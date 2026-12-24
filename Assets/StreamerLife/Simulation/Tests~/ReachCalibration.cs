using System;
using System.Collections.Generic;
using System.Linq;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    // Accelerated ACTIVE gameplay simulation, not 30 hours of PlayMode or measured human fun.
    // No external tools or accounts: named audience, anonymous crowd and wallet share real domain code.
    static void ReachCalibration()
    {
        foreach(long initial in new long[]{0,2000000,5000000})
        foreach(string style in new[]{"active","conversation","idle","clip"})
        {
            int[] seedSet={13,71,209,887,1103,7907};
            var peak=new List<int>();var follow=new List<int>();var paid=new List<int>();var income=new List<long>();
            foreach(int seed in seedSet)
            {
                var profile=CareerProfile.New();
                if(initial>0){profile.AnonymousFollowers=(int)initial;profile.LifetimeFollows=initial;profile.Reputation=78;}
                int max=0, paidCount=0;
                // 30 active hours for a new profile, or 20 active minutes around a mature channel.
                int shows=initial==0?180:2;
                for(int n=0;n<shows;n++)
                {
                    int id=profile.CompletedStreams+1;
                    var s=new StreamSession(id,unchecked(seed*1000003+n*17),profile.Subscribers,profile.Reputation,
                        profile.TotalStreamSeconds,false,.39,profile.KnownViewerIds,profile.FollowerIds,profile.ArenaSnapshot(),
                        draft:BroadcastRules.FreeDraft("Проверочный эфир"),history:profile.History,memberships:profile.MembershipsSnapshot(),
                        membershipStart:(long)profile.SavedMembershipClock,anonymousFollowers:profile.AnonymousFollowers,groupMemberships:profile.GroupPassSnapshot());
                    if(style=="active"||style=="clip")s.SetFreeGame(true);
                    if(style=="clip")s.SetMicGain(1);
                    for(int sec=0;sec<600;sec+=2)
                    {
                        s.Advance(2);
                        if(style!="idle"&&s.ActiveQuestion!=null)s.AnswerQuestion();
                        if(style=="active"||style=="clip")
                        {
                            if(sec%8==0)s.RecordFpsShot(true,true,sec%24==0);
                            if(sec>0&&sec%60==0)s.RecordFpsRound(sec%180!=0,0);
                        }
                    }
                    var res=s.Freeze();if(!profile.ApplyFinished(s,res)||!profile.IsValid())throw new Exception("invalid career at "+id+" "+initial+"/"+style+"/"+seed);
                    max=Math.Max(max,res.PeakViewers);paidCount+=res.NewPaidSubscriptions;
                }
                peak.Add(max);follow.Add(profile.Subscribers-(int)initial);paid.Add(paidCount);income.Add(profile.PendingDonations);
                if(style=="idle"&&(income.Last()!=0||paid.Last()!=0||follow.Last()>0))throw new Exception("idle mint");
                if(initial>=2000000&&(profile.AnonymousFollowers<0||max<1000))throw new Exception("reach regression");
            }
            Console.WriteLine($"base={initial} style={style} seeds={seedSet.Length} follow-delta={follow.Min()}..{follow.Max()} peak={peak.Min()}..{peak.Max()} paid-signups={paid.Min()}..{paid.Max()} pending-RUB={income.Min()}..{income.Max()}");
        }
    }
}
