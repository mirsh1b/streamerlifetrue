using System;
using System.IO;
using System.Linq;
using System.Threading;
namespace StreamerLife.Launcher
{
    internal static class PortableChecks
    {
        static int passed;
        static void Check(bool state,string note){if(!state)throw new Exception(note);passed++;}
        static void Reject(Action action){bool caught=false;try{action();}catch(InvalidDataException){caught=true;}Check(caught,"expected rejection");}
        static ReleaseManifest M(char c)=>new ReleaseManifest{Schema=1,Repo=Wire.Repo,Version=c=='a'?"0.1.0":"0.1.1",
            Commit=new string(c,40),Sha256=new string(c,64),Size=1234,BuiltUtc="2026-12-23T12:00:00Z",Archive=Wire.Archive,EntryPoint=Wire.Exe};
        static string Stage(PortableGameDirectory p,char kind)
        {
            string d=Path.Combine(p.NewWorkDirectory(),"game");Directory.CreateDirectory(d);
            var pe=new byte[220];pe[0]=0x4d;pe[1]=0x5a;pe[60]=64;pe[64]=0x50;pe[65]=0x45;pe[68]=0x64;pe[69]=0x86;pe[88]=11;pe[89]=2;
            File.WriteAllBytes(Path.Combine(d,Wire.Exe),pe);File.WriteAllText(Path.Combine(d,"UnityPlayer.dll"),"dll"+kind);
            Directory.CreateDirectory(Path.Combine(d,"StreamerLifeTrue_Data"));File.WriteAllText(Path.Combine(d,"StreamerLifeTrue_Data","globalgamemanagers"),"manager"+kind);
            return d;
        }
        static PortableGameDirectory Layout(string root,string name)
        {string p=Path.Combine(root,name);Directory.CreateDirectory(p);return new PortableGameDirectory(p);}
        sealed class PowerCut:Exception{}
        static void StopAfter(PortableGameDirectory p,string step)
        {
            try{p.Promote(Stage(p,'b'),M('b'),()=>false,at=>{if(at==step)throw new PowerCut();});throw new Exception("injection missing");}
            catch(PowerCut){}
        }
        public static void Main(string[] args)
        {
            string scratch=Path.Combine(Path.GetTempPath(),"streamer-portable-check-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(scratch);
            try
            {
                var layout=Layout(scratch,"Мои игры с пробелами");var store=new InstallStore(layout,()=>false);
                Directory.CreateDirectory(layout.Save);File.WriteAllText(Path.Combine(layout.Save,"profile"),"keep");
                var first=store.Commit(Stage(layout,'a'),M('a'));
                Check(first.Folder==layout.Live&&first.Exe==Path.Combine(layout.Root,"Game",Wire.Exe),"stable first path");
                Check(store.OwnsGamePath(first.Exe)&&!store.OwnsGamePath(Path.Combine(scratch,Wire.Exe)),"exact game identity");
                var second=store.Commit(Stage(layout,'b'),M('b'));
                Check(first.Exe==second.Exe&&store.Current().Manifest.Version=="0.1.1","stable second path");
                Check(File.ReadAllText(Path.Combine(layout.Save,"profile"))=="keep","save untouched");
                Check(Directory.GetDirectories(layout.Data,"rollback-*").Length==1,"backup retained");
                Check(File.ReadAllText(Path.Combine(layout.Live,"UnityPlayer.dll"))=="dllb","new bytes");
                Reject(()=>layout.Promote(Stage(layout,'a'),M('a'),()=>true));Check(store.Current().Manifest.Sha256==M('b').Sha256,"running game left alone");
                var foreign=Layout(scratch,"foreign");Directory.CreateDirectory(foreign.Live);File.WriteAllText(Path.Combine(foreign.Live,"mine"),"keep");
                Reject(()=>foreign.Promote(Stage(foreign,'a'),M('a'),()=>false));Check(File.Exists(Path.Combine(foreign.Live,"mine")),"foreign directory untouched");
                var other=Layout(scratch,"foreignData");Directory.CreateDirectory(other.Data);
                Reject(()=>other.NewWorkDirectory());Check(!Directory.EnumerateFileSystemEntries(other.Data).Any(),"foreign state untouched");
                foreach(var phase in new[]{"before-old","after-old","after-new"})
                {
                    var p=Layout(scratch,phase);p.Promote(Stage(p,'a'),M('a'),()=>false);StopAfter(p,phase);
                    // Reopen after abrupt process loss, without relying on exception cleanup.
                    var fresh=new PortableGameDirectory(p.Root);var current=fresh.Current();
                    Check(current!=null&&current.Exe==Path.Combine(p.Live,Wire.Exe),"recover path "+phase);
                    Check(current.Manifest.Sha256==M(phase=="after-new"?'b':'a').Sha256,"recover generation "+phase);
                    Check(!File.Exists(Path.Combine(p.Data,"switch.json")),"journal consumed "+phase);
                }
                var cross=Layout(scratch,"cross");Reject(()=>cross.Promote(Stage(layout,'a'),M('a'),()=>false));
                var missing=Layout(scratch,"missing");Reject(()=>missing.Promote(Path.Combine(missing.NewWorkDirectory(),"game"),M('a'),()=>false));
                if(args.Length==2)
                {
                    var p=Layout(scratch,"Реальный Player");var m=Wire.Read<ReleaseManifest>(File.ReadAllBytes(args[1]));
                    string stage=Path.Combine(p.NewWorkDirectory(),"game");ArchiveInstall.Extract(args[0],stage,m,CancellationToken.None);
                    var installed=new InstallStore(p,()=>false).Commit(stage,m);Check(installed.Folder==p.Live,"official source promoted");
                    Check(ArchiveInstall.LooksLikeGame(p.Live),"real Player PE and data");Check(p.Current().Manifest.Sha256==m.Sha256,"actual package manifest");
                    Console.WriteLine("Official package "+m.Version+" "+m.Sha256+" stable EXE verified");
                }
                Console.WriteLine("Portable stable-path checks passed: "+passed);
            }
            finally{Directory.Delete(scratch,true);}
        }
    }
}
