using System;
using System.IO;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    private static void GameQualityChecks()
    {
        string temporary=Path.Combine(Path.GetTempPath(),"streamer-game-quality-"+Guid.NewGuid().ToString("N"));
        try
        {
            var store=new CareerStore(temporary);var service=FundedEquipmentFixture(store);
            Check(service.Profile.GameQualityHeight==0&&!File.ReadAllText(store.SavePath).Contains("GameQualityHeight"),
                "legacy-compatible absent v6 preference stays Auto and no migration field write");
            long initial=service.Profile.Balance;long rev=service.Profile.Revision;
            foreach(int invalid in new[]{-1,1,360,540,720,810,900,1080,int.MaxValue})
                Check(!service.SetGameQualityHeight(invalid)&&service.Profile.Balance==initial&&service.Profile.Revision==rev,
                    "new starter rejects unsupported or uninstalled quality "+invalid);
            Check(service.SetGameQualityHeight(432)&&service.Profile.Revision==rev+1&&service.Profile.Balance==initial,
                "starter supported setting commits once without debit");
            rev=service.Profile.Revision;
            Check(service.SetGameQualityHeight(432)&&service.Profile.Revision==rev,"same preset is an honest no-op");
            foreach(string sku in new[]{"pc_creator","pc_performance","pc_studio_ultra","pc_flagship"})
            {
                var target=EquipmentCatalog.Get(sku);int height=target.GameRenderHeight;
                string previous=service.Profile.EquippedEquipmentId(EquipmentCategory.PC);
                long cash=service.Profile.Balance;
                int oldHeight=service.Profile.GameQualityHeight;
                Check(!service.SetGameQualityHeight(height)&&service.PurchaseEquipment(sku)&&service.Profile.Balance==cash-target.PriceRubles,
                    sku+" exact purchase but no premature quality unlock");
                Check(service.Profile.EquippedEquipmentId(EquipmentCategory.PC)==previous&&service.Profile.GameQualityHeight==oldHeight&&
                    !service.SetGameQualityHeight(height)&&service.PickUpDelivery(),sku+" paid parcel still cannot use new resolution");
                service=new CareerService(store);
                Check(service.Profile.EquippedEquipmentId(EquipmentCategory.PC)==previous&&!service.SetGameQualityHeight(height)&&service.InstallDelivery(),
                    sku+" carried migrated profile requires actual install");
                Check(service.Profile.EquippedEquipmentId(EquipmentCategory.PC)==sku&&service.Profile.Balance==cash-target.PriceRubles&&
                    service.Profile.GameQualityHeight==oldHeight&&service.SetGameQualityHeight(height),
                    sku+" installed hardware unlocks exactly its cap while preserving valid old selection");
                long changed=service.Profile.Revision;service=new CareerService(store);
                Check(service.Profile.GameQualityHeight==height&&service.Profile.Revision==changed&&
                    service.Profile.Balance==cash-target.PriceRubles&&service.SetGameQualityHeight(height)&&service.Profile.Revision==changed,
                    sku+" persistent exact quality without extra cost or revision on repeat");
            }
            long after=service.Profile.Balance;long downgradeRev=service.Profile.Revision;
            Check(service.EquipEquipment(EquipmentCatalog.StarterPc)&&service.Profile.GameQualityHeight==0&&service.Profile.Balance==after&&service.Profile.Revision==downgradeRev+1,
                "downgrade resets incompatible selected height in the same equip transaction");
            service=new CareerService(store);
            Check(service.Profile.GameQualityHeight==0&&!File.ReadAllText(store.SavePath).Contains("GameQualityHeight")&&
                !service.SetGameQualityHeight(900),"Auto survives reload and old v6 representation; expensive owned PC does not grant cap when unequipped");
            var bad=service.Profile.Copy();bad.GameQualityHeight=900;Check(!bad.IsValid(),"tampered quality above installed cap is invalid");
            bad=service.Profile.Copy();bad.GameQualityHeight=576;Check(!bad.IsValid(),"tampered unknown resolution cannot load as a legal setting");
            Check(service.StartFreeStream(404),"free broadcast starts normally before quality change");
            var session=service.ActiveSession;long led=service.Profile.Balance;
            Check(service.SetGameQualityHeight(432)&&ReferenceEquals(session,service.ActiveSession)&&service.Profile.Balance==led,
                "live quality setting commits with same session and no payment");
            Check(service.FinishStream()&&new CareerService(store).Profile.GameQualityHeight==432,"ordinary stream finish preserves selected quality");
        }
        finally {if(Directory.Exists(temporary))Directory.Delete(temporary,true);}
    }
}
