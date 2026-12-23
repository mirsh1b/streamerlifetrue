using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Threading;

namespace StreamerLife.Launcher
{
    // Packaging only. Does not publish to GitHub, sign a binary, or execute the input.
    internal static class PackageLauncher
    {
        static int Main(string[] args)
        {
            if(args.Length<3 || args.Length>4)
            {
                Console.Error.WriteLine("Usage: PackageLauncher <StreamerLifeTrue.Launcher.exe> <40-char-source-commit> <new-output-directory> [UTC build timestamp ending in Z]");
                return 2;
            }
            try
            {
                var m=Pack(args[0],args[1],args[2],args.Length==4?args[3]:null);
                Console.WriteLine(m.Version+"  "+m.Size+" bytes  sha256:"+m.Sha256);
                Console.WriteLine("Verified local release pair in "+Path.GetFullPath(args[2])+". Nothing published.");
                return 0;
            }
            catch(Exception e) when(e is IOException||e is ArgumentException||e is FormatException||e is BadImageFormatException||
                e is InvalidDataException||e is UnauthorizedAccessException)
            {Console.Error.WriteLine(e.Message);return 1;}
        }

        internal static ReleaseManifest Pack(string binary,string commit,string destination,string builtUtc)
        {
            binary=Path.GetFullPath(binary);destination=Path.GetFullPath(destination);
            var input=new FileInfo(binary);
            if(input.Name!=Wire.LauncherExe||!input.Exists||input.LinkTarget!=null||input.Length<1024||input.Length>16L*1024*1024)
                throw Wire.Bad("Expected a genuine built 64-bit StreamerLifeTrue.Launcher.exe (not a link).");
            if(!Wire.Hex(commit,40))throw Wire.Bad("Supply the exact 40-character lower-case Git commit SHA.");
            if(Directory.Exists(destination)||File.Exists(destination))throw Wire.Bad("Output must be a NEW directory; published artifacts are never replaced.");
            var assembly=AssemblyName.GetAssemblyName(binary);
            if(assembly.Name!="StreamerLifeTrue.Launcher"||assembly.Version==null||assembly.Version.Build<0)
                throw Wire.Bad("Wrong managed assembly identity.");
            var policy=LauncherMetadata.Inspect(binary);
            if(!policy.net48||!policy.systemDefault||!policy.noCertOverrides)
                throw Wire.Bad("Expected .NET Framework 4.8 target metadata, Windows system TLS and no certificate policy override.");
            string version=assembly.Version.ToString(3);
            DateTime time=input.LastWriteTimeUtc;
            if(builtUtc!=null&&(!builtUtc.EndsWith("Z",StringComparison.Ordinal)||
                !DateTime.TryParse(builtUtc,CultureInfo.InvariantCulture,DateTimeStyles.AdjustToUniversal|DateTimeStyles.AssumeUniversal,out time)))
                throw Wire.Bad("Build timestamp must be ISO UTC, e.g. 2026-12-23T17:20:00Z.");
            var directory=Path.GetDirectoryName(destination);
            Directory.CreateDirectory(directory);
            string staging=Path.Combine(directory,".pack-launcher-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(staging);
            string verify=Path.Combine(Path.GetTempPath(),"verify-launcher-"+Guid.NewGuid().ToString("N"));
            try
            {
                string archive=Path.Combine(staging,Wire.LauncherArchive);
                using(var outFile=new FileStream(archive,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var zip=new ZipArchive(outFile,ZipArchiveMode.Create,false,Encoding.UTF8))
                {
                    var stamp=new DateTimeOffset(DateTime.SpecifyKind(time,DateTimeKind.Utc));
                    stamp=stamp.Year<1980?new DateTimeOffset(1980,1,1,0,0,0,TimeSpan.Zero):stamp;
                    var exe=zip.CreateEntry(Wire.LauncherExe,CompressionLevel.Optimal);exe.LastWriteTime=stamp;
                    using(var from=File.OpenRead(binary))using(var to=exe.Open())from.CopyTo(to);
                    var help=zip.CreateEntry("Прочти.txt",CompressionLevel.Optimal);help.LastWriteTime=stamp;
                    using(var text=new StreamWriter(help.Open(),new UTF8Encoding(true)))
                    {
                        text.NewLine="\r\n";
                        text.WriteLine("Streamer Life");
                        text.WriteLine("Лаунчер "+version+" · Windows 10 22H2 / Windows 11 x64, .NET Framework 4.8+.");
                        text.WriteLine();
                        text.WriteLine("Распакуйте ZIP и откройте "+Wire.LauncherExe+". Оставьте окно открытым: оно проверяет новые выпуски игры и самого лаунчера примерно каждые 15 секунд (GitHub кэш или лимит могут увеличить интервал). Пока игра запущена, обновления ждут. Установленная игра работает офлайн. Новые игры по возможности загружаются только изменёнными файлами, всегда с проверкой SHA-256 и полной резервной загрузкой.");
                        text.WriteLine("Обложка: постановочный Blender-рендер квартиры и рабочего места Streamer Life, а не кадр Unity. Модели и материалы: tevy, KernelCAD, Poly Haven (CC0). Glam Velvet Sofa: Eric Chadwick, © 2021 Wayfair, LLC, CC BY 4.0, адаптированы геометрия и материалы. Подробности и ссылки: https://github.com/mirsh1b/streamerlifetrue/blob/main/Launcher/Artwork/CREDITS.md");
                        text.WriteLine("Лаунчер использует только официальный GitHub-репозиторий mirsh1b/streamerlifetrue. Если сборки игры ещё нет, он продолжит проверять сам. Закрытие окна останавливает все проверки; фоновых служб нет. Не отключайте защиты Windows.");
                    }
                }
                string digest;using(var src=File.OpenRead(archive))digest=ArchiveInstall.Hash(src);
                var m=new ReleaseManifest{Schema=1,Repo=Wire.Repo,Version=version,Commit=commit,
                    BuiltUtc=time.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'",CultureInfo.InvariantCulture),
                    Archive=Wire.LauncherArchive,Sha256=digest,Size=new FileInfo(archive).Length,EntryPoint=Wire.LauncherExe};
                m.Validate(true);File.WriteAllBytes(Path.Combine(staging,Wire.LauncherManifest),Wire.Write(m));
                // Run the same exe name, PE32+ GUI, assembly version, archive size and hash validator as installed clients.
                LauncherUpdates.Unpack(archive,verify,m,CancellationToken.None);
                using(var source=File.OpenRead(binary))
                using(var extracted=File.OpenRead(Path.Combine(verify,Wire.LauncherExe)))
                    if(ArchiveInstall.Hash(source)!=ArchiveInstall.Hash(extracted))throw Wire.Bad("Packaged executable differs from input.");
                Directory.Move(staging,destination);
                return m;
            }
            finally
            {
                if(Directory.Exists(staging))Directory.Delete(staging,true);
                if(Directory.Exists(verify))Directory.Delete(verify,true);
            }
        }
    }
}
