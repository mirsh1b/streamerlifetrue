using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using V3=System.Numerics.Vector3;

namespace StreamerLifeTrue
{
    // Real managed algorithms and CareerService snapshots; Unity Physics GPU/native timing
    // remains a separate opt-in Windows Player probe. No fake Unity APIs or GPU FPS estimates.
    internal static class PerformanceChecks
    {
        static int checks;
        static long sink;
        static readonly V3 Start=new V3(0,1.65f,-1.63f),Seat=new V3(0,1.205f,-.765f);
        static void Check(bool state,string text){if(!state)throw new Exception(text);checks++;}
        sealed class Geometry
        {
            readonly bool block;public long Queries;
            public Geometry(bool blocked){block=blocked;}
            public bool Clear(V3 a,V3 b)
            {
                Queries++;if(!block)return true;
                V3 center=new V3(0,1.42f,-1.20f),half=new V3(.15f,.12f,.092f)+V3.One*.095f;
                V3 lo=center-half,hi=center+half,d=b-a;float t0=0,t1=1;
                return !(Axis(a.X,d.X,lo.X,hi.X,ref t0,ref t1)&&Axis(a.Y,d.Y,lo.Y,hi.Y,ref t0,ref t1)&&Axis(a.Z,d.Z,lo.Z,hi.Z,ref t0,ref t1));
            }
            static bool Axis(float o,float delta,float lo,float hi,ref float t0,ref float t1)
            {
                if(Math.Abs(delta)<.00001f)return o>=lo&&o<=hi;
                float a=(lo-o)/delta,b=(hi-o)/delta;
                t0=Math.Max(t0,Math.Min(a,b));t1=Math.Min(t1,Math.Max(a,b));return t0<=t1;
            }
        }
        static (double ms,double bytes) Measure(Func<int,long> test,int count)
        {
            sink=unchecked(sink*31+test(Math.Min(2000,count)));
            var times=new double[5];var sizes=new double[5];
            for(int i=0;i<5;i++)
            {
                GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
                long allocated=GC.GetAllocatedBytesForCurrentThread(),started=Stopwatch.GetTimestamp();
                long result=test(count);
                times[i]=(Stopwatch.GetTimestamp()-started)*1000.0/Stopwatch.Frequency;
                sizes[i]=(GC.GetAllocatedBytesForCurrentThread()-allocated)/(double)count;sink=unchecked(sink*31+result);
            }
            Array.Sort(times);Array.Sort(sizes);return(times[2],sizes[2]);
        }
        static void Print(string label,int n,(double ms,double bytes) before,(double ms,double bytes) after)
        {
            Console.WriteLine(label+" ("+n+" iterations, median 5): before "+before.ms.ToString("F3")+"ms / "+before.bytes.ToString("F2")+
                "B each; after "+after.ms.ToString("F3")+"ms / "+after.bytes.ToString("F2")+"B each");
        }
        static long RouteWork(int count,bool before,bool blocked)
        {
            var g=new Geometry(blocked);Func<V3,V3,bool> clear=g.Clear;long sum=0;
            for(int i=0;i<count;i++)
            {
                bool ok;List<V3> route;float length;
                if(before)ok=ReferenceSeatPathSolver.Plan(Start,Seat,Seat,V3.UnitX,V3.UnitZ,clear,out route,out length);
                else ok=SeatPathSolver.Plan(Start,Seat,Seat,V3.UnitX,V3.UnitZ,clear,out route,out length);
                if(!ok)throw new Exception("Unexpected benchmark route failure.");
                sum+=route.Count+(int)(length*10000);
            }
            return sum;
        }
        static V3 ReferenceSample(List<V3> route,float length,float t)
        {
            float remaining=length*t;V3 p=route[route.Count-1];
            for(int i=1;i<route.Count;i++)
            {float dist=V3.Distance(route[i-1],route[i]);if(remaining<=dist&&dist>.00001f){p=V3.Lerp(route[i-1],route[i],remaining/dist);break;}remaining-=dist;}
            return p;
        }
        static void PathChecks()
        {
            foreach(bool blocked in new[]{false,true})
            {
                var old=new Geometry(blocked);var next=new Geometry(blocked);
                Check(ReferenceSeatPathSolver.Plan(Start,Seat,Seat,V3.UnitX,V3.UnitZ,old.Clear,out var a,out float al),"baseline route");
                Check(SeatPathSolver.Plan(Start,Seat,Seat,V3.UnitX,V3.UnitZ,next.Clear,out var b,out float bl),"optimized route");
                Check(a.Count==b.Count&&Math.Abs(al-bl)<.00001f,"identical actual route point count and length");
                for(int i=0;i<a.Count;i++)Check(V3.Distance(a[i],b[i])<.00001f,"same verified endpoint/waypoint");
                Console.WriteLine((blocked?"detour":"straight")+" actual solver clearance calls: "+old.Queries+" -> "+next.Queries);
                Check(next.Queries<=old.Queries,"fewer or equal clearance calls");
                int n=blocked?12000:50000;
                Print(blocked?"collision detour":"clear seat path",n,Measure(i=>RouteWork(i,true,blocked),n),Measure(i=>RouteWork(i,false,blocked),n));
                var sampler=new SeatDistanceSampler(b,bl);
                for(int i=0;i<2000;i++)
                {
                    float t=i/1999f;Check(V3.Distance(ReferenceSample(a,al,t),sampler.At(t))<.00001f,"same frame of camera path");
                }
                long OldSample(int count){long sum=0;for(int i=0;i<count;i++)sum+=(long)(ReferenceSample(a,al,(i%1000)/999f).Z*10000);return sum;}
                long NewSample(int count){long sum=0;for(int i=0;i<count;i++)sum+=(long)(sampler.At((i%1000)/999f).Z*10000);return sum;}
                Print(blocked?"detour render samples":"straight render samples",500000,Measure(OldSample,500000),Measure(NewSample,500000));
            }
        }
        static long Value(PresentationSnapshot s)=>s.Wall+s.Desk+s.Floor+s.Ceiling+s.Curtain+(s.Installed?20:0)+(s.Live?31:0)+(int)s.Place+
            (s.MatSku?.Length??0)+(s.ParcelSku?.Length??0)+(s.Goal?.Length??0)+(s.Evening?17:0);
        static void ProjectionChecks()
        {
            string path=Path.Combine(Path.GetTempPath(),"streamer-perf-"+Guid.NewGuid().ToString("N"));
            try
            {
                var service=new CareerService(new CareerStore(path));Check(service.StartNewCareer(false),"real isolated profile");
                var profiles=new List<CareerProfile>{service.Profile};
                Check(service.MarkSatAtDesk(),"real saved transition");profiles.Add(service.Profile);
                Check(service.SetInteriorPaint(2,5,4,1,3),"real five-surface saved change");profiles.Add(service.Profile);
                Check(service.PurchaseDeskMat("mat_small_ink"),"actual order");profiles.Add(service.Profile);
                Check(service.PickUpDelivery(),"actual carried status");profiles.Add(service.Profile);
                Check(service.InstallDelivery(),"actual installed mat");profiles.Add(service.Profile);
                Check(service.SetEvening(true),"actual evening");profiles.Add(service.Profile);
                Check(service.StartNewCareer(true),"actual reset with fresh reference");profiles.Add(service.Profile);
                var gate=new PresentationRevision();int applies=0;
                long Work(int n,bool gated)
                {
                    var revision=new PresentationRevision();PresentationSnapshot snapshot=default;long sum=0;applies=0;
                    for(int i=0;i<n;i++)
                    {
                        var p=profiles[(i/600)%profiles.Count];bool live=(i/900%2)==1;
                        if(!gated||revision.Needs(p,live))
                        {snapshot=new PresentationSnapshot(p,live);if(gated)revision.Applied(p,live);applies++;}
                        sum+=Value(snapshot);
                    }
                    return sum;
                }
                const int frames=1600000;
                long before=Work(frames,false);int oldReads=applies;long after=Work(frames,true);int newReads=applies;
                Check(before==after,"same scene fields and live flags through real profile and new career changes");
                Check(gate.Needs(profiles[0],false),"first actual project");gate.Applied(profiles[0],false);
                Check(!gate.Needs(profiles[0],false)&&gate.Needs(profiles[0],true)&&gate.Needs(profiles[0],false,true),"same revision skips, live/missing physical item repairs");
                Check(gate.Needs(profiles[profiles.Count-1],false),"new career with same revision cannot use stale projection");
                Console.WriteLine("actual profile snapshot reads over "+frames+" frames: "+oldReads+" -> "+newReads);
                Print("same actual CareerProfile field extraction with/without revision gate",frames,
                    Measure(i=>Work(i,false),frames),Measure(i=>Work(i,true),frames));
            }
            finally{if(Directory.Exists(path))Directory.Delete(path,true);}
        }
        static void AvatarPaths()
        {
            string root=Path.Combine(Path.GetTempPath(),"streamer-private-override-"+Guid.NewGuid().ToString("N"));
            string game=Path.Combine(root,"Game"),save=Path.Combine(root,"Save"),data=Path.Combine(game,"StreamerLifeTrue_Data");
            Directory.CreateDirectory(data);Directory.CreateDirectory(save);
            try{
                string[] portable={"-streamerSaveRoot",save};string target=Path.Combine(save,"Avatar","Presenter.studioactor");
                Check(StudioAvatarPath.Resolve(portable,data)==target&&!Directory.Exists(Path.GetDirectoryName(target)),"portable path in persistent Save without creating/scanning folders");
                Check(StudioAvatarPath.Resolve(Array.Empty<string>(),data)==Path.Combine(game,"Avatar","Presenter.studioactor"),"standalone manual local override");
                Check(StudioAvatarPath.ForNormalPlay(portable,data)==target,"ordinary local player still prefers owner override");
                foreach(string probe in new[]{"-probeApartmentPlayer","-probeStreamerDesktop","-probeStreamerApartment","-probeBrandStorage","-probePortableCareer","-probeVirtualEntertainment","-probeStreamerEntertainment","-PROBEAPARTMENTPLAYER"})
                    Check(StudioAvatarPath.ForNormalPlay(new[]{"-streamerSaveRoot","invalid",probe},null)==null,"capture never resolves or opens owner data: "+probe);
                bool rejected=false;try{StudioAvatarPath.Resolve(new[]{"-streamerSaveRoot",game},data);}catch(ArgumentException){rejected=true;}
                Check(rejected,"invalid portable flag never probes legacy location");
                // Simulate atomic Game replacement with only our synthetic fixture, never a user installation.
                Directory.CreateDirectory(Path.GetDirectoryName(target));File.WriteAllText(target,"sentinel");Directory.Move(game,game+"-previous");Directory.CreateDirectory(data);
                Check(File.ReadAllText(StudioAvatarPath.Resolve(portable,data))=="sentinel","replaceable Game cannot erase the personal override");
                if(!OperatingSystem.IsWindows()){
                    File.Delete(target);File.CreateSymbolicLink(target,Path.Combine(root,"absent-target"));rejected=false;
                    try{StudioAvatarPath.Resolve(portable,data);}catch(IOException){rejected=true;}Check(rejected,"do not follow even a dangling local avatar link");
                }
            }finally{Directory.Delete(root,true);}
        }
        static void ShippingChecks()
        {
            string path=Path.Combine(Path.GetTempPath(),"streamer-carton-"+Guid.NewGuid().ToString("N"));
            try{
                var store=new CareerStore(path);var p=CareerProfile.New();const int gross=5000000;
                p.TotalGrossDonations=gross;p.TotalPlatformFees=StreamRules.PlatformFee(gross);
                int net=gross-(int)p.TotalPlatformFees;p.TotalTransferFees=StreamRules.WithdrawalFee(net);
                p.TotalCashTransferred=net-(int)p.TotalTransferFees;p.Balance=p.InitialSavingsRubles+(int)p.TotalCashTransferred;
                Check(p.IsValid()&&store.Commit(p,null,CareerLoadStatus.Missing,true,out _),"isolated legitimate ledger fixture");
                var service=new CareerService(store);Check(service.MarkSatAtDesk(),"shipping fixture desk");
                foreach(var x in EquipmentCatalog.Items){
                    if(!x.IsPurchasable)continue;var card=DeliveryCard.For(x.Id);
                    Check(card.Name==x.Name&&card.PickupHint.Contains(x.Name)&&card.InstallHint.Contains(x.Name)&&card.Completed.Contains(x.Name),"canonical name "+x.Id);
                    long before=service.Profile.Balance;Check(service.PurchaseEquipment(x.Id),"order actual "+x.Id);
                    var atDoor=new PresentationSnapshot(service.Profile,false);Check(atDoor.Place==ParcelPlace.Door&&atDoor.Goal.Contains(x.Name),"door shows actual ordered "+x.Id);
                    service=new CareerService(store);Check(service.PickUpDelivery(),"pickup persisted "+x.Id);
                    var carried=new PresentationSnapshot(service.Profile,false);Check(carried.Place==ParcelPlace.Hands&&carried.Goal.Contains(x.Name),"hands show "+x.Id);
                    service=new CareerService(store);Check(service.InstallDelivery()&&service.Profile.IsEquipmentOwned(x.Id)&&service.Profile.Balance==before-x.PriceRubles,"installed and single charge "+x.Id);
                    Check(new PresentationSnapshot(service.Profile,false).Place==ParcelPlace.Hidden,"one delivered carton removed");
                    if(card.Printed!=null){
                        // Larger cartons turn along the 65cm dimension of the 65x40 dorm shelf.
                        Check((card.DockLengthwise?card.DepthCm:card.WidthCm)<=65&&(card.DockLengthwise?card.WidthCm:card.DepthCm)<=40,"dorm shelf footprint "+x.Id);
                        Check(card.WidthCm<=36&&card.DepthCm<=91,"compact entry console footprint "+x.Id);
                    }
                }
            }finally{if(Directory.Exists(path))Directory.Delete(path,true);}
        }
        static void Main()
        {
            AvatarPaths();ShippingChecks();
            PathChecks();ProjectionChecks();
            var hint=new InteractionHintCache();int rays=0;
            for(int i=0;i<3600;i++)if(hint.Due(V3.Zero,Quaternion.Identity,i/60.0,0))rays++;
            Console.WriteLine("one minute of stationary hint probes: 3600 -> "+rays+
                " (exact E never cached; changed pose always recasts)");
            var hud=new HudRevision();int controlVisits=0;
            for(int i=0;i<3600;i++){var delta=hud.Project(true,"goal","action",null,16);for(int bit=1;bit<=8;bit*=2)if(((int)delta&bit)!=0)controlVisits++;}
            Console.WriteLine("one minute of unchanged HUD projection: 14400 -> "+controlVisits+" visual control visits, including initial show");
            Check(rays<800&&controlVisits==4,"concrete stable-frame call count budget");
            Console.WriteLine(checks+" performance correctness checks; checksum "+sink+"; no native/GPU FPS implied.");
        }
    }
}
