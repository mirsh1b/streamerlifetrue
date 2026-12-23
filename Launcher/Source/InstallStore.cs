using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace StreamerLife.Launcher
{
    internal sealed class Installed
    {
        internal ReleaseManifest Manifest;
        internal string Folder;
        internal string Exe => Path.Combine(Folder,Wire.Exe);
    }

    internal sealed class InstallStore
    {
        readonly string root, versions, current, previous;
        public InstallStore(string root)
        {
            this.root=Path.GetFullPath(root); versions=Path.Combine(this.root,"versions");
            current=Path.Combine(this.root,"current.json"); previous=Path.Combine(this.root,"previous.json");
        }
        static void NoLink(string path)
        {
            if ((Directory.Exists(path) || File.Exists(path)) && (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
                throw Wire.Bad("Папка установки не может быть ссылкой.");
        }
        static ReleaseManifest LoadManifest(string path)
        {
            NoLink(path);
            if (!File.Exists(path) || new FileInfo(path).Length>32768) return null;
            var manifest=Wire.Read<ReleaseManifest>(File.ReadAllBytes(path)); manifest.Validate(); return manifest;
        }
        string VersionDir(ReleaseManifest m) => Path.Combine(versions,m.Commit + "-" + m.Sha256.Substring(0,16));
        Installed FromPointer(string path)
        {
            try
            {
                NoLink(root); NoLink(versions);
                var m=LoadManifest(path); if(m==null) return null;
                string dir=VersionDir(m); NoLink(dir);
                var marker=LoadManifest(Path.Combine(dir,".installed.json"));
                if (marker == null || marker.Commit != m.Commit || marker.Sha256 != m.Sha256 || !ArchiveInstall.LooksLikeGame(dir)) return null;
                return new Installed { Manifest=m,Folder=dir };
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException ||
                ex is System.Runtime.Serialization.SerializationException || ex is FormatException || ex is NullReferenceException)
            { return null; }
        }
        internal bool OwnsGamePath(string exe)
        {
            if(string.IsNullOrEmpty(exe) || !string.Equals(Path.GetFileName(exe),Wire.Exe,StringComparison.OrdinalIgnoreCase))return false;
            return Path.GetFullPath(exe).StartsWith(versions+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
        }
        public Installed Current() => FromPointer(current) ?? FromPointer(previous);

        public async Task<Installed> Update(AvailableBuild build, ReleaseClient client, IProgress<int> progress,
            IProgress<string> phase, CancellationToken token)
        {
            build.Manifest.Validate();
            NoLink(root); Directory.CreateDirectory(root);
            NoLink(versions); Directory.CreateDirectory(versions);
            string staging=Path.Combine(root,".stage-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(staging);
            try
            {
                string archive=Path.Combine(staging,"download.zip"), game=Path.Combine(staging,"game");
                if(new DriveInfo(Path.GetPathRoot(root)).AvailableFreeSpace < build.Manifest.Size + 64L*1024*1024)
                    throw Wire.Bad("Не хватает места для загрузки сборки.");
                phase?.Report("Загружаем обновление");
                await client.Download(build,archive,progress,token).ConfigureAwait(false);
                phase?.Report("Проверяем и распаковываем");
                await Task.Run(() => ArchiveInstall.Extract(archive,game,build.Manifest,token),token).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                return Commit(game,build.Manifest);
            }
            finally { try { Directory.Delete(staging,true); } catch (IOException) {} catch (UnauthorizedAccessException) {} }
        }

        internal Installed Commit(string verifiedStage, ReleaseManifest m)
        {
            m.Validate();
            string target=VersionDir(m); NoLink(root); NoLink(versions); NoLink(target); NoLink(current); NoLink(previous);
            if (!ArchiveInstall.LooksLikeGame(verifiedStage)) throw Wire.Bad("Проверенная сборка недоступна.");
            var bytes=Wire.Write(m);
            if (Directory.Exists(target))
            {
                var old=LoadManifest(Path.Combine(target,".installed.json"));
                if(old==null || old.Sha256 != m.Sha256 || !ArchiveInstall.LooksLikeGame(target))
                    throw Wire.Bad("Папка этой версии повреждена. Предыдущая сборка сохранена.");
            }
            else
            {
                File.WriteAllBytes(Path.Combine(verifiedStage,".installed.json"),bytes);
                Directory.Move(verifiedStage,target);
            }
            string tmp=Path.Combine(root,".pointer-" + Guid.NewGuid().ToString("N"));
            try
            {
                using(var output = new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                { output.Write(bytes,0,bytes.Length); output.Flush(true); }
                if(File.Exists(current)) File.Replace(tmp,current,previous,true); else File.Move(tmp,current);
            }
            finally { if(File.Exists(tmp)) File.Delete(tmp); }
            return FromPointer(current) ?? throw Wire.Bad("Не удалось выбрать установленную сборку.");
        }
    }
}
