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
        readonly PortableGameDirectory portable;
        readonly Func<bool> gameRunning;
        public InstallStore(PortableGameDirectory layout, Func<bool> isGameRunning) : this(layout.Data)
        {
            portable=layout;gameRunning=isGameRunning??throw new ArgumentNullException(nameof(isGameRunning));
        }
        string NewStage()
        {
            if(portable!=null)return portable.NewWorkDirectory();
            NoLink(root);Directory.CreateDirectory(root);NoLink(versions);Directory.CreateDirectory(versions);
            string staging=Path.Combine(root,".stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(staging);return staging;
        }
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
            if(portable!=null)return portable.Owns(exe);
            if(string.IsNullOrEmpty(exe) || !string.Equals(Path.GetFileName(exe),Wire.Exe,StringComparison.OrdinalIgnoreCase))return false;
            return Path.GetFullPath(exe).StartsWith(versions+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
        }
        public Installed Current() => portable!=null ? portable.Current() : FromPointer(current) ?? FromPointer(previous);

        public async Task<Installed> Update(AvailableBuild build,ReleaseClient client,IProgress<int> progress,
            IProgress<string> phase,CancellationToken token)
        {
            build.Manifest.Validate();var basis=Current();
            if(basis!=null&&!PollPlan.IsNewGame(basis.Manifest,build.Manifest))return basis;
            if(basis!=null)
            {
                try
                {
                    var patch=await client.FindPatch(build,basis,token).ConfigureAwait(false);
                    if(patch!=null)return await UpdatePatch(build,basis,patch,client,progress,phase,token).ConfigureAwait(false);
                }
                catch(ReleaseRequestFailure e) when(!token.IsCancellationRequested&&e.Code==404&&!e.RateLimited)
                {
                    client.DeferOptionalPatch(build);
                    phase?.Report("Патч недоступен. Загружаем полную проверенную сборку.");
                }
                catch(Exception e) when(!token.IsCancellationRequested&&CanFallback(e))
                {phase?.Report("Патч не подходит. Загружаем полную проверенную сборку.");}
            }
            return await UpdateFull(build,client,progress,phase,token).ConfigureAwait(false);
        }
        static bool CanFallback(Exception error)
        {
            // Invalid bytes/index may have a genuinely good full alternative. Network loss,
            // server/auth/rate failures or pending publication are not a reason to immediately
            // download a larger archive. Keep the verified old generation playable.
            return !(error is OptionalPatchPending)&&
                (error is InvalidDataException||error is System.Runtime.Serialization.SerializationException||
                error is ArgumentException||error is FormatException||
                error is System.Security.Cryptography.CryptographicException);
        }
        async Task<Installed> UpdatePatch(AvailableBuild build,Installed basis,AvailablePatch patch,ReleaseClient client,
            IProgress<int> progress,IProgress<string> phase,CancellationToken token)
        {
            string staging=NewStage();
            try
            {
                string archive=Path.Combine(staging,"patch.zip"),game=Path.Combine(staging,"game");
                phase?.Report("Загружаем только изменённые файлы");
                await client.DownloadPatch(patch,archive,progress,token).ConfigureAwait(false);
                phase?.Report("Проверяем файлы новой версии");
                await Task.Run(()=>DeltaInstall.Apply(archive,basis.Folder,game,patch,basis.Manifest,build.Manifest,token),token).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();return Commit(game,build.Manifest);
            }
            finally{try{Directory.Delete(staging,true);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
        async Task<Installed> UpdateFull(AvailableBuild build,ReleaseClient client,IProgress<int> progress,
            IProgress<string> phase,CancellationToken token)
        {
            build.Manifest.Validate();
            string staging=NewStage();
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
            if(portable!=null)return portable.Promote(verifiedStage,m,gameRunning);
            string target=VersionDir(m); NoLink(root); NoLink(versions); NoLink(target); NoLink(current); NoLink(previous);
            if (!ArchiveInstall.LooksLikeGame(verifiedStage)) throw Wire.Bad("Проверенная сборка недоступна.");
            var bytes=Wire.Write(m);
            if (Directory.Exists(target))
            {
                var old=LoadManifest(Path.Combine(target,".installed.json"));
                if(old==null || old.Sha256 != m.Sha256 || !ArchiveInstall.LooksLikeGame(target)||!DeltaInstall.MatchesVerifiedTree(verifiedStage,target))
                    throw Wire.Bad("Папка этой версии повреждена или изменена. Предыдущая сборка сохранена.");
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
