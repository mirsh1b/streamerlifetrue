#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // Defined only in opted-in development test runs; no seeds, wallet controls or object spawning in normal play.
    public sealed partial class StreamerDesktopProbe
    {
        private IEnumerator VerifyMatCheckout()
        {
            long before=service.Profile.Balance;
            yield return Click("Лавка");yield return Click("К коврикам");Page("Mats");
            if(DeskMatCatalog.Get(desktop.ProbeMat).Size!=DeskMatSize.Large)yield return Click("Размер Large");
            if(desktop.ProbeMat!="mat_desk_amber")yield return Click("Товар mat_desk_amber");
            bool loaded=false;
            foreach(var img in desktop.ProbeCanvas.GetComponentsInChildren<RawImage>())
                if(img.name=="Ткань mat_desk_amber" && img.texture!=null)loaded=true;
            Check("physical desk fabric loaded for catalog",loaded);
            yield return Click("Действие с ковриком");Page("MatReview");yield return Click("Отмена коврика");Page("Mats");
            Check("browsing large fabric and cancel leaves wallet alone",service.Profile.Balance==before);
            yield return Click("Действие с ковриком");yield return Click("Оплатить коврик");Page("Mats");
            var product=DeskMatCatalog.Get("mat_desk_amber");
            Check("actual large mat order/receipt at apartment door",service.Profile.Balance==before-product.PriceRubles&&
                service.Profile.PendingDeskMatId==product.Id&&service.Profile.DeskMatPaidRubles(product.Id)==product.PriceRubles&&service.Profile.ActiveDeliveryStatus==OrderStatus.AtDoor);
            Check("pending product cannot charge again",!ButtonNamed("Действие с ковриком").IsInteractable());
            yield return Click("К микрофону");Page("Shop");Check("one box blocks other storefront",!ButtonNamed("Заказ").IsInteractable()&&TextContains("доставку"));
            Check("real world pickup/install actions",service.PickUpDelivery()&&service.InstallDelivery()&&service.Profile.EquippedDeskMatId==product.Id);
            yield return Click("К коврикам");yield return Click("Базовый коврик");Check("restore original fabric is free",service.Profile.EquippedDeskMatId==DeskMatCatalog.StarterId&&service.Profile.Balance==before-product.PriceRubles);
            yield return Click("Действие с ковриком");Check("owned design re-equips free",service.Profile.EquippedDeskMatId==product.Id&&service.Profile.Balance==before-product.PriceRubles);
            yield return Click("Размер Small");Check("unaffordable product blocked",!ButtonNamed("Действие с ковриком").IsInteractable()&&TextContains("не хватает"));
            var loadedCareer=new CareerService(new CareerStore(directory));
            Check("installed chosen mat and paid ledger reload",loadedCareer.Profile.EquippedDeskMatId==product.Id && loadedCareer.Profile.DeskMatPaidRubles(product.Id)==product.PriceRubles);
        }
        private IEnumerator VerifyWideWithdrawal(Transform anchor,Camera cam)
        {
            // Explicit synthetic boundary only in this disposable developer slot; no normal play gift.
            const long initial=1000000000L,pending=3000000000L,gross=2147483648L;
            var store=new CareerStore(Path.Combine(directory,"wide-wallet-transfer"));
            var profile=CareerProfile.New();profile.Balance=initial;profile.PendingDonations=pending;
            profile.TotalCashTransferred=initial-profile.InitialSavingsRubles;
            profile.TotalGrossDonations=profile.TotalCashTransferred+pending;
            Check("valid synthetic numeric boundary",profile.IsValid()&&store.Commit(profile,null,CareerLoadStatus.Missing,true,out _));
            service=new CareerService(store);desktop.Initialize(service,anchor,cam);desktop.SetSeated(true);
            desktop.SetViewMode(ComputerViewMode.Focus);desktop.SetTextScale(1.3f);
            yield return Click("Журнал");
            Check("journal shows exact separate billion-ruble wallet and platform balances",TextContains(StreamRules.Rubles(initial))&&TextContains(StreamRules.Rubles(pending)));
            yield return Click("Перевод средств");Page("TransferReview");
            InputField AmountField(){foreach(var f in desktop.ProbeCanvas.GetComponentsInChildren<InputField>())if(f.name=="Сумма для перевода")return f;throw new System.InvalidOperationException("No wide amount field.");}
            var amount=AmountField();Check("all currently available amount selected",amount.text==pending.ToString(System.Globalization.CultureInfo.InvariantCulture));
            amount.text="149";Check("minimum-ruble rule enforced",!ButtonNamed("Принять перевод").IsInteractable());
            amount.text="3000000001";Check("never overdraw account",!ButtonNamed("Принять перевод").IsInteractable());
            amount.text="9223372036854775808";Check("reject overflow rather than wrap",!ButtonNamed("Принять перевод").IsInteractable());
            amount.text=gross.ToString(System.Globalization.CultureInfo.InvariantCulture);
            long fee=StreamRules.WithdrawalFee(gross),net=gross-fee;
            Check("actual fee and net quote remain exact beyond Int32",ButtonNamed("Принять перевод").IsInteractable()&&TextContains(StreamRules.Rubles(fee))&&TextContains(StreamRules.Rubles(net)));
            long old=service.Profile.Revision;Check("real revision change during visible confirmation",service.SetMicGain(.55)&&service.Profile.Revision!=old);
            yield return Click("Принять перевод");Page("TransferReview");
            Check("stale rendered quote cannot spend or double-spend",service.Profile.Balance==initial&&service.Profile.PendingDonations==pending&&TextContains("Счёт изменился"));
            amount=AmountField();amount.text=gross.ToString(System.Globalization.CultureInfo.InvariantCulture);
            yield return Click("Принять перевод");Page("Journal");
            var reloaded=new CareerService(store);
            Check("real partial withdrawal persists exact wide remainder, fee and cash",reloaded.Profile.Balance==initial+net&&reloaded.Profile.PendingDonations==pending-gross&&reloaded.Profile.TotalTransferFees==fee);
            Check("stale completed button intent replay cannot debit again",!service.WithdrawDonations(gross,old)&&service.Profile.Balance==initial+net);
            yield return Click("Перевод средств");yield return Click("Вся доступная сумма");
            long rest=pending-gross,restFee=StreamRules.WithdrawalFee(rest);
            yield return Click("Принять перевод");Page("Journal");reloaded=new CareerService(store);
            Check("all available remainder persists independently",reloaded.Profile.Balance==initial+net+rest-restFee&&reloaded.Profile.PendingDonations==0&&reloaded.Profile.TotalTransferFees==fee+restFee);
            Check("exact final large wallet is still readable in journal",TextContains(StreamRules.Rubles(reloaded.Profile.Balance)));
        }
        private IEnumerator VerifyEarnedMicrophone(Transform anchor,Camera cam)
        {
            // Different test slot. These deterministic viewer donations are real results of the
            // production sim, never a hand-edited balance or a guaranteed amount in normal play.
            var earned=Path.Combine(directory,"earned-microphone");
            service=new CareerService(new CareerStore(earned));
            Check("new earned-only test career",service.StartNewCareer(false)&&service.MarkSatAtDesk());
            long startingCash=service.Profile.Balance;int micPrice=StreamRules.MicrophonePrice,
                matPrice=DeskMatCatalog.Get("mat_small_ink").PriceRubles;
            long required=StreamRules.MinimumPendingForPrice(startingCash,micPrice+matPrice);
            long recordedPayout=0;int[] seeds={403,7674,10498,15007};
            for(int run=0;run<24&&service.Profile.PendingDonations<required;run++){
                Check("start real seeded broadcast",service.StartStream(unchecked(seeds[run%seeds.Length]+run/seeds.Length*7919))&&service.SetMicGain(.55));
                for(int step=0;step<1500&&service.ActiveSession!=null;step++){
                    service.Advance(.1);if(service.ActiveSession==null)break;
                    if(step%5==0)service.RecordFpsShot(true,step%15==0,step%25==0);
                    if((step+1)%350==0)service.RecordFpsRound(true,0);
                    if(service.ActiveSession.ActiveQuestion!=null)service.AnswerQuestion();
                }
                if(service.ActiveSession!=null)Check("settle genuine completed test broadcast",service.FinishStream());
                var recorded=service.Profile.History[0];recordedPayout+=recorded.PayoutRubles;
                Check("real earned balance reconciles actual broadcast receipts",service.Profile.PendingDonations==recordedPayout&&service.Profile.Balance==startingCash);
            }
            long platformMoney=service.Profile.PendingDonations,expectedCash=startingCash+platformMoney-StreamRules.WithdrawalFee(platformMoney);
            Check("actual hard-core earnings can cover planned equipment",platformMoney>=required&&expectedCash>=micPrice+matPrice&&recordedPayout==platformMoney);
            report.AppendLine("Earned equipment fixture: actually recorded "+platformMoney+" platform ₽; expected wallet after transfer "+expectedCash+" ₽.");
            desktop.Initialize(service,anchor,cam);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            yield return Click("Журнал");yield return Click("Перевод средств");Page("TransferReview");
            yield return Click("Принять перевод");Page("Journal");
            Check("real transfer net reaches wallet",service.Profile.Balance==expectedCash&&service.Profile.PendingDonations==0);
            yield return Click("Лавка");yield return Click("Заказ");Page("OrderReview");yield return Click("Заказ");Page("Shop");
            Check("paid microphone once using actual viewers/withdrawal",service.Profile.Balance==expectedCash-micPrice&&service.Profile.OrderStatus==OrderStatus.AtDoor&&!ButtonNamed("Заказ").IsInteractable());
            yield return Click("К коврикам");Page("Mats");
            Check("sufficient cash but second parcel honestly blocked",service.Profile.Balance>=DeskMatCatalog.Get("mat_small_ink").PriceRubles&&!ButtonNamed("Действие с ковриком").IsInteractable()&&TextContains("предыдущую доставку"));
            Check("microphone delivery accepted on same real rules",service.PickUpDelivery() && service.InstallDelivery());
            yield return Click("Студия");Check("installed mic reflected in sound card",TextContains("Студийный микрофон"));
            yield return Click("Лавка");yield return Click("К коврикам");yield return Click("Действие с ковриком");yield return Click("Оплатить коврик");
            Check("affordable next delivery unlocked after installing prior order",service.Profile.Balance==expectedCash-micPrice-matPrice&&service.Profile.PendingDeskMatId=="mat_small_ink");
            var reloaded=new CareerService(new CareerStore(earned));
            Check("upgraded microphone and exact second receipt persist",reloaded.Profile.Balance==expectedCash-micPrice-matPrice&&reloaded.Profile.OrderStatus==OrderStatus.Installed&&reloaded.Profile.PendingDeskMatId=="mat_small_ink");
        }
    }
}
#endif
