using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    private static void BroadcastDiaryChecks()
    {
        string path=Path.Combine(Path.GetTempPath(),"streamer-diary-"+Guid.NewGuid().ToString("N"));
        var store=new CareerStore(path);var career=new CareerService(store);
        Check(career.StartNewCareer(false)&&career.Profile.BroadcastDraft.GoalId=="none"&&
            career.Profile.History.Count==0&&career.Profile.BroadcastWeeks.Count==0&&career.Profile.ViewerHistoryComplete,
            "new sandbox career has optional draft and genuinely empty journal");
        long rev=career.Profile.Revision;long cash=career.Profile.Balance;
        Check(!career.SetBroadcastDraft("", "contour","none")&&
            !career.SetBroadcastDraft(new string('a',73),"contour","none")&&
            !career.SetBroadcastDraft("bad\nname","contour","none")&&
            !career.SetBroadcastDraft("name","unavailable","none")&&
            !career.SetBroadcastDraft("name","contour","nonexistent")&&career.Profile.Revision==rev,
            "invalid draft rejects without saved mutation");
        Check(career.SetBroadcastDraft("   Тихий вечер   ","contour","win_round"),"optional player-chosen title + plan saved");
        var reload=new CareerService(store);
        Check(reload.Profile.BroadcastDraft.Title=="Тихий вечер"&&reload.Profile.BroadcastDraft.GoalId=="win_round"&&
            reload.Profile.Balance==cash,"draft survives reload without economy change");
        Check(reload.StartStream(403),"start from actual saved draft");
        var first=reload.ActiveSession;
        Check(first.Draft.Title=="Тихий вечер"&&first.Draft.GoalId=="win_round"&&
            !reload.SetBroadcastDraft("другой эфир","contour","none"),
            "draft snapshot cannot be edited mid stream");
        Check(reload.SetMicGain(.55),"set actual normal sound");
        Check(reload.RecordFpsShot(true,true),"actual first tag");
        Check(!reload.RecordFpsShot(true,true),"double click not a second event");
        reload.Advance(35);
        Check(reload.RecordFpsRound(true,0)&&!reload.RecordFpsRound(true,0),"actual round and duplicate rejection");
        reload.Advance(26);
        Check(reload.SetMicGain(.95),"record actual clipping transition");
        var question=reload.ActiveSession.ActiveQuestion;
        if(question!=null) Check(reload.AnswerQuestion(),"real viewer question answered");
        int distinct=first.SeenIds.Count();
        Check(reload.FinishStream(),"settled recap after accepted gameplay");
        var result=reload.Profile.History[0];var recap=result.Recap;
        Check(recap!=null&&recap.Title=="Тихий вечер"&&recap.GoalAchieved&&
            recap.DistinctViewers==distinct&&recap.NewViewers==distinct&&recap.ReturningViewers==0,
            "immutable metadata, genuine first-career distinct viewers");
        Check(recap.Events[0].Kind==BroadcastEventKind.Started&&recap.Events.Last().Kind==BroadcastEventKind.Ended&&
            recap.Events.Any(e=>e.Kind==BroadcastEventKind.FirstTag)&&
            recap.Events.Any(e=>e.Kind==BroadcastEventKind.RoundWon)&&
            recap.Events.Any(e=>e.Kind==BroadcastEventKind.CleanMinute)&&
            recap.Events.Any(e=>e.Kind==BroadcastEventKind.ClippingStarted)&&
            recap.Events.First(e=>e.Kind==BroadcastEventKind.CleanMinute).Seconds==60,
            "timeline events from real tick/action, continuous normal minute");
        Check(recap.InsightEventId>0&&recap.Events.Single(e=>e.Id==recap.InsightEventId).Kind==BroadcastEventKind.ClippingStarted,
            "insight has a real clipping event, no invented cause");
        Check(recap.PendingAfterSettlementRubles==result.PayoutRubles&&
            recap.WithdrawableAfterSettlementRubles==(result.PayoutRubles>=StreamRules.MinimumWithdrawalRubles?
                result.PayoutRubles-StreamRules.WithdrawalFee(result.PayoutRubles):0),
            "actual settle pending and withdrawable distinct from earned gross");
        Check(recap.SimulatedStartMinute==0&&recap.SimulatedEndMinute==36&&recap.WeekIndex==1,
            "career clock from actual 61 active seconds, not OS time");
        Check(!reload.FinishStream()&&reload.Profile.BroadcastWeeks[0].CompletedStreams==1,
            "no duplicate settlement or journal entry");
        var after=new CareerService(store);
        Check(after.Profile.History[0].Recap.Events.Count==recap.Events.Count&&
            after.Profile.BroadcastWeeks[0].GrossDonationsRubles==result.GrossDonationsRubles&&
            after.Profile.BroadcastWeeks[0].PeakViewers==result.PeakViewers,
            "recap and actual aggregate both persist in same save");
        var known=new HashSet<int>(first.SeenIds);
        Check(after.SetBroadcastDraft("Без плана","contour","none")&&after.StartStream(403),
            "player may broadcast without a goal");
        var second=after.ActiveSession;after.Advance(40);
        int returning=second.SeenIds.Count(known.Contains),newPeople=second.SeenIds.Count()-returning;
        Check(after.FinishStream(),"second career session settled");
        Check(after.Profile.History[0].Recap.ReturningViewers==returning&&
            after.Profile.History[0].Recap.NewViewers==newPeople&&
            !after.Profile.History[0].Recap.GoalAchieved,"genuine returning/new split, no mandatory goal status");
        Check(after.Profile.BroadcastWeeks[0].CompletedStreams==2&&
            after.Profile.BroadcastWeeks[0].NewViewerVisits==distinct+newPeople&&
            after.Profile.BroadcastWeeks[0].ReturningViewerVisits==returning,
            "weekly aggregates count visits, never fictitious weekly uniques");

        // A failed save must not append the timeline, add a week or change the balance.
        Check(after.StartStream(4),"third stream");
        var frozen=after.ActiveSession;long gross=after.Profile.TotalGrossDonations;
        using(var held=new FileStream(Path.Combine(path,"career.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None))
        {
            after.Advance(150);
            Check(after.HasPendingSettlement&&after.Profile.CompletedStreams==2&&after.Profile.BroadcastWeeks[0].CompletedStreams==2&&
                after.Profile.TotalGrossDonations==gross&&frozen.DiaryEvents.Last().Kind==BroadcastEventKind.Ended,
                "failed autosave freezes event list, no premature aggregate/payout");
        }
        Check(after.FinishStream()&&after.Profile.CompletedStreams==3&&
            after.Profile.BroadcastWeeks[0].CompletedStreams==3&&!after.FinishStream(),
            "explicit retry atomically persists one settled recap only");
        Check(after.StartStream(22),"interrupted uncommitted stream");
        after.Advance(50);
        var interrupted=new CareerService(store);
        Check(interrupted.Profile.CompletedStreams==3&&interrupted.ActiveSession==null&&
            interrupted.Profile.BroadcastWeeks[0].CompletedStreams==3,
            "interruption does not invent a recap/week/cash transition");

        // 22 actual short broadcasts exercise bounded retained history with persistent completed IDs.
        for(int i=0;i<22;i++)
        {
            Check(interrupted.StartStream(100+i),"history stream");
            interrupted.Advance(.05);Check(interrupted.FinishStream(),"history settlement");
        }
        Check(interrupted.Profile.History.Count==20&&interrupted.Profile.History[0].Id==25&&
            interrupted.Profile.History.Last().Id==6&&interrupted.Profile.BroadcastWeeks[0].CompletedStreams==25,
            "last twenty actual entries while full weekly aggregate persists");
        Check(new CareerService(store).Profile.History.Count==20,"20-entry save reload");

        // Transform the actual saved body into the old documented v1 schema: only 5 results,
        // diary fields absent, no fabricated legacy recap. This is an isolated migration fixture.
        var envelope=JsonNode.Parse(File.ReadAllText(store.SavePath)).AsObject();
        var body=JsonNode.Parse(envelope["Data"].GetValue<string>()).AsObject();
        body["Version"]=1;
        foreach(string name in new[]{"BroadcastDraft","BroadcastWeeks","DiaryIntroducedAfterStream","DiaryIntroducedAtTick","ViewerLedger","ViewerHistoryComplete"})body.Remove(name);
        var history=body["History"].AsArray();
        while(history.Count>5)history.RemoveAt(history.Count-1);
        foreach(var old in history)old.AsObject().Remove("Recap");
        string data=body.ToJsonString();envelope["Data"]=data;
        envelope["Checksum"]=Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(data)));
        File.WriteAllText(store.SavePath,envelope.ToJsonString());
        var migrated=new CareerService(store);
        Check(migrated.HasSave&&migrated.Profile.Version==CareerProfile.CurrentVersion&&migrated.Profile.CompletedStreams==25&&
            migrated.Profile.History.Count==5&&migrated.Profile.History.All(x=>x.Recap==null)&&
            migrated.Profile.DiaryIntroducedAfterStream==25&&migrated.Profile.BroadcastWeeks.Count==0&&
            !migrated.Profile.ViewerHistoryComplete&&migrated.Profile.BroadcastDraft.GoalId=="none",
            "v1 career upgraded without backfilling unknown historical detail");
        Check(migrated.StartStream(888),"v1 migrated profile can stream");
        migrated.Advance(150);
        Check(migrated.ActiveSession==null&&migrated.Profile.History.Count==6&&
            migrated.Profile.History[0].Recap!=null&&!migrated.Profile.History[0].Recap.ViewerHistoryComplete&&
            migrated.Profile.BroadcastWeeks[0].HasHistoricalGap,
            "first v2 settlement in legacy week labels the historical gap");
        Check(new CareerService(store).Profile.History.Count==6&&new CareerService(store).Profile.BroadcastWeeks.Count==1,
            "migration round-trips exact available history");

        // A longer pure run uses actual domain streams, not invented timestamps.
        CareerProfile weekProfile=CareerProfile.New();
        for(int i=0;i<114;i++)
        {
            var session=new StreamSession(i+1,9010+i,weekProfile.Subscribers,weekProfile.Reputation,
                weekProfile.TotalStreamSeconds,weekProfile.UpgradedMicrophone,.55,weekProfile.KnownViewerIds,
                weekProfile.FollowerIds,weekProfile.ArenaSnapshot());
            session.Advance(StreamRules.DurationSeconds);
            Check(weekProfile.ApplyFinished(session,session.Freeze())&&weekProfile.IsValid(),"actual weekly stream");
        }
        Check(weekProfile.BroadcastWeeks.Count==2&&weekProfile.BroadcastWeeks[0].WeekIndex==2&&
            weekProfile.BroadcastWeeks[0].CompletedStreams==3&&weekProfile.BroadcastWeeks[1].CompletedStreams==111&&
            weekProfile.BroadcastWeeks.Sum(w=>w.CompletedStreams)==114&&
            Math.Abs(weekProfile.BroadcastWeeks.Sum(w=>w.ActiveSeconds)-114*150)<1e-8&&
            weekProfile.BroadcastWeeks.Sum(w=>w.GrossDonationsRubles)==weekProfile.TotalGrossDonations&&
            weekProfile.BroadcastWeeks.Sum(w=>w.PlatformFeeRubles)==weekProfile.TotalPlatformFees&&
            weekProfile.SimulatedMinutes==114*90,
            "settlement week boundary and complete aggregate beyond retained detail");
        Console.WriteLine("Diary QA: optional draft, real events + unique viewer ledger, atomic retry, 25 retained-policy streams, v1→v2 migration, 114-stream week boundary.");
    }
}
