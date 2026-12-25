using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Optional fallback for a player who skipped the previous sidecar-producing build.
    // Read-only access to exactly this game's former Unity preferences hive and exact
    // known keys; never export the hive, read arbitrary values or write legacy keys.
    internal static class LegacyWindowsPresentation
    {
        const string OldKey=@"Software\Streamer Life True\Streamer Life True";
        const string UiPrefix="afterSix.presentation.v1.",AudioPrefix="StreamerLife.Audio.";
        const uint Binary=3,DWord=4;
        const int Success=0,NoMore=259,MoreData=234;
        static readonly string[] FloatNames={"look","type","master","room","ui"};
        static readonly string[] IntNames={"calm","contrast","window","pixels","frames"};
        static string FullFloat(int i)=>(i<2?UiPrefix:AudioPrefix)+FloatNames[i];
        static string FullInt(int i)=>UiPrefix+IntNames[i];

        internal static bool Matches(string raw,string expected)
        {
            if(string.Equals(raw,expected,StringComparison.Ordinal))return true;
            string prefix=expected+"_h";
            if(raw==null||!raw.StartsWith(prefix,StringComparison.Ordinal)||raw.Length<=prefix.Length||raw.Length>prefix.Length+10)return false;
            for(int i=prefix.Length;i<raw.Length;i++)if(raw[i]<'0'||raw[i]>'9')return false;
            return true;
        }
        internal static bool DecodeFloat(uint kind,byte[] data,float min,float max,out float value)
        {
            value=0;if(kind!=Binary||data==null||data.Length!=4)return false;
            value=BitConverter.ToSingle(data,0);
            return !float.IsNaN(value)&&!float.IsInfinity(value)&&value>=min&&value<=max;
        }
        internal static bool DecodeInt(uint kind,byte[] data,int max,out int value)
        {
            value=0;if(kind!=DWord||data==null||data.Length!=4)return false;
            value=BitConverter.ToInt32(data,0);return value>=0&&value<=max;
        }
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int RegOpenKeyExW(IntPtr hKey,string subKey,uint options,int access,out IntPtr key);
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int RegEnumValueW(IntPtr key,uint index,StringBuilder name,ref uint length,IntPtr reserve,IntPtr kind,IntPtr data,IntPtr dataLength);
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int RegQueryValueExW(IntPtr key,string name,IntPtr reserved,out uint kind,[Out] byte[] data,ref uint length);
        [DllImport("advapi32.dll",ExactSpelling=true)]
        static extern int RegCloseKey(IntPtr key);
        // Purely diagnostic on the guarded disposable BrandStorageProbe fixture.
        // Release builds compile out both the call and its arguments; ordinary
        // Development starts also never emit registry details.
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        internal static void TraceSynthetic(string diagnostic)
        {
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            if(BrandStorageProbe.SyntheticDiagnosticsEnabled)Debug.Log("STL_BRAND_LEGACY_LOOKUP "+diagnostic);
#endif
        }
        internal static void ReadMissing(ApartmentPreferences p)
        {
            if(Application.platform!=RuntimePlatform.WindowsPlayer||Application.companyName!="Streamer Life"||Application.productName!="Streamer Life")return;
            IntPtr key=IntPtr.Zero;
            try
            {
                // KEY_QUERY_VALUE only. Enumerate value *names* in one former product key
                // to resolve Unity's optional numeric hash suffix; query bytes only for the
                // exact ten recognized keys without a current-product PlayerPrefs value.
                int openResult=RegOpenKeyExW(new IntPtr(unchecked((int)0x80000001)),OldKey,0,1,out key);
                TraceSynthetic("openCode="+openResult+" handlePresent="+(key!=IntPtr.Zero));
                if(openResult!=Success)return;
                var names=new Dictionary<string,string>(StringComparer.Ordinal);var ambiguous=new HashSet<string>(StringComparer.Ordinal);
                for(int i=0;i<FloatNames.Length;i++)names.Add(FullFloat(i),null);
                for(int i=0;i<IntNames.Length;i++)names.Add(FullInt(i),null);
                var expected=new List<string>(names.Keys);
                var raw=new StringBuilder(256);bool complete=false;
                for(uint index=0;index<4096;index++)
                {
                    raw.Clear();uint count=(uint)raw.Capacity;
                    int result=RegEnumValueW(key,index,raw,ref count,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
                    if(result==NoMore){complete=true;TraceSynthetic("enumComplete count="+index);break;}
                    if(result==MoreData){TraceSynthetic("enumOversize index="+index+" count="+count);continue;} // a name longer than 255 chars cannot be a supported key
                    if(result!=Success){TraceSynthetic("enumFailure index="+index+" code="+result);return;}
                    string actual=raw.ToString();bool matched=false;
                    foreach(var known in expected)if(Matches(actual,known))
                    {
                        if(names[known]!=null)ambiguous.Add(known);else names[known]=actual;
                        matched=true;TraceSynthetic("enumMatch "+known+" nameChars="+count+" managedChars="+actual.Length);
                        break;
                    }
                    if(!matched)TraceSynthetic("enumUnmatched nameChars="+count+" managedChars="+actual.Length);
                }
                if(!complete)return;
                Action<string,float,float,Action<float>> readFloat=(known,min,max,assign)=>{
                    bool current=PlayerPrefs.HasKey(known),multiple=ambiguous.Contains(known),present=names[known]!=null;
                    TraceSynthetic("float "+known+" current="+current+" multiple="+multiple+" present="+present);
                    if(current||multiple||!present)return;
                    byte[] data=new byte[4];uint length=4;
                    int result=RegQueryValueExW(key,names[known],IntPtr.Zero,out var kind,data,ref length);
                    float value=0;bool decoded=result==Success&&length==4&&DecodeFloat(kind,data,min,max,out value);
                    TraceSynthetic("float "+known+" query="+result+" kind="+kind+" length="+length+" hex="+BitConverter.ToString(data)+" decoded="+decoded+" value="+value.ToString("R",System.Globalization.CultureInfo.InvariantCulture));
                    if(decoded)assign(value);
                };
                Action<string,int,Action<int>> readInt=(known,max,assign)=>{
                    bool current=PlayerPrefs.HasKey(known),multiple=ambiguous.Contains(known),present=names[known]!=null;
                    TraceSynthetic("int "+known+" current="+current+" multiple="+multiple+" present="+present);
                    if(current||multiple||!present)return;
                    byte[] data=new byte[4];uint length=4;
                    int result=RegQueryValueExW(key,names[known],IntPtr.Zero,out var kind,data,ref length);
                    int value=0;bool decoded=result==Success&&length==4&&DecodeInt(kind,data,max,out value);
                    TraceSynthetic("int "+known+" query="+result+" kind="+kind+" length="+length+" hex="+BitConverter.ToString(data)+" decoded="+decoded+" value="+value);
                    if(decoded)assign(value);
                };
                readFloat(FullFloat(0),.3f,4f,v=>p.Sensitivity=v);
                readFloat(FullFloat(1),1f,1.3f,v=>p.TextScale=v);
                readFloat(FullFloat(2),0f,1f,v=>p.Master=v);
                readFloat(FullFloat(3),0f,1f,v=>p.Room=v);
                readFloat(FullFloat(4),0f,1f,v=>p.Interface=v);
                readInt(FullInt(0),1,v=>p.ReducedMotion=v==1);
                readInt(FullInt(1),1,v=>p.HighContrast=v==1);
                readInt(FullInt(2),1,v=>p.ScreenMode=v);
                readInt(FullInt(3),2,v=>p.Resolution=v);
                readInt(FullInt(4),2,v=>p.FrameLimit=v);
            }
            catch(DllNotFoundException){TraceSynthetic("dllMissing");}catch(EntryPointNotFoundException){TraceSynthetic("entryMissing");}
            finally{if(key!=IntPtr.Zero)RegCloseKey(key);}
        }
    }
}
