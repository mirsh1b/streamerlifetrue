using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
namespace StreamerLife.Launcher
{
    internal static class WindowsMotwChecks
    {
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
        static extern SafeFileHandle CreateFileW(string name,uint access,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
        static void Verify(string file)
        {
            string zone=Path.GetFullPath(file)+":Zone.Identifier";
            using(var handle=CreateFileW(zone,0x80000000,1,IntPtr.Zero,3,0x80,IntPtr.Zero))
            {
                if(handle.IsInvalid)throw new IOException("Unable to read actual Windows Zone.Identifier: "+Marshal.GetLastWin32Error());
                using(var reader=new StreamReader(new FileStream(handle,FileAccess.Read),Encoding.ASCII))
                    if(!reader.ReadToEnd().Contains("ZoneId=3"))throw new IOException("Missing Internet zone mark.");
            }
        }
        static int Main(string[] args)
        {
            if(Environment.OSVersion.Platform!=PlatformID.Win32NT){Console.WriteLine("SKIP Windows native ADS test");return 2;}
            string directory=Path.Combine(Path.GetTempPath(),"streamer-native-motw-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string inert=Path.Combine(directory,"Проверка с пробелами.exe");File.WriteAllBytes(inert,new byte[]{1,3,7,9});
                TrustedStart.MarkFromWeb(inert);Verify(inert);
                if(File.ReadAllBytes(inert).Length!=4)throw new IOException("Primary stream changed.");
                TrustedStart.MarkFromWeb(inert);Verify(inert);
                Console.WriteLine("PASS actual Windows .NET Framework NTFS ADS write+read, Russian/space filename, unchanged primary bytes, repeat.");
                if(args.Length==2)
                {
                    var game=Wire.Read<ReleaseManifest>(File.ReadAllBytes(args[1]));string stage=Path.Combine(directory,"actual-game");
                    ArchiveInstall.Extract(args[0],stage,game,default);Verify(Path.Combine(stage,Wire.Exe));
                    Console.WriteLine("PASS actual released game ZIP extracted with genuine Windows Internet zone metadata; never launched.");
                }
                return 0;
            }
            finally{Directory.Delete(directory,true);}
        }
    }
}
