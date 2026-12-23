#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // Defined only in opted-in development test runs; no seeds, wallet controls or object spawning in normal play.
    public sealed partial class StreamerDesktopProbe
    {
        private void VerifyMatCheckout()
        {
            int before=service.Profile.Balance;
            Click("Лавка");Click("К коврикам");Page("Mats");
            if(DeskMatCatalog.Get(desktop.ProbeMat).Size!=DeskMatSize.Large)Click("Размер Large");
            if(desktop.ProbeMat!="mat_desk_amber")Click("Товар mat_desk_amber");
            bool loaded=false;
            foreach(var img in desktop.ProbeCanvas.GetComponentsInChildren<RawImage>())
                if(img.name=="Ткань mat_desk_amber" && img.texture!=null)loaded=true;
            Check("physical desk fabric loaded for catalog",loaded);
            Click("Действие с ковриком");Page("MatReview");Click("Отмена коврика");Page("Mats");
            Check("browsing large fabric and cancel leaves wallet alone",service.Profile.Balance==before);
            Click("Действие с ковриком");Click("Оплатить коврик");Page("Mats");
            var product=DeskMatCatalog.Get("mat_desk_amber");
            Check("actual large mat order/receipt at apartment door",service.Profile.Balance==before-product.PriceRubles&&
                service.Profile.PendingDeskMatId==product.Id&&service.Profile.DeskMatPaidRubles(product.Id)==product.PriceRubles&&service.Profile.ActiveDeliveryStatus==OrderStatus.AtDoor);
            Check("pending product cannot charge again",!ButtonNamed("Действие с ковриком").IsInteractable());
            Click("К микрофону");Page("Shop");Check("one box blocks other storefront",!ButtonNamed("Заказ").IsInteractable()&&TextContains("доставку"));
            Check("real world pickup/install actions",service.PickUpDelivery()&&service.InstallDelivery()&&service.Profile.EquippedDeskMatId==product.Id);
            Click("К коврикам");Click("Базовый коврик");Check("restore original fabric is free",service.Profile.EquippedDeskMatId==DeskMatCatalog.StarterId&&service.Profile.Balance==before-product.PriceRubles);
            Click("Действие с ковриком");Check("owned design re-equips free",service.Profile.EquippedDeskMatId==product.Id&&service.Profile.Balance==before-product.PriceRubles);
            Click("Размер Small");Check("unaffordable product blocked",!ButtonNamed("Действие с ковриком").IsInteractable()&&TextContains("не хватает"));
            var loadedCareer=new CareerService(new CareerStore(directory));
            Check("installed chosen mat and paid ledger reload",loadedCareer.Profile.EquippedDeskMatId==product.Id && loadedCareer.Profile.DeskMatPaidRubles(product.Id)==product.PriceRubles);
        }
        private void VerifyEarnedMicrophone(Transform anchor,Camera cam)
        {
            // Different test slot. These deterministic viewer donations are real results of the
            // production sim, never a hand-edited balance or a guaranteed amount in normal play.
            var earned=Path.Combine(directory,"earned-microphone");
            service=new CareerService(new CareerStore(earned));
            Check("new earned-only test career",service.StartNewCareer(false)&&service.MarkSatAtDesk());
            foreach(int seed in new[]{403,7674,10498,15007}){
                Check("start real seeded broadcast",service.StartStream(seed)&&service.SetMicGain(.55));
                for(int step=0;step<1500&&service.ActiveSession!=null;step++){
                    service.Advance(.1);if(service.ActiveSession==null)break;
                    if(step%5==0)service.RecordFpsShot(true,step%15==0,step%25==0);
                    if((step+1)%350==0)service.RecordFpsRound(true,0);
                    if(service.ActiveSession.ActiveQuestion!=null)service.AnswerQuestion();
                }
            }
            Check("real voluntary donations available, not spending cash yet",service.Profile.PendingDonations==598&&service.Profile.Balance==1850);
            desktop.Initialize(service,anchor,cam);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            Click("Журнал");Click("Перевод средств");Page("TransferReview");
            Click("Принять перевод");Page("Journal");
            Check("real transfer net reaches wallet",service.Profile.Balance==2417&&service.Profile.PendingDonations==0);
            Click("Лавка");Click("Заказ");Page("OrderReview");Click("Заказ");Page("Shop");
            Check("paid microphone once using actual viewers/withdrawal",service.Profile.Balance==418&&service.Profile.OrderStatus==OrderStatus.AtDoor&&!ButtonNamed("Заказ").IsInteractable());
            Click("К коврикам");Page("Mats");
            Check("sufficient cash but second parcel honestly blocked",service.Profile.Balance>=DeskMatCatalog.Get("mat_small_ink").PriceRubles&&!ButtonNamed("Действие с ковриком").IsInteractable()&&TextContains("предыдущую доставку"));
            Check("microphone delivery accepted on same real rules",service.PickUpDelivery() && service.InstallDelivery());
            Click("Студия");Check("installed mic reflected in sound card",TextContains("Студийный микрофон"));
            Click("Лавка");Click("К коврикам");Click("Действие с ковриком");Click("Оплатить коврик");
            Check("affordable next delivery unlocked after installing prior order",service.Profile.Balance==19&&service.Profile.PendingDeskMatId=="mat_small_ink");
            var reloaded=new CareerService(new CareerStore(earned));
            Check("upgraded microphone, second receipt and nineteen rubles persist",reloaded.Profile.Balance==19&&reloaded.Profile.OrderStatus==OrderStatus.Installed&&reloaded.Profile.PendingDeskMatId=="mat_small_ink");
        }
    }
}
#endif
