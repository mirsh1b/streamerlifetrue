using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
namespace StreamerLifeTrue
{
    public static class PortableCareerPaths
    {
        // Accept only the sibling Save folder of the launcher's stable Game/<product>_Data.
        // No option means a regular editor/player launch. A supplied invalid option must not
        // silently select an unrelated profile or cause registry writes under the old location.
        public static string Resolve(string[] args,string playerDataPath)
        {
            string provided=null;bool found=false;
            for(int i=0;args!=null&&i<args.Length;i++)
            {
                if(!string.Equals(args[i],"-streamerSaveRoot",StringComparison.OrdinalIgnoreCase))continue;
                if(found||++i>=args.Length)throw new ArgumentException("Некорректный путь переносимого сохранения.");
                found=true;provided=args[i];
            }
            if(!found)return null;
            if(string.IsNullOrWhiteSpace(provided)||string.IsNullOrWhiteSpace(playerDataPath)||
                !Path.IsPathFullyQualified(provided)||!Path.IsPathFullyQualified(playerDataPath)||
                provided.StartsWith(@"\\",StringComparison.Ordinal)||provided.StartsWith("//",StringComparison.Ordinal))
                throw new ArgumentException("Переносимое сохранение требует абсолютную локальную папку Save.");
            foreach(var part in provided.Split(new[]{'/', '\\'},StringSplitOptions.None))
                if(part=="."||part=="..")throw new ArgumentException("Переходы между каталогами в пути Save запрещены.");
            string data=Path.GetFullPath(playerDataPath).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            string game=Path.GetDirectoryName(data),root=game==null?null:Path.GetDirectoryName(game);
            if(root==null||!string.Equals(Path.GetFileName(data),"StreamerLifeTrue_Data",StringComparison.OrdinalIgnoreCase)||
                !string.Equals(Path.GetFileName(game),"Game",StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Не удалось определить папку установленной игры.");
            string expected=Path.Combine(root,"Save"),chosen=Path.GetFullPath(provided).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            var cmp=Path.DirectorySeparatorChar=='\\'?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal;
            if(!string.Equals(chosen,expected,cmp))throw new ArgumentException("Папка Save должна находиться рядом с Game.");
            RejectLink(root);RejectLink(game);RejectLink(data);RejectLink(expected);
            foreach(var name in new[]{"career.json","career.json.bak","career.lock","settings.json","settings.json.bak"})RejectLink(Path.Combine(expected,name));
            return expected;
        }
        internal static void RejectLink(string path)
        {
            try{if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Ссылка вместо локальной папки или файла игры.");}
            catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
        }
    }

    [DataContract]
    internal sealed class PortablePresentation
    {
        [DataMember(IsRequired=true)] public int V=1;
        [DataMember(IsRequired=true)] public float Look,Scale,Master,Room,Ui;
        [DataMember(IsRequired=true)] public bool Calm,Contrast;
        [DataMember(IsRequired=true)] public int Screen,Pixels,Frames;
        private static bool Range(float v,float a,float b)=>!float.IsNaN(v)&&!float.IsInfinity(v)&&v>=a&&v<=b;
        private bool Valid()=>V==1&&Range(Look,.3f,4f)&&Range(Scale,1f,1.3f)&&Range(Master,0,1)&&Range(Room,0,1)&&Range(Ui,0,1)&&Screen>=0&&Screen<=1&&Pixels>=0&&Pixels<=2&&Frames>=0&&Frames<=2;
        private static bool CanFail(Exception ex)=>ex is IOException||ex is UnauthorizedAccessException||ex is SerializationException||ex is ArgumentException||ex is System.Xml.XmlException;
        private static PortablePresentation TryRead(string file)
        {
            try
            {
                PortableCareerPaths.RejectLink(file);
                using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))
                {
                    if(stream.Length<=0||stream.Length>16384)return null;
                    var d=(PortablePresentation)new DataContractJsonSerializer(typeof(PortablePresentation)).ReadObject(stream);
                    return d!=null&&d.Valid()?d:null;
                }
            }
            catch(Exception e)when(CanFail(e)){return null;}
        }
        internal static PortablePresentation Load(string dir)
        {
            PortableCareerPaths.RejectLink(dir);
            return TryRead(Path.Combine(dir,"settings.json"))??TryRead(Path.Combine(dir,"settings.json.bak"));
        }
        internal bool Write(string dir)
        {
            if(!Valid())return false;
            string temp=null;
            try
            {
                PortableCareerPaths.RejectLink(dir);Directory.CreateDirectory(dir);
                string file=Path.Combine(dir,"settings.json"),backup=file+".bak";PortableCareerPaths.RejectLink(file);PortableCareerPaths.RejectLink(backup);
                temp=Path.Combine(dir,"settings."+Guid.NewGuid().ToString("N")+".tmp");
                using(var s=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {new DataContractJsonSerializer(typeof(PortablePresentation)).WriteObject(s,this);s.Flush(true);}
                if(TryRead(temp)==null)return false;
                if(File.Exists(file))File.Replace(temp,file,TryRead(file)==null?null:backup);else File.Move(temp,file);
                temp=null;return true;
            }
            catch(Exception e)when(CanFail(e)){return false;}
            finally{if(temp!=null)try{File.Delete(temp);}catch(Exception e)when(CanFail(e)){}}
        }
    }
}
