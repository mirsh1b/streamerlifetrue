using System;
using System.IO;
using System.Runtime.Serialization;

namespace StreamerLife.Launcher
{
    // Physical release directories and user data never overlap. A crash during either
    // of the two same-volume renames is recovered before the next install or Play.
    internal sealed class PortableGameDirectory
    {
        const string OwnerFile="owner.txt", Owner="Streamer Life portable v1\n";
        public readonly string Root, Data, Live, Save, Logs;
        string Journal => Path.Combine(Data,"switch.json");

        public PortableGameDirectory(string chosenRoot)
        {
            if(string.IsNullOrWhiteSpace(chosenRoot)||!Path.IsPathRooted(chosenRoot))
                throw Wire.Bad("Выберите отдельную локальную папку установки.");
            Root=Path.GetFullPath(chosenRoot).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            if(Root.Length==0||string.Equals(Root,Path.GetPathRoot(chosenRoot).TrimEnd(Path.DirectorySeparatorChar),StringComparison.OrdinalIgnoreCase)
                ||Root.StartsWith(@"\\",StringComparison.Ordinal)||!Directory.Exists(Root))
                throw Wire.Bad("Нужна существующая локальная папка, не корень диска.");
            NoLinks(Root);Live=Path.Combine(Root,"Game");Data=Path.Combine(Root,"LauncherData");
            Save=Path.Combine(Root,"Save");Logs=Path.Combine(Root,"Logs");
        }
        internal static void NoLinks(string path)
        {
            for(string p=Path.GetFullPath(path);p!=null;p=Path.GetDirectoryName(p))
            {
                try{if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)
                    throw Wire.Bad("Папка игры содержит символическую ссылку.");}
                catch(FileNotFoundException){} catch(DirectoryNotFoundException){}
            }
        }
        static void WriteNew(string path,byte[] bytes)
        {
            NoLinks(path);using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {stream.Write(bytes,0,bytes.Length);stream.Flush(true);}
        }
        internal void Prepare(){EnsureData();Recover();}
        void EnsureData()
        {
            NoLinks(Data);
            var owner=Path.Combine(Data,OwnerFile);
            if(!Directory.Exists(Data))
            {
                Directory.CreateDirectory(Data);
                WriteNew(owner,System.Text.Encoding.UTF8.GetBytes(Owner));
            }
            NoLinks(owner);
            if(!File.Exists(owner)||new FileInfo(owner).Length!=System.Text.Encoding.UTF8.GetByteCount(Owner)||File.ReadAllText(owner)!=Owner)
                throw Wire.Bad("Папка LauncherData уже занята. Ничего не изменено.");
        }
        public string NewWorkDirectory()
        {
            EnsureData();string p=Path.Combine(Data,"work-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(p);return p;
        }
        internal static Installed ReadInstalled(string directory)
        {
            NoLinks(directory);
            if(!Directory.Exists(directory))return null;
            var marker=Path.Combine(directory,".installed.json");NoLinks(marker);
            if(!File.Exists(marker)||new FileInfo(marker).Length>32768)return null;
            var m=Wire.Read<ReleaseManifest>(File.ReadAllBytes(marker));m.Validate();
            NoLinks(Path.Combine(directory,Wire.Exe));NoLinks(Path.Combine(directory,"UnityPlayer.dll"));
            NoLinks(Path.Combine(directory,"StreamerLifeTrue_Data","globalgamemanagers"));
            return ArchiveInstall.LooksLikeGame(directory)?new Installed{Folder=directory,Manifest=m}:null;
        }
        [DataContract] sealed class Switch
        {
            [DataMember] public string Id,Old,Next;
        }
        string Backup(string id)=>Path.Combine(Data,"rollback-"+id);
        public void Recover()
        {
            if(!Directory.Exists(Data))return;
            EnsureData(); NoLinks(Journal);if(!File.Exists(Journal))return;
            if(new FileInfo(Journal).Length>1024)throw Wire.Bad("Не удалось проверить журнал установки.");
            var sw=Wire.Read<Switch>(File.ReadAllBytes(Journal));
            if(sw==null||!Wire.Hex(sw.Id,32)||!Wire.Hex(sw.Next,64)||(sw.Old!=null&&!Wire.Hex(sw.Old,64)))
                throw Wire.Bad("Журнал установки повреждён. Предыдущие файлы сохранены.");
            var backup=Backup(sw.Id); NoLinks(backup);NoLinks(Live);
            var live=ReadInstalled(Live);
            if(live!=null)
            {
                if(live.Manifest.Sha256!=sw.Next&&(live.Manifest.Sha256!=sw.Old||Directory.Exists(backup)))
                    throw Wire.Bad("Папка Game изменилась во время установки. Файлы сохранены.");
            }
            else if(File.Exists(Live)||Directory.Exists(Live))
                throw Wire.Bad("Папка Game занята. Она не будет заменена.");
            else if(sw.Old!=null)
            {
                var old=ReadInstalled(backup);
                if(old==null||old.Manifest.Sha256!=sw.Old)throw Wire.Bad("Не удалось проверить резервную версию.");
                Directory.Move(backup,Live);
            }
            File.Delete(Journal);
        }
        public Installed Current()
        {
            try{Recover();return ReadInstalled(Live);}
            catch(Exception e) when(e is IOException||e is InvalidDataException||e is UnauthorizedAccessException||
                e is SerializationException||e is ArgumentException||e is FormatException||e is NullReferenceException){return null;}
        }
        public bool Owns(string executable)=>!string.IsNullOrEmpty(executable)&&
            string.Equals(Path.GetFullPath(executable),Path.Combine(Live,Wire.Exe),StringComparison.OrdinalIgnoreCase);

        public Installed Promote(string verifiedStage,ReleaseManifest target,Func<bool> gameRunning,Action<string> testStep=null)
        {
            target.Validate();EnsureData();Recover();
            if(gameRunning==null||gameRunning())throw Wire.Bad("Закройте игру перед обновлением.");
            string staged=Path.GetFullPath(verifiedStage);var parent=Directory.GetParent(staged);
            if(parent?.Parent==null||!string.Equals(parent.Parent.FullName,Data,StringComparison.OrdinalIgnoreCase)||
                Path.GetFileName(staged)!="game"||!parent.Name.StartsWith("work-",StringComparison.Ordinal)||
                !Wire.Hex(parent.Name.Substring(5),32))throw Wire.Bad("Сборка находится вне подготовленной папки.");
            NoLinks(staged);
            if(!ArchiveInstall.LooksLikeGame(staged))throw Wire.Bad("Нет полной проверенной Windows-сборки.");
            var old=ReadInstalled(Live);
            if(old==null&&(Directory.Exists(Live)||File.Exists(Live)))throw Wire.Bad("Папка Game уже занята. Ничего не заменено.");
            WriteNew(Path.Combine(staged,".installed.json"),Wire.Write(target));
            var sw=new Switch{Id=Guid.NewGuid().ToString("N"),Old=old?.Manifest.Sha256,Next=target.Sha256};
            // Publish a fully flushed journal; a partial .new never authorizes a rename.
            string tmp=Path.Combine(Data,"switch-"+sw.Id+".new");WriteNew(tmp,Wire.Write(sw));File.Move(tmp,Journal);
            try
            {
                if(gameRunning())throw Wire.Bad("Обновление будет установлено после игры.");
                testStep?.Invoke("before-old");
                if(old!=null)Directory.Move(Live,Backup(sw.Id));
                testStep?.Invoke("after-old");
                Directory.Move(staged,Live);
                testStep?.Invoke("after-new");
                var installed=ReadInstalled(Live);
                if(installed==null||installed.Manifest.Sha256!=target.Sha256)throw Wire.Bad("Новая сборка не подтвердилась.");
                File.Delete(Journal);
                return installed;
            }
            catch(IOException){Recover();throw;}
            catch(UnauthorizedAccessException){Recover();throw;}
        }
    }
}
