#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    internal sealed partial class ApartmentPlayerProbe
    {
        // A separate anonymous career with real paid/installed devices and the actual Director.
        // No OS camera, owner's avatar/save, fake camera.Render or measured GPU FPS claim.
        IEnumerator PremiumEncoderJourney()
        {
            Check(string.Equals(apartment.IsolatedSaveDirectory,preparedSlot,StringComparison.OrdinalIgnoreCase),
                "premium encoder uses only the disposable career");
            if(File.Exists(StudioAvatarPath.Resolve(Environment.GetCommandLineArgs(),Application.dataPath)))
                throw new ProbeSkip("Optional local avatar present; no premium portrait capture permitted.");
            var store=new CareerStore(preparedSlot);var old=store.Load();var p=CareerProfile.New();
            const int gross=4000000;int net=gross-StreamRules.PlatformFee(gross);
            p.TotalGrossDonations=gross;p.TotalPlatformFees=gross-net;p.TotalTransferFees=StreamRules.WithdrawalFee(net);
            p.TotalCashTransferred=net-p.TotalTransferFees;p.Balance=p.InitialSavingsRubles+p.TotalCashTransferred;
            Check(old.Status==CareerLoadStatus.Loaded&&store.Commit(p,old.Profile,old.Status,true,out _),
                "premium encoder isolated balanced seed, not gameplay income");
            yield return Reload();
            foreach(string sku in new[]{"camera_cinema","pc_studio_ultra","pc_flagship"})
                Check(Career.PurchaseEquipment(sku)&&Career.PickUpDelivery()&&Career.InstallDelivery(),
                    "premium encoder actual paid and installed: "+sku);
            Check(Career.EquipEquipment("pc_studio_ultra"),"select owned Ultra hardware before opening studio");
            yield return null;yield return Seat();yield return SettleView();
            var pc=apartment.GetComponentInChildren<ComputerDesktop>();var lens=Rig.StudioLens;
            Check(pc&&lens&&Rig.StudioSubject&&Rig.StudioSubject.gameObject.activeInHierarchy,
                "installed Cinema has an actual fixed scene lens and seated public presenter");
            Vector3 lensPosition=lens.position;Quaternion lensRotation=lens.rotation;
            Click("Режиссёрская");yield return null;
            Click("Размер кадра");yield return null;
            Click("Частота кадров");yield return null;
            Click("Частота кадров");yield return null;
            Check(Career.Profile.EncoderHeight==540&&Career.Profile.EncoderFps==27,"actual Director selects the new 27 preset");
            Click("Режиссёрская сцена 2");yield return null;
            yield return WaitForPremiumOutput(pc,448,252,27,"ultra");
            var surface=ProgramTexture(pc);
            ReadPortrait(surface,"premium-ultra");
            Click("Частота кадров");yield return null;
            Check(Career.Profile.EncoderFps==30&&new CareerService(store).Profile.EncoderFps==30,
                "actual Director selects 30 and persisted selection is independent of device cap");
            yield return WaitForPremiumOutput(pc,448,252,27,"ultra with requested 30");
            Check(ProgramTexture(pc)==surface,"requested 30 does not rebuild unchanged Ultra camera output");
            long cash=Career.Profile.Balance;
            Check(Career.EquipEquipment("pc_flagship")&&Career.Profile.Balance==cash,"owned Flagship reselect is free");
            yield return null;yield return null;
            Check(Rig.StudioLens==lens&&Vector3.Distance(lensPosition,lens.position)<.0001f&&
                Quaternion.Angle(lensRotation,lens.rotation)<.05f,"upgraded PC does not move the physical Cinema lens");
            Click("Пуск или остановка трансляции");yield return null;
            var session=Career.ActiveSession;
            Check(session!=null&&session.IsFreeBroadcast&&!session.UsesFps,"premium on-air host remains a real free broadcast");
            yield return WaitForPremiumOutput(pc,512,288,30,"flagship live");
            ReadPortrait(ProgramTexture(pc),"premium-flagship");
            Click("Битрейт");yield return null;Click("Битрейт");yield return null;Click("Битрейт");yield return null;
            var reduced=StudioEncoder.CameraOutput(Career.Profile.CameraFeed,Career.Profile.EncoderHeight,Career.Profile.EncoderFps,Career.Profile.EncoderKbps);
            Check(Career.Profile.EncoderKbps==400&&reduced.Width<512&&reduced.Height<288,
                "real live bitrate control computes a smaller bounded texture");
            yield return WaitForPremiumOutput(pc,reduced.Width,reduced.Height,30,"flagship live reduced bitrate");
            Check(ReferenceEquals(session,Career.ActiveSession)&&Career.FinishStream()&&!Career.FinishStream(),
                "both premium presets and bitrate changes preserve one live session and one settlement");
            report.AppendLine("PREMIUM ENCODER actual Texture and requested cap proved; WARP is not an achieved 27/30 FPS benchmark.");
        }

        IEnumerator WaitForPremiumOutput(ComputerDesktop pc,int width,int height,int rate,string name)
        {
            int initial=pc.ProbeWebcamFrames;float deadline=Time.realtimeSinceStartup+45;
            RenderTexture output=null;
            do{
                yield return null;
                output=ProgramTexture(pc);
            }while(Time.realtimeSinceStartup<deadline&&(!output||!output.IsCreated()||output.width!=width||output.height!=height||
                pc.ProbeWebcamRequestedRate!=rate||pc.ProbeWebcamFrames<=initial+1));
            yield return new WaitForEndOfFrame();
            output=ProgramTexture(pc);
            Check(output&&output.IsCreated()&&output.width==width&&output.height==height&&
                pc.ProbeWebcamRequestedRate==rate&&pc.ProbeWebcamFrames>initial+1,
                "premium real fresh program texture and requested rate: "+name+" "+width+"x"+height+" / "+rate);
            Text status=null;foreach(var label in pc.ProbeCanvas.GetComponentsInChildren<Text>())
                if(label.name=="Выход устройства")status=label;
            Check(status&&status.text.Contains(width+" × "+height)&&status.text.Contains("до "+rate+" кадр/с"),
                "visible Director reports the actual constrained output, not a claimed hardware FPS: "+name);
            report.AppendLine("PREMIUM FRAME "+name+" actual="+output.width+"x"+output.height+" requestedCap="+pc.ProbeWebcamRequestedRate);
        }
    }
}
#endif
