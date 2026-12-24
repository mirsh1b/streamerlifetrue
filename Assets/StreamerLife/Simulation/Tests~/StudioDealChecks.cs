using System;
using System.IO;
using System.Linq;
using StreamerLifeTrue;
internal static partial class SimulationSmoke
{
    static CareerService DealCopy(CareerStore from)
    {
        string dir=Path.Combine(Path.GetTempPath(),"streamer-contract-fixture-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        var store=new CareerStore(dir);File.Copy(from.SavePath,store.SavePath);return new CareerService(store);
    }
    static void StudioDealChecks()
    {
        string dir=Path.Combine(Path.GetTempPath(),"streamer-contracts-"+Guid.NewGuid().ToString("N"));var store=new CareerStore(dir);var c=new CareerService(store);
        Check(c.StartNewCareer(false)&&!c.RefreshStudioOffer()&&!c.DiscloseStudioOffer(1)&&c.Profile.StudioOffer==null&&c.Profile.DirectIncomeRubles==0,"new career has no synthetic offer, debt or advertisement");
        Check(c.AddCreatorFriend("nika"),"real local contact for first collaboration");
        for(int run=0;run<2;run++)
        {
            Check(c.SendCreatorInvite("nika",true),"send actual collab request");c.AdvanceWorldTime(12);
            Check(c.ResolveCreatorInvite("nika")&&c.BeginCreatorSession("nika")&&c.SetFreeStreamGame(true),"NPC accepts, opens independent joint stream");
            if(run==0)
            {
                var unrelated=DealCopy(store);Check(unrelated.StartFreeStream(114)&&unrelated.SetFreeStreamGame(true),"separate show after process restart");
                unrelated.Advance(15);unrelated.RecordFpsShot(true,true);unrelated.Advance(30);
                Check(unrelated.FinishStream()&&!unrelated.CompleteCreatorInvite("nika")&&unrelated.Profile.SuccessfulCreatorCollaborations==0,"same ordinal after lost live session is not evidence that the NPC rejoined");
            }
            c.Advance(10);c.RecordFpsShot(true,true);c.Advance(31);Check(c.FinishStream()&&c.CompleteCreatorInvite("nika")&&!c.CompleteCreatorInvite("nika"),"one actual settled co-stream with gameplay");
            if(run==0){Check(c.Profile.SuccessfulCreatorCollaborations==1&&!c.RefreshStudioOffer(),"one meeting does not mint a deal");c.AdvanceWorldTime(44);}
        }
        Check(c.Profile.SuccessfulCreatorCollaborations==2&&c.RefreshStudioOffer(),"second valid co-stream unlocks optional partner");
        long id=c.Profile.StudioOffer.Id;int initial=c.Profile.Balance;var offer=c.Profile.StudioOffer;
        Check(offer.Stage==StudioDealStage.Offered&&offer.BaseRubles==1800&&offer.BonusRubles==400&&offer.FirstWindow<=c.WorldMinutes&&offer.SecondWindow>c.WorldMinutes&&c.Profile.Balance==initial&&!c.RefreshStudioOffer(),"frozen terms, distinct usable windows, no payment for viewing");
        var no=DealCopy(store);Check(no.DeclineStudioOffer(id)&&no.DeclineStudioOffer(id)&&!no.AcceptStudioOffer(id,1)&&no.Profile.Balance==initial&&no.StartFreeStream(989)&&no.FinishStream(),"decline preserves normal free career");
        var late=DealCopy(store);Check(late.AcceptStudioOffer(id,2)&&!late.AcceptStudioOffer(id,1)&&late.MoveStudioOffer(id,1)&&!late.MoveStudioOffer(id,2)&&late.Profile.StudioOffer.Moved,"schedule once, one deliberate revision only");
        for(int i=0;i<10;i++)late.AdvanceWorldTime(60);
        Check(late.RefreshStudioOffer()&&late.Profile.StudioOffer.Stage==StudioDealStage.Missed&&late.Profile.Balance==initial,"time passes only on game clock, expired agreement no penalty");
        var oldRound=DealCopy(store);Check(oldRound.AcceptStudioOffer(id,1)&&oldRound.StartFreeStream(222)&&oldRound.SetFreeStreamGame(true),"optional agreement isn't a stream start");
        oldRound.Advance(45);Check(oldRound.RecordFpsShot(true,true)&&oldRound.RecordFpsRound(true)&&oldRound.DiscloseStudioOffer(id)&&oldRound.FinishStream(),"pre-disclosure round does not meet agreement");
        Check(oldRound.Profile.StudioOffer.Stage==StudioDealStage.Missed&&oldRound.Profile.Balance==initial&&oldRound.Profile.StudioReceipts.Count==0,"signed promise without actual public content pays nothing");
        Check(c.AcceptStudioOffer(id,1)&&c.StartFreeStream(424)&&c.SetFreeStreamGame(true)&&c.DiscloseStudioOffer(id)&&c.DiscloseStudioOffer(id),"visible disclosure is idempotent");
        Check(c.ActiveSession.Chat.Count(x=>x.Text.StartsWith("Реклама."))==1&&c.ActiveSession.DiaryEvents.Any(e=>e.Kind==BroadcastEventKind.StudioPartnerDisclosed&&e.ReferenceId==id),"one audience disclosure and attributable diary item");
        // Put the on-disk 'disclosed' state in a new instance. An equally numbered new broadcast is not the old recording.
        var recovered=DealCopy(store);Check(recovered.StartFreeStream(120)&&recovered.SetFreeStreamGame(true),"reload interrupted live show");
        recovered.Advance(45);recovered.RecordFpsShot(true,true);recovered.RecordFpsRound(true);Check(recovered.FinishStream()&&recovered.Profile.StudioOffer.Stage==StudioDealStage.Scheduled&&recovered.Profile.Balance==initial,"no receipt if the recovered broadcast never actually carried the label");
        var baseOnly=DealCopy(store);Check(baseOnly.StartFreeStream(332)&&baseOnly.SetFreeStreamGame(true)&&baseOnly.DiscloseStudioOffer(id),"explicitly announce again after restart");
        baseOnly.Advance(42);Check(baseOnly.RecordFpsRound(false)&&baseOnly.FinishStream()&&baseOnly.Profile.Balance==initial+1800&&baseOnly.Profile.StudioOffer.PaidBonusRubles==0,"actual round pays fixed amount even after loss and without optional bonus");
        for(int i=0;i<350;i+=2){c.Advance(2);if(c.ActiveSession.ActiveQuestion!=null)c.ActiveSession.AnswerQuestion();if(i==30)c.RecordFpsShot(true,true);if(i==70)c.RecordFpsRound(true);}
        long before=c.Profile.TotalCashTransferred;int priorPending=c.Profile.PendingDonations;var real=c.ActiveSession;
        var cap=c.Profile.Copy();int delta=StreamRules.WealthLimit-cap.Balance;cap.TotalGrossDonations+=delta;cap.TotalCashTransferred+=delta;cap.Balance+=delta;
        Check(cap.IsValid(),"explicit historical ledger fixture at maximum wallet; not default game money");
        var frozen=real.Freeze();Check(cap.ApplyFinished(real,frozen)&&cap.SettleStudioOffer(real,frozen)&&cap.IsValid()&&
            cap.DeferredDirectRubles==2200&&cap.Balance==StreamRules.WealthLimit&&cap.StudioReceipts[0].Deferred&&!cap.RedeemStudio(),"full wallet retains payment separately without blocking broadcast settlement");
        Check(cap.BuyFood()&&cap.RedeemStudio()&&cap.DeferredDirectRubles==2200-CareerProfile.FridgePortionPriceRubles&&cap.IsValid(),"only newly available wallet room is claimed; no duplicate income");
        using(var held=new FileStream(Path.Combine(dir,"career.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None))
        {Check(!c.FinishStream()&&c.Profile.DirectIncomeRubles==0&&c.Profile.Balance==initial&&c.Profile.StudioReceipts.Count==0,"failed atomic commit leaves both wallet and contract unpaid");}
        Check(real.ChannelAnswerCount>=2&&real.FpsRounds>=1&&c.FinishStream()&&!c.FinishStream(),"real post-disclosure game and community segment");
        c=new CareerService(store);var receipt=c.Profile.StudioReceipts.Single();
        Check(c.Profile.DirectIncomeRubles==2200&&c.Profile.Balance==initial+2200&&c.Profile.TotalCashTransferred==before&&receipt.BaseRubles==1800&&receipt.BonusRubles==400&&receipt.WalletAfter==c.Profile.Balance,"one direct receipt, never charged a platform fee or double-paid after load");
        Check(c.Profile.PendingDonations==priorPending+c.Profile.History[0].PayoutRubles&&c.Profile.StudioOffer.Stage==StudioDealStage.Paid&&!c.CollectDeferredStudioPayment()&&c.Profile.IsValid(),"platform proceeds and direct proceeds reconcile separately");
    }
}
