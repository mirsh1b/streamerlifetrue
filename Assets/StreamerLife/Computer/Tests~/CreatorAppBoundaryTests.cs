using System;
using System.IO;
using StreamerLifeTrue;

// The CPU arcade and messenger share a real match receipt. No input files from a real account.
internal static class CreatorAppBoundaryTests
{
    static void Expect(bool ok,string label){if(!ok)throw new Exception("PC creator app: "+label);}
    static void Complete(ContourRound r)
    {
        for(int i=0;i<2300&&!r.Done;i++){
            r.Advance(1.0/60,Math.Sin(i*.022)*.9,Math.Cos(i*.013)*.7);
            if(i%15==0)r.Look(9,0);if(i%139==0)r.Fire();if(i%365==0)r.ReloadNow();
        }
        Expect(r.Done,"actually played the bounded local round");
    }
    public static void Run()
    {
        var dir=Path.Combine(Path.GetTempPath(),"sl-private-creator-ui-"+Guid.NewGuid().ToString("N"));
        try{
            var store=new CareerStore(dir);var service=new CareerService(store);Expect(service.StartNewCareer(false),"isolated save");
            long start=service.Profile.Balance;
            Expect(service.SetFollowedCreator("nika",true)&&!service.Profile.IsCreatorFriend("nika")&&service.Profile.Subscribers==0,"watch list independent of friendship, followers and money");
            Expect(service.AddCreatorFriend("nika")&&service.SendCreatorInvite("nika",false),"player can invite an available creator");
            service.AdvanceWorldTime(12);Expect(service.ResolveCreatorInvite("nika")&&service.BeginCreatorSession("nika")&&!service.IsBroadcastLive,"real offline practice");
            long id=service.Profile.CreatorInviteNumber("nika");
            var round=new ContourRound(17,0,_=>0,"nika",id);
            Expect(round.FriendInviteNumber==id&&round.FriendId=="nika"&&round.Teammate!=null&&round.PartnerActions==0,"NPC actor and immutable invitation identity captured at start, not at settlement");
            Expect(!CreatorPracticeReceipt.Record(service,"nika",id,round),"unfinished round cannot settle");
            var solo=new ContourRound(17,0,_=>0);Complete(solo);
            Expect(!CreatorPracticeReceipt.Record(service,"nika",id,solo),"finished solo is not a team match");
            var other=new ContourRound(17,0,_=>0,"kub",id);Complete(other);
            Expect(!CreatorPracticeReceipt.Record(service,"nika",id,other),"a different named companion cannot be relabelled in the messenger");
            Complete(round);
            Expect(round.PartnerActions>0&&round.Teammate.TravelActions>0&&round.TeamTags==round.FriendTags+round.PlayerTags,"friendly actor participated in actual simulated court");
            Expect(!CreatorPracticeReceipt.Record(service,"nika",id+1,round),"unrelated invitation refused even after an actual finished match");
            Expect(CreatorPracticeReceipt.Record(service,"nika",id,round)&&!CreatorPracticeReceipt.Record(service,"nika",id,round),"one real score; duplicate confirmation never settles");
            service=new CareerService(store);var first=service.Profile.LastCreatorTeamResult("nika");
            Expect(first!=null&&first.InviteNumber==id&&first.TeamWon==round.TeamWon&&first.PartnerActions==round.PartnerActions&&
                first.PlayerPoints==round.PlayerTags&&first.PartnerPoints==round.FriendTags,"one immutable score reproduces separate actor contributions after reload");
            // The NPC now initiates independently. No fabricated gain, new broadcast or automatic match.
            for(int i=0;i<600&&service.Profile.GetCreatorInvite("nika")!=CreatorInviteStage.IncomingPlay;i++)service.AdvanceWorldTime(30);
            long next=service.Profile.CreatorInviteNumber("nika");
            Expect(next>id&&service.Profile.GetCreatorInvite("nika")==CreatorInviteStage.IncomingPlay&&service.Profile.CreatorInviteUntil("nika")>service.WorldMinutes,"a familiar NPC sent a distinct second invitation in its actual open shift");
            Expect(service.ReplyToCreatorInvitation("nika",next,true)&&!service.Profile.CreatorSessionStarted("nika")&&!service.IsBroadcastLive&&service.BeginCreatorSession("nika"),"consent and launch are separate commands");
            Expect(!CreatorPracticeReceipt.Record(service,"nika",next,round),"cannot relabel the very same old completed actor/round as a new invitation from the SAME person");
            var nextRound=new ContourRound(2051,2,_=>0,"nika",next);Complete(nextRound);
            Expect(CreatorPracticeReceipt.Record(service,"nika",next,nextRound),"own distinct finished team match settles incoming invitation");
            var one=new LocalChannelMatch();var two=new LocalChannelMatch();
            one.Observe(3,711.05);one.Observe(3,711.27);two.Observe(3,711.27);
            Expect(one.Match.Tags==two.Match.Tags&&one.Match.RivalTags==two.Match.RivalTags&&one.Match.Cells==two.Match.Cells&&Math.Abs(one.Match.Yaw-two.Match.Yaw)<1e-6,"reopening shows actual same simulated moment");
            one.Observe(3,710.1);two=new LocalChannelMatch();two.Observe(3,710.1);
            Expect(Math.Abs(one.Match.Yaw-two.Match.Yaw)<1e-6&&one.Match.Cells==two.Match.Cells,"seek/reopen before previous position starts deterministic match");
            var reload=new CareerService(store);var receipt=reload.Profile.LastCreatorTeamResult("nika");
            Expect(receipt!=null&&receipt.InviteNumber==next&&receipt.PartnerActions==nextRound.PartnerActions&&receipt.PartnerPoints==nextRound.FriendTags&&receipt.PlayerPoints==nextRound.PlayerTags&&receipt.TeamWon==nextRound.TeamWon,"subsequent genuine team score survives process restart");
            Expect(reload.Profile.FollowsCreator("nika")&&reload.Profile.GetCreatorInvite("nika")==CreatorInviteStage.Completed&&reload.Profile.Balance==start&&reload.Profile.CompletedStreams==0&&!reload.IsBroadcastLive&&reload.Profile.Subscribers==0&&reload.Profile.PaidSubscribers==0&&reload.Profile.SuccessfulCreatorCollaborations==0,"local practice pays nothing and counts neither stream nor direct studio collaboration");
            Console.WriteLine("Creator apps: actual outbound and NPC-initiated local team games, stale same-friend receipt rejected, spectator clock and saved scores: PASS.");
        }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
}
