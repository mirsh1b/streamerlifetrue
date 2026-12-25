using System;
using System.IO;
using System.Globalization;
using System.Security.Cryptography;
using StreamerLifeTrue;

// A disposable existing portable v6 profile, compiled exclusively from the
// exact ordinary public 0.1.3 domain. Never accepts an existing directory.
internal static class ExistingV6Writer
{
    const string Source="12a1a1578ba5de275255fbd7fe28c560110abc57";
    static void Must(bool ok,string what){if(!ok)throw new InvalidOperationException(what);}
    static string Hash(string file){using(var f=File.OpenRead(file))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","").ToLowerInvariant();}
    static string N(long n)=>n.ToString(CultureInfo.InvariantCulture);
    static int Main(string[] args)
    {
        if(args.Length!=1||CareerProfile.CurrentVersion!=6||File.Exists(args[0])||Directory.Exists(args[0]))return 2;
        string root=Path.GetFullPath(args[0]),save=Path.Combine(root,"Save");
        PortableCareerPaths.RejectLink(root);PortableCareerPaths.RejectLink(Path.GetDirectoryName(root));
        var service=new CareerService(new CareerStore(save));
        Must(service.StartNewCareer(false)&&service.SetEncoderSettings(540,24,4500)&&service.SetWallPaint(3)&&
             service.BuyFridgePortion(1)&&service.SetTestHome(CareerProfile.ComfortHomeId),"actual 0.1.3 v6 career mutations");
        var p=service.Profile;
        var reopened=new CareerStore(save).Load();
        Must(reopened.Status==CareerLoadStatus.Loaded&&reopened.Profile.CareerId==p.CareerId&&
             reopened.Profile.Version==6&&reopened.Profile.Revision==p.Revision&&reopened.Profile.Balance==p.Balance&&
             reopened.Profile.CurrentHomeId==CareerProfile.ComfortHomeId,"actual v6 identity and career persisted");
        var old=new PortablePresentation{Look=1.1f,Scale=1.2f,Master=0.66f,Room=0.44f,Ui=0.53f,Calm=false,Contrast=false,Screen=0,Pixels=0,Frames=1};
        var current=new PortablePresentation{Look=1.35f,Scale=1.2f,Master=0.42f,Room=0.34f,Ui=0.53f,Calm=true,Contrast=false,Screen=0,Pixels=0,Frames=1};
        Must(old.Write(save)&&current.Write(save),"actual .3 presentation primary+backup");
        var settings=PortablePresentation.Load(save);
        Must(settings!=null&&Math.Abs(settings.Master-0.42f)<0.0001f&&settings.Calm,"actual .3 settings reopen");
        string avatar=Path.Combine(save,"Avatar");Directory.CreateDirectory(avatar);
        File.WriteAllText(Path.Combine(avatar,"synthetic-existing-avatar-sentinel.txt"),
            "STL synthetic .3 existing Avatar folder sentinel; no model or private data.\n");
        string primary=Path.Combine(save,"career.json"),backup=Path.Combine(save,"career.json.bak"),
            pref=Path.Combine(save,"settings.json"),prefBackup=Path.Combine(save,"settings.json.bak");
        Must(File.Exists(backup)&&File.Exists(prefBackup)&&File.Exists(Path.Combine(save,"career.lock"))&&
             Hash(primary)!=Hash(backup)&&Hash(pref)!=Hash(prefBackup),"actual v6 independent backup and lock");
        string backupCheck=Path.Combine(root,"backup-check");Directory.CreateDirectory(backupCheck);
        try {
            File.Copy(backup,Path.Combine(backupCheck,"career.json"),false);
            File.Copy(prefBackup,Path.Combine(backupCheck,"settings.json"),false);
            var older=new CareerStore(backupCheck).Load();var olderSettings=PortablePresentation.Load(backupCheck);
            Must(older.Status==CareerLoadStatus.Loaded&&older.Profile.Version==6&&older.Profile.CareerId==p.CareerId&&older.Profile.Revision<p.Revision&&
                 olderSettings!=null&&Math.Abs(olderSettings.Master-0.66f)<0.0001f,"actual independent older v6 primary/settings backup reopen");
        }finally{Directory.Delete(backupCheck,true);}
        File.WriteAllText(Path.Combine(root,"existing-013.json"),"{\"schemaVersion\":1,\"source\":\""+Source+
             "\",\"schema\":"+N(p.Version)+",\"id\":\""+p.CareerId+"\",\"revision\":"+N(p.Revision)+",\"balance\":"+N(p.Balance)+
             ",\"primarySha256\":\""+Hash(primary)+"\",\"backupSha256\":\""+Hash(backup)+
             "\",\"settingsSha256\":\""+Hash(pref)+"\",\"settingsBackupSha256\":\""+Hash(prefBackup)+"\"}");
        Console.WriteLine("Official game-0.1.3 domain-only synthetic existing v6 profile, real primary/backup/settings; no private data or game execution.");
        return 0;
    }
}
