using System;
using System.IO;
using System.Text;
using StreamerLifeTrue;

internal static class Program
{
    static int count;
    static void Check(bool ok,string note){if(!ok)throw new Exception(note);count++;}
    static void Reject(Action action,string note)
    {
        try{action();}catch(Exception e)when(e is IOException||e is InvalidDataException||e is ArgumentException){count++;return;}
        throw new Exception("Unexpected acceptance: "+note);
    }
    static byte[] SyntheticPe(ushort machine=0x8664)
    {
        var data=new byte[256];using var s=new MemoryStream(data);using var b=new BinaryWriter(s);
        b.Write((ushort)0x5a4d);s.Position=0x3c;b.Write((uint)0x80);s.Position=0x80;b.Write(0x4550u);b.Write(machine);
        s.Position=0x98;b.Write((ushort)0x20b);return data;
    }
    static void Main()
    {
        // Pure fixture only. Never invoke native Player, access LocalLow or touch a user install.
        string root=Path.Combine(Path.GetTempPath(),"stl-win-identity-"+Guid.NewGuid().ToString("N"));
        string exe=Path.Combine(root,WindowsGameIdentityContract.Exe),data=Path.Combine(root,WindowsGameIdentityContract.Data);
        string record=Path.Combine(data,WindowsGameIdentityContract.ReceiptName),app=Path.Combine(data,"app.info"),managers=Path.Combine(data,"globalgamemanagers");
        const string dev="0.1.3-rc.3",ship="0.1.3",expectedApp="Streamer Life\nStreamer Life";
        try
        {
            Directory.CreateDirectory(data);
            File.WriteAllBytes(exe,SyntheticPe());File.WriteAllText(app,expectedApp,new UTF8Encoding(false));File.WriteAllText(managers,"synthetic test only");
            WindowsGameIdentityContract.ValidateConfigured("Streamer Life","Streamer Life","com.streamerlifetrue.game");count++;
            Reject(()=>WindowsGameIdentityContract.ValidateConfigured("Streamer Life True","Streamer Life","com.streamerlifetrue.game"),"wrong company");
            Reject(()=>WindowsGameIdentityContract.ValidateConfigured("Streamer Life","Other","com.streamerlifetrue.game"),"wrong product");
            Reject(()=>WindowsGameIdentityContract.ValidateConfigured("Streamer Life","Streamer Life","WindowsPlayer"),"unsupported runtime sentinel as configured identifier");
            WindowsGameIdentityContract.ValidateEffectiveStandaloneIdentifier("");count++;
            WindowsGameIdentityContract.ValidateEffectiveStandaloneIdentifier(null);count++;
            Reject(()=>WindowsGameIdentityContract.ValidateEffectiveStandaloneIdentifier("WindowsPlayer"),"unexpected actual package identity");
            Reject(()=>WindowsGameIdentityContract.ValidateEffectiveStandaloneIdentifier("com.streamerlifetrue.game"),"configured ID not accepted as an observed unsupported API value");
            Reject(()=>WindowsGameIdentityContract.ExpectedRecord("0.1.3\nforged",true),"version injection");
            Reject(()=>WindowsGameIdentityContract.Verify(exe,data,dev,true),"missing build attestation");
            WindowsGameIdentityContract.WriteForActualBuild(exe,dev,true);count++;
            var expected=WindowsGameIdentityContract.ExpectedRecord(dev,true);
            Check(File.ReadAllText(record)==
                "STL_WINDOWS_IDENTITY_V1\ncompany=Streamer Life\nproduct=Streamer Life\nconfiguredIdentifier=com.streamerlifetrue.game\nversion=0.1.3-rc.3\nexecutable=StreamerLifeTrue.exe\ndata=StreamerLifeTrue_Data\nplatform=StandaloneWindows64\nbuildKind=Development\n",
                "verifiable exact LF identity contract for build and verifier");
            WindowsGameIdentityContract.Verify(exe,data,dev,true);count++;
            Reject(()=>WindowsGameIdentityContract.Verify(exe,data,dev,false),"Development vs shipping record");
            Reject(()=>WindowsGameIdentityContract.Verify(exe,data,ship,true),"version mismatch");
            File.WriteAllText(record,File.ReadAllText(record).Replace("com.streamerlifetrue.game","com.fake.stl"));Reject(()=>WindowsGameIdentityContract.Verify(exe,data,dev,true),"wrong identifier");File.WriteAllBytes(record,expected);
            File.AppendAllText(record,"\n");Reject(()=>WindowsGameIdentityContract.Verify(exe,data,dev,true),"extra line");File.WriteAllBytes(record,expected);
            File.WriteAllText(app,"Streamer Life\r\nStreamer Life");WindowsGameIdentityContract.Verify(exe,data,dev,true);count++;
            File.WriteAllText(app,"Streamer Life\nOther Product");Reject(()=>WindowsGameIdentityContract.Verify(exe,data,dev,true),"Unity app.info mismatch");File.WriteAllText(app,expectedApp);
            string fake=Path.Combine(root,"Other.exe");File.Copy(exe,fake);Reject(()=>WindowsGameIdentityContract.Verify(fake,data,dev,true),"other exe");
            string separate=Path.Combine(root,"Subdirectory",WindowsGameIdentityContract.Data);Directory.CreateDirectory(separate);
            Reject(()=>WindowsGameIdentityContract.Verify(exe,separate,dev,true),"non-sibling actual data");
            File.Delete(managers);Reject(()=>WindowsGameIdentityContract.Verify(exe,data,dev,true),"missing actual player data");File.WriteAllText(managers,"synthetic");
            File.WriteAllBytes(exe,SyntheticPe(0x14c));Reject(()=>WindowsGameIdentityContract.Verify(exe,data,dev,true),"x86 PE");File.WriteAllBytes(exe,SyntheticPe());
            File.WriteAllBytes(exe,new byte[260]);Reject(()=>WindowsGameIdentityContract.Verify(exe,data,dev,true),"malformed PE");File.WriteAllBytes(exe,SyntheticPe());
            if(!OperatingSystem.IsWindows()){
                File.Delete(record);File.CreateSymbolicLink(record,app);
                Reject(()=>WindowsGameIdentityContract.Verify(exe,data,dev,true),"linked identity receipt");
                Reject(()=>WindowsGameIdentityContract.WriteForActualBuild(exe,dev,true),"refuse linked output receipt");
                File.Delete(record);
            }
            WindowsGameIdentityContract.WriteForActualBuild(exe,ship,false);count++;
            WindowsGameIdentityContract.Verify(exe,data,ship,false);count++;
            Reject(()=>WindowsGameIdentityContract.Verify(exe,data,dev,true),"old dev receipt not accepted as shipping");
            Console.WriteLine("PASS "+count+" strict Windows artifact identity/layout synthetic checks; no native execution claim.");
        }
        finally{Directory.Delete(root,true);}
    }
}
