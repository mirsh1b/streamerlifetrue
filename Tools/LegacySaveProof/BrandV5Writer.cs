using System;
using System.IO;
using System.Globalization;
using System.Security.Cryptography;
using StreamerLifeTrue;

// Isolated fixture compiled exclusively against the exact official 0.1.2 tag.
internal static class BrandV5Writer
{
    static void Must(bool value,string step){if(!value)throw new InvalidOperationException(step);}
    static int Main(string[] args)
    {
        if(args.Length!=1||CareerProfile.CurrentVersion!=5||File.Exists(args[0])||Directory.Exists(args[0]))return 2;
        string target=args[0];var service=new CareerService(new CareerStore(target));
        Must(service.StartNewCareer(false)&&service.SetEncoderSettings(540,24,4500)&&service.SetWallPaint(3)&&service.BuyFridgePortion(1),"actual 0.1.2 fixture mutations");
        var p=service.Profile;string hash;
        using(var f=File.OpenRead(Path.Combine(target,"career.json")))using(var sha=SHA256.Create())
            hash=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");
        Must(File.Exists(Path.Combine(target,"career.json.bak")),"old build real backup");
        string n(long v)=>v.ToString(CultureInfo.InvariantCulture);
        File.WriteAllText(Path.Combine(target,"historical-brand.json"),
            "{\"schema\":"+n(p.Version)+",\"id\":\""+p.CareerId+"\",\"revision\":"+n(p.Revision)+",\"balance\":"+n(p.Balance)+",\"pending\":"+n(p.PendingDonations)+",\"paint\":"+n(p.WallPaintIndex)+",\"hash\":\""+hash+"\"}");
        Console.WriteLine("Official 0.1.2 domain only: v"+p.Version+", revision "+p.Revision+", "+p.Balance+" RUB. Synthetic proof only.");
        return 0;
    }
}
