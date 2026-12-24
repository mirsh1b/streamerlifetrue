using System;
using System.Collections.Generic;
namespace StreamerLifeTrue
{
    // Discovery is a source of actual cohort visits. Re-viewing an impression/starting a show
    // doesn't grant followers. A slice can convert once, only after staying to watch real content.
    internal sealed class RecommendationFeed
    {
        private readonly StreamRandom _rng,_editor;
        private readonly double _historySignal;
        private double _interest=.75;
        private int _slot,_established;
        private readonly int[] _recent=new int[4]; // wait 20 s, then decide once
        internal int Watching{get;private set;}
        internal long Visits{get;private set;}
        internal RecommendationFeed(int seed,IReadOnlyList<StreamResult> h)
        {
            _rng=new StreamRandom(unchecked(seed^0x51AC3B67));_editor=new StreamRandom(unchecked(seed^0x255E17C9));if(h==null)return;
            double sum=0,total=0,formats=0;bool games=false,talk=false;
            for(int i=0;i<Math.Min(8,h.Count);i++)
            {
                var r=h[i];if(r==null)continue;
                double weight=Math.Pow(.84,i);total+=weight;
                if(r.Recap==null||r.ElapsedSeconds<=0||r.PeakViewers<=0)continue;
                double density=Math.Min(1,(r.Answers+2.0*r.FpsRounds+r.FormatCorrect)/(1+r.ElapsedSeconds/55.0));
                double watched=Math.Min(1,r.AverageViewers/r.PeakViewers);
                double returns=r.Recap.ReturningViewers/(double)Math.Max(1,r.Recap.DistinctViewers);
                double sample=Math.Min(1,r.ElapsedSeconds/150.0);
                sum+=weight*density*sample*r.NormalSoundFraction*(.36+.40*watched+.24*returns);
                if(r.FpsRounds>0)games=true;else if(r.Answers>=2||r.FormatCorrect>0)talk=true;
            }
            if(games&&talk)formats=.16;
            _historySignal=total==0?0:(sum/total)*(1-Math.Exp(-total/2))*(.88+formats);
        }
        private int Draw(double mean)
        {
            if(mean<=0)return 0;int n=(int)mean;return n+(_rng.Unit()<mean-n?1:0);
        }
        internal int Tick(int tick,double fans,int named,int returning,double momentum,bool action,MicQuality quality,double presenterStrain=0)
        {
            if(tick%1200==100) // independent editorial slots; the 5-second poll does not reroll a viral boost
            {
                double r=_editor.Unit(),strength=_editor.Unit();
                _interest=r<.15?.10+.28*strength:r>.96?2.5+2.5*strength:.45+.95*strength;
            }
            double qualityFactor=quality==MicQuality.Normal?1:quality==MicQuality.Quiet?.08:0;
            double novelty=1/(1+Math.Pow(fans/270000,.53));
            int room=Math.Max(0,ChannelReach.AudienceLimit-returning);
            double leave=(action?.12:.29)+.10*presenterStrain;
            _established-=Draw(_established*leave);
            int present=_established;
            for(int i=0;i<_recent.Length;i++){_recent[i]-=Draw(_recent[i]*leave);present+=_recent[i];}
            // Enforce combined renderer/int capacity without retaining phantom conversion candidates.
            int overflow=Math.Max(0,present-room),drop=Math.Min(overflow,_established);_established-=drop;overflow-=drop;
            for(int i=0;overflow>0&&i<_recent.Length;i++)
            {int at=(_slot+i)%_recent.Length;drop=Math.Min(overflow,_recent[at]);_recent[at]-=drop;overflow-=drop;}
            Watching=Math.Min(room,present);
            int entrants=0;
            if(tick>=StreamRules.MinimumFollowerSeconds*StreamRules.TickRate&&action&&named+returning>0)
                entrants=Math.Min(room-Watching,Draw(_historySignal*(1.5*Math.Sqrt(named)+.015*fans)*novelty*momentum*_interest*qualityFactor));
            Watching+=entrants;Visits+=entrants;
            int stayed=_recent[_slot];_established+=stayed;_recent[_slot]=entrants;_slot=(_slot+1)%_recent.Length;
            if(!action||qualityFactor<1||stayed==0)return 0;
            // Cohort conversion is a subset of that cohort, not free followers from existing visitors.
            return Math.Min(stayed,Draw(stayed*(.040+.079*momentum)*(.50+.5*_rng.Unit())));
        }
    }
}
