using System;
using System.IO;
using System.Reflection;
using System.Threading;

namespace StreamerLife.Launcher
{
    // Each offline migration contract is generated from one verified stable Windows ZIP,
    // not from a mutable old install marker or an untrusted loose file.
    internal static class PortableMigration
    {
        sealed class PublishedIndex
        {
            internal readonly string Version,Commit,ArchiveHash,TableHash;internal readonly long ArchiveSize,TableSize;
            internal PublishedIndex(string version,string commit,string archiveHash,long archiveSize,string tableHash,long tableSize)
            {Version=version;Commit=commit;ArchiveHash=archiveHash;ArchiveSize=archiveSize;TableHash=tableHash;TableSize=tableSize;}
        }
        static readonly PublishedIndex[] known={
            new PublishedIndex("0.1.0","d5b3d147c893e370fb3d77565d9f7af709a84b42","559e75dd93c569440e0c5aa3c71f6735bed23c6b00b57baf239b7b5bd155b520",74922560,
                "5caa9abb3e5701fe8eee29aba427378824b5527209ec042020049ab4c4575e54",30723),
            new PublishedIndex("0.1.1","f3db2c20cc42ac15b8c990efaa67cc01deee68c7","8a2cb5714baa647fbf923b4a0d73e253891f738ac9439f0afff7925d656a570d",88368764,
                "a3ed897f7644047eef0173722797ca47347a224c7680e62028445adbb6cdd393",31096),
            new PublishedIndex("0.1.2","8cf311a6fb1285890b7c2878e0400a05059bf88d","791fea5f500064d597a82d00b06296ca87ca9336d331ba82e805cb83ac0161cb",100985178,
                "9eeab413a62b7afa7993cf461bc29fd6a78affdec0978cc01e228455381846e8",31097)
        };
        static PublishedIndex Match(ReleaseManifest m)
        {
            if(m!=null)foreach(var v in known)
                if(m.Version==v.Version&&m.Commit==v.Commit&&m.Sha256==v.ArchiveHash&&m.Size==v.ArchiveSize)return v;
            return null;
        }
        internal static bool CanImport(ReleaseManifest m)=>Match(m)!=null;

        internal static Installed Import(InstallStore legacy,PortableGameDirectory target,Func<bool> gameRunning,
            IProgress<int> progress,CancellationToken cancel)
        {
            cancel.ThrowIfCancellationRequested();
            var already=target.Current();if(already!=null)return already;
            var old=legacy.Current();if(old==null)return null;
            var m=old.Manifest;var contract=Match(m);if(contract==null)return null;
            if(gameRunning==null||gameRunning())throw Wire.Bad("Закройте игру перед переносом.");
            // An adjacent source and destination must be independent; never recurse into either.
            string oldFolder=Path.GetFullPath(old.Folder).TrimEnd(Path.DirectorySeparatorChar);
            PortableGameDirectory.NoLinks(oldFolder);
            if((target.Root+Path.DirectorySeparatorChar).StartsWith(oldFolder+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||
                (oldFolder+Path.DirectorySeparatorChar).StartsWith(target.Root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw Wire.Bad("Папка переноса пересекается со старой установкой.");
            GameFiles index;
            using(var source=Assembly.GetExecutingAssembly().GetManifestResourceStream("legacy-game-"+contract.Version+"-files.json"))
            {
                if(source==null||source.Length!=contract.TableSize||ArchiveInstall.Hash(source)!=contract.TableHash)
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
