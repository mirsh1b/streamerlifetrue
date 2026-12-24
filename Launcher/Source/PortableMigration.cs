using System;
using System.IO;
using System.Reflection;
using System.Threading;

namespace StreamerLife.Launcher
{
    // Only the published 0.1.0 file table is embedded. Legacy markers alone cannot
    // authorize importing files. Unknown future builds need their own trusted index.
    internal static class PortableMigration
    {
        const string Package="559e75dd93c569440e0c5aa3c71f6735bed23c6b00b57baf239b7b5bd155b520";
        const string ReleaseCommit="d5b3d147c893e370fb3d77565d9f7af709a84b42";
        const string Table="5caa9abb3e5701fe8eee29aba427378824b5527209ec042020049ab4c4575e54";

        internal static Installed Import(InstallStore legacy,PortableGameDirectory target,Func<bool> gameRunning,
            IProgress<int> progress,CancellationToken cancel)
        {
            cancel.ThrowIfCancellationRequested();
            var already=target.Current();if(already!=null)return already;
            var old=legacy.Current();if(old==null)return null;
            var m=old.Manifest;if(m.Version!="0.1.0"||m.Commit!=ReleaseCommit||m.Sha256!=Package||m.Size!=74922560)return null;
            if(gameRunning==null||gameRunning())throw Wire.Bad("Закройте игру перед переносом.");
            // An adjacent source and destination must be independent; never recurse into either.
            string oldFolder=Path.GetFullPath(old.Folder).TrimEnd(Path.DirectorySeparatorChar);
            PortableGameDirectory.NoLinks(oldFolder);
            if((target.Root+Path.DirectorySeparatorChar).StartsWith(oldFolder+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||
                (oldFolder+Path.DirectorySeparatorChar).StartsWith(target.Root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw Wire.Bad("Папка переноса пересекается со старой установкой.");
            GameFiles index;
            using(var source=Assembly.GetExecutingAssembly().GetManifestResourceStream("legacy-game-0.1.0-files.json"))
            {
                if(source==null||source.Length!=30723||ArchiveInstall.Hash(source)!=Table)
                    throw Wire.Bad("Не удалось подтвердить список файлов для переноса.");
                source.Position=0;using(var mem=new MemoryStream()){source.CopyTo(mem);index=Wire.Read<GameFiles>(mem.ToArray());}
            }
            long total=index.Validate(m);
            if(new DriveInfo(Path.GetPathRoot(target.Root)).AvailableFreeSpace<total+64L*1024*1024)
                throw Wire.Bad("Не хватает места для безопасного переноса; старая игра сохранена.");
            string work=target.NewWorkDirectory(),stage=Path.Combine(work,"game");Directory.CreateDirectory(stage);
            try
            {
                long done=0;byte[] buffer=new byte[81920];
                foreach(var entry in index.Files)
                {
                    cancel.ThrowIfCancellationRequested();
                    string src=DeltaInstall.CheckedPath(oldFolder,entry.Path),dst=DeltaInstall.CheckedPath(stage,entry.Path);
                    PortableGameDirectory.NoLinks(src);Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    using(var input=new FileStream(src,FileMode.Open,FileAccess.Read,FileShare.Read))
                    {
                        if(input.Length!=entry.Size)throw Wire.Bad("Старая сборка отличается от выпуска: потребуется загрузка.");
                        DeltaInstall.Copy(input,dst,entry,buffer,cancel);
                    }
                    done+=entry.Size;progress?.Report((int)(100*done/total));
                }
                cancel.ThrowIfCancellationRequested();
                TrustedStart.MarkFromWeb(Path.Combine(stage,Wire.Exe));
                return target.Promote(stage,m,gameRunning);
            }
            finally
            {
                // Only our newly-generated work directory. No old files, saves or foreign content are removed.
                try{Directory.Delete(work,true);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
}
