using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace StreamerLife.Launcher
{
    internal sealed class LauncherCopy
    {
        public ReleaseManifest Manifest;
        public string Exe;
    }

    // The portable EXE is never rewritten. Updates become immutable versioned candidates in LocalAppData.
    // The formerly-active executable and pointer stay usable until the new window actually starts.
    internal sealed class LauncherUpdates
    {
        readonly string root, versions;
        public LauncherUpdates(string root)
        { this.root=Path.GetFullPath(root); versions=Path.Combine(this.root,"versions"); }
        public static string DefaultRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StreamerLifeTrue","LauncherApp");
        static Version Three(Version v)=>new Version(v.Major,v.Minor,Math.Max(0,v.Build));
        public static bool Newer(ReleaseManifest m,Version running)
        {m.Validate(true);return Version.Parse(m.Version)>Three(running);}

        string DirectoryFor(ReleaseManifest m)=>Path.Combine(versions,m.Version+"-"+m.Sha256.Substring(0,16));
        static void NoLink(string path)
        {
            if ((Directory.Exists(path)||File.Exists(path))&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
                throw Wire.Bad("Папка лаунчера не может быть ссылкой.");
        }
        static bool TryMarker(string path,out ReleaseManifest m)
        {
            m=null;
            try
            {
                NoLink(path);
                if (!File.Exists(path)||new FileInfo(path).Length>32768)return false;
                m=Wire.Read<ReleaseManifest>(File.ReadAllBytes(path)); m.Validate(true);return true;
            }
            catch(Exception e) when (e is IOException||e is InvalidDataException||e is SerializationException||
                e is ArgumentException||e is UnauthorizedAccessException||e is NullReferenceException) {return false;}
        }

        public LauncherCopy Current()
        {
            foreach(var name in new[]{"current.json","previous.json"})
            {
                if(!TryMarker(Path.Combine(root,name),out var m))continue;
                var copy=Verified(m);
                if(copy!=null)return copy;
            }
            return null;
        }
        internal LauncherCopy Verified(ReleaseManifest m)
        {
            try
            {
                string dir=DirectoryFor(m), exe=Path.Combine(dir,Wire.LauncherExe), saved=Path.Combine(dir,"content.sha256");
                NoLink(root);NoLink(versions);NoLink(dir);NoLink(exe);NoLink(saved);
                if(!TryMarker(Path.Combine(dir,"manifest.json"),out var marker)||marker.Sha256!=m.Sha256||
                    !File.Exists(exe)||!File.Exists(saved)||new FileInfo(saved).Length!=64||
                    new FileInfo(exe).Length>16L*1024*1024)return null;
                string hash;using(var file=File.OpenRead(exe))hash=ArchiveInstall.Hash(file);
                if(!string.Equals(hash,File.ReadAllText(saved),StringComparison.Ordinal)||!ValidAssembly(exe,m.Version))return null;
                return new LauncherCopy{Manifest=m,Exe=exe};
            }
            catch(Exception e) when(e is IOException||e is UnauthorizedAccessException||e is BadImageFormatException||e is InvalidDataException){return null;}
        }
        static bool ValidAssembly(string file,string expectedVersion)
        {
            using(var src=File.OpenRead(file))
            using(var r=new BinaryReader(src))
            {
                if(src.Length<128||r.ReadUInt16()!=0x5a4d)return false;
                src.Position=60;int pe=r.ReadInt32();if(pe<64||pe>src.Length-96)return false;
                src.Position=pe;if(r.ReadUInt32()!=0x4550||r.ReadUInt16()!=0x8664)return false;
                src.Position=pe+24;if(r.ReadUInt16()!=0x20b)return false;
                src.Position=pe+24+68;if(r.ReadUInt16()!=2)return false;
            }
            var name=AssemblyName.GetAssemblyName(file);
            return name.Name=="StreamerLifeTrue.Launcher"&&Three(name.Version)==Version.Parse(expectedVersion);
        }

        public async Task<LauncherCopy> Stage(AvailableBuild release,ReleaseClient client,IProgress<int> progress,
            IProgress<string> phase,CancellationToken token)
        {
            var m=release.Manifest; m.Validate(true);
            var prior=Verified(m);if(prior!=null)return prior;
            NoLink(root);Directory.CreateDirectory(root);NoLink(versions);Directory.CreateDirectory(versions);
            string staging=Path.Combine(root,".stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(staging);
            try
            {
                phase?.Report("Загружаем новый лаунчер");
                string zip=Path.Combine(staging,"update.zip"),ready=Path.Combine(staging,"ready");
                await client.Download(release,zip,progress,token).ConfigureAwait(false);
                phase?.Report("Проверяем новый лаунчер");
                await Task.Run(()=>Unpack(zip,ready,m,token),token).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                string dest=DirectoryFor(m);NoLink(dest);
                Directory.Move(ready,dest);
                return Verified(m)??throw Wire.Bad("Новый лаунчер не прошёл итоговую проверку.");
            }
            finally{try{Directory.Delete(staging,true);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
        internal static void Unpack(string zipPath,string output,ReleaseManifest m,CancellationToken token)
        {
            m.Validate(true);
            using(var src=File.OpenRead(zipPath))
            {
                if(src.Length!=m.Size||ArchiveInstall.Hash(src)!=m.Sha256)throw Wire.Bad("Контрольная сумма лаунчера не совпала.");
                src.Position=0;using(var zip=new ZipArchive(src,ZipArchiveMode.Read,false))
                {
                    if(zip.Entries.Count<1||zip.Entries.Count>2)throw Wire.Bad("Неожиданный состав ZIP лаунчера.");
                    foreach(var item in zip.Entries)
                    {
                        if(item.FullName!=Wire.LauncherExe&&item.FullName!="Прочти.txt")throw Wire.Bad("Неожиданное имя в архиве лаунчера.");
                        if((item.ExternalAttributes & (int)FileAttributes.ReparsePoint)!=0||
                            ((item.ExternalAttributes>>16)&0xf000)==0xa000)throw Wire.Bad("Ссылки в архиве лаунчера запрещены.");
                        if(item.FullName=="Прочти.txt"&&item.Length>32768)throw Wire.Bad("Слишком большой файл описания.");
                    }
                    var entries=zip.Entries.Where(x=>x.FullName==Wire.LauncherExe).ToList();
                    if(entries.Count!=1||entries[0].Length<1024||entries[0].Length>16L*1024*1024)throw Wire.Bad("Некорректный EXE лаунчера.");
                    if(Directory.Exists(output))throw Wire.Bad("Папка извлечения уже существует.");
                    Directory.CreateDirectory(output);string file=Path.Combine(output,Wire.LauncherExe);
                    var entry=entries[0];using(var body=entry.Open())
                    using(var dst=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    {
                        long left=entry.Length;byte[] b=new byte[65536];
                        while(left>0){token.ThrowIfCancellationRequested();int n=body.Read(b,0,(int)Math.Min(b.Length,left));
                            if(n<=0)throw Wire.Bad("Лаунчер загрузился не полностью.");dst.Write(b,0,n);left-=n;}
                        if(body.ReadByte()!=-1)throw Wire.Bad("Некорректный размер лаунчера.");
                    }
                    if(!ValidAssembly(file,m.Version))throw Wire.Bad("Новый файл не является заявленной версией 64-битного лаунчера.");
                    TrustedStart.MarkFromWeb(file);
                    using(var stream=File.OpenRead(file))File.WriteAllText(Path.Combine(output,"content.sha256"),ArchiveInstall.Hash(stream));
                    File.WriteAllBytes(Path.Combine(output,"manifest.json"),Wire.Write(m));
                }
            }
        }

        public string Ticket(ReleaseManifest candidate)
        {
            var id=Guid.NewGuid().ToString("N");
            File.WriteAllBytes(Path.Combine(root,".handoff-"+id+".json"),Wire.Write(candidate));return id;
        }
        public LauncherCopy ReadTicket(string id,string runningExe)
        {
            if(!Wire.Hex(id,32))return null;
            var path=Path.Combine(root,".handoff-"+id+".json");
            if(!TryMarker(path,out var m)||DateTime.UtcNow-File.GetLastWriteTimeUtc(path)>TimeSpan.FromMinutes(2))return null;
            var copy=Verified(m);
            return copy!=null&&string.Equals(Path.GetFullPath(runningExe),copy.Exe,StringComparison.OrdinalIgnoreCase)?copy:null;
        }
        public void RemoveTicket(string id)
        {if(Wire.Hex(id,32))try{File.Delete(Path.Combine(root,".handoff-"+id+".json"));}catch(IOException){}catch(UnauthorizedAccessException){}}
        public void Activate(LauncherCopy current)
        {
            if(Verified(current.Manifest)==null)throw Wire.Bad("Не удалось подтвердить запущенный лаунчер.");
            string active=Path.Combine(root,"current.json"),backup=Path.Combine(root,"previous.json"),tmp=Path.Combine(root,".pointer-"+Guid.NewGuid().ToString("N"));
            NoLink(active);NoLink(backup);
            try
            {
                var bytes=Wire.Write(current.Manifest);using(var dst=File.Create(tmp)){dst.Write(bytes,0,bytes.Length);dst.Flush(true);}
                if(File.Exists(active))File.Replace(tmp,active,backup,true);else File.Move(tmp,active);
            }
            finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
    }

    internal static class TrustedStart
    {
        // Keep Windows Attachment Manager / ShellExecute policy in force for content from GitHub.
        public static void MarkFromWeb(string file)
        {
            if(Environment.OSVersion.Platform==PlatformID.Win32NT)
                File.WriteAllText(file+":Zone.Identifier","[ZoneTransfer]\r\nZoneId=3\r\nHostUrl=https://github.com/"+Wire.Repo+"/releases\r\n");
        }
    }
}
