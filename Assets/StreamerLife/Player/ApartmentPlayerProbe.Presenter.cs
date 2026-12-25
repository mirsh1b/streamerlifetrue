#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // Physical player journey, not the separate desktop's chart-routing fixture.
    // Read only the actual program texture already drawn for the installed camera.
    internal sealed partial class ApartmentPlayerProbe
    {
        IEnumerator PresenterWebcamJourney()
        {
            Check(string.Equals(apartment.IsolatedSaveDirectory,preparedSlot,StringComparison.OrdinalIgnoreCase),
                "portrait fixture is restricted to the disposable career");
            // The public runner must never read or photograph a private optional avatar.
            var privateFile=StudioAvatarPath.Resolve(Environment.GetCommandLineArgs(),Application.dataPath);
            if(File.Exists(privateFile))throw new ProbeSkip("Optional local avatar present; no portrait capture permitted.");

            var store=new CareerStore(preparedSlot);var loaded=store.Load();var p=CareerProfile.New();
            const int gross=54000;int net=gross-StreamRules.PlatformFee(gross);
            p.TotalGrossDonations=gross;p.TotalPlatformFees=gross-net;p.TotalTransferFees=StreamRules.WithdrawalFee(net);
            p.TotalCashTransferred=net-p.TotalTransferFees;p.Balance=p.InitialSavingsRubles+p.TotalCashTransferred;
            Check(loaded.Status==CareerLoadStatus.Loaded&&store.Commit(p,loaded.Profile,loaded.Status,true,out _),
                "isolated camera fixture has balanced seed funds; not gameplay earnings");
            yield return Reload();
            foreach(string sku in new[]{"camera_hd",EquipmentCatalog.SecondMonitor})
                Check(Career.PurchaseEquipment(sku)&&Career.PickUpDelivery()&&Career.InstallDelivery(),
                    "fixture installed paid equipment with regular career commands: "+sku);
            yield return null;yield return Seat();yield return SettleView();
            var pc=apartment.GetComponentInChildren<ComputerDesktop>();
            Check(pc&&Rig.StudioLens&&Rig.StudioSubject&&Rig.StudioFramingCenter&&Rig.SecondaryScreenCenter&&
                Rig.SecondaryScreenCenter.gameObject.activeInHierarchy,"actual camera, actor and two physical monitors are fitted");
            var mainGlow=Rig.ScreenCenter.GetComponentInChildren<Light>(true);
            var sideGlow=Rig.SecondaryScreenCenter.GetComponentInChildren<Light>(true);
            Check(MonitorDiffuseEmission.FollowsGlass(mainGlow,Rig.ScreenCenter,MonitorViewport.WidthMeters,
                MonitorViewport.WidthMeters/MonitorViewport.Aspect,false)&&mainGlow.isActiveAndEnabled,
                "physical primary glass emits one real room spill toward the seated player");
            Check(MonitorDiffuseEmission.FollowsGlass(sideGlow,Rig.SecondaryScreenCenter,WorkstationRig.SecondaryPanelWidth,
                WorkstationRig.SecondaryPanelHeight,true)&&sideGlow.isActiveAndEnabled,
                "second purchased panel emits its own correctly oriented room spill");
            Check(Rig.ScreenCenter.GetComponentsInChildren<Light>(true).Length==1&&
                Rig.SecondaryScreenCenter.GetComponentsInChildren<Light>(true).Length==1,
                "no duplicate, avatar-only or diagnostic monitor illumination");
            report.AppendLine("PORTRAIT monitor-spill primary="+mainGlow.intensity+" nits; companion="+sideGlow.intensity+
                " nits; same room emitter for first-person and viewer lenses");
            var actor=Rig.StudioSubject.GetComponentInParent<StudioActor>();
            Transform gaze=null,hips=null,leftWrist=null,rightWrist=null;
            Transform leftShoulder=null,rightShoulder=null,leftElbow=null,rightElbow=null,crown=null;
            if(actor)foreach(var t in actor.GetComponentsInChildren<Transform>())
            {
                if(t.name=="Анатомическая ось взгляда")gaze=t;
                if(t.name=="Hips")hips=t;
                if(t.name=="LeftHand")leftWrist=t;
                if(t.name=="RightHand")rightWrist=t;
                if(t.name=="LeftArm")leftShoulder=t;
                if(t.name=="RightArm")rightShoulder=t;
                if(t.name=="LeftForeArm")leftElbow=t;
                if(t.name=="RightForeArm")rightElbow=t;
                if(t.name=="StudioCrown")crown=t;
            }
            Check(actor&&actor.isActiveAndEnabled&&gaze,"real seated performer exposes the anatomical head/gaze axis");
            bool skinned=actor.GetComponentInChildren<SkinnedMeshRenderer>()!=null;
            Check(leftShoulder&&rightShoulder&&leftElbow&&rightElbow&&leftWrist&&rightWrist&&(skinned?hips:crown),
                "real model exposes both shoulders, elbow and wrist joints and crown or skinned seat root");
            report.AppendLine(skinned?"PORTRAIT source=public packaged skinned model":"PORTRAIT source=public built-in procedural host with anatomical contact landmarks");
            Click("Режиссёрская");yield return null;
            Click("Режиссёрская сцена 2");yield return null;
            Click("Пуск или остановка трансляции");yield return null;
            var live=Career.ActiveSession;
            Check(live!=null&&Career.Profile.CameraEnabled&&Career.Profile.SceneSelection==BroadcastScene.Room,
                "actual studio broadcasts the host scene without starting a minigame");
            Check(pc.ProbeSideOutput!=null,"purchased second screen is mounted");
            // Set up the second screen's actual audience-return control; not a pointer-hit assertion.
            ButtonNamed(pc.ProbeSideOutput,"Открыть эфир на втором").onClick.Invoke();yield return null;
            var lens=Rig.StudioLens;var position=lens.position;var rotation=lens.rotation;
            var frameCenter=Rig.StudioFramingCenter.position;var seatBase=hips?hips.position:actor.transform.position;
            Flow.ApplySeatedControls(true,0,0,0,false);
            Check(Flow.IsInspectingDesk,"real RMB toggles freely looking around the computer");
            Vector3 primary=Rig.ScreenCenter.position, side=Rig.SecondaryScreenCenter.position;
            Vector3 eye=Flow.Player.Eyes.transform.position;
            Vector3 away=eye+Quaternion.AngleAxis(26f*Mathf.Sign(Vector3.SignedAngle(side-eye,primary-eye,Vector3.up)),Vector3.up)*(primary-eye);
            Vector3 wristL=Vector3.zero,wristR=Vector3.zero;
            var shots=new List<Color32[]>();var directions=new List<Vector3>();var visualFaults=new List<string>();
            void Visual(bool ok,string note){report.AppendLine((ok?"POSE OK ":"POSE FAIL ")+note);if(!ok)visualFaults.Add(note);}
            var targets=new[]{primary,side,away};var glass=new[]{Rig.ScreenCenter,Rig.SecondaryScreenCenter,null};
            var labels=new[]{"primary","side","free"};
            for(int i=0;i<targets.Length;i++)
            {
                yield return TurnSeatedToward(targets[i]);
                Check(Flow.TryReadSeatedGaze(out _,out _,out var selected)&&selected==glass[i],
                    "physical eye identifies intended display or free room: "+labels[i]);
                // When the desktop has nothing visible normal camera demand sleeps. Do not force
                // Camera.Render or enable an offscreen lens in order to manufacture an image.
                int first=pc.ProbeWebcamFrames;float timeout=Time.realtimeSinceStartup+40;
                int settled=0;
                while((settled<8||pc.ProbeWebcamFrames<=first+1)&&Time.realtimeSinceStartup<timeout)
                    {settled++;yield return null;}
                yield return new WaitForEndOfFrame();
                Check(pc.ProbeWebcamFrames>first+1&&ReferenceEquals(live,Career.ActiveSession),
                    "fresh on-air webcam frames, not a frozen or restarted session: "+labels[i]);
                Visual(Vector3.Distance(position,lens.position)<.0001f&&Quaternion.Angle(rotation,lens.rotation)<.05f&&
                    Vector3.Distance(Rig.StudioFramingCenter.position,frameCenter)<.0001f&&
                    Vector3.Distance(hips?hips.position:actor.transform.position,seatBase)<.012f,
                    "same physical lens, framing and seated root: "+labels[i]);
                if(glass[i])
                {
                    var ray=new Ray(gaze.position,gaze.forward);var plane=new Plane(glass[i].forward,glass[i].position);
                    bool hit=plane.Raycast(ray,out float distance)&&distance>0;
                    Vector3 delta=ray.GetPoint(distance)-glass[i].position;
                    float w=i==0?MonitorViewport.WidthMeters:WorkstationRig.SecondaryPanelWidth;
                    Visual(hit&&Mathf.Abs(Vector3.Dot(delta,glass[i].right))<w*.5f&&Mathf.Abs(Vector3.Dot(delta,glass[i].up))<w/(2f*MonitorViewport.Aspect),
                        "anatomical head ray reaches the real monitor glass: "+labels[i]);
                }
                var output=ProgramTexture(pc);
                if(!output)throw new InvalidOperationException("Actual studio/channel return has no rendered texture: "+labels[i]);
                // Both a real control-room image and the audience return must show the very same pixels.
                RenderTexture viewerReturn=null;
                foreach(var layer in pc.ProbeSideOutput.GetComponentsInChildren<RawImage>())
                    if(layer.name=="Камера на втором"&&layer.enabled)viewerReturn=layer.texture as RenderTexture;
                Check(viewerReturn==output,"both physical screens share the on-air room image: "+labels[i]);
                Camera optical=null;
                foreach(var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude))
                    if(c.targetTexture==output){optical=c;break;}
                Check(optical&&Vector3.Distance(optical.transform.position,lens.position)<.0001f&&
                    Vector3.Angle(optical.transform.forward,frameCenter-lens.position)<.08f&&
                    Mathf.Abs(optical.fieldOfView-StudioDevices.PortraitVerticalFov)<.01f,
                    "renderer used the installed fixed physical lens and framing center: "+labels[i]);
                var face=optical.WorldToViewportPoint(gaze.position);
                Visual(face.z>optical.nearClipPlane&&face.x>.1f&&face.x<.9f&&face.y>.1f&&face.y<.95f,
                    "seated face falls inside the real program image: "+labels[i]);
                // The fixed medium shot must show more than the face. Project genuine
                // anatomical landmarks from the rendered pose, including the part of each
                // forearm nearest the keyboard/mouse (80 percent from elbow to wrist).
                // No camera, rig or gaze target is adjusted for these checks.
                Vector3 headTop=crown?crown.position:gaze.position+gaze.up*.105f-gaze.forward*.035f;
                var framed=new[]{headTop,leftShoulder.position,rightShoulder.position,leftElbow.position,rightElbow.position,
                    Vector3.Lerp(leftElbow.position,leftWrist.position,.8f),Vector3.Lerp(rightElbow.position,rightWrist.position,.8f)};
                var parts=new[]{"crown","left shoulder","right shoulder","left elbow","right elbow","left outer forearm","right outer forearm"};
                for(int j=0;j<framed.Length;j++)
                {
                    var v=optical.WorldToViewportPoint(framed[j]);
                    report.AppendLine("FRAMING "+labels[i]+" "+parts[j]+" projected="+v.ToString("F4"));
                    Visual(v.z>optical.nearClipPlane&&v.x>.025f&&v.x<.975f&&v.y>.025f&&v.y<.975f,
                        "fixed lens shows "+parts[j]+": "+labels[i]);
                }
                if(i==0){wristL=leftWrist.position;wristR=rightWrist.position;}
                else Visual(Vector3.Distance(wristL,leftWrist.position)<.04f&&Vector3.Distance(wristR,rightWrist.position)<.04f,
                    "both wrists retain their desk contacts during a plain gaze shift: "+labels[i]);
                PresenterGeometryGate.Read(Rig,actor,optical,labels[i],Visual);
                shots.Add(ReadPortrait(output,labels[i]));directions.Add(gaze.forward);
                report.AppendLine(string.Format(CultureInfo.InvariantCulture,"PORTRAIT {0} actual={1}x{2} frame={3} headWorld={4} playerWorld={5} lens={6} current=room",
                    labels[i],output.width,output.height,pc.ProbeWebcamFrames,gaze.forward.ToString("F4"),Flow.Player.Eyes.transform.forward.ToString("F4"),position.ToString("F4")));
            }
            for(int i=1;i<shots.Count;i++)Visual(Vector3.Angle(directions[0],directions[i])>10&&
                ChangedPortraitPixels(shots[0],shots[i])>.004f,"fixed-lens portrait pixels and visible pose differ from primary: "+labels[i]);
            Flow.ApplySeatedControls(true,0,0,0,false);
            Check(!Flow.IsInspectingDesk,"second RMB returns cursor after webcam comparisons");
            // An isolated debug broadcast only; use its real settlement and leave no active session.
            Check(Career.FinishStream(),"isolated webcam test broadcast ends once");
            Check(visualFaults.Count==0,"all sampled camera, head, seat and image gates; faults: "+string.Join("; ",visualFaults));
        }

        IEnumerator TurnSeatedToward(Vector3 world)
        {
            // Feedback uses actual smoothed player eyes; no teleport, rig target override or camera rotation assignment.
            var eye=Flow.Player.Eyes.transform;float deadline=Time.realtimeSinceStartup+50f;
            while(Time.realtimeSinceStartup<deadline)
            {
                var want=Quaternion.LookRotation(world-eye.position,Vector3.up).eulerAngles;
                var actual=eye.eulerAngles;
                float yaw=Mathf.DeltaAngle(actual.y,want.y),pitch=Mathf.DeltaAngle(actual.x,want.x);
                if(Mathf.Abs(yaw)<.8f&&Mathf.Abs(pitch)<.8f)break;
                Flow.ApplySeatedControls(false,Mathf.Clamp(.48f*yaw,-16f,16f),Mathf.Clamp(-.48f*pitch,-12f,12f),0,false);
                yield return null;yield return null;yield return null;
            }
            Check(Vector3.Angle(eye.forward,world-eye.position)<2.5f,"actual RMB head look reaches the requested direction");
        }
        static RenderTexture ProgramTexture(ComputerDesktop pc)
        {
            foreach(var image in pc.ProbeCanvas.GetComponentsInChildren<RawImage>())
                if(image.name=="Виртуальная вебкамера"&&image.enabled&&image.texture is RenderTexture rt)return rt;
            return null;
        }
        Color32[] ReadPortrait(RenderTexture rt,string label)
        {
            var before=RenderTexture.active;Texture2D snapshot=null;
            try
            {
                RenderTexture.active=rt;snapshot=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);
                snapshot.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);snapshot.Apply();
                var pixels=snapshot.GetPixels32();var colors=new HashSet<int>();
                for(int y=rt.height/5;y<rt.height*4/5;y+=3)for(int x=rt.width/4;x<rt.width*3/4;x+=3)
                {var c=pixels[y*rt.width+x];colors.Add(((c.r>>4)<<8)|((c.g>>4)<<4)|(c.b>>4));}
                File.WriteAllBytes(Path.Combine(directory,"presenter-webcam-"+label+"-"+rt.width+"x"+rt.height+".png"),snapshot.EncodeToPNG());
                Check(colors.Count>12,"true program frame has a nonblank central subject area: "+label);
                return pixels;
            }
            finally{RenderTexture.active=before;if(snapshot)Destroy(snapshot);}
        }
        static float ChangedPortraitPixels(Color32[] a,Color32[] b)
        {
            if(a.Length!=b.Length||a.Length==0)return 0;
            int changed=0;
            for(int i=0;i<a.Length;i++){var p=a[i];var q=b[i];if(Math.Max(Math.Abs(p.r-q.r),Math.Max(Math.Abs(p.g-q.g),Math.Abs(p.b-q.b)))>=12)changed++;}
            return (float)changed/a.Length;
        }
    }
}
#endif
