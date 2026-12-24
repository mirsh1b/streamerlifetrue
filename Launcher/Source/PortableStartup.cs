using System;
using System.IO;
using System.Runtime.Serialization;

namespace StreamerLife.Launcher
{
    // Roots come only from an explicit folder selection, a directly launched EXE or our exact
    // self-update layout. In particular the old AppData candidate cannot reveal Downloads/USB.
    internal static class PortableStartup
    {
        internal const string BootstrapName="Streamer Life.exe", SaveMarker="streamer-portable-save-v1.txt";
        internal static string SelfRoot(PortableGameDirectory p)=>Path.Combine(p.Data,"Self");
        static bool Same(string a,string b)=>string.Equals(Path.GetFullPath(a),Path.GetFullPath(b),StringComparison.OrdinalIgnoreCase);
        internal static bool Below(string file,string parent)=>Path.GetFullPath(file).StartsWith(
            Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
        internal static string Inferred(string executable,string oldSelfRoot)
        {
            if(Below(executable,oldSelfRoot))return null;
            var dir=Directory.GetParent(Path.GetFullPath(executable));
            if(dir==null)return null;
            // Candidate clients must live in <chosen>/LauncherData/Self/versions/<version-hash>/EXE.
            var versions=dir.Parent;var self=versions?.Parent;var data=self?.Parent;
            if(versions!=null&&string.Equals(versions.Name,"versions",StringComparison.OrdinalIgnoreCase)&&
                self!=null&&string.Equals(self.Name,"Self",StringComparison.OrdinalIgnoreCase)&&
                data!=null&&string.Equals(data.Name,"LauncherData",StringComparison.OrdinalIgnoreCase)&&data.Parent!=null)
                return data.Parent.FullName;
            return dir.FullName;
        }
        internal static void Prepare(PortableGameDirectory p)
        {
            // Verify ownership before a single cache or update write in this destination.
            p.Prepare();PortableGameDirectory.NoLinks(SelfRoot(p));
            PortableGameDirectory.NoLinks(p.Save);PortableGameDirectory.NoLinks(p.Logs);
        }
        internal static void EnsureBootstrap(PortableGameDirectory p,string source)
        {
            PortableGameDirectory.NoLinks(source);
            if(Same(Path.GetDirectoryName(source),p.Root))return;
            var target=Path.Combine(p.Root,BootstrapName);PortableGameDirectory.NoLinks(target);
            if(File.Exists(target))
            {
                using(var a=File.OpenRead(source))using(var b=File.OpenRead(target))
                    if(a.Length!=b.Length||ArchiveInstall.Hash(a)!=ArchiveInstall.Hash(b))
                        throw Wire.Bad("В этой папке уже есть другой Streamer Life.exe. Выберите другую папку.");
                return;
            }
            string work=p.NewWorkDirectory(),tmp=Path.Combine(work,"bootstrap.exe");
            try
            {
                File.Copy(source,tmp,false);TrustedStart.MarkFromWeb(tmp);
                File.Move(tmp,target); // never overwrite another executable
            }
            finally{try{Directory.Delete(work,true);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
        internal static bool SupportsPortableSaves(Installed game)
        {
            if(game==null)return false;
            string marker=Path.Combine(game.Folder,SaveMarker);PortableGameDirectory.NoLinks(marker);
            return File.Exists(marker)&&new FileInfo(marker).Length<=64&&File.ReadAllText(marker).Trim()=="streamer-portable-save-v1";
        }
        internal static string GameArguments(PortableGameDirectory p,bool savesSupported)
        {
            Prepare(p);Directory.CreateDirectory(p.Logs);
            var log=Path.Combine(p.Logs,"Player.log");PortableGameDirectory.NoLinks(log);
            if(!savesSupported)return "-logFile \""+log+"\"";
            RecoverSaves(p);Directory.CreateDirectory(p.Save);
            return "-streamerSaveRoot \""+p.Save+"\" -logFile \""+log+"\"";
        }
        internal static bool HasLegacySave(string dir)
        {
            bool found=false;
            foreach(var name in new[]{"career.json","career.json.bak"})
            {
                string file=Path.Combine(dir,name);PortableGameDirectory.NoLinks(file);
                try
                {
                    var attr=File.GetAttributes(file);
                    if((attr&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=0)
                        throw Wire.Bad("Вместо прежнего сохранения найден другой объект.");
                    found=true;
                }
                catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
            }
            return found;
        }
        internal static string FindPriorCareer(string localApplicationData)
        {
            string low=Path.GetFullPath(Path.Combine(localApplicationData,"..","LocalLow"));
            var named=Path.Combine(low,"Streamer Life","Streamer Life","career");
            var previous=Path.Combine(low,"Streamer Life True","Streamer Life True","career");
            // Same preference as the actual standalone game: any primary or backup under
            // the new identity establishes an independent slot, even if it needs repair.
            // Never combine an older primary with a newer backup or guess from timestamps.
            return HasLegacySave(named)?named:previous;
        }
        static string SaveDecision(PortableGameDirectory p)=>Path.Combine(p.Data,"save-origin-v1.txt");
        static string SaveImportJournal(PortableGameDirectory p)=>Path.Combine(p.Data,"save-import-v1.json");
        const string NewProfile="streamer-new-profile-v1";
        internal static bool ShouldOfferLegacySave(string source,PortableGameDirectory p)
        {
            RecoverSaves(p);
            if(HasLegacySave(p.Save)||!HasLegacySave(source))return false;
            string decision=SaveDecision(p);PortableGameDirectory.NoLinks(decision);
            return !File.Exists(decision)||new FileInfo(decision).Length>64||File.ReadAllText(decision)!=NewProfile;
        }
        internal static void ChooseNewProfile(PortableGameDirectory p)
        {
            Prepare(p);var decision=SaveDecision(p);PortableGameDirectory.NoLinks(decision);
            if(File.Exists(decision))
            {
                if(new FileInfo(decision).Length<=64&&File.ReadAllText(decision)==NewProfile)return;
                throw Wire.Bad("Не удалось сохранить выбор нового профиля. Файлы игры не изменены.");
            }
            string work=p.NewWorkDirectory(),temp=Path.Combine(work,"decision.tmp");
            try
            {
                using(var dst=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {byte[] text=System.Text.Encoding.ASCII.GetBytes(NewProfile);dst.Write(text,0,text.Length);dst.Flush(true);}
                File.Move(temp,decision);
            }
            finally{if(File.Exists(temp))File.Delete(temp);try{Directory.Delete(work);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
        [DataContract] sealed class ImportJournal
        {
            [DataMember] public string Id,Primary,Backup;
        }
        static string[] CareerFiles={"career.json","career.json.bak"};
        static string HashSave(string file)
        {
            PortableGameDirectory.NoLinks(file);
            using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                if(stream.Length<=0||stream.Length>2*1024*1024)throw Wire.Bad("Старый профиль не удалось проверить. Файлы сохранены.");
                return ArchiveInstall.Hash(stream);
            }
        }
        static bool EmptyOrPreferences(string directory)
        {
            PortableGameDirectory.NoLinks(directory);
            if(!Directory.Exists(directory))return !File.Exists(directory);
            foreach(var entry in Directory.EnumerateFileSystemEntries(directory))
            {
                PortableGameDirectory.NoLinks(entry);
                string name=Path.GetFileName(entry);
                if(Directory.Exists(entry)&&name.Equals("Avatar",StringComparison.OrdinalIgnoreCase))continue;
                if(File.Exists(entry)&&(name.Equals("settings.json",StringComparison.OrdinalIgnoreCase)||
                    name.Equals("settings.json.bak",StringComparison.OrdinalIgnoreCase)))continue;
                return false;
            }
            return true;
        }
        // A restart after either same-volume rename repairs the same verified slot before
        // the launcher may start Unity. Existing files are never replaced. The legacy
        // source is untouched; settings and the explicitly local Avatar folder stay in place.
        internal static void RecoverSaves(PortableGameDirectory p,Action<string> testStep=null)
        {
            Prepare(p);string journal=SaveImportJournal(p);PortableGameDirectory.NoLinks(journal);
            if(!File.Exists(journal))return;
            if(new FileInfo(journal).Length>1024)throw Wire.Bad("Журнал переноса сохранения повреждён.");
            var info=Wire.Read<ImportJournal>(File.ReadAllBytes(journal));
            if(info==null||!Wire.Hex(info.Id,32)||(info.Primary==null&&info.Backup==null)||
                (info.Primary!=null&&!Wire.Hex(info.Primary,64))||(info.Backup!=null&&!Wire.Hex(info.Backup,64)))
                throw Wire.Bad("Журнал переноса сохранения повреждён.");
            string work=Path.Combine(p.Data,"work-"+info.Id);PortableGameDirectory.NoLinks(work);
            PortableGameDirectory.NoLinks(p.Save);Directory.CreateDirectory(p.Save);
            // Prove both names before making either visible. A foreign primary or backup
            // appearing between attempts cannot make us start a mixed profile.
            for(int i=0;i<CareerFiles.Length;i++)
            {
                string file=CareerFiles[i],digest=i==0?info.Primary:info.Backup;
                string pending=Path.Combine(work,file),target=Path.Combine(p.Save,file);
                PortableGameDirectory.NoLinks(pending);PortableGameDirectory.NoLinks(target);
                if(Directory.Exists(target))throw Wire.Bad("Папка заняла имя сохранения. Перенос остановлен.");
                if(digest==null)
                {
                    if(File.Exists(target))throw Wire.Bad("Появился другой профиль. Перенос остановлен.");
                    continue;
                }
                if(File.Exists(target))
                {
                    if(HashSave(target)!=digest)throw Wire.Bad("Профиль изменился во время переноса. Исходник сохранён.");
                }
                else if(!File.Exists(pending)||HashSave(pending)!=digest)
                    throw Wire.Bad("Перенос сохранения не завершён. Исходник сохранён.");
            }
            for(int i=0;i<CareerFiles.Length;i++)
            {
                string digest=i==0?info.Primary:info.Backup;if(digest==null)continue;
                string file=CareerFiles[i],pending=Path.Combine(work,file),target=Path.Combine(p.Save,file);
                if(!File.Exists(target))File.Move(pending,target);
                if(HashSave(target)!=digest)throw Wire.Bad("Профиль изменился во время переноса. Исходник сохранён.");
                testStep?.Invoke(file);
            }
            File.Delete(journal);
            // Remove only the exact verified files belonging to this transaction. Never
            // recursively delete Save or any unknown contents, even inside the scratch directory.
            for(int i=0;i<CareerFiles.Length;i++)
            {
                string file=Path.Combine(work,CareerFiles[i]),digest=i==0?info.Primary:info.Backup;
                if(digest!=null&&File.Exists(file)&&HashSave(file)==digest)File.Delete(file);
            }
            try{if(Directory.Exists(work)&&!System.Linq.Enumerable.Any(Directory.EnumerateFileSystemEntries(work)))Directory.Delete(work);}
            catch(IOException){}catch(UnauthorizedAccessException){}
        }
        internal static bool ImportSaves(string source,PortableGameDirectory p,Action<string> testStep=null)
        {
            RecoverSaves(p);PortableGameDirectory.NoLinks(source);
            if(HasLegacySave(p.Save)||!EmptyOrPreferences(p.Save)||!HasLegacySave(source))return false;
            string work=p.NewWorkDirectory(),journal=SaveImportJournal(p),ticket=Path.Combine(work,"journal.tmp");
            var info=new ImportJournal{Id=Path.GetFileName(work).Substring(5)};
            bool journaled=false;
            try
            {
                for(int i=0;i<CareerFiles.Length;i++)
                {
                    string name=CareerFiles[i],from=Path.Combine(source,name),to=Path.Combine(work,name);
                    PortableGameDirectory.NoLinks(from);if(!File.Exists(from))continue;
                    using(var src=new FileStream(from,FileMode.Open,FileAccess.Read,FileShare.Read))
                    {
                        if(src.Length<=0||src.Length>2*1024*1024)throw Wire.Bad("Старый профиль не удалось проверить. Файлы сохранены.");
                        using(var dst=new FileStream(to,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                        {src.CopyTo(dst);dst.Flush(true);}
                    }
                    string digest=HashSave(to);if(i==0)info.Primary=digest;else info.Backup=digest;
                }
                if(info.Primary==null&&info.Backup==null)return false;
                using(var dst=new FileStream(ticket,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {var bytes=Wire.Write(info);dst.Write(bytes,0,bytes.Length);dst.Flush(true);}
                // Re-check the destination immediately before journal publication and never
                // mix with another running installation or retroactively overwrite its save.
                if(!EmptyOrPreferences(p.Save))return false;
                File.Move(ticket,journal);journaled=true;
                testStep?.Invoke("journal");
                RecoverSaves(p,testStep);return true;
            }
            finally
            {
                // Before publication these known scratch files are entirely ours. Afterwards
                // the durable journal owns recovery, even if the process is interrupted.
                if(!journaled)
                {
                    foreach(var name in new[]{"career.json","career.json.bak","journal.tmp"})
                    {string file=Path.Combine(work,name);PortableGameDirectory.NoLinks(file);if(File.Exists(file))File.Delete(file);}
                    try{Directory.Delete(work);}catch(IOException){}catch(UnauthorizedAccessException){}
                }
            }
        }
    }
}
