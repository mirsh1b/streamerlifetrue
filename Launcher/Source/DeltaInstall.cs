using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;

namespace StreamerLife.Launcher
{
    // New immutable installation only. No overwrite/delete within the previous game or saves.
    // Every target file is verified, including reused bytes from an older ordinary installation.
    internal static class DeltaInstall
    {
        static void NoLink(string path)
        {
            if((File.Exists(path)||Directory.Exists(path))&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
                throw Wire.Bad("Ссылка внутри обновления запрещена.");
        }
        internal static string CheckedPath(string root,string relative)
        {
            if(ArchiveInstall.Relative(relative)!=relative)throw Wire.Bad("Неверный путь патча.");
            root=Path.GetFullPath(root);NoLink(root);
            string path=root;
            foreach(string part in relative.Split('/')){path=Path.Combine(path,part);NoLink(path);}
            string full=Path.GetFullPath(path);
            if(!full.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw Wire.Bad("Выход за папку версии запрещён.");
            return full;
        }

        public static GameFiles ValidateIndex(AvailablePatch patch,ReleaseManifest basis,ReleaseManifest target)
        {
            patch.Manifest.Validate(basis,target);
            var data=patch.FilesBytes;
            if(data==null||data.Length==0||data.Length>GameFiles.LimitBytes)throw Wire.Bad("Список файлов слишком велик.");
            using(var bytes=new MemoryStream(data,false))
                if(ArchiveInstall.Hash(bytes)!=patch.Manifest.TargetFilesManifestSha256)throw Wire.Bad("Контрольная сумма списка файлов не совпала.");
            var files=Wire.Read<GameFiles>(data);
            if(files==null)throw Wire.Bad("Список файлов отсутствует.");
            files.Validate(target);return files;
        }

        public static void Apply(string archive,string baseFolder,string stage,AvailablePatch patch,
            ReleaseManifest basis,ReleaseManifest target,CancellationToken token)
        {
            var files=ValidateIndex(patch,basis,target);
            long expanded=files.Validate(target);
            baseFolder=Path.GetFullPath(baseFolder);stage=Path.GetFullPath(stage);
            NoLink(baseFolder);NoLink(Path.GetDirectoryName(stage));
            if(!Directory.Exists(baseFolder)||Directory.Exists(stage)||File.Exists(stage)||
                stage.StartsWith(baseFolder.TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw Wire.Bad("Обновление должно собираться в новой независимой папке.");
            if(new DriveInfo(Path.GetPathRoot(stage)).AvailableFreeSpace<expanded+64L*1024*1024)
                throw Wire.Bad("Не хватает места для новой версии.");
            var wanted=files.Files.ToDictionary(x=>x.Path,StringComparer.Ordinal);
            using(var source=File.OpenRead(archive))
            {
                if(source.Length!=patch.Manifest.Size||ArchiveInstall.Hash(source)!=patch.Manifest.Sha256)
                    throw Wire.Bad("Контрольная сумма патча не совпала.");
                source.Position=0;token.ThrowIfCancellationRequested();
                using(var zip=new ZipArchive(source,ZipArchiveMode.Read,false))
                {
                    if(zip.Entries.Count>files.Files.Count)throw Wire.Bad("Лишние файлы в патче.");
                    var changed=new Dictionary<string,ZipArchiveEntry>(StringComparer.Ordinal);
                    var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach(var item in zip.Entries)
                    {
                        token.ThrowIfCancellationRequested();
                        if(ArchiveInstall.Relative(item.FullName)!=item.FullName||!names.Add(item.FullName)||
                            !wanted.TryGetValue(item.FullName,out var file)||item.Length!=file.Size||
                            (item.ExternalAttributes&(int)FileAttributes.ReparsePoint)!=0||
                            ((item.ExternalAttributes>>16)&0xf000)==0xa000)
                            throw Wire.Bad("Неожиданный файл внутри патча.");
                        changed.Add(item.FullName,item);
                    }
                    Directory.CreateDirectory(stage);
                    var buffer=new byte[81920];
                    foreach(var file in files.Files)
                    {
                        token.ThrowIfCancellationRequested();
                        string output=CheckedPath(stage,file.Path);Directory.CreateDirectory(Path.GetDirectoryName(output));
                        if(changed.TryGetValue(file.Path,out var item))
                            using(var input=item.Open())Copy(input,output,file,buffer,token);
                        else
                        {
                            string path=CheckedPath(baseFolder,file.Path);
                            using(var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
                            {if(input.Length!=file.Size)throw Wire.Bad("Установленный файл изменён. Нужна полная сборка.");Copy(input,output,file,buffer,token);}
                        }
                    }
                }
            }
            // Only indexed files were ever created. Removed/unknown files of old version are omitted,
            // not edited or deleted. Even if a target checksum fails, the previous version is untouched.
            if(!ArchiveInstall.LooksLikeGame(stage))throw Wire.Bad("После обновления отсутствует полная Windows x64 игра.");
            TrustedStart.MarkFromWeb(Path.Combine(stage,Wire.Exe));
        }

        // A pre-existing version directory may have been modified after its marker was written.
        // Never point a new installation at it solely because PE/header and manifest look valid.
        // Compare the actual verified staged bytes without following symlinks or changing anything.
        internal static bool MatchesVerifiedTree(string verified,string existing)
        {
            var a=FilesOnly(verified,false);var b=FilesOnly(existing,true);
            if(a.Count!=b.Count)return false;
            foreach(var pair in a)
            {
                if(!b.TryGetValue(pair.Key,out var actual))return false;
                using(var x=File.OpenRead(pair.Value))using(var y=File.OpenRead(actual))
                    if(x.Length!=y.Length||ArchiveInstall.Hash(x)!=ArchiveInstall.Hash(y))return false;
            }
            return true;
        }
        static Dictionary<string,string> FilesOnly(string root,bool skipMarker)
        {
            root=Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
            var result=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            var pending=new Stack<string>();pending.Push(root);long bytes=0;
            while(pending.Count>0)
            {
                var dir=pending.Pop();NoLink(dir);
                foreach(var sub in Directory.EnumerateDirectories(dir)){NoLink(sub);pending.Push(sub);}
                foreach(var file in Directory.EnumerateFiles(dir))
                {
                    NoLink(file);string key=file.Substring(root.Length+1).Replace(Path.DirectorySeparatorChar,'/');
                    if(skipMarker&&key.Equals(".installed.json",StringComparison.OrdinalIgnoreCase))continue;
                    if(ArchiveInstall.Relative(key)!=key||result.ContainsKey(key)||result.Count>=GameFiles.FileLimit)
                        throw Wire.Bad("Папка старой версии содержит неожиданные файлы.");
                    bytes+=new FileInfo(file).Length;if(bytes>GameFiles.ExpandedLimit)throw Wire.Bad("Папка старой версии слишком велика.");
                    result.Add(key,file);
                }
            }
            return result;
        }

        internal static void Copy(Stream input,string output,GameFile file,byte[] buffer,CancellationToken token)
        {
            using(var dst=new FileStream(output,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var sha=SHA256.Create())
            {
                long left=file.Size;
                while(left>0)
                {
                    token.ThrowIfCancellationRequested();int read=input.Read(buffer,0,(int)Math.Min(buffer.Length,left));
                    if(read<=0)throw Wire.Bad("Файл патча неполный.");
                    sha.TransformBlock(buffer,0,read,buffer,0);
                    dst.Write(buffer,0,read);left-=read;
                }
                if(input.ReadByte()!=-1)throw Wire.Bad("Размер файла обновления не совпал.");
                sha.TransformFinalBlock(Array.Empty<byte>(),0,0);
                if(BitConverter.ToString(sha.Hash).Replace("-","").ToLowerInvariant()!=file.Sha256)
                    throw Wire.Bad("Файл установленной или новой версии не прошёл SHA-256.");
            }
        }
    }
}
