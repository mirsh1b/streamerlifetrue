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
        sealed class SynchronousProgress:IProgress<int>
        {readonly Action<int> action;public SynchronousProgress(Action<int> a){action=a;}public void Report(int p){action(p);}}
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
                string oldSelf=Path.Combine(scratch,"legacySelf"),direct=Path.Combine(layout.Root,Wire.LauncherExe);
                Check(PortableStartup.Inferred(direct,oldSelf)==layout.Root,"standalone keeps adjacent root");
                Check(PortableStartup.Inferred(Path.Combine(oldSelf,"versions","1.2.1-hash",Wire.LauncherExe),oldSelf)==null,"unknown legacy origin must choose");
                Check(PortableStartup.Inferred(Path.Combine(layout.Data,"Self","versions","1.2.2-hash",Wire.LauncherExe),oldSelf)==layout.Root,"portable update returns to real root");
                string oldProfile=Path.Combine(scratch,"legacy-save");Directory.CreateDirectory(oldProfile);
                File.WriteAllText(Path.Combine(oldProfile,"career.json"),"profile-1");
                File.WriteAllText(Path.Combine(oldProfile,"career.json.bak"),"backup-1");
                File.WriteAllText(Path.Combine(oldProfile,"career.lock"),"ignore lock");
                Check(!PortableStartup.ImportSaves(oldProfile,layout)&&File.Exists(Path.Combine(layout.Save,"profile")),"never clobber game save");
                var dest=Layout(scratch,"профиль с пробелом");
                Check(PortableStartup.ImportSaves(oldProfile,dest),"migrate profile");
                Check(File.ReadAllText(Path.Combine(dest.Save,"career.json"))=="profile-1"&&File.ReadAllText(Path.Combine(dest.Save,"career.json.bak"))=="backup-1","both source bytes preserved");
                Check(Directory.GetFiles(dest.Save).Length==2&&File.Exists(Path.Combine(oldProfile,"career.lock")),"skip lock and leave original");
                Check(!PortableStartup.ImportSaves(oldProfile,dest),"repeat never mixes slots");
                Check(!PortableStartup.ShouldOfferLegacySave(oldProfile,dest),"existing portable career never mixes with legacy");
                var empty=Layout(scratch,"empty previously opened");
                Directory.CreateDirectory(empty.Save);
                Check(PortableStartup.ShouldOfferLegacySave(oldProfile,empty),"empty Save does not hide earlier career");
                Check(PortableStartup.ImportSaves(oldProfile,empty),"empty directory accepts verified career");
                var settings=Layout(scratch,"existing preferences and avatar");Directory.CreateDirectory(settings.Save);
                File.WriteAllText(Path.Combine(settings.Save,"settings.json"),"prior preference");
                Directory.CreateDirectory(Path.Combine(settings.Save,"Avatar"));File.WriteAllText(Path.Combine(settings.Save,"Avatar","Presenter.studioactor"),"local");
                Check(PortableStartup.ShouldOfferLegacySave(oldProfile,settings),"preferences and Avatar are not a career");
                Check(PortableStartup.ImportSaves(oldProfile,settings),"copy real career into preferences-only Save");
                Check(File.ReadAllText(Path.Combine(settings.Save,"settings.json"))=="prior preference"&&File.ReadAllText(Path.Combine(settings.Save,"Avatar","Presenter.studioactor"))=="local","preferences and local avatar remain untouched");
                foreach(var cut in new[]{"journal","career.json","career.json.bak"})
                {
                    var torn=Layout(scratch,"interrupted-"+cut);
                    Directory.CreateDirectory(torn.Save);File.WriteAllText(Path.Combine(torn.Save,"settings.json"),"untouched");
                    try{PortableStartup.ImportSaves(oldProfile,torn,at=>{if(at==cut)throw new PowerCut();});throw new Exception("expected interruption");}
                    catch(PowerCut){}
                    PortableStartup.RecoverSaves(torn);
                    Check(File.ReadAllText(Path.Combine(torn.Save,"career.json"))=="profile-1"&&File.ReadAllText(Path.Combine(torn.Save,"career.json.bak"))=="backup-1","both exact files recovered after "+cut);
                    Check(File.ReadAllText(Path.Combine(torn.Save,"settings.json"))=="untouched"&&!File.Exists(Path.Combine(torn.Data,"save-import-v1.json")),"original settings and consumed journal "+cut);
                }
                var conflict=Layout(scratch,"separate career arrives");
                try{PortableStartup.ImportSaves(oldProfile,conflict,at=>{if(at=="journal")throw new PowerCut();});throw new Exception("expected interruption");}
                catch(PowerCut){}
                Directory.CreateDirectory(conflict.Save);File.WriteAllText(Path.Combine(conflict.Save,"career.json.bak"),"foreign backup");
                Reject(()=>PortableStartup.RecoverSaves(conflict));
                Check(File.ReadAllText(Path.Combine(conflict.Save,"career.json.bak"))=="foreign backup"&&!File.Exists(Path.Combine(conflict.Save,"career.json")),"no merge/write into colliding save");
                var decline=Layout(scratch,"explicit new profile");
                Check(PortableStartup.ShouldOfferLegacySave(oldProfile,decline),"offer prior to decision");
                PortableStartup.ChooseNewProfile(decline);PortableStartup.ChooseNewProfile(decline);
                Check(!PortableStartup.ShouldOfferLegacySave(oldProfile,decline)&&!PortableStartup.HasLegacySave(decline.Save),"choice of fresh profile recorded without copying");
                Check(File.ReadAllText(Path.Combine(oldProfile,"career.json"))=="profile-1","legacy unchanged after all recovery paths");
                string local=Path.Combine(scratch,"profile-path-fixture","Local");Directory.CreateDirectory(local);
                string low=Path.Combine(scratch,"profile-path-fixture","LocalLow");
                string renamed=Path.Combine(low,"Streamer Life","Streamer Life","career");
                string prior=Path.Combine(low,"Streamer Life True","Streamer Life True","career");
                Check(PortableStartup.FindPriorCareer(local)==prior,"no prior slot selected at random");
                Directory.CreateDirectory(prior);File.WriteAllText(Path.Combine(prior,"career.json"),"original");
                Check(PortableStartup.FindPriorCareer(local)==prior,"old branded career remains eligible");
                Directory.CreateDirectory(renamed);File.WriteAllText(Path.Combine(renamed,"settings.json"),"preferences only");
                Check(PortableStartup.FindPriorCareer(local)==prior,"preferences only in new name do not hide old career");
                File.WriteAllText(Path.Combine(renamed,"career.json.bak"),"different newer slot");
                Check(PortableStartup.FindPriorCareer(local)==renamed&&File.ReadAllText(Path.Combine(prior,"career.json"))=="original",
                    "new backup establishes its own slot; old primary is not merged");


                Check(PortableStartup.GameArguments(dest,true).Contains("-streamerSaveRoot \""+dest.Save+"\"")&&!PortableStartup.GameArguments(dest,false).Contains("-streamerSaveRoot"),"quoted paths; older player uses its original save");
                var sourceExe=Path.Combine(scratch,"test-launcher.exe");File.WriteAllText(sourceExe,"test launcher");
                PortableStartup.EnsureBootstrap(dest,sourceExe);PortableStartup.EnsureBootstrap(dest,sourceExe);
                Check(File.Exists(Path.Combine(dest.Root,PortableStartup.BootstrapName)),"bootstrap import idempotent");
                File.WriteAllText(sourceExe,"other");Reject(()=>PortableStartup.EnsureBootstrap(dest,sourceExe));
                var first=store.Commit(Stage(layout,'a'),M('a'));
                Check(!PortableStartup.SupportsPortableSaves(first),"no marker no migration");
                File.WriteAllText(Path.Combine(first.Folder,PortableStartup.SaveMarker),"different capability");Check(!PortableStartup.SupportsPortableSaves(first),"wrong marker no migration");
                File.WriteAllText(Path.Combine(first.Folder,PortableStartup.SaveMarker),"streamer-portable-save-v1\n");Check(PortableStartup.SupportsPortableSaves(first),"explicit supported marker");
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
                    Check(PortableMigration.CanImport(m),"official released game/index pair recognized");
                    var edited=Wire.Read<ReleaseManifest>(File.ReadAllBytes(args[1]));edited.Size=checked(edited.Size+1);
                    Check(!PortableMigration.CanImport(edited),"do not trust edited marker or file table from a different version");
                    using(var input=File.OpenRead(args[0]))Check(input.Length==m.Size&&ArchiveInstall.Hash(input)==m.Sha256,"official source archive matches published digest");
                    string stage=Path.Combine(p.NewWorkDirectory(),"game");ArchiveInstall.Extract(args[0],stage,m,CancellationToken.None);
                    var installed=new InstallStore(p,()=>false).Commit(stage,m);Check(installed.Folder==p.Live,"official source promoted");
                    Check(ArchiveInstall.LooksLikeGame(p.Live),"real Player PE and data");Check(p.Current().Manifest.Sha256==m.Sha256,"actual package manifest");
                    var legacyDir=Path.Combine(scratch,"legacy");var versions=Path.Combine(legacyDir,"versions");
                    Directory.CreateDirectory(versions);var old=new InstallStore(legacyDir);
                    var extracted=Path.Combine(scratch,"extracted-before-migration");
                    ArchiveInstall.Extract(args[0],extracted,m,CancellationToken.None);
                    var source=old.Commit(extracted,m);
                    var unmanaged=Path.Combine(source.Folder,"user-notes.txt");File.WriteAllText(unmanaged,"untouched");
                    var migrated=Layout(scratch,"Папка рядом с лаунчером");
                    Directory.CreateDirectory(migrated.Save);var saveFile=Path.Combine(migrated.Save,"player.json");File.WriteAllText(saveFile,"leave as is");
                    var changed=PortableMigration.Import(old,migrated,()=>false,null,CancellationToken.None);
                    Check(changed.Exe==Path.Combine(migrated.Root,"Game",Wire.Exe)&&changed.Manifest.Sha256==m.Sha256,"no-network migration stable path");
                    Check(Directory.EnumerateFiles(migrated.Live,"*",SearchOption.AllDirectories).Count()==190,"exactly 189 published files plus owned marker");
                    Check(!File.Exists(Path.Combine(migrated.Live,"user-notes.txt"))&&File.ReadAllText(unmanaged)=="untouched","do not follow extra files");
                    Check(old.Current().Manifest.Sha256==m.Sha256&&File.ReadAllText(saveFile)=="leave as is","original and destination save survive");
                    Check(PortableMigration.Import(old,migrated,()=>false,null,CancellationToken.None).Exe==changed.Exe,"repeat import is idempotent");
                    var busy=Layout(scratch,"busy");Reject(()=>PortableMigration.Import(old,busy,()=>true,null,CancellationToken.None));
                    Check(!Directory.Exists(busy.Live),"running legacy player prevents import");
                    var cancelled=Layout(scratch,"cancel");var cts=new CancellationTokenSource();
                    try{PortableMigration.Import(old,cancelled,()=>false,new SynchronousProgress(_=>cts.Cancel()),cts.Token);throw new Exception("cancel missing");}
                    catch(OperationCanceledException){}
                    Check(!Directory.Exists(cancelled.Live)&&old.Current()!=null&&!Directory.GetDirectories(cancelled.Data,"work-*").Any(),"cancel cleans owned stage only");
                    var veto=Layout(scratch,"veto");var file=Path.Combine(source.Folder,"UnityPlayer.dll");using(var stream=new FileStream(file,FileMode.Open,FileAccess.ReadWrite))
                    {int b=stream.ReadByte();stream.Position=0;stream.WriteByte((byte)(b^1));}
                    Reject(()=>PortableMigration.Import(old,veto,()=>false,null,CancellationToken.None));
                    Check(!Directory.Exists(veto.Live)&&old.Current()!=null&&File.Exists(unmanaged),"modified byte disqualifies old package without editing source");
                    Console.WriteLine("Official package "+m.Version+" "+m.Sha256+" verified; 189 files migrated from local cache without network.");
                }
                Console.WriteLine("Portable stable-path checks passed: "+passed);
            }
            finally{Directory.Delete(scratch,true);}
        }
    }
}
