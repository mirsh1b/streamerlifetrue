#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace StreamerLifeTrue
{
    internal sealed partial class ApartmentPlayerProbe
    {
        // Uses the same disposable player slot as EquipmentJourney. The released
        // app, order, actual delivery collision, rig, producer and viewport are not bypassed.
        private IEnumerator WebcamJourney()
        {
            // Never capture or load an optional private presenter, even if someone invokes
            // the development flag on their personal install rather than the clean CI artifact.
            if(File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath)??"", "Avatar","Presenter.studioactor")))
            {
                report.AppendLine("SKIP webcam capture: local personal avatar override present.");
                yield break;
            }
            yield return Focused();
            Check(Flow.Mode==ApartmentMode.Walking&&!Career.IsBroadcastLive&&ParcelCount()==0,"camera journey starts walking with an empty delivery slot");
            const string sku="camera_hd";int price=EquipmentCatalog.Get(sku).PriceRubles;
            // Already authenticated test career. Additional actual deterministic earnings fund
            // purchases; these are accelerated QA simulation, not a played/rendered broadcast.
            if(Career.Profile.Balance<price)
            {
                foreach(int seed in new[]{403,7674,10498,15007})EarnFixture(seed);
                Check(Career.WithdrawDonations(),"real test broadcast earnings transferred for webcam");
            }
            int balance=Career.Profile.Balance;
            Check(balance>=price&&Career.PurchaseEquipment(sku),"actual priced virtual webcam order");
            Check(Career.Profile.Balance==balance-price&&!Rig.StudioLens&&!Career.Profile.CameraFeed.Available,"charged exactly once; delivery is not installed");
            yield return null;
            yield return PickUp(OnlyParcel());yield return InstallAtDesk();yield return null;
            Check(Career.Profile.EquippedEquipmentId(EquipmentCategory.Camera)==sku&&Career.Profile.CameraFeed.Available&&Rig.StudioLens&&Rig.StudioSubject,"physical installation creates a real lens and virtual subject");
            Check(Vector3.Distance(Rig.StudioLens.position,Rig.ScreenCenter.position)<.60f&&Rig.StudioSubject.IsChildOf(Rig.transform),
                "lens and portrait are attached to the actual workstation");
            yield return Seat();yield return SettleView();
            Check(Flow.RequestComputerView(ComputerViewMode.Focus),"same monitor-focus command as the seated player");
            yield return SettleView();
            var desks=UnityEngine.Object.FindObjectsByType<ComputerDesktop>(FindObjectsInactive.Exclude);
            Check(desks.Length==1,"single actual desktop owns the webcam");
            var desk=desks[0];
            Check(Rig.StudioLens.gameObject.activeInHierarchy&&Rig.StudioSubject.gameObject.activeInHierarchy,"seated virtual subject is visible to its own camera");
            var pixelsFromKnownPack=Resources.Load<TextAsset>("StudioAvatar/Presenter");
            var actor=Rig.GetComponentInChildren<StudioActor>(true);
            Check(actor!=null&&actor.gameObject.activeInHierarchy,"actual in-world presenter instance seated");
            bool skinned=actor.GetComponentInChildren<SkinnedMeshRenderer>(false)!=null;
            // Native CI runs a clean trusted Player, without the user's optional local model.
            // Explicitly distinguish the two legitimately supported shipped visuals in evidence.
            Check(!pixelsFromKnownPack||skinned,"shipped neutral pack uses a real active skinned presenter");
            report.AppendLine(pixelsFromKnownPack&&skinned?"Webcam presenter: shipped skinned neutral resource.":"Webcam presenter: included original fallback, not public neutral mesh.");
            Click("Режиссёрская");yield return null;
            Click("Режиссёрская сцена 2");yield return null;
            Check(Career.Profile.SceneSelection==BroadcastScene.Room&&Career.Profile.CameraEnabled,"actual in-app scene selection enables virtual camera");
            Click("Пуск или остановка трансляции");yield return null;
            var session=Career.ActiveSession;
            Check(session!=null&&session.IsFreeBroadcast&&!session.UsesFps,"real independent live broadcast with installed virtual camera");
            int before=desk.ProbeActualWebcamRenderedFrames;
            float until=Time.realtimeSinceStartup+14f;int frames=0;
            while((desk.ProbeActualWebcamRenderedFrames<=before+1||!desk.ProbeActualWebcamShown)&&(frames<24||Time.realtimeSinceStartup<until)){
                frames++;yield return null;
            }
            Check(desk.ProbeActualWebcamRenderedFrames>before+1&&desk.ProbeActualWebcamShown&&desk.ProbeActualWebcamFrame,"actual app virtual camera advances at least two HDRP renders and appears in its scene");
            yield return SaveWebcam(desk.ProbeActualWebcamFrame);
            yield return Capture("webcam-direct-program");
            Check(Flow.RequestComputerView(ComputerViewMode.Physical),"same production studio remains on visible physical glass");
            yield return SettleView();
            Check(ReferenceEquals(Career.ActiveSession,session)&&desk.ProbeActualWebcamShown,"physical projection preserves same live webcam scene");
            yield return Capture("webcam-on-real-monitor");
            Check(Flow.RequestComputerView(ComputerViewMode.Focus),"return to same app without ending the live session");
            yield return SettleView();
            Click("Пуск или остановка трансляции");yield return null;
            Click("Закончить эфир");yield return null;
            Check(Career.ActiveSession==null,"actual UI ends the isolated camera broadcast");
            // Camera lifetime regression (paired with the StudioDevices source fix): an owner
            // can select the already-owned no-camera option without leaving their seat.
            int after=Career.Profile.Balance;
            Check(Career.EquipEquipment(EquipmentCatalog.NoCamera),"remove installed virtual camera while still seated");
            yield return null;yield return null;
            Check(Flow.Mode==ApartmentMode.Computer&&!Rig.StudioLens&&!actor.gameObject.activeSelf,
                "removed camera stops drawing and animating the seated performer");
            Check(Career.EquipEquipment(sku),"reattach already-owned virtual webcam");
            yield return null;yield return null;
            Check(Rig.StudioLens&&actor.gameObject.activeSelf&&Rig.GetComponentInChildren<StudioActor>(false)==actor&&Career.Profile.Balance==after,
                "reattached camera reuses exactly one performer and charges nothing");
            Click("Студия");yield return null;
            Check(desk.MayStandFromKeyboard&&Flow.RequestStandAtComputer(),"normal walk-away command after camera broadcast");
            yield return WaitMode(ApartmentMode.Walking);
            Check(!actor.gameObject.activeSelf,"standing leaves no live hidden portrait animation");

        }
        private IEnumerator SaveWebcam(RenderTexture source)
        {
            yield return new WaitForEndOfFrame();
            Texture2D frame=null;var prior=RenderTexture.active;
            try{
                Check(source&&source.IsCreated()&&source.width>=160&&source.height>=90,"actual producer render target dimensions");
                RenderTexture.active=source;
                frame=new Texture2D(source.width,source.height,TextureFormat.RGB24,false);
                frame.ReadPixels(new Rect(0,0,source.width,source.height),0,0,false);frame.Apply(false);
                var colors=new HashSet<int>();int total=0,pink=0,black=0;
                var pixels=frame.GetPixels32();
                for(int y=2;y<frame.height;y+=3)for(int x=2;x<frame.width;x+=3)
                {
                    var p=pixels[y*frame.width+x];total++;
                    colors.Add(((p.r>>4)<<8)|((p.g>>4)<<4)|(p.b>>4));
                    if(p.r>210&&p.g<36&&p.b>210)pink++;
                    if(p.r+p.g+p.b<18)black++;
                }
                File.WriteAllBytes(Path.Combine(directory,"webcam-producer-actual-"+frame.width+"x"+frame.height+".png"),frame.EncodeToPNG());
                Check(colors.Count>12&&pink*100<total&&black*100<total*94,"real camera render is nonblank and not error magenta");
            }finally{RenderTexture.active=prior;if(frame)Destroy(frame);}
        }
    }
}
#endif
