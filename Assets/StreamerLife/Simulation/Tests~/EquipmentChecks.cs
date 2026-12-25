using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    // Isolated fixture for high-priced equipment transaction tests only. No production funds injection.
    // The full account equation still holds. Current early-audience pacing is not claimed to earn
    // this balance; the larger sandbox population simulation is a separate planned change.
    private static CareerService FundedEquipmentFixture(CareerStore store)
    {
        var p=CareerProfile.New();
        const int historicalGross=5000000;
        int serviceFee=StreamRules.PlatformFee(historicalGross),afterService=historicalGross-serviceFee;
        int transferFee=StreamRules.WithdrawalFee(afterService);
        p.TotalGrossDonations=historicalGross;p.TotalPlatformFees=serviceFee;
        p.TotalTransferFees=transferFee;p.TotalCashTransferred=afterService-transferFee;
        p.Balance=p.InitialSavingsRubles+(int)p.TotalCashTransferred;
        Check(p.IsValid()&&store.Commit(p,null,CareerLoadStatus.Missing,true,out _),"isolated funded equipment ledger fixture");
        return new CareerService(store);
    }

    private static void EquipmentChecks()
    {
        string homes=Path.Combine(Path.GetTempPath(),"streamer-homes-"+Guid.NewGuid().ToString("N"));
        var hc=new CareerService(new CareerStore(homes));
        Check(!hc.SetTestHome("comfort")&&hc.StartNewCareer(false)&&hc.Profile.CurrentHomeId=="dorm","new profile begins in starter dorm");
        long retained=hc.Profile.Balance;long rev=hc.Profile.Revision;
        Check(!hc.SetTestHome("outside")&&hc.SetTestHome("comfort")&&hc.SetTestHome("comfort")&&hc.Profile.Revision==rev+1&&hc.Profile.Balance==retained,"test door selects one known home at zero cost and no duplicate write");
        hc=new CareerService(new CareerStore(homes));
        Check(hc.Profile.CurrentHomeId=="comfort"&&hc.StartFreeStream()&&!hc.SetTestHome("dorm"),"installed home restored; live show blocks move");
        Check(hc.Profile.EncoderHeight==360&&hc.Profile.EncoderFps==15&&hc.Profile.EncoderKbps==1200,"native defaults for missing encoder settings");
        long er=hc.Profile.Revision;Check(!hc.SetEncoderSettings(719,15,1200)&&hc.SetEncoderSettings(540,24,4500)&&hc.SetEncoderSettings(540,24,4500)&&hc.Profile.Revision==er+1,"only real encoder presets persist, with no duplicate write");
        var enc=new CareerService(new CareerStore(homes)).Profile;
        Check(enc.EncoderHeight==540&&enc.EncoderFps==24&&enc.EncoderKbps==4500,"desired encoder preset round trips independently of hardware capability");
        Check(StreamRules.ViewerNickname(-1)==null&&StreamRules.ViewerNickname(5)==AudienceModel.Nick(5),"moderation shows same public nickname");

        string panels=Path.Combine(Path.GetTempPath(),"streamer-panel-"+Guid.NewGuid().ToString("N"));
        var ps=new CareerStore(panels);var pc=FundedEquipmentFixture(ps);long beforePanel=pc.Profile.Balance;
        Check(pc.Profile.EquippedEquipmentId(EquipmentCategory.Monitor)==EquipmentCatalog.NoMonitor && !pc.Profile.IsEquipmentPurchased(EquipmentCatalog.SecondMonitor),"no unearned second monitor on legacy/default desk");
        Check(pc.PurchaseEquipment(EquipmentCatalog.SecondMonitor)&&!pc.Profile.IsEquipmentOwned(EquipmentCatalog.SecondMonitor)&&!pc.EquipEquipment(EquipmentCatalog.SecondMonitor)&&pc.PickUpDelivery()&&pc.Profile.EquippedEquipmentId(EquipmentCategory.Monitor)==EquipmentCatalog.NoMonitor,"paid and carried monitor not yet installed or visible");
        pc=new CareerService(ps);Check(pc.InstallDelivery()&&pc.Profile.EquippedEquipmentId(EquipmentCategory.Monitor)==EquipmentCatalog.SecondMonitor&&pc.Profile.Balance==beforePanel-6490&&!pc.PurchaseEquipment(EquipmentCatalog.SecondMonitor),"installation equips actual second monitor and purchase stays single");
        pc=new CareerService(ps);Check(pc.Profile.IsEquipmentOwned(EquipmentCatalog.SecondMonitor)&&pc.EquipEquipment(EquipmentCatalog.NoMonitor)&&pc.EquipEquipment(EquipmentCatalog.SecondMonitor),"reloading and re-equipping the owned display are free");
        Check(EquipmentCatalog.Get("pc_creator").PriceRubles==119900&&
            EquipmentCatalog.Get("pc_performance").PriceRubles==327500&&
            EquipmentCatalog.Get("pc_studio_ultra").PriceRubles==499900&&
            EquipmentCatalog.Get("pc_flagship").PriceRubles==2049900&&
            EquipmentCatalog.Get("camera_cinema").PriceRubles==99900&&
            EquipmentCatalog.Get("mic_mk02").PriceRubles==StreamRules.MicrophonePrice,
            "dated market-anchored fictional catalog plus preserved original microphone");
        string ultraDir=Path.Combine(Path.GetTempPath(),"streamer-ultra-"+Guid.NewGuid().ToString("N"));
        var ultraStore=new CareerStore(ultraDir);var ultra=FundedEquipmentFixture(ultraStore);int original=ultra.Profile.Balance;
        Check(ultra.PurchaseEquipment("pc_studio_ultra")&&!ultra.Profile.IsEquipmentOwned("pc_studio_ultra")&&
            ultra.PickUpDelivery()&&ultra.InstallDelivery()&&ultra.Profile.Balance==original-499900,"studio ultra one invoice then installation");
        var installed=new CareerService(ultraStore);
        Check(installed.Profile.EquippedEquipmentId(EquipmentCategory.PC)=="pc_studio_ultra"&&
            !installed.PurchaseEquipment("pc_studio_ultra")&&EquipmentCatalog.CameraFeed("pc_studio_ultra","camera_cinema").Width==448&&
            EquipmentCatalog.Get("pc_studio_ultra").GameRenderWidth==1440,"mid-flagship model persists, real capabilities without double charge");
        var low=CareerProfile.New();
        Check(low.EquippedEquipmentId(EquipmentCategory.PC)=="pc_starter"&&
            low.EquippedEquipmentId(EquipmentCategory.Microphone)=="mic_budget"&&
            low.EquippedEquipmentId(EquipmentCategory.Camera)=="camera_none"&&!low.CameraFeed.Available&&
            low.SceneSelection==BroadcastScene.Game&&!low.CameraEnabled&&!low.HasSceneController,
            "new career actual starter equipment, no invented camera or controller");
        Check(!low.PurchaseStudioEquipment("pc_creator")&&low.Balance==StreamRules.InitialBalance&&
            low.PendingDeliveryKind==DeliveryKind.None,"insufficient funds cannot magically buy a PC");

        string dir=Path.Combine(Path.GetTempPath(),"streamer-equipment-"+Guid.NewGuid().ToString("N"));
        var store=new CareerStore(dir);var c=FundedEquipmentFixture(store);
        long start=c.Profile.Balance;
        Check(!c.SetScene(BroadcastScene.Room)&&!c.SetCameraEnabled(true)&&!c.SetSceneFromController(BroadcastScene.Game),
            "camera-only source and hardware shortcut are unavailable on absent gear");
        Check(c.PurchaseEquipment("pc_creator")&&c.Profile.Balance==start-119900&&
            c.Profile.PendingDeliveryKind==DeliveryKind.Equipment&&c.Profile.PendingEquipmentId=="pc_creator"&&
            c.Profile.ActiveDeliveryStatus==OrderStatus.AtDoor&&c.Profile.EquipmentPaidRubles("pc_creator")==119900&&
            !c.Profile.IsEquipmentOwned("pc_creator")&&c.Profile.EquippedEquipmentId(EquipmentCategory.PC)=="pc_starter",
            "paid PC pending physical delivery; ownership/equipping after actual installation");
        Check(!c.PurchaseEquipment("pc_creator")&&!c.PurchaseEquipment("camera_hd")&&!c.PurchaseMicrophone()&&
            !c.PurchaseDeskMat("mat_small_ink")&&!c.EquipEquipment("pc_creator"),
            "single slot blocks duplicate payment or second kind of order, pending item not equipped");
        string order=string.Join(" ",OfflineWebCatalog.Get("lavka.local/order",c).Facts);
        Check(order.Contains("ПК Creator")&&order.Contains(StreamRules.Rubles(119900))&&order.Contains("Коробка у входной двери"),
            "browser actual generic equipment order/status/paid price");
        var reload=new CareerService(store);
        Check(reload.Profile.PendingEquipmentId=="pc_creator","reload actual paid delivery before pickup");
        using(var held=new FileStream(Path.Combine(dir,"career.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None))
            Check(!reload.PickUpDelivery()&&reload.Profile.ActiveDeliveryStatus==OrderStatus.AtDoor,
                "failed atomic pickup does not move parcel");
        Check(reload.PickUpDelivery(),"pickup actual equipment");
        var carried=new CareerService(store);
        Check(carried.Profile.ActiveDeliveryStatus==OrderStatus.Carried&&carried.Profile.PendingEquipmentId=="pc_creator"&&
            carried.InstallDelivery()&&carried.Profile.PendingDeliveryKind==DeliveryKind.None&&
            carried.Profile.IsEquipmentOwned("pc_creator")&&carried.Profile.EquippedEquipmentId(EquipmentCategory.PC)=="pc_creator",
            "carried save -> install actual equipment, one install and no extra debit");
        long afterPc=carried.Profile.Balance;
        Check(!carried.InstallDelivery()&&carried.EquipEquipment("pc_starter")&&carried.EquipEquipment("pc_creator")&&
            carried.Profile.Balance==afterPc,"re-equip purchased/free PC without repeating transaction");

        Check(carried.PurchaseEquipment("camera_4k")&&!carried.Profile.CameraFeed.Available&&
            carried.PickUpDelivery()&&carried.InstallDelivery(),"actual camera arrives and installed");
        var cam=carried.Profile.CameraFeed;
        Check(cam.Available&&cam.Width==320&&cam.Height==180&&cam.FramesPerSecond==20&&!carried.Profile.CameraEnabled,
            "actual camera encode caps = componentwise PC/camera minimum; default camera off");
        Check(carried.SetScene(BroadcastScene.PictureInPicture)&&carried.Profile.CameraEnabled&&
            carried.Profile.SceneSelection==BroadcastScene.PictureInPicture&&carried.SetScene(BroadcastScene.Room)&&
            !carried.SetSceneFromController(BroadcastScene.Game),"software scene switching with installed source works even before optional pult");
        Check(carried.SetCameraEnabled(false)&&!carried.Profile.CameraEnabled&&carried.Profile.SceneSelection==BroadcastScene.Game&&
            carried.SetCameraEnabled(true)&&carried.Profile.SceneSelection==BroadcastScene.Game,
            "camera toggle never leaves an invalid room/PIP composition");
        Check(carried.PurchaseEquipment("controller_compact")&&carried.PickUpDelivery()&&carried.InstallDelivery()&&
            carried.Profile.HasSceneController&&carried.SetSceneFromController(BroadcastScene.Room),
            "optional installed controller invokes same real scene command");
        long sceneWallet=carried.Profile.Balance,sceneRevision=carried.Profile.Revision;
        Check(carried.SetSceneFromController(BroadcastScene.Room)&&carried.Profile.Revision==sceneRevision&&
            carried.SetSceneFromController(BroadcastScene.PictureInPicture)&&carried.Profile.SceneSelection==BroadcastScene.PictureInPicture&&
            carried.SetSceneFromController(BroadcastScene.Room)&&carried.Profile.Balance==sceneWallet,"repeat hardware press idempotent, other key changes scene without payment");

        Check(carried.PurchaseEquipment("mic_broadcast")&&carried.Profile.PendingDeliveryKind==DeliveryKind.Equipment&&
            carried.PickUpDelivery()&&carried.InstallDelivery()&&
            carried.Profile.EquippedEquipmentId(EquipmentCategory.Microphone)=="mic_broadcast"&&
            carried.Profile.MicrophonePaidRubles==0&&carried.Profile.OrderStatus==OrderStatus.Available&&
            carried.Profile.UpgradedMicrophone,"top microphone generic ownership independent of legacy MK-02");
        Check(StreamRules.EvaluateMic(.25,"mic_broadcast")==MicQuality.Normal&&
            StreamRules.EvaluateMic(.25,EquipmentCatalog.LegacyMic)==MicQuality.Quiet&&
            StreamRules.MicLow("mic_broadcast")==.22,"actual SKU-specific sound quality, not guaranteed income");
        Check(string.Join(" ",OfflineWebCatalog.Get("spravka.local/sound",carried).Facts).Contains("22–86"),
            "browser real installed microphone range");
        Check(carried.SetMicGain(.25)&&carried.StartStream(411)&&
            carried.ActiveSession.MicrophoneProductId=="mic_broadcast"&&carried.ActiveSession.MicQuality==MicQuality.Normal&&
            !carried.PurchaseEquipment("pc_flagship")&&!carried.EquipEquipment("mic_budget"),
            "stream snapshots actual mic and blocks physical upgrade mid-air");
        int eventCount=carried.ActiveSession.DiaryEvents.Count;long revision=carried.Profile.Revision;
        using(var held=new FileStream(Path.Combine(dir,"career.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None))
            Check(!carried.SetScene(BroadcastScene.PictureInPicture)&&carried.Profile.SceneSelection==BroadcastScene.Room&&
                carried.ActiveSession.DiaryEvents.Count==eventCount&&carried.Profile.Revision==revision,
                "failed real scene save causes no false event");
        Check(carried.SetScene(BroadcastScene.PictureInPicture)&&carried.SetCameraEnabled(false)&&
            carried.ActiveSession.DiaryEvents.Any(e=>e.Kind==BroadcastEventKind.SceneChanged)&&
            carried.ActiveSession.DiaryEvents.Any(e=>e.Kind==BroadcastEventKind.CameraStateChanged),
            "live scene changes commit and produce actual events without changing donations");
        carried.Advance(150);
        Check(carried.ActiveSession==null&&carried.Profile.History[0].AppliedMicrophoneId=="mic_broadcast"&&
            !carried.Profile.GoalComplete,"top mic sound snapshot persists, no fake legacy milestone");
        var afterStream=new CareerService(store);
        Check(!afterStream.Profile.CameraEnabled&&afterStream.Profile.SceneSelection==BroadcastScene.Game&&
            afterStream.Profile.History[0].AppliedMicrophoneId=="mic_broadcast","scene and actual model save reload");
        long beforeLegacy=afterStream.Profile.Balance;
        Check(afterStream.PurchaseEquipment(EquipmentCatalog.LegacyMic)&&
            afterStream.Profile.PendingDeliveryKind==DeliveryKind.Microphone&&
            afterStream.Profile.PendingEquipmentId==EquipmentCatalog.LegacyMic&&
            afterStream.Profile.Balance==beforeLegacy-StreamRules.MicrophonePrice&&
            afterStream.PickUpMicrophone()&&afterStream.InstallMicrophone()&&
            afterStream.Profile.EquippedEquipmentId(EquipmentCategory.Microphone)==EquipmentCatalog.LegacyMic&&
            afterStream.Profile.MicrophonePaidRubles==StreamRules.MicrophonePrice&&afterStream.Profile.IsEquipmentOwned("mic_broadcast"),
            "old mic wrapper and generic shop entry same single legacy ledger, both owned");
        Check(afterStream.EquipEquipment("mic_broadcast"),"free reselect already installed microphone");

        Check(afterStream.PurchaseDeskMat("mat_small_ink")&&!afterStream.PurchaseEquipment("pc_flagship")&&
            afterStream.PickUpDelivery()&&afterStream.InstallDelivery(),
            "old desk mat owns same delivery slot and exact debit");
        Check(afterStream.PurchaseEquipment("pc_flagship")&&afterStream.PickUpDelivery()&&afterStream.InstallDelivery()&&
            afterStream.PurchaseEquipment("camera_cinema")&&afterStream.PickUpDelivery()&&afterStream.InstallDelivery(),
            "expensive real-price classes use same verified physical delivery");
        var hi=afterStream.Profile.CameraFeed;
        Check(hi.Width==512&&hi.Height==288&&hi.FramesPerSecond==30&&
            EquipmentCatalog.Get(afterStream.Profile.EquippedEquipmentId(EquipmentCategory.PC)).GameRenderWidth==1600,
            "virtual source real limits improve with actual installed equipment, no host FPS claim");
        Check(afterStream.SetScene(BroadcastScene.Room)&&afterStream.EquipEquipment("camera_none")&&
            !afterStream.Profile.CameraFeed.Available&&!afterStream.Profile.CameraEnabled&&afterStream.Profile.SceneSelection==BroadcastScene.Game&&
            afterStream.EquipEquipment("camera_cinema"),"remove/reequip camera preserves ownership, invalid scene falls back");
        var final=new CareerService(store);
        Check(final.HasSave&&final.Profile.IsValid()&&final.Profile.IsEquipmentOwned("pc_creator")&&
            final.Profile.IsEquipmentOwned("camera_4k")&&final.Profile.IsEquipmentOwned("controller_compact")&&
            final.Profile.EquippedEquipmentId(EquipmentCategory.PC)=="pc_flagship"&&
            final.Profile.OwnedEquipmentIds.Count==12&&final.Profile.IsEquipmentOwned(EquipmentCatalog.NoMonitor)&&!final.Profile.IsEquipmentOwned(EquipmentCatalog.SecondMonitor),"all previously bought physical products persist together");
        // Source of funds fixture remains labelled synthetic; production code has no wallet top-up.
        long paid=final.Profile.OwnedEquipmentIds.Sum(id=>(long)(final.Profile.EquipmentPaidRubles(id)??0));
        Check(final.Profile.Balance==start-paid-final.Profile.DeskMatPaidRubles("mat_small_ink").Value&&
            final.Profile.EquipmentPaidRubles(EquipmentCatalog.LegacyMic)==1999,
            "aggregate actual purchase ledger, old mic counted exactly once");

        // v4 fixture with existing legacy mic and no generic purchases, synthetic high wallet only for testing.
        string oldDir=Path.Combine(Path.GetTempPath(),"streamer-equipment-v4-"+Guid.NewGuid().ToString("N"));
        var oldStore=new CareerStore(oldDir);var old=FundedEquipmentFixture(oldStore);
        Check(old.PurchaseMicrophone()&&old.PickUpMicrophone()&&old.InstallMicrophone()&&old.StartStream(42),"legacy installed mic fixture");
        old.Advance(150);
        long legacyBalance=old.Profile.Balance;
        var envelope=JsonNode.Parse(File.ReadAllText(oldStore.SavePath)).AsObject();
        var body=JsonNode.Parse(envelope["Data"].GetValue<string>()).AsObject();
        body["Version"]=4;
        foreach(string name in new[]{"StudioEquipmentPurchases","EquippedPcId","EquippedCameraId","EquippedMicId","EquippedControllerId",
            "PendingStudioEquipmentId","StudioEquipmentOrderStatus","SceneSelection","CameraEnabled"})body.Remove(name);
        foreach(var oldEntry in body["History"].AsArray())oldEntry.AsObject().Remove("MicrophoneProductIdAtSettlement");
        string data=body.ToJsonString();envelope["Data"]=data;
        envelope["Checksum"]=Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(data)));
        File.WriteAllText(oldStore.SavePath,envelope.ToJsonString());
        var migrated=new CareerService(oldStore);
        Check(migrated.HasSave&&migrated.Profile.Version==CareerProfile.CurrentVersion&&
            migrated.Profile.EquippedEquipmentId(EquipmentCategory.Microphone)==EquipmentCatalog.LegacyMic&&
            migrated.Profile.MicrophonePaidRubles==1999&&migrated.Profile.Balance==legacyBalance&&
            migrated.Profile.History[0].AppliedMicrophoneId==EquipmentCatalog.LegacyMic&&
            !migrated.Profile.CameraFeed.Available&&migrated.Profile.OwnedEquipmentIds.Count==6&&migrated.Profile.EquippedEquipmentId(EquipmentCategory.Monitor)==EquipmentCatalog.NoMonitor,
            "v4→v5 maps legacy owned mic and actual price, other devices remain starter/absent");
        Check(migrated.EquipEquipment("mic_budget")&&!migrated.Profile.UpgradedMicrophone&&
            migrated.Profile.OrderStatus==OrderStatus.Installed&&migrated.EquipEquipment(EquipmentCatalog.LegacyMic)&&
            migrated.Profile.Balance==legacyBalance,"legacy paid mic stays owned when re-equipping starter");
        Console.WriteLine("Equipment QA: dated prices, single generic/legacy/mat delivery, atomic pickup/scene retry, real installed camera+PC caps, independent mic range, no duplicate monetary debit, v4 migration.");
    }
}
