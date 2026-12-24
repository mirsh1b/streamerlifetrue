#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using UnityEngine;
namespace StreamerLifeTrue
{
    public sealed partial class StreamerDesktopProbe
    {
        IEnumerator VerifyEquipmentMerchant(Transform anchor,Camera cam)
        {
            // Synthetic accounting is limited to the developer probe's disposable directory.
            // The merchant actions under test are the actual UI and saved career transaction.
            var store=new CareerStore(Path.Combine(directory,"equipment-merchant"));var p=CareerProfile.New();
            const int gross=54000;int platformFee=StreamRules.PlatformFee(gross),remaining=gross-platformFee;
            p.TotalGrossDonations=gross;p.TotalPlatformFees=platformFee;p.TotalTransferFees=StreamRules.WithdrawalFee(remaining);
            p.TotalCashTransferred=remaining-p.TotalTransferFees;p.Balance=p.InitialSavingsRubles+(int)p.TotalCashTransferred;
            Check("isolated fixture has balanced account",store.Commit(p,null,CareerLoadStatus.Missing,true,out _));
            service=new CareerService(store);desktop.Initialize(service,anchor,cam);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            int initial=service.Profile.Balance;yield return Click("Лавка");yield return Click("Витрина электроники");Page("Equipment");
            yield return Click("Категория техники Monitor");yield return Click("Устройство "+EquipmentCatalog.SecondMonitor);Check("preview does not debit funds",service.Profile.Balance==initial);
            yield return Click("Действие с устройством");Page("EquipmentReview");yield return Click("Отмена устройства");Page("Equipment");
            Check("cancelled preview is free",service.Profile.Balance==initial&&!service.Profile.IsEquipmentOwned(EquipmentCatalog.SecondMonitor));
            yield return Click("Действие с устройством");yield return Click("Оплатить устройство");Page("Equipment");
            int price=EquipmentCatalog.Get(EquipmentCatalog.SecondMonitor).PriceRubles;
            Check("paid monitor is not prematurely installed",service.Profile.Balance==initial-price&&service.Profile.EquippedEquipmentId(EquipmentCategory.Monitor)==EquipmentCatalog.NoMonitor);
            Check("purchased monitor becomes available on real delivery and installation",service.PickUpDelivery()&&service.InstallDelivery()
                &&new CareerService(store).Profile.EquippedEquipmentId(EquipmentCategory.Monitor)==EquipmentCatalog.SecondMonitor);
            yield return Click("Категория техники Camera");yield return Click("Устройство camera_hd");yield return Click("Действие с устройством");yield return Click("Оплатить устройство");
            Check("bought camera also needs installation",!service.Profile.CameraFeed.Available&&service.PickUpDelivery()&&service.InstallDelivery()&&service.Profile.CameraFeed.Available);
        }
    }
}
#endif
