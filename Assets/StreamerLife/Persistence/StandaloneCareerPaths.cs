using System;
using System.IO;

namespace StreamerLifeTrue
{
    /// <summary>Read-only slot selection for the Windows product display-name change.
    /// Caller handles verified explicit portable/probe directories first; never pass them here.</summary>
    public static class StandaloneCareerPaths
    {
        private const string ReleaseName="Streamer Life", PreviousName="Streamer Life True";
        private static bool Equal(string a,string b)=>string.Equals(a,b,StringComparison.OrdinalIgnoreCase);

        public static string Resolve(string unityPersistentDataPath,bool windowsPlayer)
        {
            string curr=ProductPath(unityPersistentDataPath),selected=Path.Combine(curr,"career");
            if(!RenameRoot(curr,windowsPlayer,out string company,out string low))return selected;
            GuardDirectory(low);
            if(ContainsCareer(company,curr,selected))return selected; // presence, NOT successful decoding
            string oldCompany=Path.Combine(low,PreviousName),oldProduct=Path.Combine(oldCompany,PreviousName);
            string old=Path.Combine(oldProduct,"career");
            return ContainsCareer(oldCompany,oldProduct,old)?old:selected;
        }

        // Optional source of presentation settings only. Caller first honours its own sidecar
        // (including a corrupt file). This never selects or reads another career's save or registry.
        public static string LegacySettingsRoot(string unityPersistentDataPath,bool windowsPlayer)
        {
            string curr=ProductPath(unityPersistentDataPath);
            if(!RenameRoot(curr,windowsPlayer,out _,out string low)||!GuardDirectory(low))return null;
            string company=Path.Combine(low,PreviousName),product=Path.Combine(company,PreviousName),old=Path.Combine(product,"career");
            if(!GuardDirectory(company)||!GuardDirectory(product)||!GuardDirectory(old))return null;
            bool primary=GuardFile(Path.Combine(old,"settings.json")),backup=GuardFile(Path.Combine(old,"settings.json.bak"));
            return primary||backup?old:null;
        }
        private static string ProductPath(string input)
        {
            if(string.IsNullOrWhiteSpace(input)||!Path.IsPathFullyQualified(input))
                throw new ArgumentException("Не удалось определить папку профиля игры.");
            return Path.GetFullPath(input).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
        }
        private static bool RenameRoot(string curr,bool windowsPlayer,out string company,out string low)
        {
            company=Path.GetDirectoryName(curr);low=company==null?null:Path.GetDirectoryName(company);
            if(!windowsPlayer||low==null||!Equal(Path.GetFileName(curr),ReleaseName)||
                !Equal(Path.GetFileName(company),ReleaseName)||!Equal(Path.GetFileName(low),"LocalLow"))return false;
            if(curr.StartsWith(@"\\",StringComparison.Ordinal)||curr.StartsWith("//",StringComparison.Ordinal))
                throw new IOException("Сетевой путь нельзя использовать для выбора прежнего профиля.");
            return true;
        }

        private static FileAttributes? Attributes(string path)
        {
            try{return File.GetAttributes(path);}
            catch(FileNotFoundException){return null;}
            catch(DirectoryNotFoundException){return null;}
            // Access denied, sharing problems or unknown I/O errors are NOT "there is no save".
        }
        private static bool GuardDirectory(string path)
        {
            var a=Attributes(path);if(!a.HasValue)return false;
            if((a.Value&FileAttributes.Directory)==0||(a.Value&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Папка сохранений недоступна для безопасного выбора.");
            return true;
        }
        private static bool GuardFile(string path)
        {
            var a=Attributes(path);if(!a.HasValue)return false;
            if((a.Value&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=0)
                throw new IOException("Вместо локального файла сохранения найден другой объект.");
            return true;
        }
        private static bool ContainsCareer(string company,string product,string directory)
        {
            if(!GuardDirectory(company)||!GuardDirectory(product)||!GuardDirectory(directory))return false;
            bool primary=GuardFile(Path.Combine(directory,"career.json")),backup=GuardFile(Path.Combine(directory,"career.json.bak"));
            string guard=Path.Combine(directory,"career.lock");
            if(GuardFile(guard))using(var lease=new FileStream(guard,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){}
            GuardFile(Path.Combine(directory,"settings.json"));GuardFile(Path.Combine(directory,"settings.json.bak"));
            // A broken primary or backup still selects THIS slot so CareerStore can recover or
            // report failure. Never silently combine newer files with another career's backup.
            return primary||backup;
        }
    }
}
