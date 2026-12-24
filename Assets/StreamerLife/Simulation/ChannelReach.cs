using System;
namespace StreamerLifeTrue
{
    // The active chat has actual bounded identities. The rest of an established channel is
    // a statistical population, NOT millions of GameObjects, invented user names or DMs.
    // Aggregate followers/viewers never enter named-visitor history; that sample is labelled.
    internal sealed class ChannelReach
    {
        internal const int FollowingLimit=90000000;
        internal const int AudienceLimit=9000000;
        private readonly StreamRandom _discovery,_growth;
        private readonly int _initialNamed,_initialAnonymous;
        private readonly double _standing;
        private long _lastEvidence;
        private double _momentum=.22,_wave=.85;
        internal int Watching{get;private set;}
        internal int Peak{get;private set;}
        internal int New{get;private set;}
        internal int Lost{get;private set;}
        internal int Followers=>_initialAnonymous+New-Lost;
        internal ChannelReach(int seed,int total,int anonymous,double reputation)
        {
            _initialAnonymous=Math.Min(FollowingLimit,Math.Max(0,anonymous));
            _initialNamed=Math.Max(0,total-_initialAnonymous);
            _standing=StreamRules.Clamp(reputation/100,0,1);
            _discovery=new StreamRandom(unchecked(seed^0x31AD68C2));_growth=new StreamRandom(unchecked(seed^0x12AB6E91));
        }
        private int Draw(double expected)
        {
            if(expected<=0)return 0;int whole=(int)Math.Floor(expected);return whole+(_growth.Unit()<expected-whole?1:0);
        }
        internal void Tick(int tick,int sample,long evidence,MicQuality audio)
        {
            if(tick%100!=0)return; // five real seconds, O(1) even at millions
            long delta=evidence-_lastEvidence;_lastEvidence=evidence;
            bool participating=delta>0;
            double sound=audio==MicQuality.Normal?1:audio==MicQuality.Quiet?.48:.31;
            // Events alter likelihood, never guarantee a viral episode. New faces arrive
            // gradually; a poor broadcast can lose real aggregate follows before the next.
            _momentum=StreamRules.Clamp(_momentum*.91+(participating?.135:0),.04,1);
            if(tick%600==0)_wave=StreamRules.Clamp(_wave+(_discovery.Unit()-.50)*.32,.52,1.36);
            double fans=(double)_initialNamed+Followers;
            double returning=fans*(.012+.056*_standing)*(.43+.57*_momentum)*sound*_wave;
            double shared=participating?Math.Min(150000,(sample+Watching)*(.015+.055*_momentum))*_discovery.Unit():0;
            // Named participants have already been counted by AudienceModel.
            int target=(int)Math.Min(AudienceLimit,Math.Max(0,returning+shared-sample));
            int gap=target-Watching;
            if(gap!=0){int step=Math.Min(Math.Abs(gap),Draw(Math.Abs(gap)*(.09+_discovery.Unit()*.10)));
                Watching+=gap>0?step:-step;}
            Peak=Math.Max(Peak,Watching);
            if(tick<StreamRules.MinimumFollowerSeconds*StreamRules.TickRate||tick%200!=0)return;
            // An engaged real act (not cursor moves, starting/muting the mic or an idle clock)
            // can introduce an anonymous viewer via a share. Capacity is a numeric storage guard.
            if(participating && sample+Watching>0)
            {
                double positive=(sample+Watching)*(.004+.021*_momentum)*(.25+.75*_standing)*sound*(.5+_growth.Unit());
                int n=Math.Min(FollowingLimit-Followers,Draw(positive));
                New+=Math.Min(n,FollowingLimit-New);
            }
            if(Followers>0 && (audio!=MicQuality.Normal||_momentum<.15))
            {
                int loss=Draw(Followers*(audio==MicQuality.Clipping?.000013:.0000017));
                Lost+=Math.Min(Math.Min(Followers,loss),FollowingLimit-Lost);
            }
        }
    }
}
