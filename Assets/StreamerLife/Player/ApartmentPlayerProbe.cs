#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace StreamerLifeTrue
{
    // Explicit Windows development-player QA only. The composition root supplies the isolated slot
    // BEFORE constructing a career. Never creates, reads or overwrites the owner's profile.
    internal sealed partial class ApartmentPlayerProbe : MonoBehaviour
    {
        const string Flag="-probeApartmentPlayer";
        static string preparedRoot,preparedSlot;
        static bool attached;
        ApartmentBootstrap apartment;
        string directory;
        readonly StringBuilder report=new StringBuilder();
        int checks;
        ApartmentGameFlow Flow=>apartment.GameFlow;
        WorkstationRig Rig=>apartment.Workstation;
        CareerService Career=>Flow.Career;
        sealed class ProbeSkip:Exception { internal ProbeSkip(string why):base(why){} }

        internal static bool BeforeWorld(ApartmentBootstrap instance,out string directory)
        {
            directory=null;string[] args=System.Environment.GetCommandLineArgs();int at=Array.IndexOf(args,Flag);
            if(at<0)return true;
            if(preparedRoot!=null)
            {
                if(string.Equals(instance.IsolatedSaveDirectory,preparedSlot,StringComparison.OrdinalIgnoreCase))return true;
                return Refuse("Second composition must explicitly use the same isolated slot.");
            }
            try
            {
                if(Array.LastIndexOf(args,Flag)!=at||Array.IndexOf(args,"-probeStreamerApartment")>=0||Array.IndexOf(args,"-probeStreamerDesktop")>=0)
                    throw new ArgumentException("Run the three native probes in separate player processes.");
                if(at+1>=args.Length||!Path.IsPathFullyQualified(args[at+1]))
                    throw new ArgumentException(Flag+" requires a NEW absolute output directory.");
                string absolute=Path.GetFullPath(args[at+1]);
                if(Directory.Exists(absolute)||File.Exists(absolute))throw new IOException("Output directory already exists.");
                string ordinary=Path.GetFullPath(Application.persistentDataPath).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
                if(absolute.Equals(ordinary,StringComparison.OrdinalIgnoreCase)||absolute.StartsWith(ordinary+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Never run the probe inside ordinary career storage.");
                for(var ancestor=Path.GetDirectoryName(absolute);ancestor!=null;ancestor=Path.GetDirectoryName(ancestor))
                    if(Directory.Exists(ancestor)&&(File.GetAttributes(ancestor)&FileAttributes.ReparsePoint)!=0)
                        throw new IOException("Output directory may not traverse a symbolic link.");
                Directory.CreateDirectory(absolute);
                preparedRoot=absolute;preparedSlot=Path.Combine(absolute,"career");
                instance.IsolatedSaveDirectory=preparedSlot;directory=absolute;
                Application.runInBackground=true;
                return true;
            }
            catch(Exception e){return Refuse(e.Message);}
        }
        static bool Refuse(string why)
        {Debug.LogError("STL_PLAYER_PROBE_FAIL: "+why);if(!Application.isEditor)Application.Quit(1);return false;}
        internal static void FailStartup(string output,string error)
        {
            if(string.IsNullOrEmpty(output))return;
            if(string.Equals(output,preparedRoot,StringComparison.OrdinalIgnoreCase))
                try{File.WriteAllText(Path.Combine(output,"player-probe.txt"),"STL_PLAYER_PROBE_FAIL: startup "+error);}
                catch(Exception e) when(e is IOException||e is UnauthorizedAccessException){}
            Refuse("Actual apartment startup failed: "+error);
        }
        internal static void Attach(ApartmentBootstrap instance,string output)
        {
            if(string.IsNullOrEmpty(output))return;
            if(attached||!string.Equals(output,preparedRoot,StringComparison.OrdinalIgnoreCase)||
                !string.Equals(instance.IsolatedSaveDirectory,preparedSlot,StringComparison.OrdinalIgnoreCase))
            {Refuse("Probe root or isolated career path mismatch.");return;}
            attached=true;
            var host=new GameObject("STL isolated native player probe");
            var probe=host.AddComponent<ApartmentPlayerProbe>();
            probe.apartment=instance;probe.directory=output;probe.StartCoroutine(probe.Run());
        }
        IEnumerator Run()
        {
            // Flatten nested coroutines ourselves so exceptions from any native step cause an honest
            // FAIL/SKIP report and exit code, not an abandoned Unity coroutine with no marker.
            var pending=new Stack<IEnumerator>();pending.Push(Steps());
            while(pending.Count>0)
            {
                object item=null;bool more;
                try{more=pending.Peek().MoveNext();if(more)item=pending.Peek().Current;}
                catch(ProbeSkip skip){Complete("SKIP",2,skip.Message);yield break;}
                catch(Exception e){Complete("FAIL",1,e.ToString());yield break;}
                if(!more){(pending.Pop() as IDisposable)?.Dispose();continue;}
                if(item is IEnumerator nested){pending.Push(nested);continue;}
                yield return item;
            }
            Complete("PASS",0,null);
        }
        IEnumerator Steps()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null||!SystemInfo.supportsComputeShaders||SystemInfo.graphicsShaderLevel<45)
                throw new ProbeSkip("No supported rendered HDRP device; physical monitor cannot be judged.");
            report.AppendLine("Graphics: "+SystemInfo.graphicsDeviceType+" / "+SystemInfo.graphicsDeviceName);
            yield return Focused();
            VerifyComposition(false);
            Flow.StartCareer(false);yield return null;
            Check(Flow.Mode==ApartmentMode.Walking&&!Flow.IsPaused&&Career.HasSave,"fresh isolated player at entrance");
            yield return HousingJourney();
            yield return PerformanceWindow("walk-idle",72,true);
            yield return MonitorJourney();
            yield return EquipmentJourney();
            yield return PresenterWebcamJourney();
            yield return PremiumEncoderJourney();
        }
        void VerifyComposition(bool loaded)
        {
            Check(apartment!=null&&string.IsNullOrEmpty(apartment.StartupError)&&Flow!=null&&Rig!=null,"real apartment composition");
            Check(string.Equals(apartment.IsolatedSaveDirectory,preparedSlot,StringComparison.OrdinalIgnoreCase),"exact isolated career path");
            Check(Career.HasSave==loaded,"expected save loaded state");
        }
        IEnumerator Focused()
        {
            float timeout=Time.realtimeSinceStartup+5f;
            while(!Application.isFocused&&Time.realtimeSinceStartup<timeout)yield return null;
            if(!Application.isFocused)throw new ProbeSkip("Windows player is not the focused foreground application.");
            yield return null;
        }
        void Check(bool state,string note)
        {
            if(!Application.isFocused)throw new ProbeSkip("Windows foreground focus lost during: "+note);
            if(!state)throw new InvalidOperationException(note);
            checks++;report.AppendLine("OK "+note);
        }
        void Complete(string outcome,int code,string error)
        {
            report.AppendLine("STL_PLAYER_PROBE_"+outcome+" checks="+checks);
            if(error!=null)report.AppendLine(error);
            try{File.WriteAllText(Path.Combine(directory,"player-probe.txt"),report.ToString());}
            catch(Exception e){outcome="FAIL";code=1;error="Could not write probe report: "+e.Message;}
            string marker="STL_PLAYER_PROBE_"+outcome+" checks="+checks+" output="+directory;
            if(code==1)Debug.LogError(marker+" "+error);else Debug.Log(marker+(error==null?"":" "+error));
            StartCoroutine(CloseIsolatedWorld(code));
        }
        IEnumerator CloseIsolatedWorld(int code)
        {
            // GameFlow normally intercepts quitting during an unfinished live stream. The probe
            // may fail at exactly that point. Dispose ONLY its already verified isolated root
            // before quitting, so even a failed test exits with its honest non-zero status.
            if(apartment!=null&&string.Equals(apartment.IsolatedSaveDirectory,preparedSlot,StringComparison.OrdinalIgnoreCase))
            {Destroy(apartment.gameObject);yield return null;yield return null;}
            if(!Application.isEditor)Application.Quit(code);
            else {gameObject.SetActive(false);Destroy(gameObject);}
        }
    }
}
#endif
