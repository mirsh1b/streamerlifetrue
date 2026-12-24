using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;

namespace StreamerLife.Launcher
{
#pragma warning disable CS0649 // DataContractJsonSerializer populates wire fields.
    [DataContract] internal sealed class GameFile
    {
        [DataMember(Name="path")] public string Path;
        [DataMember(Name="sizeBytes")] public long Size;
        [DataMember(Name="sha256")] public string Sha256;
    }

    [DataContract] internal sealed class GameFiles
    {
        public const int LimitBytes=16*1024*1024,FileLimit=35000;
        public const long ExpandedLimit=12L*1024*1024*1024;
        [DataMember(Name="schemaVersion")] public int Schema;
        [DataMember(Name="repo")] public string Repo;
        [DataMember(Name="version")] public string Version;
        [DataMember(Name="commit")] public string Commit;
        [DataMember(Name="archiveSha256")] public string ArchiveSha256;
        [DataMember(Name="files")] public List<GameFile> Files;

        public long Validate(ReleaseManifest target)
        {
            target.Validate();
            if(Schema!=1||Repo!=Wire.Repo||Version!=target.Version||Commit!=target.Commit||
                ArchiveSha256!=target.Sha256||Files==null||Files.Count==0||Files.Count>FileLimit)
                throw Wire.Bad("Список файлов не соответствует опубликованной сборке.");
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var exact=new HashSet<string>(StringComparer.Ordinal);
            string prior=null;long total=0;
            foreach(var file in Files)
            {
                if(file==null||ArchiveInstall.Relative(file.Path)!=file.Path||
                    file.Path.Equals(".installed.json",StringComparison.OrdinalIgnoreCase)||
                    (prior!=null&&string.CompareOrdinal(prior,file.Path)>=0)||!names.Add(file.Path)||
                    file.Size<0||file.Size>ExpandedLimit-total||!Wire.Hex(file.Sha256,64))
                    throw Wire.Bad("Некорректный файл в списке обновления.");
                exact.Add(file.Path);total+=file.Size;prior=file.Path;
            }
            foreach(string path in names)
            {
                int slash=path.IndexOf('/');
                while(slash>=0)
                {if(names.Contains(path.Substring(0,slash)))throw Wire.Bad("Файл и папка имеют один путь.");slash=path.IndexOf('/',slash+1);}
            }
            if(!exact.Contains(Wire.Exe)||!exact.Contains("UnityPlayer.dll")||!exact.Contains("StreamerLifeTrue_Data/globalgamemanagers"))
                throw Wire.Bad("В обновлении нет полной Windows игры.");
            return total;
        }
    }

    [DataContract] internal sealed class GamePatch
    {
        [DataMember(Name="schemaVersion")] public int Schema;
        [DataMember(Name="repo")] public string Repo;
        [DataMember(Name="targetVersion")] public string TargetVersion;
        [DataMember(Name="targetCommit")] public string TargetCommit;
        [DataMember(Name="targetArchiveSha256")] public string TargetArchiveSha256;
        [DataMember(Name="targetFilesManifest")] public string TargetFilesManifest;
        [DataMember(Name="targetFilesManifestSha256")] public string TargetFilesManifestSha256;
        [DataMember(Name="baseVersion")] public string BaseVersion;
        [DataMember(Name="baseCommit")] public string BaseCommit;
        [DataMember(Name="baseArchiveSha256")] public string BaseArchiveSha256;
        [DataMember(Name="archive")] public string Archive;
        [DataMember(Name="sha256")] public string Sha256;
        [DataMember(Name="sizeBytes")] public long Size;

        public void Validate(ReleaseManifest basis,ReleaseManifest target)
        {
            basis.Validate();target.Validate();
            if(Schema!=1||Repo!=Wire.Repo||TargetVersion!=target.Version||TargetCommit!=target.Commit||
                TargetArchiveSha256!=target.Sha256||TargetFilesManifest!=Wire.FilesManifest||
                !Wire.Hex(TargetFilesManifestSha256,64)||BaseVersion!=basis.Version||BaseCommit!=basis.Commit||
                BaseArchiveSha256!=basis.Sha256||basis.Sha256==target.Sha256||Archive!=Wire.PatchArchive||
                !Wire.Hex(Sha256,64)||Size<=0||Size>=target.Size)
                throw Wire.Bad("Патч не подходит к установленной и новой версиям.");
        }
    }

    internal sealed class AvailablePatch
    {
        public GamePatch Manifest;
        public byte[] FilesBytes;
        public Uri ArchiveUri;
    }
#pragma warning restore CS0649
}
