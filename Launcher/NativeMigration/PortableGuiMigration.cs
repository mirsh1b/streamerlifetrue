using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Microsoft.Win32.SafeHandles;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Automation;

// Native, isolated process acceptance; intentionally not compiled into the end-user launcher.
internal static class PortableGuiMigration
{
    const string Product="StreamerLifeTrue.Launcher.exe",Game="StreamerLifeTrue.exe";
    const string Hash010="559e75dd93c569440e0c5aa3c71f6735bed23c6b00b57baf239b7b5bd155b520";
    const string Hash011="8a2cb5714baa647fbf923b4a0d73e253891f738ac9439f0afff7925d656a570d";
    static readonly StringComparison CI=StringComparison.OrdinalIgnoreCase;
    [DataContract]sealed class Manifest {
        [DataMember(Name="repo")]public string Repo{get;set;}
        [DataMember(Name="version")]public string Version{get;set;}
        [DataMember(Name="commit")]public string Commit{get;set;}
        [DataMember(Name="sha256")]public string Hash{get;set;}
        [DataMember(Name="sizeBytes")]public long Size{get;set;}
        [DataMember(Name="entryPoint")]public string Entry{get;set;}
    }
    [DllImport("user32.dll")]static extern IntPtr GetDlgItem(IntPtr dialog,int id);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr button,uint message,IntPtr w,IntPtr l);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [StructLayout(LayoutKind.Sequential)] struct NativeRect { public int Left,Top,Right,Bottom; }
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr hwnd,out NativeRect rect);
    [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr hwnd,IntPtr dc,uint flags);

    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
    static extern SafeFileHandle CreateFileW(string path,uint access,uint sharing,IntPtr security,uint disposition,uint flags,IntPtr template);
    static string ReadZone(string exe)
    {
        using(var handle=CreateFileW(Path.GetFullPath(exe)+":Zone.Identifier",0x80000000,1,IntPtr.Zero,3,0x80,IntPtr.Zero)){
            Need(handle!=null&&!handle.IsInvalid,"Native Zone.Identifier stream unavailable.");
            using(var stream=new FileStream(handle,FileAccess.Read))using(var rd=new StreamReader(stream))return rd.ReadToEnd();
        }
    }
    static string Hash(Stream stream){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();}
    static string HashFile(string p){using(var input=File.OpenRead(p))return Hash(input);}
    static void Need(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
    static Manifest Read(string p){using(var f=File.OpenRead(p))return (Manifest)new DataContractJsonSerializer(typeof(Manifest)).ReadObject(f);}
    static void Absent(string p){Need(!File.Exists(p)&&!Directory.Exists(p),"Refusing to alter existing fixture or installation: "+Path.GetFileName(p));}
    static void OwnedStop(Process p){if(p!=null&&!p.HasExited){p.CloseMainWindow();if(!p.WaitForExit(5000)){p.Kill();p.WaitForExit();}}}
    static AutomationElement Window(Process p,bool prompt)
    {
        var filter=new PropertyCondition(AutomationElement.ProcessIdProperty,p.Id);
        foreach(AutomationElement w in AutomationElement.RootElement.FindAll(TreeScope.Children,filter)){
            if(w.Current.Name!="Streamer Life")continue;
            if(!prompt&&w.Current.ClassName!="#32770")return w;
            if(prompt&&w.Current.ClassName=="#32770"){
                var text=new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text);
                foreach(AutomationElement label in w.FindAll(TreeScope.Descendants,text))
                    if(label.Current.Name.StartsWith("Найдена старая игра.",StringComparison.Ordinal))return w;
            }
        }return null;
    }
    static void CaptureWindow(Process p,string evidence,string phase)
    {
        var own=Window(p,false);Need(own!=null,"Native launcher window unavailable for capture.");
        IntPtr hwnd=new IntPtr(own.Current.NativeWindowHandle);uint owner;
        GetWindowThreadProcessId(hwnd,out owner);
        Need(owner==(uint)p.Id,"Capture must be only this verified candidate's HWND.");
        Need(GetWindowRect(hwnd,out var r),"Could not query actual launcher HWND dimensions.");
        int width=r.Right-r.Left,height=r.Bottom-r.Top;
        Need(width>=240&&height>=240&&width<=1800&&height<=1400,"Invalid actual launcher window dimensions.");
        string path=Path.Combine(evidence,"launcher-"+phase+"-"+width+"x"+height+".png");
        using(var bitmap=new Bitmap(width,height,PixelFormat.Format24bppRgb))
        {
            using(var graphics=Graphics.FromImage(bitmap))
            {
                IntPtr dc=graphics.GetHdc();bool printed;
                try{printed=PrintWindow(hwnd,dc,2)||PrintWindow(hwnd,dc,0);}finally{graphics.ReleaseHdc(dc);}
                Need(printed,"Native HWND picture unavailable; refuse desktop fallback.");
            }
            var colors=new HashSet<int>();
            for(int y=4;y<height;y+=Math.Max(4,height/28))
            for(int x=4;x<width;x+=Math.Max(4,width/28))colors.Add(bitmap.GetPixel(x,y).ToArgb());
            Need(colors.Count>20,"Native HWND capture is blank or incomplete.");
            bitmap.Save(path,ImageFormat.Png);
        }
        string version=FileVersionInfo.GetVersionInfo(p.MainModule.FileName).FileVersion;
        File.WriteAllText(Path.Combine(evidence,"launcher-"+phase+"-window.txt"),
            "Actual PrintWindow of owned launcher HWND only. Version "+version+"; size "+width+"x"+height+
            "; image SHA256 "+HashFile(path)+"; EXE SHA256 "+HashFile(p.MainModule.FileName)+". No desktop or other windows.");
    }
    static void Until(Process p,Func<bool> success,int seconds,string state)
    {
        var deadline=DateTime.UtcNow.AddSeconds(seconds);
        do{if(p.HasExited)throw new IOException("Candidate exited before "+state+" ("+p.ExitCode+").");
           try{if(success())return;}catch(ElementNotAvailableException){}
           Thread.Sleep(150);
        }while(DateTime.UtcNow<deadline);
        throw new TimeoutException("Native gate did not observe "+state+".");
    }
    static string SafeChild(string root,string relative){
        Need(!Path.IsPathRooted(relative)&&relative.IndexOf(':')<0&&!relative.Split('/','\\').Any(x=>x==".."||x=="."),"Invalid path in fixed official ZIP.");
        string f=Path.GetFullPath(Path.Combine(root,relative));Need(f.StartsWith(root+Path.DirectorySeparatorChar,CI),"Outside archive root.");return f;
    }
    static Process Start(string exe)=>Process.Start(new ProcessStartInfo(exe){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(exe)});
    static int Main(string[] args)
    {
        try{
            Need(Environment.OSVersion.Platform==PlatformID.Win32NT&&Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true"&&Environment.GetEnvironmentVariable("RUNNER_OS")=="Windows","Fresh disposable Windows Actions worker required.");
            Need(args.Length==3,"Usage: PortableGuiMigration packaged-launcher.exe official-game-pair NEW-evidence-directory");
            string binary=Path.GetFullPath(args[0]),pair=Path.GetFullPath(args[1]),evidence=Path.GetFullPath(args[2]);
            Need(FileVersionInfo.GetVersionInfo(binary).FileVersion=="1.2.1.0","Expected the actual candidate 1.2.1 executable.");
            string appData=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StreamerLifeTrue");
            Absent(appData);Absent(evidence);
            string scratch=Path.Combine(Environment.GetEnvironmentVariable("RUNNER_TEMP"),"stl-portable-gui-"+Guid.NewGuid().ToString("N"));
            Absent(scratch);
            string target=Path.Combine(scratch,"Игры с пробелом","Streamer Life"),oldRoot=Path.Combine(appData,"Launcher");
            string meta=Path.Combine(pair,"streamerlifetrue-win-x64.json"),zip=Path.Combine(pair,"StreamerLifeTrue-Windows-x64.zip");
            var m=Read(meta);
            Need(m.Repo=="mirsh1b/streamerlifetrue"&&m.Entry==Game&&(
                (m.Version=="0.1.0"&&m.Hash==Hash010&&m.Size==74922560&&m.Commit=="d5b3d147c893e370fb3d77565d9f7af709a84b42")||
                (m.Version=="0.1.1"&&m.Hash==Hash011&&m.Size==88368764&&m.Commit=="f3db2c20cc42ac15b8c990efaa67cc01deee68c7")),
                "Unrecognized official source metadata.");
            Need(new FileInfo(zip).Length==m.Size&&HashFile(zip)==m.Hash,"Wrong official game ZIP.");
            Directory.CreateDirectory(evidence);Directory.CreateDirectory(target);
            string old=Path.Combine(oldRoot,"versions",m.Commit+"-"+m.Hash.Substring(0,16));Directory.CreateDirectory(old);
            var original=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            using(var a=ZipFile.OpenRead(zip))foreach(var e in a.Entries){if(e.Name.Length==0)continue;
                string file=SafeChild(old,e.FullName);Directory.CreateDirectory(Path.GetDirectoryName(file));e.ExtractToFile(file);
                original.Add(e.FullName,HashFile(file));}
            Need(original.Count==189,"Unexpected released game file count.");
            File.Copy(meta,Path.Combine(old,".installed.json"));File.Copy(meta,Path.Combine(oldRoot,"current.json"));
            File.WriteAllText(Path.Combine(old,"user-file.txt"),"preserve");
            string exe=Path.Combine(target,Product);File.Copy(binary,exe,false);
            // Constrain this copy's .NET default proxy to a socket with no outbound connection;
            // the same published Windows executable remains byte-identical. No OS proxy, hosts,
            // firewall or other applications are modified.
            var blocker=new TcpListener(IPAddress.Loopback,0);int denied=0;bool stopped=false;
            blocker.Start();int port=((IPEndPoint)blocker.LocalEndpoint).Port;
            var worker=new Thread(()=>{while(!Volatile.Read(ref stopped)){try{using(var client=blocker.AcceptTcpClient()){
                Interlocked.Increment(ref denied);using(var net=client.GetStream()){var error=Encoding.ASCII.GetBytes("HTTP/1.1 503 Unavailable\r\nConnection: close\r\nContent-Length: 0\r\n\r\n");net.Write(error,0,error.Length);}}}
                catch(SocketException){if(Volatile.Read(ref stopped))return;}catch(IOException){}catch(ObjectDisposedException){return;}}}){IsBackground=true};worker.Start();
            var config="<configuration><system.net><defaultProxy enabled=\"true\"><proxy usesystemdefault=\"false\" bypassonlocal=\"false\" proxyaddress=\"http://127.0.0.1:"+port+"\"/></defaultProxy></system.net></configuration>";
            File.WriteAllText(exe+".config",config);
            string gameDir=Path.Combine(target,"Game"),liveMeta=Path.Combine(gameDir,".installed.json");
            Process p=null;try{
                p=Start(exe);Until(p,()=>{
                    var dialog=Window(p,true);if(dialog==null)return false;
                    var hwnd=new IntPtr(dialog.Current.NativeWindowHandle);var yes=GetDlgItem(hwnd,6);
                    uint id;GetWindowThreadProcessId(yes,out id);
                    Need(yes!=IntPtr.Zero&&id==(uint)p.Id,"Wrong confirmation control/process.");
                    Need(PostMessage(yes,0x00F5,IntPtr.Zero,IntPtr.Zero),"Could not accept migration confirmation.");
                    return true;},35,"actual migration consent dialog");
                Until(p,()=>File.Exists(liveMeta)&&Window(p,false)!=null,120,"adjacent installed game and responsive main window");
                string live=Path.Combine(gameDir,Game);Need(Read(liveMeta).Hash==m.Hash&&HashFile(live)==original[Game],"Stable executable identity changed.");
                foreach(var f in original)Need(HashFile(SafeChild(gameDir,f.Key))==f.Value&&HashFile(SafeChild(old,f.Key))==f.Value,"Published byte changed: "+f.Key);
                Need(Directory.GetFiles(gameDir,"*",SearchOption.AllDirectories).Length==190&&!File.Exists(Path.Combine(gameDir,"user-file.txt"))&&File.ReadAllText(Path.Combine(old,"user-file.txt"))=="preserve","Foreign files copied or altered.");
                Need(ReadZone(live).Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Contains("ZoneId=3"),"Native Internet zone missing.");
                Until(p,()=>{var w=Window(p,false);if(w==null)return false;var btn=w.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,"Играть"));return btn!=null&&btn.Current.IsEnabled&&Volatile.Read(ref denied)>0;},45,"real enabled Play button after denied network check");
                CaptureWindow(p,evidence,"migrated");
                OwnedStop(p);p.Dispose();p=null;
                string moved=Path.Combine(scratch,"Игра после переноса");Directory.Move(target,moved);p=Start(Path.Combine(moved,Product));
                Until(p,()=>{var w=Window(p,false);if(w==null)return false;var btn=w.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,"Играть"));return btn!=null&&btn.Current.IsEnabled;},45,"Play after physically relocating the whole portable directory");
                CaptureWindow(p,evidence,"relocated");
                Need(File.Exists(Path.Combine(moved,"Game",Game))&&File.Exists(Path.Combine(oldRoot,"current.json"))&&!Directory.Exists(target),"Portable game lost when moved.");
                File.WriteAllText(Path.Combine(evidence,"native-portable-gui.txt"),"PASS: actual packaged 1.2.1 UI; "+m.Version+" / "+m.Hash+"; 189 file digests matched before and after migration; scalar NTFS zone; origin retained; Play enabled after moving chosen root. Denied proxy connections: "+denied+". This is not a native Unity Player render or legacy picker acceptance.");
                Console.WriteLine("PASS: real packaged WinForms migration and relocated offline Play; "+m.Version);
            }finally{if(p!=null){OwnedStop(p);p.Dispose();}Volatile.Write(ref stopped,true);blocker.Stop();worker.Join(1000);}
            // No recursive cleanup of AppData. These freshly created fixtures remain on the single-use runner.
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
