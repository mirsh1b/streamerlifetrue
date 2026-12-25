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
            CheckCinemaClearance(lens,false);
            Check(Career.PurchaseDeskMat("mat_desk_wave")&&Career.PickUpDelivery()&&Career.InstallDelivery(),
                "wide desk mat is bought, carried and actually installed before premium lens inspection");
            yield return null;yield return null;
            Check(Rig.StudioLens==lens,"changing physical support retains the installed Cinema device");
            CheckCinemaClearance(lens,true);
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

        // Use the actual readable imported display mesh, not a loose collider or
        // a guessed camera screenshot. Check the same physical rays after cloth support lifts.
        static bool BlocksCinemaRay(Transform monitor,Vector3[] vertices,int[] triangles,Vector3 origin,Vector3 target)
        {
            var start=monitor.InverseTransformPoint(origin);var direction=monitor.InverseTransformPoint(target)-start;
            for(int i=0;i<triangles.Length;i+=3)
            {
                var a=vertices[triangles[i]];var edge1=vertices[triangles[i+1]]-a;var edge2=vertices[triangles[i+2]]-a;
                var h=Vector3.Cross(direction,edge2);float det=Vector3.Dot(edge1,h);
                if(Mathf.Abs(det)<1e-9f)continue;
                float f=1f/det;var s=start-a;float u=f*Vector3.Dot(s,h);
                if(u<0||u>1)continue;
                var q=Vector3.Cross(s,edge1);float v=f*Vector3.Dot(direction,q);
                if(v<0||u+v>1)continue;
                float t=f*Vector3.Dot(edge2,q);
                if(t>.00001f&&t<.99999f)return true;
            }
            return false;
        }
        void CheckCinemaClearance(Transform lens,bool wide)
        {
            var expected=StudioDevices.CinemaDeskMount+Vector3.up*(wide?StudioDevices.WideMatSupport:0f);
            Check(lens.parent&&lens.parent.parent==Rig.transform&&Vector3.Distance(lens.parent.localPosition,expected)<.0001f,
                "Cinema standing device follows real desk support: "+(wide?"wide cloth":"bare ash"));
            Check(Vector3.Angle(lens.forward,Rig.StudioFramingCenter.position-lens.position)<.08f,
                "fixed premium lens remains aimed at the same real seated framing after physical support registration");
            var filter=Rig.Monitor.GetComponent<MeshFilter>();
            Check(filter&&filter.sharedMesh&&filter.sharedMesh.isReadable,"actual imported monitor geometry available for Cinema ray checks");
            var mesh=filter.sharedMesh;var vertices=mesh.vertices;var triangles=mesh.triangles;
            Check(!BlocksCinemaRay(Rig.Monitor,vertices,triangles,lens.position,Rig.StudioFramingCenter.position),
                "Cinema centre ray does not cross any actual monitor triangle");
            var actor=Rig.StudioSubject.GetComponentInParent<StudioActor>();int landmarks=0;
            foreach(var t in actor.GetComponentsInChildren<Transform>())
            {
                string key=t.name;
                if(key!="Анатомическая ось взгляда"&&key!="StudioCrown"&&key!="Neck"&&key!="LeftArm"&&key!="RightArm"&&
                    key!="LeftForeArm"&&key!="RightForeArm"&&key!="LeftHand"&&key!="RightHand")continue;
                Check(!BlocksCinemaRay(Rig.Monitor,vertices,triangles,lens.position,t.position),
                    "Cinema physical sight reaches real "+key+" without the monitor shell");
                landmarks++;
            }
            Check(landmarks>=8,"Cinema evaluates actual seated anatomical landmarks");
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
            pc.ProbeRefresh();
            Text status=null;foreach(var label in pc.ProbeCanvas.GetComponentsInChildren<Text>())
                if(label.name=="Выход устройства")status=label;
            Check(status&&status.text.Contains(width+" × "+height)&&status.text.Contains("до "+rate+" кадр/с"),
                "visible Director reports the actual constrained output, not a claimed hardware FPS: "+name);
            report.AppendLine("PREMIUM FRAME "+name+" actual="+output.width+"x"+output.height+" requestedCap="+pc.ProbeWebcamRequestedRate);
        }
    }
}
#endif
