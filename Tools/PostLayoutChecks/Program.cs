using System;
using System.IO;
using StreamerLifeTrue;
class Program
{
    static string temp=Path.Combine(Path.GetTempPath(),"stl-postlayout-audit-"+Guid.NewGuid().ToString("N"));
    static int checks;static void C(string note,bool ok){if(!ok)throw new Exception("FAILED "+note);checks++;Console.WriteLine("PASS "+note);}
    static CareerService New(string slot)=>new CareerService(new CareerStore(Path.Combine(temp,slot)));
    static void Aim(ContourRound r){var d=r.Bots[0].Center-r.Eye;double yaw=Math.Atan2(d.X,d.Z)*180/Math.PI;
        double pitch=Math.Atan2(d.Y,Math.Sqrt(d.X*d.X+d.Z*d.Z))*180/Math.PI;r.Look(yaw-r.Yaw,pitch-r.Pitch);}
    static void Partnership()
    {
        var s=New("optional-studio-deal");
        C("fresh partner",s.StartNewCareer(false)&&!s.RefreshStudioOffer()&&s.Profile.StudioOffer==null);
        C("real local friend",s.AddCreatorFriend("nika"));
        for(int i=0;i<2;i++){
            C("legitimate invitation "+i,s.SendCreatorInvite("nika",true));s.AdvanceWorldTime(12);
            C("accepted co-stream "+i,s.ResolveCreatorInvite("nika")&&s.BeginCreatorSession("nika")&&s.SetFreeStreamGame(true));
            s.Advance(10);var duel=new ContourRound(462,0,_=>0);Aim(duel);var shot=duel.Fire();
            C("recorded actual pulse "+i,shot.Fired&&shot.Hit&&s.RecordFpsShot(shot.Hit,shot.Tagged,shot.Precision));
            duel.Advance(.4,0,0);Aim(duel);shot=duel.Fire();
            C("second actual pulse "+i,shot.Fired&&shot.Hit);s.Advance(.5);s.RecordFpsShot(shot.Hit,shot.Tagged,shot.Precision);
            s.Advance(31);C("settle and complete once "+i,s.FinishStream()&&s.CompleteCreatorInvite("nika")&&!s.CompleteCreatorInvite("nika"));
            if(i==0)s.AdvanceWorldTime(44);
        }
        long cash=s.Profile.Balance;
        C("earned offer",s.RefreshStudioOffer());var offer=s.Profile.StudioOffer;
        C("offer terms",offer!=null&&offer.Stage==StudioDealStage.Offered&&s.Profile.Balance==cash);
        C("second window",s.AcceptStudioOffer(offer.Id,2)&&New("optional-studio-deal").Profile.StudioOffer.Slot==2);
        C("first moved",s.MoveStudioOffer(offer.Id,1)&&New("optional-studio-deal").Profile.StudioOffer.Moved&&New("optional-studio-deal").Profile.StudioOffer.Slot==1);
        C("cannot disclose offline",!s.DiscloseStudioOffer(offer.Id));
        C("start explicit studio",s.StartFreeStream()&&s.ActiveSession!=null&&!s.ActiveSession.UsesFps);
        C("disclose",s.DiscloseStudioOffer(offer.Id)&&s.ActiveSession.DisclosedStudioOfferId==offer.Id&&s.Profile.Balance==cash);
        C("game source",s.SetFreeStreamGame(true));var round=new ContourRound(711,0,_=>0);
        for(int i=0;i<12000&&!round.Done;i++)round.Advance(1.0/60,0,0);
        s.Advance(42);C("completed actual round",round.Done&&s.RecordFpsRound(round.Won)&&s.FinishStream());
        var saved=New("optional-studio-deal");
        C("exact paid base/bonus once",saved.Profile.StudioOffer.Stage==StudioDealStage.Paid&&saved.Profile.Balance==cash+offer.BaseRubles&&saved.Profile.StudioReceipts.Count==1&&saved.Profile.StudioReceipts[0].BonusRubles==0);
    }
    static void Incoming()
    {
        var s=New("real-incoming-creator");C("separate inbox",s.StartNewCareer(false)&&s.AddCreatorFriend("nika"));
        double tomorrow=s.WorldMinutes+1440;int steps=0;
        while(s.WorldMinutes+1e-7<tomorrow&&steps++<2000)s.AdvanceWorldTime(Math.Min(60,(tomorrow-s.WorldMinutes)/.6));
        C("same tomorrow reached",steps<2000);
        C("friend alone no invented request",s.FlushWorldTime()&&s.Profile.GetCreatorInvite("nika")==CreatorInviteStage.None);
        C("actual local acquaintance",s.SendCreatorMessage("nika","Как насчёт игры на неделе?"));
        for(int i=0;i<300&&s.Profile.GetCreatorInvite("nika")!=CreatorInviteStage.IncomingPlay;i++)s.AdvanceWorldTime(30);
        C("earned inbound invitation",s.Profile.GetCreatorInvite("nika")==CreatorInviteStage.IncomingPlay&&s.Profile.CreatorInviteUntil("nika")>s.WorldMinutes&&!s.IsBroadcastLive);
        long ticket=s.Profile.CreatorInviteNumber("nika"),money=s.Profile.Balance;
        C("accept actual invitation",s.ReplyToCreatorInvitation("nika",ticket,true));var p=New("real-incoming-creator").Profile;
        C("acceptance persisted, no forced game",p.GetCreatorInvite("nika")==CreatorInviteStage.AcceptedPlay&&p.CreatorInviteNumber("nika")==ticket&&!p.CreatorSessionStarted("nika")&&!s.IsBroadcastLive&&p.Balance==money);
        C("explicit begin",s.BeginCreatorSession("nika"));
        var round=new ContourRound(unchecked((int)(12527+ticket)+4513),0,s.ArenaLevel,"nika",ticket);
        C("partner identity",round.FriendId=="nika"&&round.FriendInviteNumber==ticket&&round.Teammate!=null);
        for(int i=0;i<12000&&!round.Done;i++)round.Advance(1.0/60,0,0);
        C("actual team receipt",CreatorPracticeReceipt.Record(s,"nika",ticket,round));
        C("completed with no payment",s.Profile.GetCreatorInvite("nika")==CreatorInviteStage.Completed&&s.Profile.LastCreatorTeamResult("nika")?.InviteNumber==ticket&&round.PartnerActions>0&&s.Profile.Balance==money);
    }
    static void Condition()
    {
        var s=New("performer-condition");C("rested",s.StartNewCareer(false)&&string.IsNullOrEmpty(s.HostConditionNotice));
        for(int i=0;i<29;i++)s.AdvanceWorldTime(60);
        C("neglect",s.FlushWorldTime()&&s.HostConditionNotice.Contains("усталость и голод"));
        C("depleted host still free",s.StartFreeStream()&&s.ActiveSession!=null&&s.ActiveSession.PresenterStrain>.95&&!s.ActiveSession.UsesFps);
        var live=s.ActiveSession;string privateNotice=s.HostConditionNotice;bool corner=false;
        for(int i=0;i<1600&&!corner;i++){s.Advance(.5);if(live.ActiveQuestion==null)continue;if(live.HostAnswerWaitSeconds>0){corner=true;break;}s.AnswerQuestion();}
        Console.WriteLine("Actual pure exhausted answer cooldown overlap: "+corner);
        foreach(var msg in live.Chat)if(msg.Text.Contains(privateNotice))throw new Exception("private notice leaked");
        C("food within same session",s.TakeFridgePortion()&&s.EatHeldPortion()&&ReferenceEquals(live,s.ActiveSession));
        C("hunger warning gone",!s.HostConditionNotice.Contains("голод"));
        C("sleep and second meal",s.FinishStream()&&s.SleepHours(8)&&s.TakeFridgePortion()&&s.EatHeldPortion()&&string.IsNullOrEmpty(s.HostConditionNotice));
    }
    static void LifecycleLeave()
    {
        var s=New("real-window-lifecycle");C("fresh lifecycle",s.StartNewCareer(false)&&s.AddCreatorFriend("nika")&&s.StartFreeStream());
        s.Advance(2);C("settle lifecycle",s.FinishStream());string old=s.Profile.CareerId;
        C("replace profile",s.StartNewCareer(true)&&s.Profile.CareerId!=old&&s.Profile.History.Count==0&&!s.Profile.IsCreatorFriend("nika"));
        C("fresh actual start",s.StartFreeStream()&&s.FinishStream());
        var l=New("active-stream-leave");C("fresh live leave",l.StartNewCareer(false)&&l.StartFreeStream());
        var live=l.ActiveSession;C("host desk",live.HostAtDesk&&l.SetHostAtDesk(false));
        double before=live.ElapsedSeconds;long gross=live.GrossDonationsRubles,paid=live.GrossPaidSubscriptionsRubles;int followers=live.NewSubscribers;
        for(int i=0;i<80;i++)l.Advance(.5);
        C("absence no passive receipts",ReferenceEquals(live,l.ActiveSession)&&live.ElapsedSeconds>before&&live.GrossDonationsRubles==gross&&live.GrossPaidSubscriptionsRubles==paid&&live.NewSubscribers==followers);
        C("same show returns",l.SetHostAtDesk(true)&&ReferenceEquals(live,l.ActiveSession)&&live.HostAtDesk);
        C("switch same live to game",l.SetFreeStreamGame(true)&&ReferenceEquals(live,l.ActiveSession));
        C("settle once",l.FinishStream()&&!l.FinishStream()&&New("active-stream-leave").Profile.CompletedStreams==1);
    }
    static int Main(){try{Directory.CreateDirectory(temp);Partnership();Incoming();Condition();LifecycleLeave();Console.WriteLine("PASS "+checks+" exact domain operations from previously unreached desktop fixtures, not native UI");return 0;}finally{Directory.Delete(temp,true);}}
}
