using System;
using StreamerLifeTrue;

// Real deterministic CPU game state; no Player/GPU/fabricated prerecorded friend result.
internal static class ContourTeamChecks
{
    static int checks;
    static void Assert(bool test,string why){checks++;if(!test)throw new InvalidOperationException(why);}
    static double Range(ContourPoint a,ContourPoint b)
    {double x=a.X-b.X,z=a.Z-b.Z;return Math.Sqrt(x*x+z*z);}
    internal static void Run()
    {
        int allTags=0,allSignals=0,allLosses=0,allContacts=0,teamWins=0;
        int minActions=int.MaxValue,minTags=int.MaxValue,maxTags=0;
        for(int tier=0;tier<6;tier++)for(int seed=0;seed<10;seed++)
        {
            long invite=103+seed+tier*100;
            var a=new ContourRound(1730+seed,tier,_=>0,"nika",invite);
            var b=new ContourRound(1730+seed,tier,_=>0,"nika",invite);
            var solo=new ContourRound(1730+seed,tier,_=>0,null,invite);
            var nextInvite=new ContourRound(1730+seed,tier,_=>0,"nika",invite+1);
            Assert(a.FriendInviteNumber==invite&&b.FriendInviteNumber==invite&&solo.FriendInviteNumber==0&&nextInvite.FriendId==a.FriendId&&nextInvite.FriendInviteNumber!=a.FriendInviteNumber,"same person new invite has a separate immutable match identity; solos carry no invitation");
            Assert(a.FriendId=="nika"&&a.Teammate!=null&&solo.Teammate==null&&solo.FriendTags==0,"friend is optional on the existing match");
            Assert(a.Bots.Count==solo.Bots.Count&&Range(a.Player,a.Teammate.Position)>.639,"one distinct real player-friendly body at spawn");
            Assert(a.PlayerTags==a.Tags&&a.PartnerActions==0&&!a.TeamWon,"no fabricated starting score/action or premature win");
            int steps=0;
            while(!a.Done)
            {
                a.Advance(1.0/60,0,0);steps++;
                if(steps%6==0)b.Advance(.10,0,0);
                var f=a.Teammate;
                Assert(a.Bots.Count==a.Map.BotCount,"friendly participant is never in the rival/reticle pool");
                if(f.Active){
                    Assert(a.Map.Free(f.Position.X,f.Position.Z,.289),"visible friend always stays on the virtual court");
                    Assert(Range(f.Position,a.Player)>=.639999-1e-5,"player and friendly participant remain separate bodies");
                    foreach(var rival in a.Bots)if(rival.Active)
                        Assert(Range(f.Position,rival.Position)>=.639999-1e-5,"no teleport/intersection with rival bodies");
                }
                Assert(f.Tags<=f.Contacts&&f.Contacts<=f.Signals&&f.Actions>=f.Signals&&a.TeamTags==a.Tags+a.FriendTags,"separate counters come only from recorded activity");
                Assert(!a.TeamWon||a.Done,"team result only after finished duration");
                Assert(steps<2150,"bounded real thirty-five-second match");
            }
            if(!b.Done)b.Advance(.1,0,0);
            Assert(b.Done&&a.FriendTags==b.FriendTags&&a.PartnerActions==b.PartnerActions&&a.RivalTags==b.RivalTags&&Math.Abs(a.Teammate.Travelled-b.Teammate.Travelled)<1e-6,"same seed/input and different frame partition reproduce exact team round");
            Assert(a.Teammate.Travelled>1.0&&a.PartnerActions>0,"actual local actor takes real movement/marker actions even if player stands still");
            Assert(a.PlayerTags==0&&a.Hits==0&&a.Shots==0,"friend does not create player input/individual credit");
            Assert(a.FriendInviteNumber==invite&&a.TeamWon==(a.TeamTags>a.RivalTags)&&a.Won==a.TeamWon,"result is true combined score, not a friend invitation");
            int tags=a.FriendTags,actions=a.PartnerActions,opponents=a.RivalTags;
            a.Advance(4,1,1);a.Fire();Assert(a.FriendTags==tags&&a.PartnerActions==actions&&a.RivalTags==opponents,"completed game cannot accrue further partner or team points");
            minActions=Math.Min(minActions,actions);minTags=Math.Min(minTags,tags);maxTags=Math.Max(maxTags,tags);
            allTags+=tags;allSignals+=a.Teammate.Signals;allContacts+=a.Teammate.Contacts;allLosses+=a.Teammate.Losses;if(a.TeamWon)teamWins++;
        }
        Assert(allSignals>allContacts&&allContacts>allTags&&allTags>0,"partner can miss, make contact, and score");
        Assert(allLosses>0&&teamWins>0&&teamWins<60,"partner has real defeats; not every unattended round is won");
        var crowded=new ContourRound(6262,5,_=>0,"nika",9001);
        crowded.Advance(2,0,0);
        long before=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<1800;i++)crowded.Advance(1.0/60,0,0);
        long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
        Assert(allocated==0,"virtual teammate adds no per-tick managed object churn on the eight-rival court");
        Console.WriteLine($"Team CPU allocation: 1,800 fixed steps, eight rivals plus one teammate, {allocated} bytes after warm-up.");
        Console.WriteLine($"Teams: 60 seeded local rounds / actions min {minActions} / friend tags {minTags}..{maxTags}; {allSignals} attempts / {allContacts} contacts / {allTags} friend points, {allLosses} friend losses, {teamWins} team wins.");
        Console.WriteLine($"PASS {checks} team checks (CPU-only; actual skinned scene native validation remains required).");
    }
}
