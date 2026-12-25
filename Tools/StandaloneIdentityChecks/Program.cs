using System;
using System.IO;
using StreamerLifeTrue;
class Program
{
    static int n;
    static void Check(bool ok,string note){if(!ok)throw new Exception(note);n++;}
    static void Block(Action f,string note){try{f();}catch(IOException){n++;return;}throw new Exception(note);}
    static void VerifyHistorical(string source,string test)
    {
        source=Path.GetFullPath(source);string receipt=Path.Combine(source,"historical-brand.json");
        PortableCareerPaths.RejectLink(source);PortableCareerPaths.RejectLink(receipt);
        if(!File.Exists(receipt)||new FileInfo(receipt).Length>1024)throw new IOException("Isolated historical fixture receipt required.");
        using var paper=System.Text.Json.JsonDocument.Parse(File.ReadAllText(receipt));
        var proof=paper.RootElement;
        string hash(string path){using var f=File.OpenRead(path);return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(f));}
        string primary=Path.Combine(source,"career.json"),backup=primary+".bak";
        PortableCareerPaths.RejectLink(primary);PortableCareerPaths.RejectLink(backup);
        Check(proof.GetProperty("schema").GetInt32()==5&&hash(primary)==proof.GetProperty("hash").GetString(),"verified old-release fixture");
        var low=Path.Combine(test,"historical","LocalLow");
        string curr=Path.Combine(low,"Streamer Life","Streamer Life"),old=Path.Combine(low,"Streamer Life True","Streamer Life True","career");
        Directory.CreateDirectory(old);File.Copy(primary,Path.Combine(old,"career.json"));File.Copy(backup,Path.Combine(old,"career.json.bak"));
        Check(StandaloneCareerPaths.Resolve(curr,true)==old,"old official slot selected");
        var c=new CareerService(new CareerStore(old));var p=c.Profile;
        var rev=proof.GetProperty("revision").GetInt64();var id=proof.GetProperty("id").GetString();var wallet=proof.GetProperty("balance").GetInt64();
        Check(c.HasSave&&p.Version==CareerProfile.CurrentVersion&&p.CareerId==id&&p.Revision==rev&&p.Balance==wallet&&
            p.PendingDonations==proof.GetProperty("pending").GetInt64()&&p.WallPaintIndex==proof.GetProperty("paint").GetInt32()&&
            p.EncoderHeight==540&&p.EncoderFps==24&&p.EncoderKbps==4500,"exact released v5 save opens under new identity with old values");
        Check(c.SetTestHome(CareerProfile.ComfortHomeId),"migrate old real writer bytes via one game service operation");
        var reopened=new CareerStore(old).Load();
        Check(reopened.Status==CareerLoadStatus.Loaded&&reopened.Profile.Version==CareerProfile.CurrentVersion&&
            reopened.Profile.Revision==rev+1&&reopened.Profile.CareerId==id&&reopened.Profile.Balance==wallet&&
            reopened.Profile.CurrentHomeId==CareerProfile.ComfortHomeId&&!Directory.Exists(curr),"persist migrated same slot and old wallet");
        Check(hash(primary)==proof.GetProperty("hash").GetString(),"source old release fixture bytes unchanged");
    }
    static int Main(string[] args)
    {
        string test=Path.Combine(Path.GetTempPath(),"stl-standalone-identity-"+Guid.NewGuid().ToString("N"));
        string low=Path.Combine(test,"LocalLow"),cur=Path.Combine(low,"Streamer Life","Streamer Life"),old=Path.Combine(low,"Streamer Life True","Streamer Life True");
        string nc=Path.Combine(cur,"career"),oc=Path.Combine(old,"career"),newFile=Path.Combine(nc,"career.json"),newBak=newFile+".bak";
        try
        {
            Check(StandaloneCareerPaths.Resolve(cur,true)==nc&&!Directory.Exists(test),"fresh selector has no write side effects");
            if(args.Length>0){if(args.Length!=2||args[0]!="--historical")throw new ArgumentException("Expected --historical <synthetic fixture directory>");VerifyHistorical(args[1],test);}
            foreach(string probe in new[]{"-probeBrandStorage","-probePortableCareer","-probeVirtualEntertainment","-probeStreamerEntertainment"})
                Check(StudioAvatarPath.ForNormalPlay(new[]{probe},null)==null,"diagnostics never open optional private avatar");
            string other=Path.Combine(low,"Other Studio","Streamer Life");Check(StandaloneCareerPaths.Resolve(other,true)==Path.Combine(other,"career"),"other organisation never scans legacy");
            Directory.CreateDirectory(oc);File.WriteAllText(Path.Combine(oc,"note.txt"),"not a save");
            Check(StandaloneCareerPaths.Resolve(cur,true)==nc,"old empty/profile-adjacent directory is not an old career");
            Check(StandaloneCareerPaths.LegacySettingsRoot(cur,true)==null,"no settings when old folder is only an empty shell");
            string os=Path.Combine(oc,"settings.json");File.WriteAllText(os,"old synthetic presentation");
            Check(StandaloneCareerPaths.LegacySettingsRoot(cur,true)==oc&&StandaloneCareerPaths.Resolve(cur,true)==nc,"legacy prefs-only namespace can supply a sidecar, not a false career");
            Check(StandaloneCareerPaths.LegacySettingsRoot(cur,false)==null&&StandaloneCareerPaths.LegacySettingsRoot(other,true)==null,"manual ordinary non-Windows/other project never searches old settings");
            File.Move(os,os+".bak");Check(StandaloneCareerPaths.LegacySettingsRoot(cur,true)==oc,"old settings backup alone discovered");
            var oldStore=new CareerStore(oc);var a=new CareerService(oldStore);Check(a.StartNewCareer(false)&&a.BuyFridgePortion(1),"genuine previous game namespace with nondefault ledger and backup");
            string aid=a.Profile.CareerId;long wallet=a.Profile.Balance;long rev=a.Profile.Revision;
            Check(StandaloneCareerPaths.Resolve(cur,true)==oc&&StandaloneCareerPaths.Resolve(cur,false)==nc,"only Windows renamed product reuses older slot");
            var continued=new CareerService(new CareerStore(StandaloneCareerPaths.Resolve(cur,true)));
            Check(continued.Profile.CareerId==aid&&continued.Profile.Balance==wallet&&continued.Profile.Revision==rev&&continued.BuyFridgePortion(2)&&!Directory.Exists(nc),"one original ID continues in place with no sandbox copy or merge");
            using(var hold=new FileStream(Path.Combine(oc,"career.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None))
                Block(()=>StandaloneCareerPaths.Resolve(cur,true),"busy old slot is not replaced by a false fresh start");
            File.Move(oldStore.SavePath,oldStore.SavePath+".test-owned");
            Check(StandaloneCareerPaths.Resolve(cur,true)==oc&&new CareerStore(oc).Load().Status==CareerLoadStatus.Recovered,"old backup alone selects and recovers exactly the previous slot");
            File.Move(oldStore.SavePath+".test-owned",oldStore.SavePath);
            Directory.CreateDirectory(nc);File.WriteAllText(Path.Combine(nc,"settings.json"),"user preferences only, not a career");
            Check(StandaloneCareerPaths.Resolve(cur,true)==oc,"new settings alone cannot hide the actual old career");
            File.WriteAllText(newFile,"broken new");Check(StandaloneCareerPaths.Resolve(cur,true)==nc&&new CareerStore(nc).Load().Status==CareerLoadStatus.Invalid,"corrupt new primary never splices old valid backup/profile");
            File.Move(newFile,newBak);Check(StandaloneCareerPaths.Resolve(cur,true)==nc&&new CareerStore(nc).Load().Status==CareerLoadStatus.Invalid,"corrupt new backup alone also owns its namespace");
            File.Delete(newBak);var b=new CareerService(new CareerStore(nc));Check(b.StartNewCareer(false)&&b.BuyFridgePortion(1),"a deliberately separate second identity");
            string bid=b.Profile.CareerId;Check(bid!=aid&&new CareerService(new CareerStore(StandaloneCareerPaths.Resolve(cur,true))).Profile.CareerId==bid,"if both slots exist choose existing new identity, do not touch old");
            File.WriteAllText(newFile,"broken");var repaired=new CareerService(new CareerStore(StandaloneCareerPaths.Resolve(cur,true)));
            Check(repaired.LoadStatus==CareerLoadStatus.Recovered&&repaired.Profile.CareerId==bid&&new CareerService(oldStore).Profile.CareerId==aid,"recovery uses that SAME identity's backup, not other old slot");
            File.Delete(newFile);File.Delete(newBak);
            Directory.CreateDirectory(newFile);Block(()=>StandaloneCareerPaths.Resolve(cur,true),"directory masquerading as career blocks fallback");Directory.Delete(newFile);
            // Windows runners may not grant symlink creation. Report rather than claim coverage there.
            try
            {
                File.CreateSymbolicLink(newFile,oldStore.SavePath);
                Block(()=>StandaloneCareerPaths.Resolve(cur,true),"linked career cannot redirect new profile to another");File.Delete(newFile);
                var outside=Path.Combine(test,"external");Directory.CreateDirectory(outside);
                var oldCare=Path.Combine(oc,"career.json");File.Move(oldCare,oldCare+".test-owned");
                File.CreateSymbolicLink(oldCare,Path.Combine(outside,"absent.json"));
                Block(()=>StandaloneCareerPaths.Resolve(cur,true),"even a dangling link is not a missing profile");File.Delete(oldCare);File.Move(oldCare+".test-owned",oldCare);
                Console.WriteLine("Both link guard fixtures passed.");
            }
            catch(UnauthorizedAccessException){Console.WriteLine("Link creation unavailable on this host (not counted).");}
            catch(IOException ex)when((ex.HResult&0xffff)==1314){Console.WriteLine("Link privilege unavailable on this Windows host (not counted).");}
            catch(PlatformNotSupportedException){Console.WriteLine("Link creation unavailable on this host (not counted).");}
            Console.WriteLine("PASS "+n+" standalone identity cases: real current/legacy careers never mixed. This is a filesystem+domain test, not a Unity Player run.");return 0;
        } catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        finally{if(Directory.Exists(test))Directory.Delete(test,true);}
    }
}
