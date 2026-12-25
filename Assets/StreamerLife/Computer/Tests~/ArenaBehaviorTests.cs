using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using StreamerLifeTrue;

internal static class ArenaBehaviorTests
{
    static int checks;
    static void Check(bool v,string label){if(!v)throw new Exception(label);checks++;}
    static void Aim(ContourRound r,ContourPoint target){
        var d=target-r.Eye;
        double yaw=Math.Atan2(d.X,d.Z)*180/Math.PI;
        double pitch=Math.Atan2(d.Y,Math.Sqrt(d.X*d.X+d.Z*d.Z))*180/Math.PI;
        r.Look(yaw-r.Yaw,pitch-r.Pitch);
    }
    static ContourRound Duel(int tier=0)=>new ContourRound(462,tier,_=>0);
    static void MapChecks(){
        for(int t=0;t<=5;t++){
            var r=Duel(t);
            Check(r.Map.BotCount==r.Bots.Count,"visible actors match lobby");
            for(int i=0;i<r.Bots.Count;i++)Check(r.Map.Free(r.Bots[i].Position.X,r.Bots[i].Position.Z,.30),"free spawn");
            for(int i=0;i<2099;i++){r.Advance(1.0/60,1,1);Check(r.Map.Free(r.Player.X,r.Player.Z,.29),"no world/cover penetration");}
            r.Advance(.1,0,0);Check(r.Done&&r.Elapsed<=35.00001,"finite round");
        }
        var a=Duel();var b=Duel();for(int i=0;i<180;i++)a.Advance(1.0/60,1,0);for(int i=0;i<60;i++)b.Advance(1.0/20,1,0);
        Check((a.Player-b.Player).Length<1e-8,"frame partition stable");
        Check((a.Bots[0].Position-b.Bots[0].Position).Length<1e-8,"AI partition stable");
        var p=a.Player;a.Advance(0,1,1);a.Advance(double.NaN,1,1);Check((p-a.Player).Length==0,"paused and invalid deltas");
        var crowd=Duel(5);
        crowd.Bots[0].Respawn=.01;crowd.Bots[1].Position=crowd.Map.Spawn(0,1);
        crowd.Advance(1.0/60,0,0);
        Check(crowd.Bots[0].Active&&(crowd.Bots[0].Position-crowd.Bots[1].Position).Length>=.62,"occupied respawn chooses another free site");
        var press=Duel();press.Bots[0].Position=press.Player+new ContourPoint(0,0,.73);
        for(int i=0;i<720;i++){
            Aim(press,press.Bots[0].Center);press.Advance(1.0/60,0,1);
            Check((press.Player-press.Bots[0].Position).Length>=.63999,"forward input cannot pass through an active opponent");
            Check(press.Map.Free(press.Player.X,press.Player.Z,.29),"actor slide preserves arena collision");
        }
        Check(ContourViewRecipe.SurfaceHeight(1920,1080,true,true,4096)==1080,"direct camera has native 1080p target");
        Check(ContourViewRecipe.SurfaceHeight(1280,720,true,true,4096)==720,"direct 720p is not wastefully supersampled");
        Check(ContourViewRecipe.SurfaceHeight(1920,1080,true,false,4096)==720,"physical screen sized by real display coverage");
        Check(ContourViewRecipe.SurfaceHeight(3840,2160,true,true,8192)==1080,"4K cap bounds GPU load");
        Check(ContourViewRecipe.SurfaceHeight(3840,2160,false,true,8192)==540,"dashboard preview remains inexpensive");
        Check(ContourViewRecipe.SurfaceHeight(1920,1080,true,true,1536)==720&&ContourViewRecipe.SurfaceHeight(1920,1080,true,true,512)==540,"lower memory surface limits honored");
        var block=new ContourBlock(0,0,2,2,2);
        Check(block.Crosses(new ContourPoint(0,1,-2),new ContourPoint(0,1,2)),"wall blocks sight");
        Check(!block.Crosses(new ContourPoint(0,3,-2),new ContourPoint(0,3,2)),"over cover passes");
    }
    static void PlayChecks(){
        var r=Duel();Aim(r,r.Bots[0].Center);
        var hit=r.Fire();Check(hit.Fired&&hit.Hit&&!hit.Tagged,"tag requires two centre pulses");
        Check(!r.Fire().Fired,"cadence");
        r.Advance(.4,0,0);Aim(r,r.Bots[0].Center);hit=r.Fire();
        Check(hit.Hit&&hit.Tagged&&r.Tags==1&&!r.Bots[0].Active,"successful tag with respawn delay");
        r.Advance(1.2,0,0);Check(r.Bots[0].Active,"bot returns");
        r.ReloadNow();Check(r.Reload>0&&!r.Fire().Fired&&r.RechargeProgress<.001,"reload suppresses pulse and starts at zero");
        r.Advance(.4,0,0);Check(r.RechargeProgress>.42&&r.RechargeProgress<.57&&r.Cells<r.CellCapacity,"HUD recharge reports actual partial fill");
        r.Advance(.6,0,0);
        Check(r.Cells==7&&r.Reload==0,"energy recharged");
        double y=r.Eye.Y;r.Jump();r.Advance(.12,0,0);Check(r.Eye.Y>y,"jump rises");r.Advance(1,0,0);Check(Math.Abs(r.Eye.Y-y)<.001,"jump lands");
        r.Look(0,900);Check(r.Pitch<=65,"pitch clamp");r.Look(0,-1800);Check(r.Pitch>=-65,"pitch clamp down");
        // Seeded end-to-end loop: real look directions, collisions, energy, hit detection, result.
        var live=Duel();for(int i=0;i<2101;i++){
            live.Advance(1.0/60,0,0);
            if(live.Bots[0].Active){Aim(live,live.Bots[0].Center);live.Fire();}
        }
        Check(live.Done&&live.Won&&live.Tags>0,"complete actual playable duel");
        Check(live.Hits<=live.Shots&&live.Tags<=live.Hits,"accounting");
        var idle=Duel();idle.Advance(35,0,0);Check(!idle.Won,"AFK earns no win");
        Console.WriteLine("Duel: "+live.Tags+"–"+live.RivalTags+" / "+live.Hits+" hits / "+live.Shots+" pulses.");
    }
    static void CareerChecks()
    {
        string dir=Path.Combine(Path.GetTempPath(),"contour-isolated-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try {
            var store=new CareerStore(dir);var c=new CareerService(store);
            Check(c.StartNewCareer(true)&&c.MarkSatAtDesk()&&c.StartStream(883),"real career/desk/stream");
            long initialCash=c.Profile.Balance;
            for(int match=0;match<3;match++) {
                var duel=new ContourRound(2800+match,0,c.ArenaLevel);
                for(int tick=0;tick<35*60;tick++){
                    c.Advance(1.0/60);duel.Advance(1.0/60,0,0);
                    var opponent=duel.Bots[0];
                    if(!opponent.Active||duel.Done)continue;
                    Aim(duel,opponent.Center);
                    var shot=duel.Fire();
                    if(shot.Fired)Check(c.RecordFpsShot(shot.Hit,shot.Tagged,shot.Precision),"record only an actual pulse");
                }
                Check(duel.Done&&duel.Won&&c.RecordFpsRound(duel.Won,0),"real arena→viewer signal/credit settlement");
                Check(!c.RecordFpsRound(true,0),"duplicate match rejection");
            }
            Check(c.ArenaWins==3&&c.ArenaCredits==3*ArenaRules.RoundReward(0),"three won duels");
            Check(c.ActiveSession.FpsWins==3&&c.ActiveSession.FpsRounds==3,"real stream stats");
            Check(c.PurchaseArenaUpgrade(ArenaUpgrade.WidePulse)&&c.ArenaLevel(ArenaUpgrade.WidePulse)==1,"earned module");
            Check(c.EquipArenaFinish(1)&&!c.EquipArenaFinish(3),"only unlocked cosmetic");
            Check(c.Profile.Balance==initialCash&&c.Profile.ArenaWins==0,"arena never posts rubles / active snapshot isolated");
            Check(c.FinishStream(),"end actual stream once");
            int remain=3*ArenaRules.RoundReward(0)-ArenaRules.UpgradeCost(ArenaUpgrade.WidePulse,0);
            var reload=new CareerService(new CareerStore(dir));
            Check(reload.ArenaFinish==1&&reload.ArenaWins==3&&reload.ArenaCredits==remain,"appearance and virtual account survive reload");
            Check(reload.Profile.Balance==initialCash&&reload.Profile.History.Count==1,"actual diary and cash kept distinct");
            var rec=reload.Profile.History[0];Check(rec.FpsWins==3&&rec.FpsKills>0&&rec.FpsShots>=rec.FpsHits,"real receipt gameplay data");
            Check(rec.Recap!=null&&rec.Recap.Events.Count>=3,"actual arena results generate meaningful diary events");
            if(rec.Recap.InsightEventId>=0){var evidence=new DiaryPageSlice(rec.Recap.Events.Count,DeskDiaryProjection.EvidencePage(rec.Recap,5),5);bool present=false;
                for(int at=evidence.Start;at<evidence.End;at++)if(rec.Recap.Events[at].Id==rec.Recap.InsightEventId)present=true;
                Check(present,"actual source event belongs to projected evidence page");}
            Check(reload.StartNewCareer(true)&&reload.ArenaWins==0&&reload.ArenaFinish==0,"confirmed new slot resets arena too");
            Console.WriteLine("Real stream: three wins, "+rec.FpsKills+" tags, "+rec.FpsShots+" pulses; credits/finish/receipt survived reload.");
        } finally {Directory.Delete(dir,true);}
    }
    static void AllocationChecks()
    {
        // Warm the actual rule paths then measure steady state, excluding test setup/logging.
        // This is a managed CPU micro-check, not an FPS result from a Unity GPU.
        var warm=Duel(5);warm.Advance(3,1,.25);Aim(warm,warm.Bots[0].Center);warm.Fire();
        var r=Duel(5);long before=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<1800;i++){
            if(i%11==0){Aim(r,r.Bots[0].Center);r.Fire();}
            r.Advance(1.0/60,Math.Sin(i*.01),1);
        }
        long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
        Check(bytes<=1024,"fixed-step arena steady-state allocates no recurring managed objects");
        Console.WriteLine("Managed arena 1800 fixed steps, 8 bots: "+bytes+" bytes allocated after warm-up.");
    }
    static void DiaryProjectionChecks(){DiaryProjectionTests.Run(Check);}
    static void SignalProjectionChecks()
    {
        string dir=Path.Combine(Path.GetTempPath(),"volna-gain-"+Guid.NewGuid().ToString("N"));
        try{
            var c=new CareerService(new CareerStore(dir));Check(c.StartNewCareer(false),"new isolated gain career");
            Check(c.SetMicGain(.39)&&DeskSignalProjection.Gain(c,null)==.39,"idle gain comes from saved profile");
            Check(DeskSignalProjection.Gain(c,.22)==.22,"unsaved idle preview while dragging");
            Check(c.StartStream(403)&&c.SetMicGain(.67),"initial active gain change accepted");
            Check(Math.Abs(c.Profile.MicGain-.39)<1e-8,"career profile is intentionally unchanged mid-stream");
            Check(Math.Abs(DeskSignalProjection.Gain(c,null)-.67)<1e-8,"active gain not stale profile projection");
            c.Advance(.4);
            Check(c.FinishStream()&&Math.Abs(DeskSignalProjection.Gain(new CareerService(new CareerStore(dir)),null)-.67)<1e-8,"settled fader reloads actual final live gain");
        }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
    static void ShopOfferChecks()
    {
        string dir=Path.Combine(Path.GetTempPath(),"contour-shop-"+Guid.NewGuid().ToString("N"));
        try{
            var c=new CareerService(new CareerStore(dir));Check(c.StartNewCareer(false),"new store test slot");
            var item=DeskMatCatalog.Get("mat_desk_amber");var other=DeskMatCatalog.Get("mat_small_ink");
            var available=DeskMatOffer.For(c.Profile,item);
            Check(available.CanAct&&available.Kind==DeskMatOfferKind.Available&&available.Action=="Заказать","catalog visibly offers affordable product");
            Check(c.PurchaseDeskMat(item.Id),"purchase actually debits account");
            var door=DeskMatOffer.For(c.Profile,item);Check(!door.CanAct&&door.Kind==DeskMatOfferKind.Delivered,"receipt at door not repurchase");
            Check(DeskMatOffer.For(c.Profile,other).Kind==DeskMatOfferKind.OtherDelivery,"occupied parcel precedes insufficiency");
            Check(c.PickUpDelivery()&&DeskMatOffer.For(c.Profile,item).Kind==DeskMatOfferKind.Carried,"carried receipt tells correct next step");
            Check(c.InstallDelivery()&&DeskMatOffer.For(c.Profile,item).Kind==DeskMatOfferKind.Equipped,"installed product neither rebuy nor re-equip");
            Check(DeskMatOffer.For(c.Profile,other).Kind==DeskMatOfferKind.Insufficient,"visible true cash shortfall");
            long cash=c.Profile.Balance;Check(c.EquipDeskMat(DeskMatCatalog.StarterId)&&DeskMatOffer.For(c.Profile,item).Kind==DeskMatOfferKind.Owned,"unmounted owned mat uses free install action");
            Check(c.EquipDeskMat(item.Id)&&c.Profile.Balance==cash&&DeskMatOffer.For(new CareerService(new CareerStore(dir)).Profile,item).Kind==DeskMatOfferKind.Equipped,"owned checkout survives reload without expense");
        }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
    static void ConnectivityChecks(){
        for(int tier=0;tier<=5;tier++){
            var map=new ContourMap(tier);const double step=.35;
            int nx=(int)(map.HalfX*2/step)+1,nz=(int)(map.HalfZ*2/step)+1;
            var reachable=new bool[nx,nz];var q=new System.Collections.Generic.Queue<(int x,int z)>();
            int sx=(int)Math.Round(map.HalfX/step),sz=(int)Math.Round(1.4/step);
            q.Enqueue((sx,sz));reachable[sx,sz]=true;
            int[] dx={1,0,-1,0},dz={0,1,0,-1};
            while(q.Count>0){var c=q.Dequeue();
                for(int dir=0;dir<4;dir++){int x=c.x+dx[dir],z=c.z+dz[dir];
                    if(x<0||x>=nx||z<0||z>=nz||reachable[x,z]||!map.Free(x*step-map.HalfX,z*step-map.HalfZ,.29))continue;
                    reachable[x,z]=true;q.Enqueue((x,z));
                }
            }
            for(int bot=0;bot<map.BotCount;bot++)for(int cycle=0;cycle<2;cycle++){
                var spot=map.Spawn(bot,cycle);
                int ix=(int)Math.Round((spot.X+map.HalfX)/step),iz=(int)Math.Round((spot.Z+map.HalfZ)/step);
                Check(reachable[ix,iz],"reachable spawn in lobby "+tier);
            }
        }
        var normal=Duel();var aided=new ContourRound(462,0,g=>g==ArenaUpgrade.AimAssist?2:0);
        Aim(normal,normal.Bots[0].Center);Aim(aided,aided.Bots[0].Center);
        double initial=aided.Yaw;aided.Look(4,0);aided.AssistFocus(.1);
        Check(aided.Yaw<initial+4&&aided.Yaw>initial,"in-arena stabilization eases only in range");
        normal.Look(4,0);double noMod=normal.Yaw;normal.AssistFocus(.1);Check(noMod==normal.Yaw,"unowned stabilization has no effect");
    }
    static void CameraRecipeChecks(ContourPoint[] actualTool)
    {
        double[] lo={double.MaxValue,double.MaxValue,double.MaxValue},hi={double.MinValue,double.MinValue,double.MinValue};
        foreach(var v in actualTool){lo[0]=Math.Min(lo[0],v.X);lo[1]=Math.Min(lo[1],v.Y);lo[2]=Math.Min(lo[2],v.Z);hi[0]=Math.Max(hi[0],v.X);hi[1]=Math.Max(hi[1],v.Y);hi[2]=Math.Max(hi[2],v.Z);}
        int visible=0;double minX=1,maxX=0,maxY=0;
        foreach(var v in actualTool){
            var n=new ContourPoint((v.X-(lo[0]+hi[0])*.5)/(hi[0]-lo[0]),(v.Y-(lo[1]+hi[1])*.5)/(hi[1]-lo[1]),(v.Z-(lo[2]+hi[2])*.5)/(hi[2]-lo[2]));
            var image=ContourViewRecipe.DisplayPoint(ContourViewRecipe.ToCamera(n));
            Check(image.Z>.045,"tool never clips into near plane");minX=Math.Min(minX,image.X);maxX=Math.Max(maxX,image.X);maxY=Math.Max(maxY,image.Y);
            if(image.X>=0&&image.X<=1&&image.Y>=0&&image.Y<=1)visible++;
        }
        Check(visible>=actualTool.Length*.92,"at least 92% of tool vertices on screen");
        Check(minX>.51&&maxX<.965&&maxY<.49,"tool does not obscure crosshair or side bezel");
        Console.WriteLine("Tool: "+visible+"/"+actualTool.Length+" author vertices visible, central reticle unobstructed.");
    }
    static void SignalChecks(){
        var r=Duel();var p=r.VisualEndpoint();Check(p.Z>=r.Eye.Z&&p.Z<=r.Map.HalfZ+.001,"neutral pulse terminates within court");
        r.Look(75,-65);p=r.VisualEndpoint();Check(p.Y>=.025&&p.Y<.08,"low pulse meets ground");
        var idle=Duel();idle.Bots[0].Position=new ContourPoint(.2,0,-3.0);idle.Advance(8,0,0);
        Check(idle.RivalPulses>0&&idle.LastRivalIndex>=0&&idle.LastRivalIndex<idle.Bots.Count,"visible rival feedback corresponds to a real emitted pulse");
        Check((idle.LastRivalContact-idle.LastRivalOrigin).Length>1,"real incoming signal endpoints");
    }
    static void ArtChecks(string path){
        using var file=File.OpenRead(path);
        using var unzip=new GZipStream(file,CompressionMode.Decompress);
        using var bin=new BinaryReader(unzip);
        Check(Encoding.ASCII.GetString(bin.ReadBytes(4))=="CNTR","asset header");Check(bin.ReadUInt16()==1,"asset version");
        int count=bin.ReadUInt16(),verts=0,tris=0;Check(count==11,"eleven author models");
        for(int m=0;m<count;m++){
            var name=Encoding.ASCII.GetString(bin.ReadBytes(bin.ReadByte()));int n=bin.ReadInt32(),ix=bin.ReadInt32();Check(n>0&&ix%3==0,name+" valid counts");
            var tool=name=="emitter"?new ContourPoint[n]:null;
            for(int i=0;i<n;i++){
                float[] v=new float[8];for(int c=0;c<8;c++){v[c]=bin.ReadSingle();Check(!float.IsNaN(v[c]),name+" finite vertex");}
                if(tool!=null)tool[i]=new ContourPoint(v[0],v[1],v[2]);
            }
            if(tool!=null)CameraRecipeChecks(tool);
            for(int i=0;i<ix;i++)Check(bin.ReadUInt16()<n,name+" triangle index");
            verts+=n;tris+=ix/3;
        }
        Check(unzip.ReadByte()==-1,"no trailing asset payload");
        Console.WriteLine("Art: "+count+" models / "+verts+" vertices / "+tris+" triangles.");
    }
    public static void Main(string[] args){
        CreatorAppBoundaryTests.Run();ContourTeamChecks.Run();ArenaArchitectureTests.Run(args.Length>=3&&args[1]=="--export-court"?args[2]:null);MapChecks();PlayChecks();ConnectivityChecks();SignalChecks();CareerChecks();AllocationChecks();DiaryProjectionChecks();SignalProjectionChecks();ShopOfferChecks();ArtChecks(args[0]);Console.WriteLine("PASS "+checks+" assertions (isolated CPU; no GPU claims).");
    }
}
