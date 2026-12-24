using System;
using System.Collections.Generic;

namespace StreamerLifeTrue
{
    internal sealed class ContourBot
    {
        internal ContourPoint Position;
        internal double Phase, TagCharge, Respawn, Flash, Heading;
        internal int Lives,Integrity;
        internal double Obscured,ThinkAt;internal bool Repositioning;internal ContourPoint Peek;
        internal bool Active=>Respawn<=0;
        internal ContourPoint Center => Position+new ContourPoint(0,1.15,0);
    }

    internal readonly struct ContourPulse
    {
        internal readonly bool Fired,Hit,Tagged,Precision;
        internal readonly int Target;
        internal ContourPulse(bool fired,bool hit=false,bool tagged=false,bool precision=false,int target=-1)
        {Fired=fired;Hit=hit;Tagged=tagged;Precision=precision;Target=target;}
    }

    /// <summary>Pure local game rules. Movement, charge telegraphs, collisions and shots only operate
    /// on in-memory fictional geometry. This is not a real-world or external-game system.</summary>
    internal sealed class ContourRound
    {
        internal readonly ContourMap Map;
        internal readonly List<ContourBot> Bots=new List<ContourBot>();
        private readonly int[] ranks=new int[6];
        private readonly Random rand;
        private double sincePulse, invulnerability, reload, simBucket, jumpVelocity, jumpOffset;
        internal double Elapsed {get;private set;}
        internal double Remaining=>Math.Max(0,ArenaRules.RoundSeconds-Elapsed);
        internal double Reload=>reload;
        internal int CellCapacity=>Capacity();
        internal double RechargeProgress=>reload<=0?1:Math.Max(0,Math.Min(1,1-reload/RechargeSeconds));
        private double RechargeSeconds=>.83-Level(ArenaUpgrade.AutoPulse)*.10;
        internal bool Done =>Remaining<=.00001;
        internal ContourTeammate Teammate{get;}
        internal string FriendId=>Teammate?.FriendId;
        internal long FriendInviteNumber{get;}
        internal int FriendTags=>Teammate?.Tags??0;
        internal int PartnerActions=>Teammate?.Actions??0;
        internal int TeammateActionCount=>PartnerActions;
        internal int PlayerTags=>Tags;
        internal int TeamTags=>Tags+FriendTags;
        internal bool TeamWon=>Done&&TeamTags>RivalTags;
        internal bool Won=>TeamWon;
        internal double Yaw,Pitch;
        internal ContourPoint Player{get;private set;}
        internal ContourPoint Eye=>Player+new ContourPoint(0,1.52+jumpOffset,0);
        internal int Tags{get;private set;} internal int RivalTags{get;private set;}
        internal int Shield{get;private set;}=100;
        internal int Cells{get;private set;}=7;
        internal int Shots{get;private set;} internal int Hits{get;private set;}
        internal double PulseFlash=>Math.Max(0,1-sincePulse/.12);
        internal double HurtFlash{get;private set;}
        internal int RivalPulses{get;private set;}
        internal int LastRivalIndex{get;private set;}=-1;
        internal ContourPoint LastRivalOrigin,LastRivalContact;
        internal int Level(ArenaUpgrade upgrade)=>ranks[(int)upgrade];

        internal ContourRound(int seed,int tier,Func<ArenaUpgrade,int> read,string friendId=null,long friendInviteNumber=0)
        {
            rand=new Random(seed);Map=new ContourMap(tier);ApplyMods(read);
            Player=new ContourPoint(0,0,-Map.HalfZ+1.4);Cells=Capacity();sincePulse=5;invulnerability=1.6;
            for(int i=0;i<Map.BotCount;i++)Bots.Add(new ContourBot { Position=FindOpenSpawn(Map.Spawn(i,0),i,true),Phase=rand.NextDouble()*4,
                TagCharge=-rand.NextDouble()*1.7,Integrity=2 });
            foreach(var bot in Bots){var d=Eye-bot.Center;bot.Heading=Math.Atan2(d.X,d.Z)*180/Math.PI;}
            if(!string.IsNullOrWhiteSpace(friendId)&&friendId.Length<=64){
                // Bind accepted invite identity to the immutable match. A previous finished
                // Nika round is not evidence for a fresh Nika invite with a different ticket.
                FriendInviteNumber=Math.Max(0,friendInviteNumber);
                Teammate=new ContourTeammate(friendId,seed,FindOpenSpawn(new ContourPoint(.95,0,-Map.HalfZ+1.75),-1,true));
            }
        }
        internal void ApplyMods(Func<ArenaUpgrade,int> read)
        {
            for(int i=0;i<ranks.Length;i++)ranks[i]=Math.Max(0,Math.Min(ArenaRules.MaxUpgradeLevel,read((ArenaUpgrade)i)));
        }
        internal void Look(double x,double y)
        {
            if(Done)return;
            Yaw=(Yaw+x)%360;Pitch=Math.Max(-65,Math.Min(65,Pitch+y));
        }
        internal void Jump(){if(!Done&&jumpOffset<=0.00001)jumpVelocity=4.5;}
        private int Capacity()=>7+Level(ArenaUpgrade.AutoPulse)*4;
        internal void ReloadNow(){if(!Done&&reload<=0&&Cells<Capacity())reload=RechargeSeconds;}
        internal ContourPoint Forward
        {
            get {
                double y=Yaw*Math.PI/180,p=Pitch*Math.PI/180,c=Math.Cos(p);
                return new ContourPoint(Math.Sin(y)*c,Math.Sin(p),Math.Cos(y)*c);
            }
        }

        // Fixed steps make strafes and bot exposure independent of frame rate. A paused or hidden
        // PC receives no active delta. Mouse look is an input delta, not multiplied by frame time.
        internal void Advance(double active,double side,double forward)
        {
            if(Done||double.IsNaN(active)||double.IsInfinity(active)||active<=0)return;
            simBucket+=Math.Min(active,ArenaRules.RoundSeconds-Elapsed);
            const double step=1.0/60;
            while(simBucket+1e-8>=step&&!Done){Tick(step,side,forward);simBucket-=step;}
        }
        private void Tick(double dt,double side,double ahead)
        {
            Elapsed=Math.Min(ArenaRules.RoundSeconds,Elapsed+dt);
            sincePulse+=dt;invulnerability=Math.Max(0,invulnerability-dt);
            HurtFlash=Math.Max(0,HurtFlash-dt*3);
            if(reload>0){reload=Math.Max(0,reload-dt);if(reload<=0)Cells=Capacity();}
            jumpOffset=Math.Max(0,jumpOffset+jumpVelocity*dt);
            jumpVelocity=jumpOffset>0?jumpVelocity-12*dt:0;
            double length=Math.Sqrt(side*side+ahead*ahead);if(length>1){side/=length;ahead/=length;}
            double speed=3.45*(1+.15*Level(ArenaUpgrade.Turbo)),y=Yaw*Math.PI/180;
            double dx=(Math.Cos(y)*side+Math.Sin(y)*ahead)*dt*speed;
            double dz=(Math.Cos(y)*ahead-Math.Sin(y)*side)*dt*speed;
            var oldPlayer=Player;Player=WalkWithActors(Player,dx,dz);
            bool actuallyMoving=(Player-oldPlayer).Length>dt*1.6;
            if(Teammate!=null){
                if(Teammate.AdvanceClock(dt))
                    Teammate.Return(FindOpenSpawn(new ContourPoint(.95,0,-Map.HalfZ+1.75),-1,true,false));
                Teammate.Walk(Map,Player,Bots,dt);
                int marker=Teammate.PlayMarker(Map,Bots,dt);
                if(marker>=0){
                    var scored=Bots[marker];scored.Flash=1;scored.Integrity--;scored.TagCharge-=.25;
                    if(scored.Integrity<=0){Teammate.Scored();scored.Respawn=1.1;scored.TagCharge=-1;}
                }
            }
            for(int i=0;i<Bots.Count;i++){
                var b=Bots[i];b.Flash=Math.Max(0,b.Flash-dt*4);
                if(!b.Active){
                    b.Respawn-=dt;
                    if(b.Active){b.Position=FindOpenSpawn(Map.Spawn(i,++b.Lives),i,true);b.Repositioning=false;b.Obscured=0;b.Integrity=2;b.TagCharge=-1.05;}
                    else continue;
                }
                // Gracefully turn around instead of walking through pillars or exiting the playfield.
                double turn=Math.Sin(Elapsed*.64+b.Phase)*.5+b.Phase+b.Lives*.29;
                bool direct=Map.Visible(b.Center,Eye);
                b.Obscured=direct?0:b.Obscured+dt;
                if(direct)b.Repositioning=false;
                if(!b.Repositioning&&b.Obscured>.62&&Elapsed>=b.ThinkAt){
                    b.ThinkAt=Elapsed+.72+i*.029;
                    b.Repositioning=ContourReposition.Pick(Map,b.Position,Eye,b.Phase,out b.Peek);
                }
                double mx=Math.Cos(turn)*(1.02+i*.03),mz=Math.Sin(turn)*.64;
                if(b.Repositioning){
                    var step=b.Peek-b.Position;
                    if(step.Length<.19){b.Repositioning=false;}else{mx=step.X/step.Length*1.52;mz=step.Z/step.Length*1.52;}
                }
                var m=Map.Slide(b.Position,mx*dt,mz*dt,.30);
                if((m-Player).Length<.64||(Teammate!=null&&Teammate.Active&&PlanarSquared(m,Teammate.Position)<BodyGap*BodyGap))m=b.Position;
                for(int j=0;j<Bots.Count;j++)if(j!=i&&Bots[j].Active&&(m-Bots[j].Position).Length<.62){m=b.Position;break;}
                if((m-b.Position).Length<.004)b.Phase+=.86;
                b.Position=m;
                bool sight=Map.Visible(b.Center,Eye);
                bool playerAvailable=sight&&invulnerability<=0;
                bool partnerAvailable=Teammate!=null&&Teammate.CanReceive&&Map.Visible(b.Center,Teammate.Center);
                // Alternate eligible virtual sport participants instead of taking every point
                // from the real player's scoreboard. Both have a visible 100-point shield.
                bool partnerTurn=partnerAvailable&&(!playerAvailable||(RivalPulses+i)%3==0);
                var destination=partnerTurn?Teammate.Center:Eye;
                var toward=destination-b.Center;b.Heading=Math.Atan2(toward.X,toward.Z)*180/Math.PI;
                if(playerAvailable||partnerAvailable)
                    b.TagCharge+=dt*(partnerTurn?.46:actuallyMoving?.33:.64)*(1+Map.Tier*.035);
                else b.TagCharge=Math.Max(-1.3,b.TagCharge-dt*.72);
                if(b.TagCharge<1)continue;
                b.TagCharge=-.5-rand.NextDouble()*.65;
                LastRivalIndex=i;LastRivalOrigin=b.Center;LastRivalContact=destination;RivalPulses++;
                if(partnerTurn){
                    if(Teammate.ReceiveVirtualTag())RivalTags++;
                    continue;
                }
                Shield-=30;HurtFlash=1;
                if(Shield>0)continue;
                RivalTags++;Shield=100;invulnerability=2.2;Player=FindOpenSpawn(new ContourPoint(0,0,-Map.HalfZ+1.4),-1,false);
                jumpOffset=jumpVelocity=0;
            }
        }

        private const double BodyGap=.64;
        private bool ClearActor(ContourPoint p,int ignore,bool avoidPlayer,bool avoidFriend=true)
        {
            if(avoidPlayer&&PlanarSquared(p,Player)<BodyGap*BodyGap)return false;
            if(avoidFriend&&Teammate!=null&&Teammate.Active&&PlanarSquared(p,Teammate.Position)<BodyGap*BodyGap)return false;
            for(int i=0;i<Bots.Count;i++){
                var bot=Bots[i];if(i==ignore||!bot.Active)continue;
                if(PlanarSquared(p,bot.Position)<BodyGap*BodyGap)return false;
            }
            return true;
        }
        private static double PlanarSquared(ContourPoint a,ContourPoint b)
        {double x=a.X-b.X,z=a.Z-b.Z;return x*x+z*z;}
        private ContourPoint WalkWithActors(ContourPoint from,double dx,double dz)
        {
            // Resolve world geometry AND actors independently on each axis. A diagonal movement
            // can still slide along a robot rather than tunnelling through it or sticking in place.
            var x=Map.Slide(from,dx,0,.29);if(!ClearActor(x,-1,false))x=from;
            var z=Map.Slide(x,0,dz,.29);return ClearActor(z,-1,false)?z:x;
        }
        private ContourPoint FindOpenSpawn(ContourPoint preferred,int except,bool avoidPlayer,bool avoidFriend=true)
        {
            if(Map.Free(preferred.X,preferred.Z,.34)&&ClearActor(preferred,except,avoidPlayer,avoidFriend))return preferred;
            for(int ring=1;ring<=4;ring++)for(int n=0;n<16;n++){
                double angle=(n+Math.Max(0,except)*3)*Math.PI/8,r=ring*.74;
                var point=new ContourPoint(preferred.X+r*Math.Cos(angle),0,preferred.Z+r*Math.Sin(angle));
                if(Map.Free(point.X,point.Z,.34)&&ClearActor(point,except,avoidPlayer,avoidFriend))return point;
            }
            // Six bounded arenas and <=8 actors always have a free grid site; search deterministically
            // instead of spawning through a character when several are clustered at the preferred site.
            for(double z=Map.HalfZ-.7;z>-Map.HalfZ+.4;z-=.9)for(double x=-Map.HalfX+.7;x<Map.HalfX-.4;x+=.9){
                var site=new ContourPoint(x,0,z);
                if(Map.Free(x,z,.34)&&ClearActor(site,except,avoidPlayer,avoidFriend))return site;
            }
            return preferred;
        }

        internal ContourPoint VisualEndpoint()
        {
            // Cosmetic pulse tip. Actual scoring always uses Fire(), never a tracing effect.
            double rad=Math.PI/180,cp=Math.Cos(Pitch*rad);
            var d=new ContourPoint(Math.Sin(Yaw*rad)*cp,Math.Sin(Pitch*rad),Math.Cos(Yaw*rad)*cp);
            var eye=Eye;double near=0,far=40;
            for(int i=0;i<12;i++){
                double mid=(near+far)*.5;var p=eye+d*mid;
                bool blocked=p.Y<=.03||Math.Abs(p.X)>Map.HalfX||Math.Abs(p.Z)>Map.HalfZ||!Map.Visible(eye,p);
                if(blocked)far=mid;else near=mid;
            }
            return eye+d*near;
        }
        internal void AssistFocus(double dt)
        {
            int rank=Level(ArenaUpgrade.AimAssist);if(rank==0||dt<=0||Done)return;
            double best=1e6,targetYaw=Yaw,targetPitch=Pitch;
            foreach(var b in Bots){
                if(!b.Active||!Map.Visible(Eye,b.Center))continue;
                var d=b.Center-Eye;
                double yaw=Math.Atan2(d.X,d.Z)*180/Math.PI;
                double pitch=Math.Atan2(d.Y,Math.Sqrt(d.X*d.X+d.Z*d.Z))*180/Math.PI;
                double dx=(yaw-Yaw+540)%360-180,dy=pitch-Pitch;
                double e=dx*dx+dy*dy,cone=2.8+rank*2.7;
                if(e>cone*cone||e>=best)continue;
                best=e;targetYaw=Yaw+dx;targetPitch=pitch;
            }
            if(best<1e6){double k=1-Math.Exp(-dt*(2.5+rank*1.65));Look((targetYaw-Yaw)*k,(targetPitch-Pitch)*k);}
        }

        internal ContourPulse Fire()
        {
            if(Done||reload>0||sincePulse<.25-Level(ArenaUpgrade.AutoPulse)*.035)return default;
            if(Cells<=0){ReloadNow();return default;}
            Cells--;Shots++;sincePulse=0;
            var ray=Forward;int target=-1;double nearest=double.MaxValue,selectedVertical=0;
            for(int i=0;i<Bots.Count;i++){
                var b=Bots[i];if(!b.Active)continue;
                var c=b.Center-Eye;double distance=c.Dot(ray);if(distance<=0||distance>=nearest)continue;
                var rejection=c-ray*distance;
                double lateral=Math.Sqrt(rejection.X*rejection.X+rejection.Z*rejection.Z);
                double extra=distance*.009*Level(ArenaUpgrade.AimAssist);
                double radius=.39+.09*Level(ArenaUpgrade.WidePulse)+extra;
                if(lateral>radius||Math.Abs(rejection.Y)>.72+extra)continue;
                bool visible=Map.Visible(Eye,b.Center);
                if(!visible && (Level(ArenaUpgrade.Rebound)==0||distance>5+3*Level(ArenaUpgrade.Rebound)))continue;
                target=i;nearest=distance;selectedVertical=-rejection.Y;
            }
            if(target<0)return new ContourPulse(true);
            var bot=Bots[target];bool precise=selectedVertical>.28;
            Hits++;bot.Flash=1;bot.TagCharge-=.35;
            bot.Integrity-=precise?2:1;
            if(bot.Integrity>0)return new ContourPulse(true,true,false,precise,target);
            Tags++;bot.Respawn=1.1;bot.TagCharge=-1;
            return new ContourPulse(true,true,true,precise,target);
        }
    }
}
