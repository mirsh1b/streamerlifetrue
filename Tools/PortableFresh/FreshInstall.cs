using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

internal static class FreshInstall
{
    const string Game="StreamerLifeTrue.exe", Launcher="StreamerLifeTrue.Launcher.exe";
    const string Candidate="1a13572f3a6e0f4b858885229bd4e094569ad627cffd3220338ae533a06a92e9";
    const string Shipping="791fea5f500064d597a82d00b06296ca87ca9336d331ba82e805cb83ac0161cb";
    const string TableHash="9eeab413a62b7afa7993cf461bc29fd6a78affdec0978cc01e228455381846e8";
    const string ShippingSource="8cf311a6fb1285890b7c2878e0400a05059bf88d";
    [DataContract]sealed class Table{
        [DataMember(Name="archiveSha256")]public string Hash;
        [DataMember(Name="commit")]public string Commit;
        [DataMember(Name="version")]public string Version;
        [DataMember(Name="files")]public List<Entry> Files;
    }
    [DataContract]sealed class Entry{
        [DataMember(Name="path")]public string Path;
        [DataMember(Name="sizeBytes")]public long Size;
        [DataMember(Name="sha256")]public string Hash;
    }
    [DataContract]sealed class Manifest{
        [DataMember(Name="sha256")]public string Hash;
        [DataMember(Name="commit")]public string Commit;
        [DataMember(Name="version")]public string Version;
        [DataMember(Name="sizeBytes")]public long Size;
        [DataMember(Name="entryPoint")]public string EntryPoint;
    }
    static void Need(bool c,string msg){if(!c)throw new InvalidDataException(msg);}
    static string Hash(string path){using(var input=File.OpenRead(path))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();}
    static T Read<T>(string path){using(var file=File.OpenRead(path))return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(file);}
    static string SafeChild(string root,string rel){
        Need(!Path.IsPathRooted(rel)&&!rel.Contains(":")&&!rel.Contains("\\")&&!rel.Split('/').Any(p=>p==".."||p=="."||p==""),"Unsafe published index path");
        string child=Path.GetFullPath(Path.Combine(root,rel));
        Need(child.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"File outside fixture root");
        return child;
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
    static extern SafeFileHandle CreateFileW(string path,uint access,uint sharing,IntPtr security,uint disposition,uint flags,IntPtr template);
    static string ReadZone(string exe){
        using(var h=CreateFileW(exe+":Zone.Identifier",0x80000000,1,IntPtr.Zero,3,0x80,IntPtr.Zero)){
            Need(h!=null&&!h.IsInvalid,"Expected real Internet Zone on installed Player");
            using(var fs=new FileStream(h,FileAccess.Read))using(var r=new StreamReader(fs))return r.ReadToEnd();
        }
    }
    [STAThread]static int Main(string[] args){
        Process p=null;string root=null,oldRoot=null,evidence=null;
        try{
            Need(Environment.OSVersion.Platform==PlatformID.Win32NT&&Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true"&&Environment.GetEnvironmentVariable("RUNNER_OS")=="Windows","Fresh disposable Windows Actions worker required");
            Need(args.Length==3,"FreshInstall <exact candidate exe> <official game index> <new evidence directory>");
            evidence=Path.GetFullPath(args[2]);Need(!Directory.Exists(evidence)&&!File.Exists(evidence),"Evidence directory already exists");
            var binary=Path.GetFullPath(args[0]);Need(Hash(binary)==Candidate&&FileVersionInfo.GetVersionInfo(binary).FileVersion=="1.2.1.0","Wrong effective launcher candidate");
            var index=Path.GetFullPath(args[1]);Need(Hash(index)==TableHash,"Wrong exact public target file index");
            var table=Read<Table>(index);Need(table.Version=="0.1.2"&&table.Commit==ShippingSource&&table.Hash==Shipping&&table.Files.Count==189,"Wrong published game file index");
            oldRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StreamerLifeTrue");
            Need(!File.Exists(oldRoot)&&!Directory.Exists(oldRoot),"A real preexisting profile is not an isolated fixture");
            Directory.CreateDirectory(evidence);
            root=Path.Combine(Environment.GetEnvironmentVariable("RUNNER_TEMP"),"fresh-portable-"+Guid.NewGuid().ToString("N"),"Игры","Streamer Life");
            Need(!Directory.Exists(root),"Fresh folder already exists");Directory.CreateDirectory(root);
            string exe=Path.Combine(root,Launcher);File.Copy(binary,exe,false);
            Need(Directory.GetFiles(root).Length==1&&Directory.GetDirectories(root).Length==0,"Expected only exact launcher in blank folder");
            // No injected cache, proxy, fixtures, manifest, local game or updater API.
            // This actual candidate must use its ordinary public anonymous discovery and download.
            p=Process.Start(new ProcessStartInfo(exe){UseShellExecute=true,WorkingDirectory=root});
            var watch=Stopwatch.StartNew();var game=Path.Combine(root,"Game");var marker=Path.Combine(game,".installed.json");
            var ready=false;
            while(watch.Elapsed.TotalSeconds<300){
                Need(!p.HasExited,"Actual GUI exited before install");
                Need(OwnedNativeWindows.MigrationDialog(p)==IntPtr.Zero,"Fresh install presented a legacy migration dialog");
                if(File.Exists(marker)&&OwnedNativeWindows.PlayEnabled(p)){ready=true;break;}
                Thread.Sleep(500);
            }
            Need(ready,"Actual public fresh install did not reach enabled Play in adjacent folder");
            var m=Read<Manifest>(marker);Need(m.Hash==Shipping&&m.Commit==ShippingSource&&m.Version=="0.1.2"&&m.Size==100985178&&m.EntryPoint==Game,"Wrong actual installed public release");
            Need(Directory.GetFiles(game,"*",SearchOption.AllDirectories).Length==190&&
                Directory.GetFiles(game,"*",SearchOption.AllDirectories).All(f=>(File.GetAttributes(f)&FileAttributes.ReparsePoint)==0),"Unexpected installed files");
            var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var f in table.Files){
                Need(seen.Add(f.Path),"Duplicate table file");
                string path=SafeChild(game,f.Path);Need(File.Exists(path)&&new FileInfo(path).Length==f.Size&&Hash(path)==f.Hash,"Fresh public install bytes differ: "+f.Path);
            }
            Need(ReadZone(Path.Combine(game,Game)).Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Contains("ZoneId=3"),"Missing normal Windows Internet Zone");
            Need(!Directory.Exists(oldRoot)&&!File.Exists(oldRoot),"Unexpected separate legacy AppData store created");
            Need(File.Exists(Path.Combine(root,"LauncherData","owner.txt"))&&File.Exists(exe),"Adjacent root not owned");
            OwnedNativeWindows.Report(p,evidence,"fresh-adjacent-public",root,Path.Combine(oldRoot,"Launcher"),0);
            File.WriteAllText(Path.Combine(evidence,"fresh-public-native.txt"),"PASS: exact 1.2.1 candidate "+Candidate+" newly installed actual anonymous public 0.1.2 "+Shipping+"; all 189 files matched official digests; stable adjacent Game path; enabled actual Play; preserved ZoneId=3; no legacy AppData created; no game launched.");
            Console.WriteLine("PASS: real candidate on Windows downloaded the current ordinary public game into blank adjacent folder; 189 files and actual Play.");
            return 0;
        }catch(Exception e){
            if(evidence!=null&&Directory.Exists(evidence)&&p!=null&&root!=null&&oldRoot!=null)
                try{OwnedNativeWindows.Report(p,evidence,"fresh-failure",root,Path.Combine(oldRoot,"Launcher"),0);}catch(IOException){}
            Console.Error.WriteLine(e);return 1;
        }finally{
            if(p!=null){if(!p.HasExited){p.CloseMainWindow();if(!p.WaitForExit(5000)){p.Kill();p.WaitForExit();}}p.Dispose();}
            // Retain only runner-owned evidence; never remove a real user folder.
        }
    }
}
