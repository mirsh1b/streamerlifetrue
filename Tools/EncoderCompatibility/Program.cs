using System;
using System.Globalization;
using System.IO;
using System.Linq;
using StreamerLifeTrue;

internal static class EncoderCompatibility
{
    const string Marker="STL-SYNTHETIC-ENCODER-COMPATIBILITY-v1";
    static void Must(bool ok,string reason){if(!ok)throw new InvalidOperationException(reason);}
    static string Snapshot(CareerProfile p)=>string.Join("\n",Marker,p.CareerId,p.Revision.ToString(CultureInfo.InvariantCulture),
        p.Balance.ToString(CultureInfo.InvariantCulture),p.CompletedStreams.ToString(CultureInfo.InvariantCulture),
        p.CurrentHomeId,p.MicGain.ToString("R",CultureInfo.InvariantCulture),p.DeskFinishIndex.ToString(CultureInfo.InvariantCulture));
    static void SaveMarker(string dir,CareerProfile p)=>File.WriteAllText(Path.Combine(dir,"synthetic-encoder.expected"),Snapshot(p));
    static void CheckMarker(string dir,CareerProfile p)=>Must(File.ReadAllText(Path.Combine(dir,"synthetic-encoder.expected"))==Snapshot(p),
        "exact generated career identity, revision, balance, history and unrelated preferences must survive");
    static CareerService Open(string dir)
    {
        string archive=Path.Combine(dir,"career.json");var original=File.ReadAllBytes(archive);
        var service=new CareerService(new CareerStore(dir));
        Must(service.LoadStatus==CareerLoadStatus.Loaded&&service.HasSave,"primary synthetic save must load, not silently recover an older backup");
        CheckMarker(dir,service.Profile);
        Must(File.ReadAllBytes(archive).SequenceEqual(original),"ordinary read must not modify the synthetic career");
        return service;
    }
    static int Main(string[] args)
    {
        try{
            Must(args.Length==2&&Path.IsPathFullyQualified(args[1]),"mode and new isolated directory required");
            string dir=args[1];
#if LEGACY_013
            Must(!CareerProfile.ValidEncoder(540,27,1200)&&!CareerProfile.ValidEncoder(540,30,1200),"must be the actual historical validator");
            if(args[0]=="write-old")
            {
                Must(!Directory.Exists(dir)&&!File.Exists(dir),"entire synthetic slot must be new");
                var c=new CareerService(new CareerStore(dir));
                Must(c.StartNewCareer(false)&&c.SetEncoderSettings(540,24,1200)&&c.SetMicGain(.63)&&
                    c.SetTestHome("comfort")&&c.SetWallPaint(3)&&c.StartFreeStream(9021),"original shipping operations");
                c.Advance(3);Must(c.FinishStream(),"one original settled episode");
                SaveMarker(dir,c.Profile);
                Console.WriteLine("Old 0.1.3 wrote a completely synthetic primary career with encoder 24.");
            }
            else if(args[0]=="read-high-with-old")
            {
                var c=Open(dir);
                Must(c.Profile.EncoderFps==24&&c.Profile.EncoderHeight==540&&c.Profile.EncoderKbps==1200,"historical Player sees safe legacy 24 fallback");
                Must(c.SetMicGain(.53),"ordinary historical progress is still writable");
                SaveMarker(dir,c.Profile);
                Console.WriteLine("Exact old 0.1.3 reader loaded the new primary, retained all unrelated progress, and wrote a normal setting.");
            }
            else throw new InvalidOperationException("Unknown historical mode");
#else
            Must(CareerProfile.ValidEncoder(540,27,1200)&&CareerProfile.ValidEncoder(540,30,1200),"must be the premium-enabled validator");
            if(args[0]=="upgrade")
            {
                var c=Open(dir);
                Must(c.Profile.EncoderFps==24,"old v6 requested rate remains intact");
                Must(c.SetEncoderSettings(540,27,1200)&&new CareerService(new CareerStore(dir)).Profile.EncoderFps==27&&
                    c.SetEncoderSettings(540,30,1200),"real extension is persistent");
                SaveMarker(dir,c.Profile);
                Console.WriteLine("New source read old primary intact and saved actual 27 then 30.");
            }
            else if(args[0]=="reopen-after-old-write")
            {
                var c=Open(dir);
                Must(c.Profile.EncoderFps==24&&Math.Abs(c.Profile.MicGain-.53)<1e-9,"old write loses only unsupported high-rate choice, not progress");
                Must(c.SetEncoderSettings(540,30,1200)&&new CareerService(new CareerStore(dir)).Profile.EncoderFps==30,"new preference can be selected again");
                Console.WriteLine("New source reloaded the old write unchanged; selecting 30 works again.");
            }
            else throw new InvalidOperationException("Unknown current mode");
#endif
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
