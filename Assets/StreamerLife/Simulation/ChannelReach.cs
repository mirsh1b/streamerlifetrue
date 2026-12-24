using System;
using System.Collections.Generic;
namespace StreamerLifeTrue
{
    // The active chat has actual bounded identities. The rest of an established channel is
    // a statistical population, NOT millions of GameObjects, invented user names or DMs.
    // Aggregate followers/viewers never enter named-visitor history; that sample is labelled.
    internal sealed class ChannelReach
    {
        internal const int FollowingLimit=90000000;
        internal const int AudienceLimit=9000000;
        private readonly StreamRandom _discovery,_growth,_support,_ambient;
        internal const int MaxGroupPayments=1000000;
        private const long Hour=PaidMemberships.TermTicks/(30*24);
        private readonly Dictionary<long,int> _paidUntil;
        private long _nextExpiry=long.MaxValue,_clockStart;
        private int _paidCount;
        private bool _engagedInPeriod;
        internal int NewPaid {get;private set;}
        internal int Donors {get;private set;}
        internal int Donations {get;private set;}
        internal int PaidAt(long now){Expire(now);return _paidCount;}
        internal Dictionary<long,int> MembershipSnapshot(long now){Expire(now);return new Dictionary<long,int>(_paidUntil);}
        private void Expire(long now)
        {
            if(now<_nextExpiry)return;
            var dead=new List<long>();_nextExpiry=long.MaxValue;
            foreach(var b in _paidUntil){if(b.Key<=now){dead.Add(b.Key);_paidCount-=b.Value;}else _nextExpiry=Math.Min(_nextExpiry,b.Key);}
            foreach(long t in dead)_paidUntil.Remove(t);
        }
        private int DrawSupport(double mean){int n=(int)mean;return n+(_support.Unit()<mean-n?1:0);}
        private void Support(int tick,double sound)
        {
            long now=_clockStart+tick;Expire(now);
            if(!_engagedInPeriod||tick<90*StreamRules.TickRate||Watching<=0)return;
            int eligible=Math.Min(Watching,Followers);
            int donating=Math.Min(Math.Min(MaxGroupPayments-Donors,Math.Max(0,Followers-Donors)),
                DrawSupport(eligible*.000048*sound*(.4+.6*_momentum)));
            if(donating>0){Donors+=donating;Donations+=donating*(30+10*_support.Next(10));}
            int available=Math.Max(0,Followers-_paidCount);
            int paid=Math.Min(Math.Min(available,MaxGroupPayments-NewPaid),DrawSupport(Math.Min(eligible,available)*.000021*sound*_momentum));
            if(paid<=0)return;
            // Anonymous group terms expire together at the next full in-game hour following
            // their 30-day anniversary. At most 721 non-empty expiry buckets, not millions of IDs.
            long expiry=((now+PaidMemberships.TermTicks+Hour-1)/Hour)*Hour;
            _paidUntil.TryGetValue(expiry,out int n);_paidUntil[expiry]=n+paid;
            _nextExpiry=Math.Min(_nextExpiry,expiry);_paidCount+=paid;NewPaid+=paid;
        }
        private readonly int _initialNamed,_initialAnonymous;
        private readonly double _standing;
        private long _lastEvidence;
        private double _momentum=.22,_wave=.85;
        private int _regularWatching;
        private readonly RecommendationFeed _listing;
        internal int Watching=>_regularWatching+_listing.Watching;
        internal long RecommendedVisits=>_listing.Visits;
        internal int RecommendationFollows{get;private set;}
        internal int Peak{get;private set;}
        internal int New{get;private set;}
        internal int Lost{get;private set;}
        internal int Followers=>_initialAnonymous+New-Lost;
        internal ChannelReach(int seed,int total,int anonymous,double reputation,Dictionary<long,int> groups=null,long clockStart=0,IReadOnlyList<StreamResult> history=null)
        {
            _listing=new RecommendationFeed(seed,history);
            _clockStart=clockStart;_paidUntil=groups==null?new Dictionary<long,int>():new Dictionary<long,int>(groups);
            foreach(var b in _paidUntil){_paidCount+=b.Value;_nextExpiry=Math.Min(_nextExpiry,b.Key);}
            _support=new StreamRandom(unchecked(seed^0x44961BBC));_ambient=new StreamRandom(unchecked(seed^0x2145D613));
            _initialAnonymous=Math.Min(FollowingLimit,Math.Max(0,anonymous));
            _initialNamed=Math.Max(0,total-_initialAnonymous);
            _standing=StreamRules.Clamp(reputation/100,0,1);
            _discovery=new StreamRandom(unchecked(seed^0x31AD68C2));_growth=new StreamRandom(unchecked(seed^0x12AB6E91));
        }
        private int Draw(double expected)
        {
            if(expected<=0)return 0;int whole=(int)Math.Floor(expected);return whole+(_growth.Unit()<expected-whole?1:0);
        }
        internal void DismissRecentActivity(long evidence){_lastEvidence=evidence;_engagedInPeriod=false;}
        internal void Tick(int tick,int sample,long evidence,MicQuality audio,bool engagedConversation=false,double presenterStrain=0,bool hostAtDesk=true)
        {
            if(tick%100!=0)return; // five real seconds, O(1) even at millions
            long delta=evidence-_lastEvidence;_lastEvidence=evidence;
            bool participating=hostAtDesk&&(delta>0||engagedConversation);if(!hostAtDesk)_engagedInPeriod=false;_engagedInPeriod|=participating;
            double sound=audio==MicQuality.Normal?1:audio==MicQuality.Quiet?.48:.31;
            // Events alter likelihood, never guarantee a viral episode. New faces arrive
            // gradually; a poor broadcast can lose real aggregate follows before the next.
            _momentum=StreamRules.Clamp(_momentum*.91+(participating?.135:0),.04,1);
            if(tick%600==0)_wave=StreamRules.Clamp(_wave+(_ambient.Unit()-.50)*.32,.52,1.36);
            double fans=(double)_initialNamed+Followers;
            double returning=fans*(.012+.056*_standing)*(.43+.57*_momentum)*sound*_wave*(1-.28*presenterStrain);
            double shared=participating?Math.Min(150000,(sample+_regularWatching)*(.015+.055*_momentum))*_discovery.Unit():0;
            // Named participants have already been counted by AudienceModel.
            int target=(int)Math.Min(AudienceLimit,Math.Max(0,returning+shared-sample));
            int gap=target-_regularWatching;
            if(gap!=0){int step=Math.Min(Math.Abs(gap),Draw(Math.Abs(gap)*(.09+_discovery.Unit()*.10)));
                _regularWatching+=gap>0?step:-step;}
            int approved=_listing.Tick(tick,fans,sample,_regularWatching,_momentum,participating,audio,presenterStrain);
            if(approved>0)
            {
                int credited=Math.Min(approved,Math.Min(FollowingLimit-Followers,FollowingLimit-New));
                New+=credited;RecommendationFollows+=credited;
            }
            Peak=Math.Max(Peak,Watching);
            if(tick<StreamRules.MinimumFollowerSeconds*StreamRules.TickRate||tick%200!=0)return;
            // An engaged real act (not cursor moves, starting/muting the mic or an idle clock)
            // can introduce an anonymous viewer via a share. Capacity is a numeric storage guard.
            Support(tick,sound);bool qualityPeriod=_engagedInPeriod;_engagedInPeriod=false;
            if(qualityPeriod && sample+Watching>0)
            {
                double positive=(sample+_regularWatching)*(.004+.021*_momentum)*(.25+.75*_standing)*sound*(.5+_growth.Unit());
                // At scale most impressions are repeat exposure. A 5M channel should not
                // gain tens of thousands of NEW followers for every ordinary two-minute segment.
                double novelty=1.0/(1.0+Math.Pow(Math.Max(0,fans)/30000.0,.48));
                int n=Math.Min(FollowingLimit-Followers,Draw(positive*novelty));
                New+=Math.Min(n,FollowingLimit-New);
            }
            if(Followers>0 && (audio!=MicQuality.Normal||_momentum<.15))
            {
                int loss=Draw(Followers*(audio==MicQuality.Clipping?.000045:.0000017));
                Lost+=Math.Min(Math.Min(Followers,loss),FollowingLimit-Lost);
            }
        }
    }
}
