using System;
using System.IO;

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
            Directory.CreateDirectory(p.Save);
            return "-streamerSaveRoot \""+p.Save+"\" -logFile \""+log+"\"";
        }
        internal static bool HasLegacySave(string dir)
        {
            foreach(var name in new[]{"career.json","career.json.bak"})
            {string f=Path.Combine(dir,name);PortableGameDirectory.NoLinks(f);if(File.Exists(f))return true;}
            return false;
        }
        // Never combine two career slots. The destination directory is promoted atomically when no slot exists.
        internal static bool ImportSaves(string source,PortableGameDirectory p)
        {
            Prepare(p);PortableGameDirectory.NoLinks(source);
            if(Directory.Exists(p.Save))return false;
            if(!HasLegacySave(source))return false;
            string work=p.NewWorkDirectory(),stage=Path.Combine(work,"save");Directory.CreateDirectory(stage);
            try
            {
                foreach(var name in new[]{"career.json","career.json.bak"})
                {
                    string from=Path.Combine(source,name);PortableGameDirectory.NoLinks(from);if(!File.Exists(from))continue;
                    using(var src=new FileStream(from,FileMode.Open,FileAccess.Read,FileShare.Read))
                    {
                        if(src.Length<=0||src.Length>2*1024*1024)throw Wire.Bad("Старый профиль не удалось проверить. Файлы сохранены.");
                        using(var dst=new FileStream(Path.Combine(stage,name),FileMode.CreateNew,FileAccess.Write,FileShare.None))
                        {src.CopyTo(dst);dst.Flush(true);}
                    }
                }
                Directory.Move(stage,p.Save);return true;
            }
            finally{try{Directory.Delete(work,true);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
    }
}
