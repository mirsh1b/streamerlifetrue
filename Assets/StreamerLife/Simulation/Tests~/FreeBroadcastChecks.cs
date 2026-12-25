using System;
using System.IO;
using System.Linq;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    static void FreeBroadcastChecks()
    {
        FrameClockBoundedGapChecks();
        // Use real, settled interactive histories. A display count, a blank history, arbitrary
        // control clicks, empty shows or time spent AFK must not start a recommendation campaign.
        var feedHost=new CareerService(new CareerStore(Path.Combine(Path.GetTempPath(),"streamer-discover-"+Guid.NewGuid().ToString("N"))));
        Check(feedHost.StartNewCareer(false),"new discovery fixture");
        for(int archiveIndex=0;archiveIndex<5;archiveIndex++)
        {
            Check(feedHost.StartFreeStream(420+archiveIndex)&&feedHost.SetFreeStreamGame(true),"genuine historical show");
            feedHost.ActiveSession.SetMicGain(.55);
            for(int i=0;i<150;i+=2){feedHost.Advance(2);if(feedHost.ActiveSession.ActiveQuestion!=null)feedHost.ActiveSession.AnswerQuestion();if(i%6==0)feedHost.RecordFpsShot(true,true);if(i%40==0&&i>0)feedHost.RecordFpsRound(true);}
            Check(feedHost.FinishStream(),"record actual past show");
        }
        var promoted=new RecommendationFeed(987,feedHost.Profile.History);
        var duplicate=new RecommendationFeed(987,feedHost.Profile.History);
        var cold=new RecommendationFeed(987,null);var inactive=new RecommendationFeed(987,feedHost.Profile.History);
        int converted=0,duplicateConverted=0;
        for(int i=100;i<=6000;i+=100){converted+=promoted.Tick(i,10000,50,120,1,true,MicQuality.Normal);
            duplicateConverted+=duplicate.Tick(i,10000,50,120,1,true,MicQuality.Normal);
            cold.Tick(i,10000,50,120,1,true,MicQuality.Normal);inactive.Tick(i,10000,50,120,1,false,MicQuality.Normal);
            if(i<1000)Check(converted==0,"no follow before recommended visit has watched");
        }
        Check(cold.Visits==0&&inactive.Visits==0&&promoted.Visits>0&&converted>0&&converted<=promoted.Visits&&converted==duplicateConverted&&promoted.Visits==duplicate.Visits,"recommendation needs attributable past/current engagement; free preview visits convert once");
        var speechDir=Path.Combine(Path.GetTempPath(),"streamer-ceiling-check-"+Guid.NewGuid().ToString("N"));
        var speaking=new CareerService(new CareerStore(speechDir));Check(speaking.StartNewCareer(false)&&!speaking.SendChannelMessage("Привет")&&speaking.StartFreeStream(991),"public text allowed only while live");
        for(int i=0;i<40&&speaking.ActiveSession.ActiveQuestion==null;i++)speaking.Advance(2);
        var ask=speaking.ActiveSession.ActiveQuestion;
        Check(!speaking.SendChannelMessage("/ban 42")&&!speaking.SendChannelMessage("<b>чат</b>")&&speaking.SendChannelMessage("  Всем привет!  ")&&!speaking.SendChannelMessage("Спам"),"plain text, no commands/markup, scoped rate limit");
        Check(speaking.ActiveSession.Chat.Last().ViewerId==-1&&speaking.ActiveSession.Chat.Last().Text=="Всем привет!"&&ReferenceEquals(ask,speaking.ActiveSession.ActiveQuestion),"own public text does not close an unanswered question or fake another viewer");
        for(int i=0;i<45;i++){speaking.Advance(6);speaking.ActiveSession.SetMicGain(1);speaking.ActiveSession.SetMicGain(.38);speaking.SendChannelMessage("Сообщение "+i);}
        Check(speaking.ActiveSession.GrossDonationsRubles==0&&speaking.ActiveSession.NewSubscribers==0&&speaking.ActiveSession.PaidSubscribers==0,"typing or repeatedly correcting gain cannot earn audience rewards");
        for(int i=0;i<1000;i++){speaking.Advance(2);if(speaking.ActiveSession.ActiveQuestion!=null)speaking.AnswerQuestion();}
        Check(!speaking.ActiveSession.UsesFps&&speaking.FinishStream()&&speaking.Profile.History[0].Answers>22,"conversation deck keeps accepting real answers after the original short prompt list");
        var millionStore=new CareerStore(Path.Combine(Path.GetTempPath(),"streamer-crowd-"+Guid.NewGuid().ToString("N")));
        var big=CareerProfile.New();big.AnonymousFollowers=5000000;big.LifetimeFollows=5000000;big.Reputation=85;
        Check(big.IsValid()&&millionStore.Commit(big,null,CareerLoadStatus.Missing,true,out _),"compact mature-population fixture");
        var star=new CareerService(millionStore);Check(star.StartFreeStream(601)&&star.ActiveSession.Viewers==0,"even a multi-million channel starts gradually");
        star.Advance(180);var show=star.ActiveSession;Check(show.Viewers>10000&&show.NewSubscribers==0&&show.GrossDonationsRubles==0&&show.Chat.Count<=22,"large organic live viewership without generating millions of chat accounts or idle rewards");
        Check(star.SetFreeStreamGame(true),"a real arena is manually selected");for(int i=0;i<160;i++){star.Advance(1);star.RecordFpsShot(true,true);}
        Check(show.GrossPaidSubscriptionsRubles>0&&show.GrossDonationsRubles>0&&show.NewSubscribers>0&&star.FinishStream(),"active performance can cause anonymous follows, single settlement");
        var afterStar=new CareerService(millionStore);var rec=afterStar.Profile.History[0];
        Check(afterStar.Profile.Subscribers==5000000+rec.NewSubscribers-rec.LostSubscribers&&rec.AnonymousPeakViewers>10000&&rec.Recap.DistinctViewers<rec.PeakViewers&&new FileInfo(millionStore.SavePath).Length<200000,"millions survive reload; named diary remains honest and bounded");
        Check(rec.AnonymousPaidSignups>0&&rec.AnonymousDonorCount>0&&afterStar.Profile.PaidSubscribers==rec.NewPaidSubscriptions&&afterStar.Profile.PendingDonations==rec.PayoutRubles,"aggregate support from actual live cohort; one net settlement plus named membership, no fake message IDs");
        Check(afterStar.Profile.FoodPurchases==0&&afterStar.Profile.TotalGrossPaidSubscriptions==rec.GrossPaidSubscriptionsRubles,"separate paid, donation and spending totals");
        int originalPaid=afterStar.Profile.PaidSubscribers;long beforeIncome=afterStar.Profile.TotalGrossPaidSubscriptions;
        Check(afterStar.StartStream(13)&&afterStar.ActiveSession.PaidSubscribers==originalPaid&&afterStar.FinishStream(),"planned show does not hide existing cohort memberships");
        var aged=afterStar.Profile.Copy();aged.PrepareWorld(afterStar.Profile,31*24*60);aged.Revision++;
        Check(aged.PaidSubscribers==0&&aged.TotalGrossPaidSubscriptions==beforeIncome&&millionStore.Commit(aged,afterStar.Profile,afterStar.LoadStatus,false,out _),"one month of actual simulated calendar expires existing passes without renewal, new charge or duplicate late income");
        Console.WriteLine("Large-channel fixture: 5,000,000 initial followers; peak "+rec.PeakViewers+", new follows "+rec.NewSubscribers+", local memberships "+rec.NewPaidSubscriptions+", donations "+rec.GrossDonationsRubles+" RUB. Not default starting stats or a pacing benchmark.");
        var expiryTest=new PaidMemberships(null);Check(expiryTest.Join(11,0)&&expiryTest.Count(30L*24*60*StreamRules.DurationSeconds*StreamRules.TickRate/StreamRules.SimulatedMinutesPerFullStream)==0,"month passes are measured in simulated time");
        var organic=new ChannelReach(515,0,0,70);long proof=0;
        for(int t=100;t<=18000;t+=100)organic.Tick(t,8,++proof,MicQuality.Normal);
        Check(organic.Followers>0,"new channels can organically reach anonymous audiences without a tier or hours gate");
        string install=Path.Combine(Path.GetTempPath(),"streamer-portable-game-"+Guid.NewGuid().ToString("N"));
        string dataPath=Path.Combine(install,"Game","StreamerLifeTrue_Data"),saveDir=Path.Combine(install,"Save");
        Check(PortableCareerPaths.Resolve(Array.Empty<string>(),dataPath)==null&&PortableCareerPaths.Resolve(new[]{"-streamerSaveRoot",saveDir},dataPath)==saveDir,"regular launch stays legacy; portable locates sibling Save");
        foreach(var args in new[]{new[]{"-streamerSaveRoot"},new[]{"-streamerSaveRoot","Save"},new[]{"-streamerSaveRoot",Path.Combine(install,"Other")},new[]{"-streamerSaveRoot",saveDir,"-streamerSaveRoot",saveDir}})
        {bool rejected=false;try{PortableCareerPaths.Resolve(args,dataPath);}catch(ArgumentException){rejected=true;}Check(rejected,"reject malformed, repeated and unrelated roots");}
        var pres=new PortablePresentation{Look=1.5f,Scale=1.2f,Master=.9f,Room=.6f,Ui=.8f,Calm=true,Contrast=true,Screen=1,Pixels=2,Frames=2};
        Check(pres.Write(saveDir)&&PortablePresentation.Load(saveDir).Look==1.5f,"portable presentation round-trip");
        pres.Look=2.2f;Check(pres.Write(saveDir),"alternate settings persisted");File.WriteAllText(Path.Combine(saveDir,"settings.json"),"truncated");
        Check(PortablePresentation.Load(saveDir).Look==1.5f&&pres.Write(saveDir)&&PortablePresentation.Load(saveDir).Look==2.2f,"recover backup and repair primary without destroying good backup");
        var psave=new CareerService(new CareerStore(saveDir));Check(psave.StartNewCareer(false)&&File.Exists(Path.Combine(saveDir,"career.json")),"career beside portable preferences");
        string socials=Path.Combine(Path.GetTempPath(),"streamer-npc-"+Guid.NewGuid().ToString("N"));
        var socialStore=new CareerStore(socials);var npc=new CareerService(socialStore);
        Check(npc.StartNewCareer(false)&&npc.GetCreatorPresence("nika")==CreatorPresence.Available&&npc.GetCreatorPresence("sova")==CreatorPresence.Offline,"local creator schedules differ on one clock");
        long socialCash=npc.Profile.Balance;Check(npc.SetFollowedCreator("grom",true)&&npc.Profile.FollowsCreator("grom")&&!npc.Profile.IsCreatorFriend("grom")&&npc.Profile.PaidSubscribers==0&&npc.Profile.Subscribers==0&&npc.Profile.Balance==socialCash,"following another local channel is not friendship, audience or money");
        npc=new CareerService(socialStore);Check(npc.Profile.FollowsCreator("grom")&&npc.SetFollowedCreator("grom",false)&&!npc.Profile.FollowsCreator("grom")&&!npc.SetFollowedCreator("real-external-id",true),"channel bookmarks survive reload, unfollow is free, unknown channels rejected");
        Check(!npc.SendCreatorInvite("nika",false)&&!npc.AddCreatorFriend("arbitrary")&&npc.AddCreatorFriend("nika")&&npc.AddCreatorFriend("sova")&&npc.AddCreatorFriend("nika"),"only local known friends receive invites");
        Check(npc.SendCreatorMessage("sova","Привет, когда игра?")&&npc.Profile.CreatorMessages("sova").Count==1&&!npc.PollCreatorReply("sova"),"offline NPC does not immediately reply or fake presence");
        Check(npc.SendCreatorMessage("nika","Зайдёшь в игру?")&&npc.Profile.CreatorMessages("nika").Count==2&&!npc.SendCreatorMessage("nika","<tag>"),"text and offline reply policy, no markup");
        Check(npc.SendCreatorInvite("nika",false)&&npc.SendCreatorInvite("sova",true)&&!npc.ResolveCreatorInvite("nika"),"pending is persisted, cannot force response instantly");
        npc.AdvanceWorldTime(12);Check(npc.ResolveCreatorInvite("nika")&&!npc.ResolveCreatorInvite("sova")&&npc.Profile.GetCreatorInvite("sova")==CreatorInviteStage.PendingStream,"offline invitation remains unread until the actual next online slot");
        Check(npc.BeginCreatorSession("nika")&&!npc.IsBroadcastLive&&!npc.CompleteCreatorInvite("nika"),"practice invite does not force a stream or fake a result");
        long inv=npc.Profile.CreatorInviteNumber("nika");Check(!npc.RecordCreatorPracticeRound("nika",inv,1,true)&&!npc.RecordCreatorTeamRound("nika",inv+1,1,true,1,1,2)&&npc.RecordCreatorTeamRound("nika",inv,1,false,0,0,2)&&!npc.RecordCreatorTeamRound("nika",inv,1,false,0,0,2),"actual practice callback keyed to one invite");
        npc.AdvanceWorldTime(55);Check(npc.SendCreatorInvite("nika",true),"can choose a later co-stream");
        npc.AdvanceWorldTime(12);Check(npc.ResolveCreatorInvite("nika")&&npc.BeginCreatorSession("nika")&&npc.IsBroadcastLive&&!npc.CompleteCreatorInvite("nika"),"co-stream starts free studio, not completed by opening app");
        Check(npc.SetFreeStreamGame(true),"same co-stream can show a genuine game event");npc.Advance(10);npc.RecordFpsShot(true,true);npc.Advance(25);
        Check(npc.FinishStream()&&npc.CompleteCreatorInvite("nika")&&!npc.CompleteCreatorInvite("nika"),"co-stream completion uses settled same-ID real evidence, one closing message");
        npc=new CareerService(socialStore);Check(npc.Profile.GetCreatorInvite("nika")==CreatorInviteStage.Completed&&npc.Profile.CreatorMessages("nika").Count<=16&&npc.Profile.IsCreatorFriend("sova"),"friends, bounded DM and independent statuses survive reload");
        int waits=0;while(!npc.ResolveCreatorInvite("sova")&&waits++<30)npc.AdvanceWorldTime(60);
        Check(npc.Profile.GetCreatorInvite("sova")==CreatorInviteStage.Declined&&npc.Profile.CreatorMessages("sova").Last().Text.Contains("Только увидел"),"old invitation is read on next online shift and no belated instant agreement");
        string home=Path.Combine(Path.GetTempPath(),"streamer-meal-"+Guid.NewGuid().ToString("N"));
        var hs=new CareerStore(home);var life=new CareerService(hs);Check(life.StartNewCareer(false),"start household");
        double e0=life.Energy01,h0=life.Hunger01,w0=life.WorldMinutes;long cash=life.Profile.Balance;
        life.AdvanceWorldTime(10);life.AdvanceWorldTime(double.NaN);life.AdvanceWorldTime(-5);
        Check(life.WorldMinutes==w0+6&&life.Energy01<e0&&life.Hunger01>h0,"only valid active gameplay advances household");
        Check(life.TakeFridgePortion()&&!life.TakeFridgePortion()&&life.Profile.FridgePortions==2&&life.Profile.HoldingFood,"take one actual portion; no double hand");
        life=new CareerService(hs);Check(life.Profile.HoldingFood&&life.WorldMinutes==w0+6&&!life.SleepHours(8)&&life.EatHeldPortion()&&!life.EatHeldPortion()&&life.Hunger01<h0,"held food survives reset, eating callback works once");
        long order=life.Profile.NextFoodPurchaseId;Check(life.BuyFridgePortion(order)&&life.BuyFridgePortion(order)&&life.Profile.FridgePortions==3&&life.Profile.Balance==cash-85,"idempotent grocery order and household ledger");
        double beforeSleep=life.WorldMinutes;Check(life.StartFreeStream(74)&&!life.SleepHours(8)&&life.FinishStream()&&!life.SleepHours(1)&&life.SleepHours(6),"sleep only outside stream with actual durations");
        var morning=new CareerService(hs);Check(morning.WorldMinutes==beforeSleep+360&&morning.Energy01>e0&&morning.Profile.FridgePortions==3&&morning.Profile.FoodEaten==1,"morning persists time, needs, stock; no offline elapsed time");
        var pass=new PaidMemberships(null);
        Check(pass.Join(8,0)&&!pass.Join(8,1)&&pass.Count(PaidMemberships.TermTicks-1)==1&&pass.Count(PaidMemberships.TermTicks)==0,"a membership lasts thirty simulated days, never renews or charges twice by itself");
        var mdir=Path.Combine(Path.GetTempPath(),"streamer-member-"+Guid.NewGuid().ToString("N"));
        var mstore=new CareerStore(mdir);var mp=CareerProfile.New();
        // Rich-audience fixture constructed only in this isolated test; no production cheats.
        ((System.Collections.Generic.List<int>)mp.FollowerIds).AddRange(Enumerable.Range(0,1000));mp.LifetimeFollows=1000;mp.Reputation=80;
        var mark=typeof(CareerProfile).GetMethod("MarkViewer",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        foreach(int viewer in mp.FollowerIds)mark.Invoke(mp,new object[]{viewer});
        Check(mstore.Commit(mp,null,CareerLoadStatus.Missing,true,out string fixtureError),"valid fixture of established unpaid followers: "+fixtureError);
        var mc=new CareerService(mstore);Check(mc.StartFreeStream(993)&&mc.SetFreeStreamGame(true),"fixture opens a real voluntary broadcast");
        var ms=mc.ActiveSession;mc.Advance(180);Check(ms.PaidSubscribers==0,"no paid signups while AFK, even with many returning followers");
        for(int second=0;second<7200&&ms.NewPaidSubscriptions==0;second++)
        {
            mc.Advance(1);if(second%2==0)mc.RecordFpsShot(true,true);
            if(ms.ActiveQuestion!=null)mc.AnswerQuestion();
        }
        Check(ms.NewPaidSubscriptions>0&&ms.PaidSubscribers==ms.NewPaidSubscriptions&&ms.GrossPaidSubscriptionsRubles==ms.NewPaidSubscriptions*149,"a genuine returning follower buys a distinct paid pass on an engaged show");
        Check(mc.FinishStream()&&!mc.FinishStream(),"shared platform ledger settles once");
        var marg=new CareerService(mstore);var mr=marg.Profile.History[0];
        Check(marg.Profile.PaidSubscribers>0&&marg.Profile.PaidSubscribers<marg.Profile.Subscribers&&marg.Profile.TotalGrossPaidSubscriptions==mr.GrossPaidSubscriptionsRubles,"paid signups & gross persist separately from followers/donations");
        int received=mr.GrossDonationsRubles+mr.GrossPaidSubscriptionsRubles;
        Check(marg.Profile.PendingDonations==received-StreamRules.PlatformFee(received)&&mr.PlatformFeeRubles==StreamRules.PlatformFee(received),"one fee and exact combined withdrawable platform amount");
        var seenLines=new System.Collections.Generic.HashSet<string>();
        for(int kind=0;kind<ChannelPhrases.FamilyCount;kind++)
            for(int index=0;index<ChannelPhrases.FormsPerFamily;index++)
                if(!seenLines.Add(ChannelPhrases.At(kind,index)))throw new InvalidDataException("Duplicate composed chat line");
        Check(seenLines.Count==5376,"5376 distinct bounded, event-specific Russian chat variants");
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
        Check(reloaded.StartFreeStream(163,"Модерация"),"open a live chat for moderation");
        var mod=reloaded.ActiveSession;reloaded.Advance(180);
        var line=mod.Chat.First(m=>m.ViewerId>=0);
        Check(!reloaded.SetChatBan(-1,true)&&!reloaded.SetChatBan(StreamRules.MaxViewerIdentity-1,true),"cannot ban owner or fabricated viewer");
        Check(reloaded.SetChatBan(line.ViewerId,true)&&reloaded.SetChatBan(line.ViewerId,true)&&reloaded.Profile.BannedChatViewerIds.Count==1,"ban author by actual stable viewer identity, idempotent");
        Check(!mod.Chat.Any(m=>m.ViewerId==line.ViewerId)&&mod.ActiveQuestion?.Viewer!=line.ViewerId,"remove old messages and pending question without a miss");
        reloaded.Advance(150);Check(!mod.Chat.Any(m=>m.ViewerId==line.ViewerId),"muted viewer cannot send subsequent lines");
        Check(reloaded.FinishStream(),"finish moderated stream");
        reloaded=new CareerService(store);Check(reloaded.Profile.IsChatBanned(line.ViewerId)&&reloaded.SetChatBan(line.ViewerId,false)&&!reloaded.Profile.IsChatBanned(line.ViewerId),"ban survives reload, unban works offline");
        Check(reloaded.Profile.BroadcastDraft.Title=="На потом"&&reloaded.StartStream()&&reloaded.ActiveSession.UsesFormatActivity&&!reloaded.SetFreeStreamGame(true),"legacy planned format and draft unaffected");
    }
}
