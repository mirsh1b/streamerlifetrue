using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.Json.Nodes;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    static StudioVideoSettings FormerCameraOutput(StudioVideoSettings cap,int height,int rate,int kbps)
    {
        int fps=cap.Available?Math.Min(cap.FramesPerSecond,rate):0;
        int h=cap.Available?Math.Min(cap.Height,height):0,w=cap.Available?Math.Min(cap.Width,h*16/9):0;
        if(fps>0&&w>0){float budget=kbps*1000f/(fps*w*h);if(budget<.18f){float ratio=(float)Math.Sqrt(budget/.18f);w=(int)(w*ratio);h=(int)(h*ratio);}}
        return new StudioVideoSettings(w/2*2,h/2*2,fps);
    }
    static JsonObject EncoderBody(CareerStore store)
    {
        var envelope=JsonNode.Parse(File.ReadAllText(store.SavePath)).AsObject();
        return JsonNode.Parse(envelope["Data"].GetValue<string>()).AsObject();
    }
    static CareerProfile DecodeEncoderBody(JsonObject body)
    {
        using var bytes=new MemoryStream(Encoding.UTF8.GetBytes(body.ToJsonString()));
        return (CareerProfile)new DataContractJsonSerializer(typeof(CareerProfile)).ReadObject(bytes);
    }
    static void PremiumEncoderChecks()
    {
        int[] rates={10,15,24,27,30},heights={180,360,540},bitrates={400,1200,2500,4500};
        Check(StudioEncoder.NextRate(10)==15&&StudioEncoder.NextRate(15)==24&&StudioEncoder.NextRate(24)==27&&
            StudioEncoder.NextRate(27)==30&&StudioEncoder.NextRate(30)==10,"existing rate cycle retained and premium choices reachable/wrap");
        foreach(var pc in EquipmentCatalog.Items)
        {
            if(pc.Category!=EquipmentCategory.PC)continue;
            foreach(var camera in EquipmentCatalog.Items)
            {
                if(camera.Category!=EquipmentCategory.Camera)continue;
                var source=EquipmentCatalog.CameraFeed(pc.Id,camera.Id);
                foreach(int h in heights)foreach(int rate in rates)foreach(int kbps in bitrates)
                {
                    var output=StudioEncoder.CameraOutput(source,h,rate,kbps);
                    Check(!source.Available?!output.Available:
                        output.Available&&output.Width<=source.Width&&output.Height<=source.Height&&output.Height<=h&&
                        output.Width%2==0&&output.Height%2==0&&output.FramesPerSecond==Math.Min(source.FramesPerSecond,rate)&&
                        (long)output.Width*output.Height*output.FramesPerSecond<=512L*288*30,
                        "actual local texture limited by installed equipment, display choice and bounded pixel throughput");
                    if(rate<=24)
                    {
                        var former=FormerCameraOutput(source,h,rate,kbps);
                        Check(output.Width==former.Width&&output.Height==former.Height&&output.FramesPerSecond==former.FramesPerSecond,
                            "existing encoder presets unchanged pixel-for-pixel");
                    }
                }
            }
        }
        var ultra=StudioEncoder.CameraOutput(EquipmentCatalog.CameraFeed("pc_studio_ultra","camera_cinema"),540,30,1200);
        var flagship=StudioEncoder.CameraOutput(EquipmentCatalog.CameraFeed("pc_flagship","camera_cinema"),540,30,1200);
        var low=StudioEncoder.CameraOutput(EquipmentCatalog.CameraFeed("pc_flagship","camera_cinema"),540,30,400);
        Check(ultra.Width==448&&ultra.Height==252&&ultra.FramesPerSecond==27&&flagship.Width==512&&flagship.Height==288&&flagship.FramesPerSecond==30,
            "premium 27/30 hardware caps can really be selected");
        Check(low.Available&&low.Width<flagship.Width&&low.Height<flagship.Height&&low.FramesPerSecond==30,"low bitrate reduces texture pixel load, not the advertised selected cadence");
        Check(!StudioEncoder.CameraOutput(EquipmentCatalog.CameraFeed("pc_flagship","camera_cinema"),540,29,1200).Available,"invalid rate cannot create output");
        foreach(int rate in rates)foreach(int hostRate in new[]{20,60,144,300})
        {
            var cadence=new StudioVideoCadence();int count=0;
            for(int tick=0;tick<10*hostRate;tick++)
            {
                double now=(double)tick/hostRate;
                if(cadence.TrySchedule(now,rate)){count++;Check(!cadence.TrySchedule(now,rate),"one camera request per host timestamp");}
            }
            Check(count==10*Math.Min(hostRate,rate),"phase-locked camera cadence respects host speed, including 27/30");
        }
        var stalled=new StudioVideoCadence();
        Check(stalled.TrySchedule(1,30)&&!stalled.TrySchedule(1.001,30)&&stalled.TrySchedule(90,30)&&!stalled.TrySchedule(90.001,30),
            "slow rendering never queues past camera frames");
        stalled.Reset();Check(stalled.TrySchedule(91,27),"visible program resumes with one fresh request");

        string dir=Path.Combine(Path.GetTempPath(),"stl-encoder-only-"+Guid.NewGuid().ToString("N"));
        try
        {
            var store=new CareerStore(dir);var p=CareerProfile.New();
            const int gross=4000000;int net=gross-StreamRules.PlatformFee(gross);
            p.TotalGrossDonations=gross;p.TotalPlatformFees=gross-net;p.TotalTransferFees=StreamRules.WithdrawalFee(net);
            p.TotalCashTransferred=net-p.TotalTransferFees;p.Balance=p.InitialSavingsRubles+p.TotalCashTransferred;
            Check(store.Commit(p,null,CareerLoadStatus.Missing,true,out _),"balanced isolated premium studio fixture");
            var c=new CareerService(store);string id=c.Profile.CareerId;long initial=c.Profile.Balance;
            Check(c.Profile.EncoderFps==15&&!EncoderBody(store).ContainsKey("EncoderHighFps"),"missing optional encoder setting keeps original default");
            foreach(int rate in rates)
            {
                Check(c.SetEncoderSettings(540,rate,1200),"actual desired preset saves even before buying equipment");
                var body=EncoderBody(store);var loaded=new CareerService(store);
                Check(loaded.LoadStatus==CareerLoadStatus.Loaded&&loaded.Profile.EncoderFps==rate&&
                    loaded.Profile.CareerId==id&&loaded.Profile.Balance==initial&&loaded.Profile.Version==CareerProfile.CurrentVersion,
                    "same career and desired preset survive real save/load");
                Check(body["EncoderFps"].GetValue<int>()==Math.Min(rate,24)&&
                    (rate>24?body["EncoderHighFps"].GetValue<int>()==rate:!body.ContainsKey("EncoderHighFps")),
                    "legacy v6 sees valid 24 fallback, high preference is optional");
            }
            long revision=c.Profile.Revision;
            Check(!c.SetEncoderSettings(540,29,1200)&&c.Profile.Revision==revision&&c.SetEncoderSettings(540,30,1200)&&c.Profile.Revision==revision,
                "invalid selection and repeated current setting do not rewrite save");
            var malformed=EncoderBody(store);malformed["EncoderHighFps"]=29;
            Check(!DecodeEncoderBody(malformed).IsValid(),"forged high-rate member is rejected");
            malformed=EncoderBody(store);malformed["EncoderFps"]=15;
            Check(!DecodeEncoderBody(malformed).IsValid(),"inconsistent legacy fallback is rejected");
            malformed=EncoderBody(store);malformed["EncoderFps"]=30;
            Check(!DecodeEncoderBody(malformed).IsValid(),"high rate never corrupts the legacy member");

            StudioVideoSettings Output()=>StudioEncoder.CameraOutput(c.Profile.CameraFeed,c.Profile.EncoderHeight,c.Profile.EncoderFps,c.Profile.EncoderKbps);
            Check(!Output().Available&&c.PurchaseEquipment("camera_cinema")&&c.PickUpDelivery()&&!Output().Available,
                "purchased or carried camera never enables actual output");
            Check(c.InstallDelivery()&&Output().FramesPerSecond==15&&Output().Height==144,"starter PC constrains installed Cinema even at selected 30");
            Check(c.PurchaseEquipment("pc_studio_ultra")&&c.PickUpDelivery()&&Output().FramesPerSecond==15&&c.InstallDelivery()&&Output().FramesPerSecond==27,
                "paid but not installed Ultra cannot unlock camera output");
            Check(c.PurchaseEquipment("pc_flagship")&&c.PickUpDelivery()&&Output().FramesPerSecond==27&&c.InstallDelivery()&&Output().FramesPerSecond==30,
                "Flagship realizes installed Cinema cap, not a shop preview");
            c=new CareerService(store);Check(Output().FramesPerSecond==30&&c.EquipEquipment(EquipmentCatalog.StarterPc)&&Output().FramesPerSecond==15&&c.Profile.EncoderFps==30,
                "downgrade caps actual output but preserves desired encoder setting");
            long wallet=c.Profile.Balance;
            Check(c.EquipEquipment("pc_flagship")&&c.Profile.Balance==wallet&&c.StartFreeStream(4242),"owned selection free, real active broadcast started");
            var live=c.ActiveSession;
            Check(c.SetEncoderSettings(540,27,1200)&&Output().FramesPerSecond==27&&ReferenceEquals(live,c.ActiveSession)&&
                c.SetEncoderSettings(540,30,1200)&&Output().FramesPerSecond==30&&ReferenceEquals(live,c.ActiveSession),
                "live choice changes only actual virtual camera, no extra broadcast");
            Check(c.FinishStream()&&!c.FinishStream()&&c.SetEncoderSettings(540,24,1200)&&
                !EncoderBody(store).ContainsKey("EncoderHighFps")&&new CareerService(store).Profile.EncoderFps==24,
                "one settlement, normal selection erases optional high preference correctly");
        }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
}
