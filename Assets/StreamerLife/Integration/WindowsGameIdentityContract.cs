using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace StreamerLifeTrue
{
    // Win32's Application.identifier is not a supported mapping of the macOS/UWP
    // application identifier. Keep the configured ID as a verified build attestation,
    // and bind it to the actual standalone process layout and Unity-generated app.info.
    // This is not Authenticode/signature; qualification authenticates the complete ZIP.
    public static class WindowsGameIdentityContract
    {
        public const string Company="Streamer Life",Product="Streamer Life",ConfiguredIdentifier="com.streamerlifetrue.game";
        public const string Exe="StreamerLifeTrue.exe",Data="StreamerLifeTrue_Data",ReceiptName="streamer-windows-identity-v1.txt";
        private static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
        static void Need(bool ok,string reason){if(!ok)throw new InvalidDataException(reason);}
        public static void ValidateConfigured(string company,string product,string identifier)
            =>Need(company==Company&&product==Product&&identifier==ConfiguredIdentifier,"Windows player configured identity differs from the stable contract.");
        // Actual qualified Unity 6000.7.1f1 Win32 RC2 reported an empty
        // Application.identifier. Absence on the unsupported desktop mapping is
        // distinct from the configured build ID; an unexpected runtime package ID
        // cannot silently pass this exact platform's native storage gate.
        public static void ValidateEffectiveStandaloneIdentifier(string identifier)
            =>Need(string.IsNullOrEmpty(identifier),"Unexpected runtime package identifier for the measured Win32 standalone player.");
        public static byte[] ExpectedRecord(string version,bool development)
        {
            Need(version!=null&&version.Length<=40&&Regex.IsMatch(version,@"\A(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-[0-9A-Za-z.-]+)?\z"),
                "Invalid Windows player version.");
            return Utf8.GetBytes("STL_WINDOWS_IDENTITY_V1\ncompany="+Company+"\nproduct="+Product+
                "\nconfiguredIdentifier="+ConfiguredIdentifier+"\nversion="+version+"\nexecutable="+Exe+
                "\ndata="+Data+"\nplatform=StandaloneWindows64\nbuildKind="+(development?"Development":"Release")+"\n");
        }
        static string Absolute(string p)
        {
            Need(!string.IsNullOrEmpty(p)&&Path.IsPathFullyQualified(p)&&!p.StartsWith(@"\\",StringComparison.Ordinal)&&
                !p.StartsWith("//",StringComparison.Ordinal),"Expected absolute local Windows player paths.");
            return Path.GetFullPath(p).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
        }
        static void RegularFile(string path)
        {
            PortableCareerPaths.RejectLink(path);
            Need(File.Exists(path)&&new FileInfo(path).Length>0,"Expected actual regular Windows player file.");
        }
        static string Layout(string executable,string dataDirectory)
        {
            var exe=Absolute(executable);var data=Absolute(dataDirectory);
            string parent=Path.GetDirectoryName(exe);
            var comparison=Path.DirectorySeparatorChar=='\\'?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal;
            Need(parent!=null&&Path.GetFileName(exe)==Exe&&Path.GetFileName(data)==Data&&
                string.Equals(Path.Combine(parent,Data),data,comparison),"Actual Windows process executable/Data sibling changed.");
            PortableCareerPaths.RejectLink(parent);PortableCareerPaths.RejectLink(data);
            RegularFile(exe);
            // Check the actual process file format, not arbitrary file-version metadata
            // (Unity's Windows PE resources describe the engine, not game identity).
            using(var stream=File.OpenRead(exe))
            using(var binary=new BinaryReader(stream))
            {
                Need(stream.Length>=128&&binary.ReadUInt16()==0x5a4d,"Actual Windows process is not a PE file.");
                stream.Position=0x3c;uint offset=binary.ReadUInt32();
                Need(offset>=0x40&&offset<=stream.Length-26,"Actual Windows process has an invalid PE header.");
                stream.Position=offset;Need(binary.ReadUInt32()==0x00004550&&binary.ReadUInt16()==0x8664,"Actual executable is not Windows x64 PE.");
                stream.Position=offset+24L;Need(binary.ReadUInt16()==0x20b,"Actual executable is not Windows PE32+.");
            }
            var managers=Path.Combine(data,"globalgamemanagers");RegularFile(managers);
            var info=Path.Combine(data,"app.info");RegularFile(info);
            Need(new FileInfo(info).Length<=64,"Invalid Unity-generated app.info size.");
            var actual=Utf8.GetString(File.ReadAllBytes(info)).Replace("\r\n","\n");
            Need(actual==Company+"\n"+Product,"Unity-generated Windows company/product identity changed.");
            return data;
        }
        static bool Equal(byte[] a,byte[] b)
        {
            if(a.Length!=b.Length)return false;
            for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
            return true;
        }
        public static void WriteForActualBuild(string executable,string version,bool development)
        {
            // Called only by the Editor after actual successful Windows BuildReport and its
            // configured identity hard-check. Never fabricate missing Unity files.
            var data=Layout(executable,Path.Combine(Path.GetDirectoryName(Absolute(executable)),Data));
            var target=Path.Combine(data,ReceiptName);PortableCareerPaths.RejectLink(target);
            File.WriteAllBytes(target,ExpectedRecord(version,development));
            Verify(executable,data,version,development);
        }
        public static void Verify(string executable,string dataDirectory,string version,bool development)
        {
            var data=Layout(executable,dataDirectory);
            var target=Path.Combine(data,ReceiptName);RegularFile(target);
            var expected=ExpectedRecord(version,development);
            Need(new FileInfo(target).Length==expected.Length&&Equal(File.ReadAllBytes(target),expected),
                "Build-generated Windows identity record differs from the exact configured identifier/version/platform.");
        }
    }
}
