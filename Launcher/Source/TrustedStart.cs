using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace StreamerLife.Launcher
{
    internal static class TrustedStart
    {
        const uint GenericWrite=0x40000000,CreateAlways=2,FileShareRead=1,Normal=0x80;

        // .NET Framework's File.WriteAllText rejects the colon of an NTFS alternate stream
        // before calling Windows. Use the documented native file API for the actual stream,
        // then write through its SafeFileHandle. This preserves ZoneId=3 / SmartScreen policy.
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
        static extern SafeFileHandle CreateFileW(string lpFileName,uint dwDesiredAccess,uint dwShareMode,
            IntPtr lpSecurityAttributes,uint dwCreationDisposition,uint dwFlagsAndAttributes,IntPtr hTemplateFile);

        internal static string ZoneStream(string file)
        {
            string full=Path.GetFullPath(file);
            if(!File.Exists(full)||!string.Equals(Path.GetExtension(full),".exe",StringComparison.OrdinalIgnoreCase)||
                (File.GetAttributes(full)&FileAttributes.ReparsePoint)!=0)
                throw Wire.Bad("Проверенный исполняемый файл недоступен.");
            // File is an already verified newly staged executable. Canonicalize ordinary path
            // BEFORE appending the one fixed Windows metadata stream name.
            if(full.IndexOf(':',2)>=0)throw Wire.Bad("Недопустимый путь исполняемого файла.");
            return full+":Zone.Identifier";
        }

        public static void MarkFromWeb(string file)
        {
            if(Environment.OSVersion.Platform!=PlatformID.Win32NT)return;
            string path=ZoneStream(file);
            using(var handle=CreateFileW(path,GenericWrite,FileShareRead,IntPtr.Zero,CreateAlways,Normal,IntPtr.Zero))
            {
                if(handle==null||handle.IsInvalid)
                {
                    int code=Marshal.GetLastWin32Error();
                    // Fail closed on non-NTFS or denied metadata. Never install an unmarked
                    // download just to make launching succeed.
                    throw Wire.Bad("Windows не удалось отметить загруженный файл (код "+code+"). Предыдущая сборка сохранена.");
                }
                byte[] zone=Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\nHostUrl=https://github.com/"+Wire.Repo+"/releases\r\n");
                using(var stream=new FileStream(handle,FileAccess.Write))
                {stream.Write(zone,0,zone.Length);stream.Flush(true);}
            }
        }
    }
}
