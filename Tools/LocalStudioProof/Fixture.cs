using System;
using System.IO;
using StreamerLifeTrue;

// Creates only a fresh, isolated calibration career beside an authored test mannequin.
internal static class Fixture
{
    static void Must(bool ok,string step){if(!ok)throw new InvalidOperationException(step);}
    static int Main(string[] args)
    {
        if(args.Length!=1)return 2;
        var root=Path.GetFullPath(args[0]);
        var leaf=Path.GetFileName(root);const string prefix="stl-neutral-load-";
        Must(leaf.StartsWith(prefix,StringComparison.Ordinal)&&Guid.TryParseExact(leaf.Substring(prefix.Length),"N",out _),"isolated fixture name required");
        PortableCareerPaths.RejectLink(root);
        var token=Path.Combine(root,"neutral-fixture.txt");
        PortableCareerPaths.RejectLink(token);
        Must(File.Exists(token)&&new FileInfo(token).Length<=40&&File.ReadAllText(token)=="STL_SYNTHETIC_NEUTRAL_ONLY_V1\n","isolated test marker required");
        string save=Path.Combine(root,"Save"),dir=Path.Combine(save,"Avatar"),file=Path.Combine(dir,"Presenter.studioactor");
        PortableCareerPaths.RejectLink(save);PortableCareerPaths.RejectLink(dir);PortableCareerPaths.RejectLink(file);
        Must(Directory.Exists(dir)&&File.Exists(file)&&Directory.GetFileSystemEntries(save).Length==1&&Directory.GetFileSystemEntries(dir).Length==1,
            "only a newly authored mannequin may occupy this Save");
        var data=StudioActorData.Parse(File.ReadAllBytes(file));
        Must(data.Bones.Length==20&&data.Parts.Length==1&&data.Parts[0].AlphaMode==StudioActorData.SurfaceAlpha.Mask&&
            data.Parts[0].DoubleSided&&data.Parts[0].Alpha?.Length==64,"exact anonymous fixture STAC4 packet required");
        var store=new CareerStore(save);var p=CareerProfile.New();
        const int gross=54000;long net=gross-StreamRules.PlatformFee(gross);
        p.TotalGrossDonations=gross;p.TotalPlatformFees=gross-net;p.TotalTransferFees=StreamRules.WithdrawalFee(net);
        p.TotalCashTransferred=net-p.TotalTransferFees;p.Balance=p.InitialSavingsRubles+p.TotalCashTransferred;
        Must(store.Commit(p,null,CareerLoadStatus.Missing,true,out _),"new synthetic balanced fixture only");
        var c=new CareerService(store);
        Must(c.PurchaseEquipment("camera_hd")&&c.PickUpDelivery()&&c.InstallDelivery(),"equip real paid camera");
        Must(c.Profile.EquippedEquipmentId(EquipmentCategory.Camera)=="camera_hd","camera remains installed on ordinary game startup");
        Console.WriteLine("Prepared synthetic neutral camera fixture; no private file, no visual or Unity claim.");
        return 0;
    }
}
