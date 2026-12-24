using System;
using System.IO;
using System.Linq;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    static void FreeBroadcastChecks()
    {
        string dir=Path.Combine(Path.GetTempPath(),"streamer-live-"+Guid.NewGuid().ToString("N"));
        var store=new CareerStore(dir);var c=new CareerService(store);
        Check(!c.StartFreeStream()&&c.StartNewCareer(false),"free studio requires a career");
        Check(c.SetBroadcastDraft("На потом","sound_workshop","clean_audio")&&!c.StartFreeStream(title:"  ")&&c.StartFreeStream(421,"Вечер без плана"),"explicit free studio starts without modifying a scheduled format");
        var s=c.ActiveSession;
        Check(s.IsFreeBroadcast&&!s.UsesFps&&!s.UsesFormatActivity&&!s.UsesEntertainment&&s.Viewers==0&&s.Draft.FormatId=="free_studio","quiet empty studio with no minigame at start");
        c.Advance(180);
        Check(c.IsBroadcastLive&&s.ElapsedSeconds==180&&s.PeakViewers>0&&s.Chat.Count>0&&s.Parcels.Count==0&&s.Misses==0,"gradual arrivals, real chat, no forced game or automatic 150s finish");
        Check(s.GrossDonationsRubles==0&&s.NewSubscribers==0&&!c.RecordFpsShot(true,true)&&!c.RecordFpsRound(true),"idle conversation does not mint money or followers or fake kills");
        Check(c.SetFreeStreamGame(true)&&ReferenceEquals(s,c.ActiveSession)&&s.UsesFps&&c.RecordFpsShot(true,true),"explicitly selects game and accepts the actual event in the same live session");
        Check(!c.RecordFpsRound(true),"time spent chatting does not fulfill a round timer");
        Check(c.SetFreeStreamGame(false)&&!c.RecordFpsShot(true,true)&&s.FpsKills==1&&s.Score==0&&s.FpsRounds==0,"return to conversation preserves genuine game totals, blocks fabricated post-game events");
        c.Advance(2);
        Check(c.FinishStream()&&!c.FinishStream()&&c.Profile.CompletedStreams==1,"one settlement for one broadcast irrespective of source switches; "+c.LastError);
        var reloaded=new CareerService(store);
        var last=reloaded.Profile.History.First();
        Check(reloaded.HasSave&&last.IsFreeBroadcast&&last.Recap.Title=="Вечер без плана"&&last.Recap.FormatId=="free_studio"&&last.ElapsedSeconds==182&&last.FpsKills==1&&last.Misses==0&&last.CorrectSorts==0,"long free broadcast round trips through real save and diary");
        Check(reloaded.Profile.BroadcastDraft.Title=="На потом"&&reloaded.StartStream()&&reloaded.ActiveSession.UsesFormatActivity&&!reloaded.SetFreeStreamGame(true),"legacy planned format and draft unaffected");
    }
}
