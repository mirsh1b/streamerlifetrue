using System;
using System.Collections.Generic;

namespace StreamerLifeTrue
{
    // Pure fictional sport participant, unrelated to a network player or real equipment.
    // Walks actual court stations and emits scored virtual tag events; a name alone never scores.
    internal sealed class ContourTeammate
    {
        readonly Random random;
        ContourPoint station;
        bool hasStation;
        double stationAge,walkBucket,charge,nextSignal;
        internal string FriendId{get;}
        internal ContourPoint Position{get;private set;}
        internal ContourPoint Center=>Position+new ContourPoint(0,1.15,0);
        internal double Heading{get;private set;}
        internal double PulseFlash{get;private set;}
        internal double Flash{get;private set;}
        internal double Respawn{get;private set;}
        internal double Invulnerable{get;private set;}=1.6;
        internal int Shield{get;private set;}=100;
        internal bool Active=>Respawn<=0;
        internal bool CanReceive=>Active&&Invulnerable<=0;
        internal int Tags{get;private set;}
        internal int Signals{get;private set;}
        internal int Contacts{get;private set;}
        internal int TravelActions{get;private set;}
        internal int Actions=>Signals+TravelActions;
        internal int Losses{get;private set;}
        internal double Travelled{get;private set;}
        internal ContourPoint LastOrigin{get;private set;}
        internal ContourPoint LastContact{get;private set;}
        internal bool LastHit{get;private set;}
        internal ContourTeammate(string friendId,int seed,ContourPoint spawn)
        {
            FriendId=friendId;Position=spawn;Heading=0;
            // Own deterministic random stream; the existing solo match RNG remains untouched.
            unchecked {int identity=seed^0x435452;foreach(char c in friendId)identity=identity*31+c;random=new Random(identity);}
            nextSignal=1.25+random.NextDouble()*.6;
        }
        internal bool AdvanceClock(double dt)
        {
            PulseFlash=Math.Max(0,PulseFlash-3.5*dt);Flash=Math.Max(0,Flash-4*dt);
            Invulnerable=Math.Max(0,Invulnerable-dt);
            if(Active)return false;
            Respawn=Math.Max(0,Respawn-dt);return Active;
        }
        internal void Return(ContourPoint spawn)
        {
            Position=spawn;hasStation=false;stationAge=0;charge=0;Shield=100;Invulnerable=1.6;
        }
        internal bool ReceiveVirtualTag()
        {
            if(!CanReceive)return false;
            Shield-=30;Flash=1;
            if(Shield>0)return false;
            Losses++;Shield=0;Respawn=1.6;hasStation=false;charge=0;return true;
        }
        internal void Scored()=>Tags++;
        static double PlanarSq(ContourPoint a,ContourPoint b)
        {double x=a.X-b.X,z=a.Z-b.Z;return x*x+z*z;}
        static bool FreeActor(ContourPoint p,ContourPoint player,List<ContourBot> others)
        {
            if(PlanarSq(p,player)<.64*.64)return false;
            foreach(var bot in others)if(bot.Active&&PlanarSq(p,bot.Position)<.64*.64)return false;
            return true;
        }
        private void PickStation(ContourMap court,ContourPoint player,List<ContourBot> bots)
        {
            hasStation=false;stationAge=0;
            // Random reachable virtual stations, chosen independently from rival locations.
            // Other moving sport models are simply solid occupants of the court.
            double start=random.NextDouble()*Math.PI*2;
            for(int ring=0;ring<3;ring++)for(int k=0;k<12;k++)
            {
                double a=start+k*Math.PI/6,range=3.3-ring*.78;
                var p=Position+new ContourPoint(Math.Cos(a)*range,0,Math.Sin(a)*range);
                if(!court.Free(p.X,p.Z,.32)||!FreeActor(p,player,bots)||
                    !ContourReposition.WalkableSegment(court,Position,p))continue;
                station=p;hasStation=true;return;
            }
        }
        internal void Walk(ContourMap court,ContourPoint player,List<ContourBot> bots,double dt)
        {
            if(!Active)return;
            stationAge+=dt;
            if(!hasStation){if(stationAge>.35)PickStation(court,player,bots);return;}
            var target=station-Position;double distance=target.Length;
            if(distance<.12||stationAge>2.8){hasStation=false;stationAge=.36;return;}
            var step=target*(Math.Min(distance,dt*2.05)/Math.Max(distance,1e-8));
            var old=Position;
            var x=court.Slide(old,step.X,0,.29);if(!FreeActor(x,player,bots))x=old;
            var z=court.Slide(x,0,step.Z,.29);if(FreeActor(z,player,bots))x=z;
            var delta=x-old;double moved=delta.Length;
            Position=x;
            if(moved<dt*.12){hasStation=false;stationAge=.10;return;}
            Heading=Math.Atan2(delta.X,delta.Z)*180/Math.PI;Travelled+=moved;walkBucket+=moved;
            while(walkBucket>=2.5){walkBucket-=2.5;TravelActions++;}
        }
        // Returns an actual contact with one virtual rival, or -1. The visible ally signal
        // is sampled from this event only; no cosmetic score, no offscreen/AFK reward.
        internal int PlayMarker(ContourMap court,List<ContourBot> bots,double dt)
        {
            if(!Active)return -1;
            int candidate=-1;double distance=81;
            for(int i=0;i<bots.Count;i++)
            {
                var b=bots[i];double sq=PlanarSq(Position,b.Position);
                if(!b.Active||sq>distance||!court.Visible(Center,b.Center))continue;
                candidate=i;distance=sq;
            }
            if(candidate<0){charge=Math.Max(0,charge-dt*.8);return -1;}
            charge+=dt;
            if(charge<nextSignal)return -1;
            charge=0;nextSignal=1.05+random.NextDouble()*.9;
            Signals++;PulseFlash=1;LastOrigin=Center;LastContact=bots[candidate].Center;
            // A local partner is competent, but not a guaranteed solo win or automatic score.
            LastHit=random.NextDouble()<.63;if(!LastHit)return -1;
            Contacts++;return candidate;
        }
    }
}
