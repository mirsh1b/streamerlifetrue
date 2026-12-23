using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace StreamerLife.Launcher
{
    internal static class ArchiveInstall
    {
        const long ExpandedLimit = 12L * 1024 * 1024 * 1024;
        const int CountLimit = 35000;
        internal static string Hash(Stream stream)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
        }
        internal static string Relative(string entry)
        {
            if (string.IsNullOrEmpty(entry) || entry.Length > 215 || entry[0] == '/' || entry.IndexOf('\\') >= 0)
                throw Wire.Bad("Недопустимый путь в архиве.");
            string name = entry.EndsWith("/",StringComparison.Ordinal) ? entry.Substring(0,entry.Length-1) : entry;
            foreach (string part in name.Split('/'))
            {
                if (part.Length == 0 || part == "." || part == ".." || part.EndsWith(".",StringComparison.Ordinal) ||
                    part.EndsWith(" ",StringComparison.Ordinal) || part.Any(c => c < 32 || "<>:\"|?*".Contains(c)))
                    throw Wire.Bad("Недопустимое имя файла в архиве.");
                string stem = part.Split('.')[0].TrimEnd().ToUpperInvariant();
                if (new[] { "CON", "PRN", "AUX", "NUL", "CLOCK$", "CONIN$", "CONOUT$" }.Contains(stem) ||
                    (stem.Length == 4 && (stem.StartsWith("COM",StringComparison.Ordinal) || stem.StartsWith("LPT",StringComparison.Ordinal)) &&
                    "0123456789¹²³".Contains(stem[3]))) throw Wire.Bad("В архиве обнаружено зарезервированное имя Windows.");
            }
            return name;
        }

        public static void Extract(string archive, string stage, ReleaseManifest manifest, CancellationToken token)
        {
            manifest.Validate();
            using (var input = new FileStream(archive,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                if (input.Length != manifest.Size || !string.Equals(Hash(input),manifest.Sha256,StringComparison.Ordinal))
                    throw Wire.Bad("Контрольная сумма сборки не совпала. Установленная игра не изменена.");
                token.ThrowIfCancellationRequested(); input.Position = 0;
                using (var zip = new ZipArchive(input,ZipArchiveMode.Read,false))
                {
                    if (zip.Entries.Count == 0 || zip.Entries.Count > CountLimit) throw Wire.Bad("Недопустимое число файлов.");
                    long expanded = 0;
                    var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var e in zip.Entries)
                    {
                        token.ThrowIfCancellationRequested();
                        string name = Relative(e.FullName);
                        if (!names.Add(name) || name.Equals(".installed.json",StringComparison.OrdinalIgnoreCase) ||
                            (e.ExternalAttributes & (int)FileAttributes.ReparsePoint) != 0 ||
                            ((e.ExternalAttributes >> 16) & 0xF000) == 0xA000)
                            throw Wire.Bad("Повторяющийся или неподдерживаемый тип файла.");
                        if (e.Length < 0 || e.Length > ExpandedLimit-expanded || (e.FullName.EndsWith("/") && e.Length != 0))
                            throw Wire.Bad("Слишком большой распакованный архив.");
                        expanded += e.Length;
                    }
                    if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(stage))).AvailableFreeSpace < expanded + 64L*1024*1024)
                        throw Wire.Bad("Для распаковки не хватает места на диске.");
                    // Caller supplies a unique, empty stage. Never extract into an existing installation or the save directory.
                    string root = Path.GetFullPath(stage).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    if (Directory.Exists(stage)) throw Wire.Bad("Папка распаковки уже существует.");
                    Directory.CreateDirectory(stage);
                    var buffer = new byte[81920];
                    foreach (var e in zip.Entries)
                    {
                        token.ThrowIfCancellationRequested();
                        string path = Path.GetFullPath(Path.Combine(stage,Relative(e.FullName).Replace('/',Path.DirectorySeparatorChar)));
                        if (!path.StartsWith(root,StringComparison.OrdinalIgnoreCase)) throw Wire.Bad("Путь выходит за пределы сборки.");
                        if (e.FullName.EndsWith("/",StringComparison.Ordinal)) { Directory.CreateDirectory(path); continue; }
                        Directory.CreateDirectory(Path.GetDirectoryName(path));
                        long remaining=e.Length;
                        using (var body=e.Open())
                        using (var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                        {
                            while (remaining > 0)
                            {
                                token.ThrowIfCancellationRequested();
                                int count=body.Read(buffer,0,(int)Math.Min(buffer.Length,remaining));
                                if (count<=0) throw Wire.Bad("Распакованный файл неполон.");
                                output.Write(buffer,0,count); remaining-=count;
                            }
                            if (body.ReadByte() != -1) throw Wire.Bad("Размер распакованного файла не совпал.");
                        }
                    }
                }
            }
            if (!LooksLikeGame(stage)) throw Wire.Bad("В архиве нет полной Windows x64 сборки Unity.");
            TrustedStart.MarkFromWeb(Path.Combine(stage,Wire.Exe));
        }

        public static bool LooksLikeGame(string folder)
        {
            if (!File.Exists(Path.Combine(folder,"UnityPlayer.dll")) ||
                !File.Exists(Path.Combine(folder,"StreamerLifeTrue_Data","globalgamemanagers"))) return false;
            try
            {
                using (var f=new FileStream(Path.Combine(folder,Wire.Exe),FileMode.Open,FileAccess.Read,FileShare.Read))
                using (var reader = new BinaryReader(f))
                {
                    if (f.Length<128 || reader.ReadUInt16()!=0x5A4D) return false;
                    f.Position=0x3c; int pe=reader.ReadInt32();
                    if (pe<0x40 || pe>f.Length-26) return false;
                    f.Position=pe; if (reader.ReadUInt32()!=0x4550 || reader.ReadUInt16()!=0x8664) return false;
                    f.Position=pe+24; return reader.ReadUInt16()==0x20b;
                }
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}
