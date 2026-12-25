using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Net;
using System.Net.Sockets;
using System.Management;
using Microsoft.Win32.SafeHandles;

internal static class SaveChoiceNative
{
    const string Game="StreamerLifeTrue.exe", Launcher="StreamerLifeTrue.Launcher.exe";
    const string ExeHash="1a13572f3a6e0f4b858885229bd4e094569ad627cffd3220338ae533a06a92e9";
    const string OldSource="8cf311a6fb1285890b7c2878e0400a05059bf88d";
    const string Marker="streamer-portable-save-v1.txt";
    const BindingFlags Any=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    [DataContract]sealed class Input {
        [DataMember(Name="shippingSource")]public string Source="";
        [DataMember(Name="shippingArchiveSha256")]public string Archive="";
        [DataMember(Name="shippingArchiveSize")]public long Size=0;
        [DataMember(Name="version")]public string Version="";
        [DataMember(Name="workflowRunId")]public long Run=0;
        [DataMember(Name="workflowRunAttempt")]public long Attempt=0;
        [DataMember(Name="launcherExeSha256")]public string LauncherHash="";
        [DataMember(Name="portableMarkerVerified")]public bool Marked=false;
    }
    [DataContract]sealed class Historical {
        [DataMember(Name="schema")]public int Schema=0;
        [DataMember(Name="id")]public string Id="";
        [DataMember(Name="hash")]public string Hash="";
    }
    [DataContract]sealed class Receipt {
        [DataMember]public int schemaVersion=1;
        [DataMember]public long workflowRunId,workflowRunAttempt;
        [DataMember]public int installedFileCount;
        [DataMember]public string shippingSource,shippingArchiveSha256,shippingVersion,launcherExeSha256,historicalSource,choice,
            originalPrimarySha256,originalBackupSha256,launchOutcome;
        [DataMember]public bool actualAppDialogObserved,oldPrimaryUnchanged,oldBackupUnchanged,observedCopiedPrimary,
            observedCopiedBackup,freshDecision,deferralReopened,actualGameProcessObserved,normalArgsObserved,
            actualGameBootMarkerObserved,actualGameClosedCleanly,ordinaryInternetZonePreserved,osSecurityAcknowledged=false;
    }
    static void Need(bool b,string msg){if(!b)throw new InvalidDataException(msg);}
    static T Read<T>(string file){using(var src=File.OpenRead(file))return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(src);}
    static string Hash(string file){using(var f=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
        using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();}
    static bool SameHash(string file,string hash){try{return File.Exists(file)&&Hash(file)==hash;}catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}}
    static bool EqualsPath(string a,string b)=>string.Equals(a,b,StringComparison.OrdinalIgnoreCase);
    static void Absent(string p){Need(!File.Exists(p)&&!Directory.Exists(p),"Refuse preexisting profile or fixture location.");}
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
    static extern SafeFileHandle CreateFileW(string path,uint access,uint sharing,IntPtr security,uint disposition,uint flags,IntPtr template);
    static string ReadZone(string exe){
        using(var h=CreateFileW(exe+":Zone.Identifier",0x80000000,1,IntPtr.Zero,3,0x80,IntPtr.Zero)){
            Need(h!=null&&!h.IsInvalid,"Expected actual ordinary Internet Zone stream");
            using(var f=new FileStream(h,FileAccess.Read))using(var r=new StreamReader(f))return r.ReadToEnd();
        }
    }
    static void SeedThroughPublishedStore(string launcher,string root,string pair,Input x){
        // Reflect only fixed methods in the exact immutable already-published launcher,
        // with CLR-typed arguments and no alternate Player start. It owns archive/NTFS
        // validation, the actual adjacent game promotion and internal installed marker.
        var a=Assembly.Load(File.ReadAllBytes(launcher));
        var layoutType=a.GetType("StreamerLife.Launcher.PortableGameDirectory",true);
        var storeType=a.GetType("StreamerLife.Launcher.InstallStore",true);
        var manifestType=a.GetType("StreamerLife.Launcher.ReleaseManifest",true);
        var extractType=a.GetType("StreamerLife.Launcher.ArchiveInstall",true);
        object manifest;using(var f=File.OpenRead(Path.Combine(pair,"streamerlifetrue-win-x64.json")))
            manifest=new DataContractJsonSerializer(manifestType).ReadObject(f);
        Need((string)manifestType.GetField("Version",Any).GetValue(manifest)==x.Version&&
             (string)manifestType.GetField("Commit",Any).GetValue(manifest)==x.Source&&
             (string)manifestType.GetField("Sha256",Any).GetValue(manifest)==x.Archive&&
             (long)manifestType.GetField("Size",Any).GetValue(manifest)==x.Size,"Manifest is not the authenticated marked shipping pair.");
        var layout=Activator.CreateInstance(layoutType,Any,null,new object[]{root},null);
        var store=Activator.CreateInstance(storeType,Any,null,new object[]{layout,new Func<bool>(()=>false)},null);
        string work=(string)layoutType.GetMethod("NewWorkDirectory",Any).Invoke(layout,null);
        string stage=Path.Combine(work,"game");
        extractType.GetMethod("Extract",Any).Invoke(null,new object[]{Path.Combine(pair,"StreamerLifeTrue-Windows-x64.zip"),stage,manifest,CancellationToken.None});
        storeType.GetMethod("Commit",Any).Invoke(store,new object[]{stage,manifest});
        Need(File.Exists(Path.Combine(root,"Game",".installed.json"))&&File.ReadAllText(Path.Combine(root,"Game",Marker))=="streamer-portable-save-v1\n",
             "Published store did not install exact marked shipping package.");
    }

    static int VerifySeededFiles(string archive,string game){
        int count=0;var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using(var zip=ZipFile.OpenRead(archive))
        foreach(var e in zip.Entries){
            if(e.Name.Length==0)continue;
            string path=Path.GetFullPath(Path.Combine(game,e.FullName));
            Need(!Path.IsPathRooted(e.FullName)&&e.FullName.IndexOf(':')<0&&!e.FullName.Split('/', '\\').Any(v=>v==".."||v==".")&&
                 path.StartsWith(game+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)&&seen.Add(e.FullName),
                 "Invalid path in previously authenticated shipping ZIP.");
            Need(File.Exists(path)&&new FileInfo(path).Length==e.Length,"Seeded game file length changed.");
            string expected;using(var data=e.Open())using(var h=SHA256.Create())expected=BitConverter.ToString(h.ComputeHash(data)).Replace("-","").ToLowerInvariant();
            Need(Hash(path)==expected,"Seeded game member digest mismatch.");
            count++;
        }
        Need(count>100&&Directory.GetFiles(game,"*",SearchOption.AllDirectories).Length==count+1,"Exact shipping files plus one owned installed marker required.");
        return count;
    }
    static Process FindActualGame(string exe){
        var matches=new List<Process>();
        foreach(var p in Process.GetProcessesByName("StreamerLifeTrue"))
        {
            try{
                if(p.HasExited){p.Dispose();continue;}
                if(EqualsPath(p.MainModule.FileName,exe)){matches.Add(p);continue;}
            }catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
            p.Dispose();throw new InvalidDataException("A game not belonging to the disposable fixture appeared.");
        }
        if(matches.Count>1){foreach(var p in matches)p.Dispose();throw new InvalidDataException("More than one actual fixture game process.");}
        return matches.SingleOrDefault();
    }
    static bool NativeArguments(Process p,string save,string logs){
        using(var q=new ManagementObjectSearcher("SELECT CommandLine,ExecutablePath FROM Win32_Process WHERE ProcessId="+p.Id))
        using(var set=q.Get()){
            foreach(ManagementObject row in set){
                var args=(string)row["CommandLine"];
                if(args!=null&&EqualsPath((string)row["ExecutablePath"],p.MainModule.FileName)&&
                    args.Contains("-streamerSaveRoot \""+save+"\"")&&args.Contains("-logFile \""+Path.Combine(logs,"Player.log")+"\"")&&
                    args.IndexOf("-probe",StringComparison.OrdinalIgnoreCase)<0)return true;
            }
        }
        return false;
    }
    static void Until(Process p,Func<bool> fn,int seconds,string message){
        var clock=Stopwatch.StartNew();while(clock.Elapsed.TotalSeconds<seconds){Need(!p.HasExited,"Actual launcher exited: "+message);if(fn())return;Thread.Sleep(100);}
        throw new TimeoutException(message);
    }
    static void StopOwned(Process p){
        if(p==null)return;
        try{if(!p.HasExited){p.CloseMainWindow();if(!p.WaitForExit(5000)){p.Kill();p.WaitForExit();}}}finally{p.Dispose();}
    }
    [STAThread]static int Main(string[] args){
        Process app=null,game=null; TcpListener block=null;Thread worker=null;bool stopped=false;int rejected=0;
        try{
            Need(Environment.OSVersion.Platform==PlatformID.Win32NT&&Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true"&&Environment.GetEnvironmentVariable("RUNNER_OS")=="Windows","Fresh disposable Actions Windows required.");
            Need(args.Length==5,"SaveChoiceNative case actual-launcher-exe game-pair historical-fixture evidence.json");
            string choice=args[0],binary=Path.GetFullPath(args[1]),pair=Path.GetFullPath(args[2]),historical=Path.GetFullPath(args[3]),outFile=Path.GetFullPath(args[4]);
            Need(choice=="yes"||choice=="cancel"||choice=="no","Wrong isolated choice.");
            var x=Read<Input>(Path.Combine(Path.GetDirectoryName(pair),"SeamInput.json"));
            Need(x.Marked&&(x.Version=="0.1.3"||x.Version=="0.1.4")&&x.LauncherHash==ExeHash&&Hash(binary)==ExeHash&&
                 FileVersionInfo.GetVersionInfo(binary).FileVersion=="1.2.1.0"&&
                 Hash(Path.Combine(pair,"StreamerLifeTrue-Windows-x64.zip"))==x.Archive&&x.Run.ToString()==Environment.GetEnvironmentVariable("GITHUB_RUN_ID")&&
                 x.Attempt.ToString()==Environment.GetEnvironmentVariable("GITHUB_RUN_ATTEMPT"),"Wrong authentic shared exact launcher/shipping input.");
            Absent(outFile);
            var h=Read<Historical>(Path.Combine(historical,"historical-brand.json"));
            string primary=Path.Combine(historical,"career.json"),backup=Path.Combine(historical,"career.json.bak");
            Need(h.Schema==5&&Guid.TryParseExact(h.Id,"N",out _)&&EqualsPath(Hash(primary),h.Hash)&&File.Exists(backup),
                 "Verified historical source writer did not produce real v5 old primary and backup.");
            string low=Path.GetFullPath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"..","LocalLow"));
            string old=Path.Combine(low,"Streamer Life True","Streamer Life True","career"),named=Path.Combine(low,"Streamer Life","Streamer Life","career");
            Absent(old);Absent(named);
            string legacyApps=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StreamerLifeTrue");
            Absent(legacyApps);
            using(var p=FindActualGame(""))Need(p==null,"Existing game not a fixture.");
            Directory.CreateDirectory(old);
            File.Copy(primary,Path.Combine(old,"career.json"),false);File.Copy(backup,Path.Combine(old,"career.json.bak"),false);
            string oldPrimary=Hash(primary),oldBackup=Hash(backup);
            string root=Path.Combine(Environment.GetEnvironmentVariable("RUNNER_TEMP"),"stl-save-choice-"+Guid.NewGuid().ToString("N"),"Игра с пробелом");
            Directory.CreateDirectory(root);
            string exe=Path.Combine(root,Launcher);File.Copy(binary,exe,false);
            SeedThroughPublishedStore(exe,root,pair,x);
            int installedFiles=VerifySeededFiles(Path.Combine(pair,"StreamerLifeTrue-Windows-x64.zip"),Path.Combine(root,"Game"));
            string gameExe=Path.Combine(root,"Game",Game),save=Path.Combine(root,"Save"),logs=Path.Combine(root,"Logs"),decision=Path.Combine(root,"LauncherData","save-origin-v1.txt");
            bool zone=ReadZone(gameExe).Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Contains("ZoneId=3");
            Need(zone,"Ordinary published store did not preserve Internet zone.");
            Directory.CreateDirectory(logs);File.WriteAllText(Path.Combine(logs,"synthetic-retained.txt"),"keep");
            // In this test only, constrain just the launcher's .NET proxy to an owned
            // local rejecting endpoint. No Windows network/security policy is changed.
            // This keeps unannounced newer releases from altering the exact seeded fixture.
            block=new TcpListener(IPAddress.Loopback,0);block.Start();int port=((IPEndPoint)block.LocalEndpoint).Port;
            var listener=block;
            worker=new Thread(()=>{while(!Volatile.Read(ref stopped)){try{using(var c=listener.AcceptTcpClient()){
                Interlocked.Increment(ref rejected);using(var s=c.GetStream()){byte[] b=Encoding.ASCII.GetBytes("HTTP/1.1 503 Service Unavailable\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");s.Write(b,0,b.Length);}
            }}catch(SocketException){}catch(ObjectDisposedException){return;}}}){IsBackground=true};worker.Start();
            File.WriteAllText(exe+".config","<configuration><system.net><defaultProxy enabled=\"true\"><proxy usesystemdefault=\"false\" bypassonlocal=\"false\" proxyaddress=\"http://127.0.0.1:"+port+"\"/></defaultProxy></system.net></configuration>");
            app=Process.Start(new ProcessStartInfo(exe){UseShellExecute=true,WorkingDirectory=root});
            Until(app,()=>OwnedSaveChoiceWindows.PlayReady(app)&&Volatile.Read(ref rejected)>0,75,"Actual owned launcher Play did not enable offline.");
            OwnedSaveChoiceWindows.ClickPlay(app);
            IntPtr dialog=IntPtr.Zero;
            Until(app,()=>{dialog=OwnedSaveChoiceWindows.ChoiceDialog(app);return dialog!=IntPtr.Zero;},30,"Actual app-owned legacy profile question absent.");
            var result=new Receipt{workflowRunId=x.Run,workflowRunAttempt=x.Attempt,shippingSource=x.Source,shippingVersion=x.Version,
                shippingArchiveSha256=x.Archive,launcherExeSha256=ExeHash,historicalSource=OldSource,choice=choice,
                originalPrimarySha256=oldPrimary,originalBackupSha256=oldBackup,installedFileCount=installedFiles,actualAppDialogObserved=true,ordinaryInternetZonePreserved=zone};
            OwnedSaveChoiceWindows.Answer(app,dialog,choice);
            if(choice=="cancel"){
                Until(app,()=>OwnedSaveChoiceWindows.PlayReady(app),20,"Cancel did not restore Play.");
                Need(!File.Exists(decision)&&!File.Exists(Path.Combine(save,"career.json"))&&!File.Exists(Path.Combine(save,"career.json.bak")),"Cancel had a side effect.");
                using(var p=FindActualGame(gameExe))Need(p==null,"Cancel launched Player.");
                OwnedSaveChoiceWindows.ClickPlay(app);
                Until(app,()=>{dialog=OwnedSaveChoiceWindows.ChoiceDialog(app);return dialog!=IntPtr.Zero;},20,"Canceled choice did not return on next Play.");
                result.deferralReopened=true;OwnedSaveChoiceWindows.Answer(app,dialog,"cancel");
                Until(app,()=>OwnedSaveChoiceWindows.PlayReady(app),20,"Second Cancel did not restore Play.");
                Need(!File.Exists(decision)&&!File.Exists(Path.Combine(save,"career.json"))&&!File.Exists(Path.Combine(save,"career.json.bak")),"Second Cancel copied or decided.");
                using(var p=FindActualGame(gameExe))Need(p==null,"Second Cancel launched Player.");
                result.launchOutcome="deferred-no-player";
            }else{
                string destPrimary=Path.Combine(save,"career.json"),destBackup=Path.Combine(save,"career.json.bak");
                var clock=Stopwatch.StartNew();bool sawChoice=false;
                while(clock.Elapsed.TotalSeconds<60){
                    Need(!app.HasExited,"Launcher exited unexpectedly after app consent.");
                    if(choice=="yes"){
                        bool primaryNow=SameHash(destPrimary,oldPrimary),backupNow=SameHash(destBackup,oldBackup);
                        result.observedCopiedPrimary|=primaryNow;result.observedCopiedBackup|=backupNow;
                        sawChoice|=primaryNow&&backupNow&&!File.Exists(Path.Combine(root,"LauncherData","save-import-v1.json"));
                    }else{
                        result.freshDecision|=File.Exists(decision)&&File.ReadAllText(decision)=="streamer-new-profile-v1";
                        Need(!SameHash(destPrimary,oldPrimary)&&!SameHash(destBackup,oldBackup),"No copied legacy profile despite fresh decision.");
                        foreach(string candidate in new[]{destPrimary,destBackup})if(File.Exists(candidate)){
                            string text=null;try{text=File.ReadAllText(candidate);}catch(IOException){}
                            Need(text==null||!text.Contains(h.Id),"Fresh career reused synthetic historical identity.");
                        }
                        sawChoice=result.freshDecision;
                    }
                    if(game==null){game=FindActualGame(gameExe);if(game!=null){result.actualGameProcessObserved=true;
                        try{result.normalArgsObserved=NativeArguments(game,save,logs);}catch(ManagementException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
                    }}
                    if(sawChoice&&(game!=null||OwnedSaveChoiceWindows.OsWarningVisible(app)||clock.Elapsed.TotalSeconds>20))break;
                    Thread.Sleep(25);
                }
                Need(sawChoice,"Actual affirmative import/fresh decision was not observed.");
                if(choice=="yes")Need(!File.Exists(decision),"Import unexpectedly chose a fresh career.");
                if(game!=null){
                    result.launchOutcome=result.normalArgsObserved?"ordinary-player-process-observed":"ordinary-player-arguments-unconfirmed";
                    string log=Path.Combine(logs,"Player.log");
                    if(!game.HasExited){
                        var boot=Stopwatch.StartNew();
                        while(boot.Elapsed.TotalSeconds<45&&!game.HasExited){
                            try{if(File.Exists(log)&&File.ReadAllText(log).Contains("STL_BOOTSTRAP_READY:")){result.actualGameBootMarkerObserved=true;break;}}catch(IOException){}
                            Thread.Sleep(500);
                        }
                        if(!game.HasExited&&game.CloseMainWindow()&&game.WaitForExit(15000))result.actualGameClosedCleanly=game.ExitCode==0;
                    }else result.actualGameClosedCleanly=game.ExitCode==0;
                }else result.launchOutcome=OwnedSaveChoiceWindows.OsWarningVisible(app)?"ordinary-os-confirmation-observed-not-acknowledged":"normal-player-launch-unconfirmed";
            }
            result.oldPrimaryUnchanged=SameHash(Path.Combine(old,"career.json"),oldPrimary);
            result.oldBackupUnchanged=SameHash(Path.Combine(old,"career.json.bak"),oldBackup);
            Need(result.oldPrimaryUnchanged&&result.oldBackupUnchanged&&File.ReadAllText(Path.Combine(logs,"synthetic-retained.txt"))=="keep",
                 "Legacy source or unrelated synthetic logs changed.");
            Need(!Directory.Exists(named),"Unexpected write to renamed ordinary LocalLow.");
            using(var f=new FileStream(outFile,FileMode.CreateNew,FileAccess.Write,FileShare.None))new DataContractJsonSerializer(typeof(Receipt)).WriteObject(f,result);
            Console.WriteLine("PASS: actual published launcher app-owned "+choice+" choice; exact old source preserved. Launch outcome is recorded separately: "+result.launchOutcome);
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        finally{
            StopOwned(game);if(app!=null&&!app.HasExited&&OwnedSaveChoiceWindows.OsWarningVisible(app)){app.Kill();app.WaitForExit();app.Dispose();app=null;}StopOwned(app);Volatile.Write(ref stopped,true);if(block!=null)block.Stop();if(worker!=null)worker.Join(1000);
            // Never recurse over a real user profile. Disposable fixtures are left on the CI worker.
        }
    }
}
