using System;
using System.IO;
using System.Linq;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    private static void HostAwayChecks()
    {
        var st=new CareerStore(Path.Combine(Path.GetTempPath(),"streamer-away-"+Guid.NewGuid().ToString("N")));
        var p=CareerProfile.New();p.AnonymousFollowers=5000000;p.LifetimeFollows=5000000;p.Reputation=85;
        Check(p.IsValid()&&st.Commit(p,null,CareerLoadStatus.Missing,true,out _),"isolated mature channel, never a fresh career perk");
        var c=new CareerService(st);Check(!c.SetHostAtDesk(false)&&c.StartFreeStream(601)&&c.SetMicGain(.55)&&c.SetFreeStreamGame(true),"host presence only affects actual live session");
        var live=c.ActiveSession;int id=live.Id;
        for(int sec=0;sec<160;sec++)
        {
            c.AdvanceWorldTime(1);c.Advance(1);
            if(sec%4==0)c.RecordFpsShot(true,true);
            if(sec%40==0&&sec>0)c.RecordFpsRound(true);
            if(live.ActiveQuestion!=null)c.AnswerQuestion();
        }
        int gross=live.GrossDonationsRubles,paid=live.GrossPaidSubscriptionsRubles,follow=live.NewSubscribers,answers=live.ChannelAnswerCount,kills=live.FpsKills,rounds=live.FpsRounds;
        long recommended=live.RecommendedVisits;double elapsed=live.ElapsedSeconds,world=c.WorldMinutes;int viewers=live.Viewers;
        Check(gross>0&&paid>0&&follow>0&&viewers>10000,"actual prior work already earned money, paid passes and fans");
        Check(c.SetHostAtDesk(false)&&c.SetHostAtDesk(false)&&!live.HostAtDesk&&c.ActiveSession==live&&live.Id==id&&live.ElapsedSeconds==elapsed&&c.WorldMinutes==world,
            "seat transition is idempotent and never increments active/world clock or replaces live identity");
        Check(!c.SetFreeStreamGame(false)&&!c.SendChannelMessage("не у компьютера")&&!c.AnswerQuestion()&&!c.RecordFpsShot(true,true)&&!c.RecordFpsRound(true)&&!c.SleepHours(8),
            "walking cannot submit stale keyboard actions, swap source or sleep in a live show");
        bool sawAway=false;
        for(int sec=0;sec<90;sec++)
        {
            c.AdvanceWorldTime(1);c.Advance(1);
            sawAway|=live.Chat.Any(m=>m.ViewerId>=0&&(m.Text.Contains("отошёл")||m.Text.Contains("перерыв")||m.Text.Contains("пока ведущий вернётся")));
            if(sec==8)Check(c.TakeFridgePortion()&&c.EatHeldPortion()&&c.Profile.FoodEaten==1&&c.IsBroadcastLive,"physical food operation during same live show, not sleep");
        }
        Check(c.ActiveSession==live&&live.Id==id&&Math.Abs(live.ElapsedSeconds-elapsed-90)<1e-6&&Math.Abs(c.WorldMinutes-world-90*.6)<1e-6,
            "one shared active/world clock continues through actual absence and food; no extra time on return");
        Check(live.Viewers<viewers&&sawAway&&live.GrossDonationsRubles==gross&&live.GrossPaidSubscriptionsRubles==paid&&live.NewSubscribers==follow&&live.RecommendedVisits==recommended&&
            live.ChannelAnswerCount==answers&&live.FpsKills==kills&&live.FpsRounds==rounds,"present viewers can react/leave; no new money/follows/rounds from walking or old active grace");
        Check(c.SetHostAtDesk(true)&&c.ActiveSession==live&&live.HostAtDesk&&live.Id==id,"return to same session/source");
        for(int sec=0;sec<35;sec++){c.AdvanceWorldTime(1);c.Advance(1);}
        Check(live.GrossDonationsRubles==gross&&live.GrossPaidSubscriptionsRubles==paid&&live.NewSubscribers==follow,"re-entering chair alone is not reward-producing interaction");
        for(int sec=0;sec<180;sec++)
        {c.AdvanceWorldTime(1);c.Advance(1);if(sec%4==0)c.RecordFpsShot(true,true);if(sec%40==0&&sec>0)c.RecordFpsRound(true);if(live.ActiveQuestion!=null)c.AnswerQuestion();}
        Check(live.FpsKills>kills&&live.GrossDonationsRubles>gross&&live.GrossPaidSubscriptionsRubles>paid&&live.NewSubscribers>follow,"new actual actions after returning can produce the same ordinary audience reaction again");
        var result=live.Freeze();Check(c.FinishStream()&&!c.FinishStream()&&c.Profile.CompletedStreams==1&&c.Profile.PendingDonations==result.PayoutRubles,
            "one correct settlement includes the whole shared episode and all genuinely earned amounts");
        c=new CareerService(st);Check(c.Profile.History[0].ElapsedSeconds==result.ElapsedSeconds&&c.Profile.FoodEaten==1&&c.Profile.HasSatAtDesk==p.HasSatAtDesk,"session duration and one actual eaten portion survive independent reload");
        Console.WriteLine("Host left during mature stream: same ID, 90 seconds advanced once, zero new revenue/fans while away, food allowed, sleep blocked, return actions resume normally.");
    }
}
