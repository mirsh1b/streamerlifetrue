using System;

namespace StreamerLifeTrue
{
    /// <summary>NPC channel program, not the player's career/session. Opening a channel reads the
    /// schedule, it never starts the show, pays the viewer or changes their own match.</summary>
    internal sealed class LocalChannelMatch
    {
        long serial=-1;int simulated,creator=-1;
        internal ContourRound Match {get;private set;}
        internal void Observe(int author,double worldMinutes)
        {
            if(double.IsNaN(worldMinutes)||double.IsInfinity(worldMinutes)||worldMinutes<0)return;
            // Same in-game time gives the same simulated frame for late joins, reopening or reload.
            double seconds=worldMinutes*StreamRules.DurationSeconds/StreamRules.SimulatedMinutesPerFullStream;
            int period=ArenaRules.RoundSeconds+5;long block=(long)Math.Floor(seconds/period);
            int sample=Math.Min(ArenaRules.RoundSeconds*12,(int)((seconds%period)*12));
            if(Match==null||block!=serial||creator!=author||sample<simulated){
                creator=author;serial=block;simulated=0;
                Match=new ContourRound(unchecked(13031+author*311+(int)block*81),author%3,_=>0);
            }
            while(simulated<sample&&!Match.Done){
                int tick=++simulated;double t=tick/12.0;
                Match.Look(Math.Sin(t*.73+author)*2.1,Math.Sin(t*.84)*.3);
                Match.AssistFocus(1.0/12);Match.Advance(1.0/12,Math.Sin(t*.62+author)*.72,Math.Cos(t*.41)*.46);
                if(tick%13==0)Match.Fire();if(Match.Cells==0)Match.ReloadNow();
            }
        }
    }
}
