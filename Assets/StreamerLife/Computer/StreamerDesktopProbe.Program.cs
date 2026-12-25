#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        internal Canvas ProbeSideOutput=>sideCanvas;
        internal int ProbeWebcamFrames=>virtualFeed?.RenderedFrames??0;
    }
    public sealed partial class StreamerDesktopProbe
    {
        RawImage ProgramLayer(string key)
        {
            foreach(var image in desktop.ProbeCanvas.GetComponentsInChildren<RawImage>())if(image.name==key)return image;
            return null;
        }

        // Program routing test chart, not a screenshot of a player's face or proof of the final portrait.
        // This test never opens an OS webcam, desktop or an optional local avatar file.
        IEnumerator VerifyPublicProgram()
        {
            var chart=new GameObject("Тестовая таблица маршрутизации видеосигнала");chart.transform.SetParent(transform,false);chart.transform.position=new Vector3(72,62,51);
            Material chartInk=null;VolumeProfile fixtureExposure=null;
            try{
                var boundary=chart.AddComponent<BoxCollider>();boundary.isTrigger=true;boundary.size=Vector3.one*6;
                var local=chart.AddComponent<Volume>();local.isGlobal=false;local.priority=2500;local.blendDistance=0;
                fixtureExposure=ScriptableObject.CreateInstance<VolumeProfile>();var exposure=fixtureExposure.Add<Exposure>();
                exposure.mode.Override(ExposureMode.Fixed);exposure.fixedExposure.Override(0);local.sharedProfile=fixtureExposure;
                var marker=GameObject.CreatePrimitive(PrimitiveType.Cube);marker.transform.SetParent(chart.transform,false);
                marker.layer=29;marker.transform.localPosition=new Vector3(0,0,1);marker.transform.localScale=new Vector3(.76f,.50f,.1f);
                var shader=Shader.Find("HDRP/Unlit");Check("test chart has HDRP unlit shader",shader!=null);
                chartInk=new Material(shader);chartInk.SetColor("_UnlitColor",new Color(1,.02f,.02f));marker.GetComponent<Renderer>().sharedMaterial=chartInk;
                desktop.SetStudioCamera(chart.transform,marker.transform);
                yield return Click("Режиссёрская");yield return Click("Режиссёрская сцена 2");Check("actual installed virtual camera selected",service.Profile.CameraEnabled&&service.Profile.SceneSelection==BroadcastScene.Room);
                yield return Click("Пуск или остановка трансляции");var live=service.ActiveSession;
                Check("program starts real free broadcast without a game",live!=null&&live.IsFreeBroadcast&&!live.UsesFps);
                yield return Click("Платформа Волна");yield return Click("Платформа Канал");
                for(int i=0;i<150;i++){desktop.ProbeRefresh();var image=ProgramLayer("Ведущий в эфире канала");if(image!=null&&image.enabled&&image.texture is RenderTexture)break;yield return null;}
                var viewer=ProgramLayer("Ведущий в эфире канала");var desk=ProgramLayer("Виртуальная вебкамера");
                Check("studio and channel use precisely the same rendered texture",viewer!=null&&desk!=null&&viewer.enabled&&desk.enabled&&viewer.texture!=null&&viewer.texture==desk.texture);
                var surface=(RenderTexture)viewer.texture;var before=ChartCenter(surface,captureDashboard?"public-program-test-chart.png":null);
                Check("private virtual test chart reached the public channel output",before.r>before.g+12);
                // Move only the in-scene subject. A real fixed webcam leaves its old centre
                // empty and shows that same marker at the projected right-hand position.
                int beforeMove=desktop.ProbeWebcamFrames;
                marker.transform.localPosition=new Vector3(.59f,0,1);
                for(int i=0;i<150&&desktop.ProbeWebcamFrames<=beforeMove+1;i++)yield return null;
                Check("moving the subject produced fresh public frames",desktop.ProbeWebcamFrames>beforeMove+1);
                var center=ChartCenter(surface,null);
                // Expected independent optical projection of the marker centre, not a
                // point chosen from the captured image after the fact.
                float projectedRight=.5f+.5f*.59f/(Mathf.Tan(StudioDevices.PortraitVerticalFov*.5f*Mathf.Deg2Rad)*surface.width/surface.height);
                var right=ChartCenter(surface,null,projectedRight);
                Check("subject leaves fixed webcam centre instead of dragging the camera",center.r<=center.g+12);
                Check("same subject remains visible on the right of the fixed webcam",right.r>right.g+12);
                marker.transform.localPosition=Vector3.forward;
                yield return Click("Журнал");Page("Journal");yield return Click("Платформа Волна");var tick=desktop.ProbeWebcamFrames;chartInk.SetColor("_UnlitColor",new Color(.02f,1,.02f));
                for(int i=0;i<150&&desktop.ProbeWebcamFrames<=tick+1;i++)yield return null;
                desktop.ProbeRefresh();viewer=ProgramLayer("Ведущий в эфире канала");
                Check("public output stays active with a different primary application",viewer!=null&&viewer.enabled&&desktop.ProbeWebcamFrames>tick&&ReferenceEquals(live,service.ActiveSession));
                var after=ChartCenter((RenderTexture)viewer.texture,null);Check("journal did not freeze the public feed on an obsolete frame",after.g>after.r+12);
                // The primary glass is genuinely behind the same physical eye, not just an
                // invisible app flag. Hidden program rendering sleeps; career and its ID keep going.
                desktop.SetViewMode(ComputerViewMode.Physical);PreparePointerProjection();yield return null;
                var eye=desktop.ProbeCanvas.worldCamera;var originalLook=eye.transform.rotation;
                int resumedFrame=0;
                try{
                    eye.transform.rotation=Quaternion.AngleAxis(180,Vector3.up)*originalLook;
                    yield return null;yield return null;int hidden=desktop.ProbeWebcamFrames;
                    double time=service.ActiveSession.ElapsedSeconds;service.Advance(1);
                    for(int i=0;i<6;i++)yield return null;
                    Check("program camera stops when entire physical glass is behind actual eye",desktop.ProbeWebcamFrames==hidden);
                    Check("hidden physical output does not pause or restart the real career",ReferenceEquals(live,service.ActiveSession)&&live.ElapsedSeconds>time);
                    resumedFrame=hidden;
                }finally{eye.transform.rotation=originalLook;}
                for(int i=0;i<150&&desktop.ProbeWebcamFrames<=resumedFrame;i++)yield return null;
                Check("returning to visible glass requests a fresh real frame",desktop.ProbeWebcamFrames>resumedFrame&&ReferenceEquals(live,service.ActiveSession));
                desktop.SetViewMode(ComputerViewMode.Focus);
                // Drive the actual side-screen button while the purchased monitor is focused.
                var secondary=new GameObject("Изолированное второе стекло");secondary.transform.SetParent(chart.transform,false);
                desktop.SetCompanionScreen(secondary.transform);desktop.SelectPhysicalMonitor(secondary.transform);desktop.SetViewMode(ComputerViewMode.Focus);
                Button select=null;foreach(var b in desktop.ProbeSideOutput.GetComponentsInChildren<Button>())if(b.name=="Открыть эфир на втором")select=b;
                Check("secondary program is a real selectable on the focused purchased screen",select!=null&&select.IsInteractable()&&service.Profile.EquippedEquipmentId(EquipmentCategory.Monitor)==EquipmentCatalog.SecondMonitor);
                yield return ClickCompanion("Открыть эфир на втором");
                desktop.ProbeRefresh();RawImage side=null;foreach(var image in desktop.ProbeSideOutput.GetComponentsInChildren<RawImage>())if(image.name=="Камера на втором")side=image;
                Check("companion monitor uses exactly the channel feed without an extra camera",side!=null&&side.enabled&&side.texture==viewer.texture);
                desktop.SetCompanionScreen(null);desktop.SetViewMode(ComputerViewMode.Focus);
                yield return Click("Свернуть платформу");yield return null;yield return null;int dormant=desktop.ProbeWebcamFrames;
                for(int i=0;i<6;i++)yield return null;
                Check("hidden program needs no camera passes",dormant==desktop.ProbeWebcamFrames);
            }finally{
                desktop.SetStudioCamera(null,null);chart.SetActive(false);Destroy(chart);if(chartInk!=null)Destroy(chartInk);
                if(fixtureExposure!=null){foreach(var effect in fixtureExposure.components)if(effect!=null)Destroy(effect);Destroy(fixtureExposure);}
            }
        }
        Color32 ChartCenter(RenderTexture target,string captured,float horizontal=.5f)
        {
            var previous=RenderTexture.active;Texture2D frame=null;
            try{
                RenderTexture.active=target;frame=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
                frame.ReadPixels(new Rect(0,0,target.width,target.height),0,0);frame.Apply();
                if(captured!=null)File.WriteAllBytes(Path.Combine(directory,captured),frame.EncodeToPNG());
                return frame.GetPixel(Mathf.Clamp((int)(horizontal*target.width),0,target.width-1),target.height/2);
            }finally{RenderTexture.active=previous;if(frame!=null)Destroy(frame);}
        }
    }
}
#endif
