using System;
using System.Collections.Generic;
using System.Numerics;
using V3 = System.Numerics.Vector3;

namespace StreamerLifeTrue
{
    // Tests the exact production solver/policy, not UnityEngine or PhysX. The analytical blocker
    // expands boxes by a 95 mm eye envelope (conservative around corners). Unity play mode is still required.
    internal static class PlayerChecks
    {
        readonly struct Box
        {
            readonly V3 min,max;
            public Box(V3 center,V3 half) { min=center-half;max=center+half; }
            public bool Blocks(V3 a,V3 b,float guard=.095f)
            {
                V3 d=b-a; float t0=0,t1=1;
                return Axis(a.X,d.X,min.X-guard,max.X+guard,ref t0,ref t1)&&
                    Axis(a.Y,d.Y,min.Y-guard,max.Y+guard,ref t0,ref t1)&&
                    Axis(a.Z,d.Z,min.Z-guard,max.Z+guard,ref t0,ref t1);
            }
            static bool Axis(float o,float delta,float low,float high,ref float t0,ref float t1)
            {
                if(Math.Abs(delta)<.00001f)return o>=low&&o<=high;
                float first=(low-o)/delta,second=(high-o)/delta;
                t0=Math.Max(t0,Math.Min(first,second));t1=Math.Min(t1,Math.Max(first,second));
                return t0<=t1;
            }
        }
        static readonly V3 Seat=new V3(0,1.205f,-.765f),Right=V3.UnitX,Forward=V3.UnitZ;
        static readonly List<Box> Desk=new List<Box> {
            // Scale and coordinates correspond to the workstation's actual BoxColliders in desk-local space.
            new Box(new V3(0,.728f,0),new V3(.700f,.0125f,.350f)),
            new Box(new V3(0,.456f,-.77f),new V3(.25f,.0425f,.235f)),
            new Box(new V3(0,.819f,-1.013f),new V3(.2325f,.30f,.05f)),
            new Box(new V3(0,1.0221f,.139f),new V3(.295f,.176f,.0365f)),
            new Box(new V3(.466f,.234f,.055f),new V3(.107f,.234f,.221f))
        };
        static int tests;
        static void Assert(bool ok,string label) { if(!ok)throw new Exception(label);tests++; }
        static bool Clear(V3 a,V3 b,List<Box> set)
        {foreach(var box in set)if(box.Blocks(a,b))return false;return true;}
        static bool Inspect(V3 a,V3 b,List<Box> blockers,out int points)
        {
            points=0;bool planned=SeatPathSolver.Plan(a,b,Seat,Right,Forward,(x,y)=>Clear(x,y,blockers),out var route,out var length);
            if(!planned)return false;points=route.Count;
            Assert(V3.Distance(route[0],a)<.00001f&&V3.Distance(route[route.Count-1],b)<.00001f,"endpoints preserved");
            float sum=0;
            for(int i=1;i<route.Count;++i)
            {
                Assert(Clear(route[i-1],route[i],blockers),"every emitted arc segment is clear");
                sum+=V3.Distance(route[i-1],route[i]);
            }
            Assert(Math.Abs(sum-length)<.00001f,"distance follows actual emitted path");return true;
        }

        static void FridgeReachChecks()
        {
            // Exact authored cabinet slab/side bounds in HomeFurniture.BindFridge. The pure
            // ray check has no 95 mm eye-collider guard: it's the actual first-hit sight line.
            var solids=new List<Box>{
                new Box(new V3(-1.854f,.41f,1.35f),new V3(.0175f,.41f,.255f)),
                new Box(new V3(-1.61f,.41f,1.102f),new V3(.26f,.41f,.0185f)),
                new Box(new V3(-1.61f,.41f,1.598f),new V3(.26f,.41f,.0185f))};
            foreach(float y in new[]{.065f,.32f,.55f,.795f})solids.Add(new Box(new V3(-1.61f,y,1.35f),new V3(.25f,.013f,.235f)));
            var hinge=new V3(-1.369f,0,1.095f);var panel=new Box(new V3(.030f,.431f,.255f),new V3(.0275f,.3675f,.259f));
            var inverse=Quaternion.Inverse(Quaternion.CreateFromAxisAngle(V3.UnitY,85f*(float)Math.PI/180));
            // Reproduce the dead ray from the old deeper slot, then prove the physical row
            // is accessible from standing positions inside the same one-metre reach.
            var old=new V3(-1.55f,.590f,1.35f);
            var oldEye=old+new V3(.72f,1.675f-old.Y,0);
            Assert(solids.Exists(b=>b.Blocks(oldEye,old,0)),"old deep slot ray intersects an authored shelf");
            var shelf=new V3(FridgeAccessGeometry.ShelfX,FridgeAccessGeometry.ShelfY,FridgeAccessGeometry.ShelfZ);
            for(int i=0;i<3;i++)
            {
                var target=shelf+new V3(FridgeAccessGeometry.PortionDepth(i),FridgeAccessGeometry.PortionY,-FridgeAccessGeometry.PortionLateral(i));
                Assert(target.X+.09f<-1.3665f&&target.X-.055f>-1.8365f,"visual tray and utensil fit inside closed chamber");
                int viable=0;
                foreach(float depth in new[]{.64f,.74f,.84f,.94f})
                    foreach(float off in new[]{0f,-.12f,.12f,-.24f,.24f})
                    {
                        var eye=shelf+new V3(depth,1.675f-shelf.Y,-off);
                        if(!FridgeAccessGeometry.WithinReach(eye.X-shelf.X,eye.Z-shelf.Z)||V3.Distance(eye,target)>1.8f)continue;
                        if(solids.Exists(b=>b.Blocks(eye,target,0)))continue;
                        if(panel.Blocks(V3.Transform(eye-hinge,inverse),V3.Transform(target-hinge,inverse),0))continue;
                        // Conservatively reject stand poses whose 255mm body would touch the open
                        // leaf in plan. Actual floor/wall capsule casts stay in the native gate.
                        var body=V3.Transform(new V3(eye.X,.431f,eye.Z)-hinge,inverse);
                        if(panel.Blocks(body,body,.255f))continue;
                        viable++;
                    }
                Assert(viable>=2,"each real portion has more than one unoccluded reachable standing ray in the authored cabinet");
            }
            Assert(FridgeAccessGeometry.WithinReach(.8f,.6f)&&!FridgeAccessGeometry.WithinReach(1.001f,0),
                "no acceptance-distance relaxation");
        }

        static int Main()
        {
            FridgeReachChecks();
            var focusApproach=new SeatedMonitorApproach();
            foreach(int rate in new[]{12,30,60,144,300})
            {
                focusApproach.Begin();
                Assert(!focusApproach.Tick(0,false)&&!focusApproach.Tick(float.NaN,false),"paused/corrupt delta cannot create full-screen transition");
                int completed=0;double at=0;
                for(int frame=0;frame<rate;frame++)if(focusApproach.Tick(1f/rate,false)){completed++;at=(frame+1)/(double)rate;}
                Assert(completed==1&&at>=.229&&at<.23+1.01/rate&&!focusApproach.Active,"one completed approach at actual elapsed frame, never immediate");
                focusApproach.Begin();focusApproach.Tick(.05f,false);focusApproach.Cancel();
                Assert(!focusApproach.Tick(1,false)&&!focusApproach.Active,"F2 reversal or focus loss cancels delayed switch");
            }
            focusApproach.Begin();Assert(focusApproach.Tick(0,true)&&!focusApproach.Tick(0,true),"reduced motion is immediate and singular");
            foreach(var kind in new[]{HomeGestureKind.Take,HomeGestureKind.Eat,HomeGestureKind.Sleep})
            foreach(bool reducedMotion in new[]{false,true})foreach(float rate in new[]{15f,60f,144f,300f})
            {
                var g=new HomeGesture();g.Start(kind);
                Assert(!g.Step(0,reducedMotion)&&!g.Step(float.NaN,reducedMotion)&&g.Phase==0,"paused or invalid dt never commits");
                int milestones=0;
                for(int frame=0;frame<rate*4;frame++)if(g.Step(1/rate,reducedMotion))milestones++;
                Assert(milestones==1&&g.Phase==1&&g.Committed,"one persistent action per complete gesture");
                g.Start(kind);g.Step(.01f,reducedMotion);g.Stop();
                Assert(!g.Step(1,reducedMotion)&&!g.Committed&&g.Kind==HomeGestureKind.None,"cancel before contact does not spend food or time");
                g.Start(kind);while(!g.Committed)g.Step(.01f,reducedMotion);g.Stop();
                Assert(!g.Step(1,reducedMotion),"cancel after contact cannot fire a second transaction");
            }
            var head=new SeatLookModel();
            foreach(bool physical in new[]{false,true})foreach(bool captured in new[]{false,true})
            foreach(bool popup in new[]{false,true})foreach(bool typing in new[]{false,true})foreach(bool looking in new[]{false,true})
            {
                bool permitted=physical&&!captured&&!popup&&!typing;
                Assert(SeatLookModel.MayUseWheel(physical,captured,popup,typing,looking)==(permitted&&looking),"wheel belongs to camera only in free-look");
                foreach(bool pressed in new[]{false,true})
                    Assert(SeatLookModel.LookAfterPress(looking,pressed,physical,captured,popup,typing)==(permitted&&(pressed!=looking)),
                        "RMB press toggles once; app capture/typing/popup/direct view never acquires head-look");
            }
            bool free=SeatLookModel.LookAfterPress(false,true,true,false,false,false);
            Assert(free,"RMB edge starts looking");
            for(int i=0;i<240;i++)free=SeatLookModel.LookAfterPress(free,false,true,false,false,false);
            Assert(free,"release and 240 idle frames preserve the toggled mode");
            Assert(!SeatLookModel.LookAfterPress(free,true,true,false,false,false),"second RMB edge returns cursor");
            head.Turn(1000,-1000,4);head.Turn(1000,-1000,4);Assert(head.Yaw==108&&head.Pitch==54,"bounded head turn");
            head.Turn(float.NaN,0,1);head.Wheel(float.PositiveInfinity);Assert(head.Yaw==108&&head.DesiredLean==0,"ignore nonfinite input");
            head.Wheel(9999);Assert(head.DesiredLean==SeatLookModel.Near,"physical approach limit");
            foreach(int hz in new[]{15,30,60,144,300})
            {float pos=0;for(int i=0;i<hz;i++){float next=head.Step(pos,1f/hz,false);Assert(next>=pos&&next<=head.DesiredLean,"no lean overshoot");pos=next;}
             Assert(Math.Abs(pos-SeatLookModel.Near)<.00026f,"equivalent real time across frame rates");}
            head.BlockAt(.04f);Assert(head.Step(.04f,.1f,false)==.04f,"blocked camera does not hammer colliders");
            head.Wheel(-9999);Assert(head.DesiredLean==SeatLookModel.Far&&head.Step(.04f,.01f,true)==SeatLookModel.Far,"bounded retreat/reduced motion");
            head.Reset();Assert(head.DesiredLean==0&&head.Pitch==0&&head.Yaw==0,"new seat starts neutral");
            V3[] approaches = {new V3(-.72f,1.675f,-1.2f),new V3(.72f,1.675f,-1.2f),
                new V3(0,1.675f,-1.55f),new V3(-.92f,1.675f,-.65f),new V3(.92f,1.675f,-.65f)};
            int rounds=0;
            foreach(var approach in approaches)
            {
                Assert(Inspect(approach,Seat,Desk,out _),"enter from proposed approach");
                Assert(Inspect(Seat,approach,Desk,out _),"return from chair to free approach");rounds++;
            }
            var pivot=new V3(0,1.42f,-1.20f);
            var barrier=new List<Box>(Desk){new Box(pivot,new V3(.15f,.12f,.092f))};
            var start=new V3(0,1.65f,-1.63f);
            Assert(!Clear(start,Seat,barrier),"direct path intentionally blocked");
            Assert(Inspect(start,Seat,barrier,out var points)&&points>2,"a genuinely clear multi-point detour");
            var wall=new List<Box>{new Box(new V3(0,1.4f,-1.28f),new V3(20,4,.10f))};
            Assert(!Inspect(start,Seat,wall,out _),"no route through an unbroken wall");
            var occupied=new List<Box>{new Box(Seat,new V3(.2f,.2f,.2f))};
            Assert(!Inspect(start,Seat,occupied,out _),"do not land inside an object");

            Assert(ApartmentInputPolicy.ActiveFrameSeconds(0f)==0f&&ApartmentInputPolicy.ActiveFrameSeconds(.016f)==.016f,
                "ordinary rendered frame is credited once exactly");
            Assert(!ApartmentInputPolicy.IsLongFrameGap(1f)&&ApartmentInputPolicy.ActiveFrameSeconds(1f)==1f&&
                !ApartmentInputPolicy.IsLongFrameGap(1.001f)&&ApartmentInputPolicy.ActiveFrameSeconds(1.001f)==1f,
                "crossing one second is slow rendering, not an automatic pause or catch-up");
            Assert(!ApartmentInputPolicy.IsLongFrameGap(4.999f)&&ApartmentInputPolicy.ActiveFrameSeconds(4.999f)==1f&&
                ApartmentInputPolicy.IsLongFrameGap(5f)&&ApartmentInputPolicy.ActiveFrameSeconds(5f)==0f,
                "only a real five-second discontinuity pauses; no gap credit");
            Assert(ApartmentInputPolicy.ActiveFrameSeconds(float.NaN)==0f&&ApartmentInputPolicy.ActiveFrameSeconds(float.PositiveInfinity)==0f&&
                ApartmentInputPolicy.ActiveFrameSeconds(-.2f)==0f,"nonfinite or negative elapsed values never credit time");
            float[] rendered={.016f,1.12f,1.35f,2.1f,.015f,5.1f,.033f};
            float credits=0f;
            foreach(float actual in rendered)credits+=ApartmentInputPolicy.ActiveFrameSeconds(actual);
            Assert(Math.Abs(credits-3.064f)<.0001f,"multiple slow render frames and one long gap grant only bounded active seconds, no later catch-up");

            int combinations=0;
            foreach(ApartmentMode m in Enum.GetValues(typeof(ApartmentMode)))
            foreach(bool focus in new[]{false,true})
            foreach(bool menu in new[]{false,true})
            foreach(bool title in new[]{false,true})
            foreach(bool capture in new[]{false,true})
            foreach(bool livePause in new[]{false,true})
            {
                var policy=new ApartmentInputPolicy(m,focus,menu,title,capture,livePause);
                if(!focus||menu)Assert(!policy.LockPointer&&!policy.AllowStreamTime&&!policy.DesktopEnabled&&policy.DesktopSuspended,"modal/OS focus wins");
                if(m!=ApartmentMode.Computer)Assert(!policy.DesktopEnabled&&policy.AllowStreamTime==(focus&&!menu),
                    "walking/seating/exiting keep exactly the world-active stream clock but no PC input");
                if(focus&&!menu)Assert(!policy.DesktopSuspended,"physical monitor stays alive throughout active world modes");
                if(m==ApartmentMode.Computer&&focus&&!menu)
                {
                    Assert(policy.DesktopEnabled,"computer can accept UI or game input");
                    Assert(policy.LockPointer==(capture&&!livePause),"only live match takes mouse");
                    Assert(policy.AllowStreamTime==!livePause,"pause freezes stream clock");
                }
                if(!focus)Assert(policy.PauseAudio,"OS focus loss silences world");
                combinations++;
            }
            // The actual 26-inch display is tilted by 3° and above the keyboard. An ideal 2D screen
            // drawn over it must not cover the bezel or extend past the viewport at either corner.
            var centre=new V3(0,1.0282f-1.205f,.1135f+.765f);
            float tilt=3f*(float)Math.PI/180f;
            var panelUp=new V3(0,(float)Math.Cos(tilt),(float)Math.Sin(tilt));
            foreach(float aspect in new[]{16f/9f,4f/3f,21f/9f})
            {
                var fit=MonitorViewport.Calculate(centre,V3.UnitX,panelUp,aspect);
                float tan=(float)Math.Tan(fit.Fov*Math.PI/360);
                var r=V3.Normalize(V3.Cross(V3.UnitY,fit.Gaze));var u=V3.Normalize(V3.Cross(fit.Gaze,r));
                float coverX=Math.Min(MonitorViewport.MaxWidth,MonitorViewport.MaxHeight*MonitorViewport.Aspect/aspect);
                float coverY=Math.Min(MonitorViewport.MaxHeight,MonitorViewport.MaxWidth*aspect/MonitorViewport.Aspect);
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)
                {
                    var corner=centre+x*.289f*V3.UnitX+y*(.289f/MonitorViewport.Aspect)*panelUp;
                    float z=V3.Dot(corner,fit.Gaze), nx=Math.Abs(V3.Dot(corner,r)/(z*tan*aspect)),ny=Math.Abs(V3.Dot(corner,u)/(z*tan));
                    Assert(nx>coverX&&ny>coverY,"overlay entirely inside physical display");
                    Assert(nx<.985f&&ny<.985f,"all physical corners and room margin visible");
                }
            }
            // World-canvas mode on several monitor/window shapes and actual seat geometry.
            foreach(float aspect in new[]{4f/3f,16f/10f,16f/9f,21f/9f,32f/9f})
            foreach(int height in new[]{540,720,900,1080,1440,2160})
            {
                var fit=MonitorViewport.CalculatePhysical(centre,V3.UnitX,panelUp,aspect,height);
                var focus=MonitorViewport.Calculate(centre,V3.UnitX,panelUp,aspect);
                Assert(fit.Fov>=focus.Fov&&fit.Fov<=82,"physical view visibly wider than direct focus");
                Assert(V3.Distance(fit.Gaze,focus.Gaze)<.00001f,"same gaze, no seat movement");
                float tan=(float)Math.Tan(fit.Fov*Math.PI/360);
                var r=V3.Normalize(V3.Cross(V3.UnitY,fit.Gaze));var u=V3.Normalize(V3.Cross(fit.Gaze,r));
                float sx=0,sy=0;
                for(int signX=-1;signX<=1;signX+=2)for(int signY=-1;signY<=1;signY+=2)
                {
                    var q=centre+signX*.289f*V3.UnitX+signY*(.289f/MonitorViewport.Aspect)*panelUp;
                    float z=V3.Dot(q,fit.Gaze), nx=Math.Abs(V3.Dot(q,r)/(z*tan*aspect)),ny=Math.Abs(V3.Dot(q,u)/(z*tan));
                    sx=Math.Max(sx,nx);sy=Math.Max(sy,ny);
                    Assert(nx<=.831f&&ny<=.741f,"world glass never clips and surroundings remain");
                    Assert(z>0,"screen always in front of camera");
                }
                Assert(sx>.18f&&sy>.45f,"physical monitor preserves a usable size");
                if(Math.Abs(aspect-16f/9)<.001f&&height==720)Assert(sy>.69f,"readable physical view at 720p");
                if(Math.Abs(aspect-16f/9)<.001f&&height==1080)Assert(sy>.57f&&sy<.61f,"room context at 1080p");
            }
            // The whole-desk cloth raises keyboard, monitor and its real screen by 3.05 mm.
            foreach(float aspect in new[]{4f/3f,16f/9f,21f/9f})
            {
                var lifted=centre+new V3(0,.00305f,0);
                var a=MonitorViewport.CalculatePhysical(centre,V3.UnitX,panelUp,aspect,1080);
                var b=MonitorViewport.CalculatePhysical(lifted,V3.UnitX,panelUp,aspect,1080);
                Assert(V3.Distance(a.Gaze,b.Gaze)>.001f&&V3.Distance(a.Gaze,b.Gaze)<.005f,"retarget slightly to real raised monitor- not position");
                Assert(Math.Abs(b.Fov-a.Fov)<.2f,"small height difference preserves physical legibility");
            }
            var zoom=new SeatedViewMotion();
            foreach(int hz in new[]{30,60,144,240})
            {
                zoom.Aim(34,22,false);float last=34;
                for(int frame=0;frame<100&&zoom.Active;frame++){
                    float v=zoom.Advance(1f/hz);Assert(v<=last+.00001f&&v>=22,"zoom in monotonic without overshoot");last=v;
                }
                Assert(!zoom.Active&&Math.Abs(zoom.Current-22)<.0001f,"arrives in all frame rates");
                zoom.Aim(22,34,false);float midway=zoom.Advance(.07f);Assert(midway>22&&midway<34,"smooth return");
                zoom.Aim(midway,24,false);Assert(zoom.Current==midway,"rapid reversal starts exactly at shown FOV");
                while(zoom.Active)zoom.Advance(.03f);
                Assert(zoom.Current==24,"reversal converges");
                zoom.Aim(24,38,true);Assert(!zoom.Active&&zoom.Current==38,"reduced motion is immediate");
                zoom.Aim(38,23,false);zoom.Advance(.05f,true);Assert(!zoom.Active&&zoom.Current==23,"reduced motion enabled during transition");
            }
            foreach(ApartmentMode m in Enum.GetValues(typeof(ApartmentMode)))
            foreach(bool started in new[]{false,true})foreach(bool windowFocus in new[]{false,true})foreach(bool paused in new[]{false,true})
                Assert(SeatedViewPolicy.MayToggle(m,started,windowFocus,paused)==(m==ApartmentMode.Computer&&started&&windowFocus&&!paused),"mode switch gated by real seat and active window");
            foreach(bool captured in new[]{false,true})foreach(bool focusView in new[]{false,true})foreach(bool popup in new[]{false,true})foreach(bool typing in new[]{false,true})
                Assert(SeatedViewPolicy.Escape(captured,focusView,popup,typing)==(!captured&&!popup&&!typing&&focusView?SeatedEscape.PhysicalView:SeatedEscape.Desktop),"correct single Esc layer including real typing owner");
            // Compare cached path samples against the exact former per-frame distance algorithm.
            Assert(SeatPathSolver.Plan(start,Seat,Seat,Right,Forward,(x,y)=>Clear(x,y,barrier),out var route,out var length),"sample real checked detour");
            var sampler=new SeatDistanceSampler(route,length);
            for(int i=0;i<=200;i++)
            {
                float t=i/200f,remaining=length*t;V3 prior=route[route.Count-1];
                for(int j=1;j<route.Count;j++)
                {
                    float extent=V3.Distance(route[j-1],route[j]);
                    if(remaining<=extent&&extent>.00001f){prior=V3.Lerp(route[j-1],route[j],remaining/extent);break;}
                    remaining-=extent;
                }
                Assert(V3.Distance(sampler.At(t),prior)<.00001f,"precomputed arc length preserves the actual camera path");
            }
            var hud=new HudRevision();
            Assert(hud.Project(true,"goal","hint",null,16)==HudChange.All,"initial HUD fields all initialize");
            for(int i=0;i<600;i++)Assert(hud.Project(true,"goal","hint",null,16)==HudChange.None,"stable HUD never rewrites native controls");
            Assert(hud.Project(true,"goal","hint",null,21)==(HudChange.Goal|HudChange.Action),"accessibility updates both visible labels");
            Assert(hud.Project(false,"goal","hint",null,21)==(HudChange.Dot|HudChange.Goal|HudChange.Action),"hidden walking HUD clears correctly");
            Assert(hud.Project(false,null,null,"notice",21)==HudChange.Notice,"notice visible in paused mode");
            Assert(hud.Project(false,null,null,null,21)==HudChange.Notice,"notice disappears");
            var hintCache=new InteractionHintCache();int idleRays=0;
            for(int i=0;i<600;i++)if(hintCache.Due(V3.Zero,Quaternion.Identity,i/60.0,1))idleRays++;
            Assert(idleRays>=100&&idleRays<120,"stationary hint ray throttled to <=90ms");
            Assert(hintCache.Due(new V3(.0001f,0,0),Quaternion.Identity,10,1),"real movement invalidates hint");
            Assert(hintCache.Due(new V3(.0001f,0,0),Quaternion.CreateFromAxisAngle(V3.UnitY,.0001f),10,1),"real gaze change invalidates hint");
            Assert(hintCache.Due(new V3(.0001f,0,0),Quaternion.CreateFromAxisAngle(V3.UnitY,.0001f),10,2),"saved room projection invalidates hint");
            hintCache.Invalidate();
            Assert(hintCache.Due(new V3(.0001f,0,0),Quaternion.CreateFromAxisAngle(V3.UnitY,.0001f),10,2),"resume invalidates hint");
            var walls=new List<int>();var desks=new List<int>();var microphone=new List<bool>();
            var floors=new List<int>();var ceilings=new List<int>();var curtains=new List<int>();
            var presentation=new StudioAppearanceBinding(walls.Add,desks.Add,microphone.Add,floors.Add,ceilings.Add,curtains.Add);
            Assert(presentation.Apply(3,5,false,true),"initial actual desk finish requires one reflection request");
            // Restore real saved palette, installed device in idle pose.
            Assert(walls.Count==1&&walls[0]==3&&desks.Count==1&&desks[0]==5,"restore two different saved finishes");
            Assert(microphone.Count==1&&!microphone[0],"restore idle pose once");
            for(int i=0;i<180;i++)Assert(!presentation.Apply(3,5,false,false),"unchanged desk never asks for reflection refresh"); // walking, seating, opening studio.
            Assert(walls.Count==1&&desks.Count==1&&microphone.Count==1,"desktop/walking do not start a stream or repaint");
            presentation.Apply(3,5,true,false);for(int i=0;i<240;i++)presentation.Apply(3,5,true,false);
            Assert(microphone.Count==2&&microphone[1],"real start approaches only once; pause does not retract");
            presentation.Apply(3,5,false,false);presentation.Apply(3,5,false,false);
            Assert(microphone.Count==3&&!microphone[2],"stream end or frozen settlement retracts only once");
            Assert(presentation.Apply(5,2,false,false),"changed desk finish requests one reflection refresh");
            Assert(!presentation.Apply(5,2,false,false),"unchanged save no duplicate refresh");
            Assert(walls.Count==2&&walls[1]==5&&desks.Count==2&&desks[1]==2,"atomic wall and desk transition on same snapshot");
            Assert(microphone.Count==3,"repainting does not move microphone");
            presentation.Apply(5,2,false,true);
            Assert(microphone.Count==4&&!microphone[3]&&desks.Count==2,"newly installed mic gets pose without repaint");
            Assert(floors.Count==1&&floors[0]==0&&ceilings.Count==1&&ceilings[0]==0,"legacy floor and ceiling restored only once");
            presentation.Apply(5,2,false,false,4,3);
            Assert(floors.Count==2&&floors[1]==4&&ceilings.Count==2&&ceilings[1]==3,"both independent new surface values applied");
            presentation.Apply(5,2,false,false,4,1);presentation.Apply(5,2,false,false,4,1);
            Assert(floors.Count==2&&ceilings.Count==3&&ceilings[2]==1,"ceiling-only change neither repaints floor nor repeats");
            Assert(walls.Count==2&&desks.Count==2&&microphone.Count==4,"floor and ceiling don't disturb other scene state");
            Assert(curtains.Count==1&&curtains[0]==0,"legacy curtain fabric uses original color");
            for(int i=1;i<=5;i++){presentation.Apply(5,2,false,false,4,1,i);presentation.Apply(5,2,false,false,4,1,i);}
            Assert(curtains.Count==6&&curtains[5]==5,"all six curtain fabrics apply exactly once, including black");
            Assert(walls.Count==2&&desks.Count==2&&floors.Count==2&&ceilings.Count==3&&microphone.Count==4,"curtain finish cannot alter other finishes or microphone");
            // No camera or renderer can make a second physical delivery appear for a saved SKU.
            foreach(string sku in new[]{"mic_mk02","mat_starter","mat_small_ink","mat_desk_grid"})
            {
                Assert(ParcelProjection.Decide(false,null,ParcelPlace.Hidden,sku,ParcelPlace.Door)==ParcelChange.Create,"load/purchase spawns selected real package");
                Assert(ParcelProjection.Decide(true,sku,ParcelPlace.Door,sku,ParcelPlace.Door)==ParcelChange.None,"same order idempotent on every frame");
                Assert(ParcelProjection.Decide(true,sku,ParcelPlace.Door,sku,ParcelPlace.Hands)==ParcelChange.Move,"pickup moves existing object, never clones");
                Assert(ParcelProjection.Decide(false,null,ParcelPlace.Hidden,sku,ParcelPlace.Hands)==ParcelChange.Create,"restart while carrying recreates one product");
                Assert(ParcelProjection.Decide(true,sku,ParcelPlace.Hands,sku,ParcelPlace.Hands)==ParcelChange.None,"carried package stable");
                Assert(ParcelProjection.Decide(true,sku,ParcelPlace.Hands,null,ParcelPlace.Hidden)==ParcelChange.Remove,"installation removes box once");
                Assert(ParcelProjection.Decide(false,null,ParcelPlace.Hidden,null,ParcelPlace.Hidden)==ParcelChange.None,"finished no delivery");
                Assert(ParcelProjection.Decide(true,sku,ParcelPlace.Door,sku+"-different",ParcelPlace.Door)==ParcelChange.Create,"replacement SKU uses new package geometry");
            }
            Assert(ParcelProjection.Decide(true,"stale",ParcelPlace.Door,null,ParcelPlace.Hands)==ParcelChange.Remove,"invalid pending id never keeps stale parcel");
            Console.WriteLine(rounds+" seat/stand approaches; "+points+"-point obstructed eye path; "+combinations+
                " focus/cursor combinations, 3 fitted display aspects, "+tests+" assertions passed. Pure managed checks; Unity execution not implied.");
            return 0;
        }
    }
}
