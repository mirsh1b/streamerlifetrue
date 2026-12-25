#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Deliberately separate from ordinary isolated probes: this tests the real production
    // command-line Save path, not merely an injected temporary CareerStore in the Editor.
    internal sealed class PortableCareerProbe:MonoBehaviour
    {
        const string Flag="-probePortableCareer",Fixture="STL_NATIVE_PORTABLE_ONLY_V1\n";
        static string preparedSave,preparedRoot;
        static bool attached,guarded;
        static Dictionary<string,string> beforeLegacy;
        ApartmentBootstrap boot;
        string phase;
        [Serializable] sealed class Receipt { public string id;public long revision;public long balance; }
        static readonly string[] FloatKeys={"afterSix.presentation.v1.look","afterSix.presentation.v1.type",
            "StreamerLife.Audio.master","StreamerLife.Audio.room","StreamerLife.Audio.ui"};
        static readonly string[] IntKeys={"afterSix.presentation.v1.calm","afterSix.presentation.v1.contrast","afterSix.presentation.v1.window",
            "afterSix.presentation.v1.pixels","afterSix.presentation.v1.frames"};

        internal static bool BeforeWorld(out string phase)
        {
            phase=null;var args=Environment.GetCommandLineArgs();
            int index=Array.FindIndex(args,x=>string.Equals(x,Flag,StringComparison.OrdinalIgnoreCase));
            if(index<0)return true;
            try
            {
                Need(!guarded&&Array.FindLastIndex(args,x=>string.Equals(x,Flag,StringComparison.OrdinalIgnoreCase))==index&&index+1<args.Length,
                    "Single explicit portable fixture phase required.");
                phase=args[index+1];Need(phase=="write"||phase=="read","Unknown portable fixture phase.");
                foreach(var flag in new[]{"-probeBrandStorage","-probeApartmentPlayer","-probeStreamerApartment","-probeStreamerDesktop","-probeVirtualEntertainment","-probeStreamerEntertainment"})
                    Need(!Array.Exists(args,x=>string.Equals(x,flag,StringComparison.OrdinalIgnoreCase)),"Do not combine two Development probes.");
                Need(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true"&&Environment.GetEnvironmentVariable("RUNNER_OS")=="Windows",
                    "Portable fixture is allowed only in a disposable Windows Actions process.");
                Need(Application.platform==RuntimePlatform.WindowsPlayer&&Application.companyName=="Streamer Life"&&Application.productName=="Streamer Life"&&
                    Application.identifier=="com.streamerlifetrue.game"&&Path.GetFileName(Application.dataPath)=="StreamerLifeTrue_Data"&&
                    Application.version==Environment.GetEnvironmentVariable("STL_EXPECTED_PORTABLE_VERSION"),
                    "Exact verified game/company/portable Development Player required.");
                string runner=Environment.GetEnvironmentVariable("RUNNER_TEMP");
                Need(!string.IsNullOrWhiteSpace(runner)&&Path.IsPathFullyQualified(runner),"Missing disposable runner root.");
                preparedSave=PortableCareerPaths.Resolve(args,Application.dataPath);
                Need(preparedSave!=null,"Explicit sibling Save argument required.");
                preparedRoot=Path.GetDirectoryName(preparedSave);
                string expectedParent=Path.GetDirectoryName(preparedRoot);
                Need(string.Equals(Path.GetFullPath(runner).TrimEnd(Path.DirectorySeparatorChar),expectedParent,StringComparison.OrdinalIgnoreCase),
                    "Fixture game must be in a new direct child of RUNNER_TEMP.");
                string folder=Path.GetFileName(preparedRoot);
                const string prefix="streamer-portable-native-",suffix=" (Save and spaces)";
                Need(folder.StartsWith(prefix,StringComparison.Ordinal)&&folder.EndsWith(suffix,StringComparison.Ordinal)&&
                    folder.Length==prefix.Length+32+suffix.Length&&Guid.TryParseExact(folder.Substring(prefix.Length,32),"N",out _),
                    "Wrong isolated fixture root name.");
                string guard=Path.Combine(preparedRoot,"portable-fixture-v1.txt");
                PortableCareerPaths.RejectLink(guard);
                Need(File.Exists(guard)&&new FileInfo(guard).Length<=64&&File.ReadAllText(guard)==Fixture,"Missing exact fixture marker.");
                CheckOrdinarySaveAbsent();
                beforeLegacy=LegacySnapshot();
                string receipt=Path.Combine(preparedRoot,"portable-expected.json");
                PortableCareerPaths.RejectLink(receipt);
                string report=Path.Combine(preparedRoot,"portable-"+phase+".txt");PortableCareerPaths.RejectLink(report);
                Need(!File.Exists(report),"Never overwrite a former portable test report.");
                if(phase=="write")
                {
                    Need(!File.Exists(receipt)&&(!Directory.Exists(preparedSave)||!HasEntries(preparedSave)),
                        "Write phase will never modify an existing portable profile.");
                }
                else
                {
                    Need(File.Exists(receipt)&&new FileInfo(receipt).Length<1024,"Missing first actual process receipt.");
                    Need(File.Exists(Path.Combine(preparedSave,"career.json"))&&File.Exists(Path.Combine(preparedSave,"settings.json")),
                        "Read phase requires files written by the previous process.");
                }
                guarded=true;Application.runInBackground=true;return true;
            }
            catch(Exception e){FailStartup(e.Message);return false;}
        }
        static bool HasEntries(string dir)
        {using(var enumerator=Directory.EnumerateFileSystemEntries(dir).GetEnumerator())return enumerator.MoveNext();}
        static void Need(bool condition,string note){if(!condition)throw new InvalidOperationException(note);}
        static void CheckOrdinarySaveAbsent()
        {
            string current=Path.GetFullPath(Application.persistentDataPath);
            string low=Path.GetDirectoryName(Path.GetDirectoryName(current));
            Need(Path.GetFileName(low)=="LocalLow","Expected actual Windows LocalLow namespace.");
            // Never read either profile while proving an adjacent Save. Safety guard touches names only.
            foreach(string name in new[]{"Streamer Life","Streamer Life True"})
            {
                string company=Path.Combine(low,name),product=Path.Combine(company,name),slot=Path.Combine(product,"career");
                PortableCareerPaths.RejectLink(low);PortableCareerPaths.RejectLink(company);PortableCareerPaths.RejectLink(product);
                PortableCareerPaths.RejectLink(slot);
                Need(!Directory.Exists(slot)&&!File.Exists(slot),"Ordinary save directory unexpectedly exists; refuse fixture.");
            }
        }
        static Dictionary<string,string> LegacySnapshot()
        {
            var state=new Dictionary<string,string>();
            foreach(var key in FloatKeys)state.Add(key,PlayerPrefs.HasKey(key)?PlayerPrefs.GetFloat(key).ToString("R",CultureInfo.InvariantCulture):null);
            foreach(var key in IntKeys)state.Add(key,PlayerPrefs.HasKey(key)?PlayerPrefs.GetInt(key).ToString(CultureInfo.InvariantCulture):null);
            return state;
        }
        static void CheckLegacyUntouched()
        {
            CheckOrdinarySaveAbsent();var now=LegacySnapshot();
            foreach(var pair in beforeLegacy)Need(now[pair.Key]==pair.Value,"Legacy preference was unexpectedly written.");
        }
        internal static void FailStartup(string error)
        {Debug.LogError("STL_PORTABLE_CAREER_FAIL: "+error);Application.Quit(1);}
        internal static void Attach(ApartmentBootstrap owner,string phase)
        {
            if(!guarded||attached||owner.IsolatedSaveDirectory!=null){FailStartup("Portable test must use the actual command-line root, not injected isolated storage.");return;}
            attached=true;var host=new GameObject("STL actual portable process probe");var probe=host.AddComponent<PortableCareerProbe>();
            probe.boot=owner;probe.phase=phase;probe.StartCoroutine(probe.Run());
        }
        IEnumerator Run()
        {
            yield return null; // allow real mixer Start and production title initialization
            try
            {
                Need(boot!=null&&boot.GameFlow!=null&&string.IsNullOrEmpty(boot.StartupError),"Real apartment failed to initialize.");
                var flow=boot.GameFlow;var career=flow.Career;var receipt=Path.Combine(preparedRoot,"portable-expected.json");
                if(phase=="write")
                {
                    Need(!career.HasSave&&flow.ProbeHasPortablePreferences,"Genuinely fresh portable service and preferences required.");
                    Need(career.StartNewCareer(false)&&career.Profile.CurrentHomeId==CareerProfile.StarterHomeId,"Actual fresh career creation failed.");
                    Need(career.SetEncoderSettings(540,24,4500)&&career.SetTestHome(CareerProfile.ComfortHomeId),"Actual career updates failed.");
                    flow.ProbeSetPortablePreferences();
                    var p=career.Profile;
                    WriteNew(receipt,JsonUtility.ToJson(new Receipt{id=p.CareerId,revision=p.Revision,balance=p.Balance}));
                }
                Need(career.HasSave&&flow.ProbeHasPortablePreferences,"Real portable career/settings were not loaded.");
                var expected=JsonUtility.FromJson<Receipt>(File.ReadAllText(receipt));
                var current=career.Profile;
                Need(expected!=null&&!string.IsNullOrEmpty(expected.id)&&current.CareerId==expected.id&&current.Revision==expected.revision&&current.Balance==expected.balance,
                    "Real service differs from the first native process identity/revision/balance.");
                Need(current.Version==CareerProfile.CurrentVersion&&current.EncoderHeight==540&&current.EncoderFps==24&&current.EncoderKbps==4500&&current.CurrentHomeId==CareerProfile.ComfortHomeId,
                    "Real encoder/home choices were not persisted.");
                var onDisk=new CareerStore(preparedSave).Load();
                Need(onDisk.Status==CareerLoadStatus.Loaded&&onDisk.Profile.CareerId==current.CareerId&&onDisk.Profile.Revision==current.Revision&&onDisk.Profile.Balance==current.Balance,
                    "On-disk sibling Save does not contain the actual CareerService snapshot.");
                Need(File.Exists(Path.Combine(preparedSave,"career.json.bak")),"Two real commits did not produce the adjacent backup.");
                var diskPrefs=PortablePresentation.Load(preparedSave);
                Need(diskPrefs!=null&&Near(diskPrefs.Look,1.35f)&&Near(diskPrefs.Scale,1.2f)&&Near(diskPrefs.Master,.42f)&&Near(diskPrefs.Room,.34f)&&Near(diskPrefs.Ui,.53f)&&diskPrefs.Calm,
                    "Saved portable settings are not the exact chosen values.");
                Need(flow.ProbeVerifyPortablePreferences(),"Actual GameFlow and mixer do not use the saved portable preferences.");
                CheckLegacyUntouched();
                WriteNew(Path.Combine(preparedRoot,"portable-"+phase+".txt"),"STL_PORTABLE_CAREER_PASS "+phase+" — exact adjacent career, encoder, home, backup and mixer values. Ordinary career absent; legacy settings unchanged.");
                Debug.Log("STL_PORTABLE_CAREER_PASS "+phase);Application.Quit(0);
            }
            catch(Exception e){FailStartup(e.Message);}
        }
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.0001f;
        static void WriteNew(string path,string contents)
        {
            PortableCareerPaths.RejectLink(path);using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {var bytes=System.Text.Encoding.UTF8.GetBytes(contents);f.Write(bytes,0,bytes.Length);f.Flush(true);}
        }
    }
    public sealed partial class ApartmentGameFlow
    {
        internal bool ProbeHasPortablePreferences=>prefs!=null&&prefs.IsPortable;
        internal void ProbeSetPortablePreferences()
        {
            if(!ProbeHasPortablePreferences)throw new InvalidOperationException("Refuse changing nonportable preferences.");
            prefs.Sensitivity=1.35f;prefs.TextScale=1.2f;prefs.Master=.42f;prefs.Room=.34f;prefs.Interface=.53f;prefs.ReducedMotion=true;
            ApplyPresentationSettings();ApplyVolumes();
        }
        internal bool ProbeVerifyPortablePreferences()=>ProbeHasPortablePreferences&&roomAudio!=null&&prefs.ReducedMotion&&
            Mathf.Abs(prefs.Sensitivity-1.35f)<.0001f&&Mathf.Abs(prefs.TextScale-1.2f)<.0001f&&
            Mathf.Abs(prefs.Master-.42f)<.0001f&&Mathf.Abs(prefs.Room-.34f)<.0001f&&Mathf.Abs(prefs.Interface-.53f)<.0001f&&
            Mathf.Abs(roomAudio.MasterVolume-.42f)<.0001f&&Mathf.Abs(roomAudio.RoomVolume-.34f)<.0001f&&Mathf.Abs(roomAudio.UiVolume-.53f)<.0001f;
        }
    }
#endif
