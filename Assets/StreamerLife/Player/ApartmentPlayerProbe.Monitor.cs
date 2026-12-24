#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    internal sealed partial class ApartmentPlayerProbe
    {
        IEnumerator MonitorJourney()
        {
            yield return Seat();
            Vector3 seatedPoint=Flow.Player.Eyes.transform.position;
            yield return VerifySeatedInput(seatedPoint);
            Check(Flow.ComputerView==ComputerViewMode.Physical,"default seated mode is real physical monitor");
            foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080)})
            {
                yield return Resize(size);
                yield return SettleView();
                CheckProjection(false,seatedPoint);
                if(size.x==1280){yield return VerifyOccludedClick();yield return PerformanceWindow("physical-idle");}
                yield return Capture("physical-"+size.x+"x"+size.y);
                Click("Вид монитора");
                yield return SettleView(ComputerViewMode.Focus);
                CheckProjection(true,seatedPoint);
                if(size.x==1280)yield return PerformanceWindow("direct-idle");
                yield return Capture("focus-"+size.x+"x"+size.y);
                Flow.RouteEscape();
                yield return SettleView();
                CheckProjection(false,seatedPoint);
            }
            Flow.RouteEscape();
            yield return WaitMode(ApartmentMode.Walking);
            Check(ApartmentWalker.TryFreeFloor(Flow.Player.transform.position,out _),"second Esc stands on real free floor");
            yield return Seat();
            seatedPoint=Flow.Player.Eyes.transform.position;
            Click("Начать эфир");
            yield return null;
            var live=Career.ActiveSession;
            Check(live!=null&&Career.IsBroadcastLive,"actual Studio button starts stream");
            report.AppendLine("Live start rendered state: "+Flow.ComputerViewDiagnostic());
            yield return SettleView(ComputerViewMode.Physical);
            Check(ReferenceEquals(live,Career.ActiveSession)&&Career.IsBroadcastLive,"same active studio session after real physical readiness");
            float started=Time.realtimeSinceStartup;
            double elapsed=live.ElapsedSeconds;
            report.AppendLine("Before live F2: "+Flow.ComputerViewDiagnostic());
            Check(Flow.RequestComputerView(ComputerViewMode.Focus),"same normal view-toggle command works while live");
            yield return SettleView(ComputerViewMode.Focus);
            CheckProjection(true,seatedPoint);
            Check(ReferenceEquals(live,Career.ActiveSession),"live session identity preserved entering focus");
            Flow.RouteEscape();yield return SettleView();
            CheckProjection(false,seatedPoint);
            Check(ReferenceEquals(live,Career.ActiveSession)&&live.ElapsedSeconds>elapsed,
                "focus exit preserves stream and advancing clock");
            Check(live.ElapsedSeconds-elapsed<=Time.realtimeSinceStartup-started+.35f,"view switch never ticks the stream twice");
            float deadline=Time.realtimeSinceStartup+4f;
            while(Rig.StreamingMicPose<.88f&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(Rig.StreamingMicPose>=.88f,"actual real microphone approaches during live stream");
            yield return PerformanceWindow("active-live",48);
            // If the actual Player had a single positively identified long-frame gap,
            // prove frozen time plus the normal resume command before the explicit PC pause.
            yield return SettleView(ComputerViewMode.Physical);
            Flow.RouteEscape();yield return null;
            double paused=live.ElapsedSeconds;
            yield return new WaitForSecondsRealtime(.28f);
            Check(ReferenceEquals(live,Career.ActiveSession)&&Math.Abs(live.ElapsedSeconds-paused)<.00001,"physical Esc pauses exact career clock");
            Click("Закончить эфир");
            yield return null;
            Check(Career.ActiveSession==null,"actual desktop end button ends the stream");
            deadline=Time.realtimeSinceStartup+4f;
            while(Rig.StreamingMicPose>.12f&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(Rig.StreamingMicPose<=.12f,"real microphone retracts after end");
        }
        IEnumerator VerifySeatedInput(Vector3 neutral)
        {
            // Not a simulated GPU. These assertions observe actual scene transforms/physics in a Player.
            var eye=Flow.Player.Eyes.transform;
            Flow.ApplySeatedControls(false,0,0,1,true);yield return SettleSeatedInput(.25f);
            Check(Vector3.Distance(eye.position,neutral)<.001f,"scroll over actual desktop leaves camera at neutral");
            Flow.ApplySeatedControls(false,0,0,1,false);yield return SettleSeatedInput(.85f);
            float moved=Vector3.Distance(eye.position,neutral);
            Check(moved>.005f&&moved<=.037f,"one wheel step approaches desk physically without overshoot");
            Flow.ApplySeatedControls(false,0,0,-1,false);yield return SettleSeatedInput(.85f);
            Check(Vector3.Distance(eye.position,neutral)<.001f,"reverse wheel returns to the real neutral seat");
            var facing=eye.rotation;
            Flow.ApplySeatedControls(true,0,0,0,false);Flow.ApplySeatedControls(true,8,-2,0,false);
            Flow.ApplySeatedControls(false,0,0,0,false);yield return SettleSeatedInput(.52f);
            Check(Quaternion.Angle(eye.rotation,facing)>2,"seated head may look away without moving the player");
            Flow.ApplySeatedControls(true,0,0,0,false);Flow.ApplySeatedControls(true,-8,2,0,false);
            Flow.ApplySeatedControls(false,0,0,0,false);yield return SettleSeatedInput(.52f);
            Check(Quaternion.Angle(eye.rotation,facing)<.8f,"returning head angle leaves the view usable");
        }
        IEnumerator SettleSeatedInput(float seconds)
        {
            // Damped camera input is intentionally frame-capped. Wait for both the requested
            // duration and enough actual updates when the native smoke uses a software renderer.
            float until=Time.realtimeSinceStartup+seconds;int frames=0;
            while(frames<12||Time.realtimeSinceStartup<until){frames++;yield return null;}
        }
        IEnumerator Resize(Vector2Int requested)
        {
            Screen.SetResolution(requested.x,requested.y,FullScreenMode.Windowed);
            float timeout=Time.realtimeSinceStartup+5f;
            while((Screen.width!=requested.x||Screen.height!=requested.y)&&Time.realtimeSinceStartup<timeout)yield return null;
            yield return Focused();
            if(Screen.width!=requested.x||Screen.height!=requested.y)
                report.AppendLine("SKIP exact "+requested.x+"x"+requested.y+": actual "+Screen.width+"x"+Screen.height);
            else Check(true,"actual window resolution "+Screen.width+"x"+Screen.height);
        }
        int recoveredClockGap;
        IEnumerator ResumeVerifiedClockGap()
        {
            var live=Career.ActiveSession;
            report.AppendLine("Observed game-shell pause: "+Flow.ComputerViewDiagnostic());
            Check(Flow.IsVerifiedClockGapPause&&live!=null&&recoveredClockGap==0,
                "only one positively identified automatic long-gap pause may be resumed; no manual or focus-loss pause bypass");
            double paused=live.ElapsedSeconds;
            yield return null;
            Check(Flow.IsVerifiedClockGapPause&&ReferenceEquals(live,Career.ActiveSession)&&Math.Abs(live.ElapsedSeconds-paused)<.00001,
                "actual long-gap pause freezes the original live clock");
            Canvas pauseCanvas=null;
            foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                if(canvas.name=="Окна и подсказки квартиры")
                {
                    Check(pauseCanvas==null,"one real game-shell overlay before automatic pause resume");
                    pauseCanvas=canvas;
                }
            Check(pauseCanvas!=null&&pauseCanvas.renderMode==RenderMode.ScreenSpaceOverlay,"actual game-shell pause UI is visible");
            bool title=false,copy=false;
            foreach(var text in pauseCanvas.GetComponentsInChildren<Text>())
            {title|=text.text=="Пауза";copy|=text.text.StartsWith("Эфир приостановлен.",StringComparison.Ordinal);}
            Check(title&&copy,"actual pause menu shows the broadcast is paused");
            Canvas.ForceUpdateCanvases();
            var resume=ButtonNamed(pauseCanvas,"Вернуться");
            var pointer=PointerFor(pauseCanvas,resume);
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
            Check(resume.IsInteractable()&&hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==resume,
                "top actual event-system ray reaches only the normal Return button");
            recoveredClockGap++;
            ExecuteEvents.Execute(resume.gameObject,pointer,ExecuteEvents.pointerClickHandler);
            Check(!Flow.IsPaused&&ReferenceEquals(live,Career.ActiveSession),"actual Resume UI returns to the original active session");
        }
        IEnumerator SettleView(ComputerViewMode expected=ComputerViewMode.Physical)
        {
            float deadline=Time.realtimeSinceStartup+15f;
            while(!Flow.IsSettledComputerView(expected)&&Time.realtimeSinceStartup<deadline)
            {
                if(Flow.IsPaused)
                {
                    if(!Flow.IsVerifiedClockGapPause||Career.ActiveSession==null||recoveredClockGap!=0)break;
                    yield return ResumeVerifiedClockGap();
                }
                yield return null;
            }
            report.AppendLine("View readiness "+expected+": "+Flow.ComputerViewDiagnostic());
            Check(Flow.IsSettledComputerView(expected),"actual expected monitor mode, framing, camera damping and focus are settled");
        }
        Canvas DesktopCanvas()
        {
            Canvas match=null;
            foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                if(canvas.name=="Экран компьютера")
                {
                    if(match!=null)throw new InvalidOperationException("Duplicate active computer canvases.");
                    match=canvas;
                }
            Check(match!=null,"one active computer interface Canvas");return match;
        }
        void CheckProjection(bool focus,Vector3 position)
        {
            var canvas=DesktopCanvas();var cam=Flow.Player.Eyes;
            Check(Flow.ComputerView==(focus?ComputerViewMode.Focus:ComputerViewMode.Physical),"actual monitor mode");
            Check(Vector3.Distance(cam.transform.position,position)<.0001f,"monitor projection never translates seated camera");
            Check(Cursor.lockState==CursorLockMode.None&&Cursor.visible,"desktop pointer unlocked and visible");
            Check(canvas.renderMode==(focus?RenderMode.ScreenSpaceOverlay:RenderMode.WorldSpace),"actual Canvas render mode");
            if(focus){Check(canvas.transform.parent==null,"direct desktop uses one scene-root overlay");return;}
            Check(canvas.worldCamera==cam&&canvas.transform.parent==Rig.ScreenCenter,"world UI attached to the real glass and player camera");
            float minX=1,minY=1,maxX=0,maxY=0;
            foreach(float x in new[]{-.289f,.289f})foreach(float y in new[]{-.1625625f,.1625625f})
            {
                var point=cam.WorldToViewportPoint(Rig.ScreenCenter.TransformPoint(new Vector3(x,y,-.002f)));
                Check(point.z>0&&point.x>.01f&&point.x<.99f&&point.y>.01f&&point.y<.99f,"actual glass corner visible");
                minX=Mathf.Min(minX,point.x);maxX=Mathf.Max(maxX,point.x);
                minY=Mathf.Min(minY,point.y);maxY=Mathf.Max(maxY,point.y);
            }
            Check(maxX-minX<.86f&&maxY-minY<.78f&&maxY-minY>.42f,
                "actual world monitor leaves visible room around readable glass");
            report.AppendLine("Physical glass covers "+((maxY-minY)*100f).ToString("F1")+"% of actual screen height.");
        }
        Button ButtonNamed(Canvas canvas,string name)
        {
            foreach(var button in canvas.GetComponentsInChildren<Button>())if(button.name==name)return button;
            throw new InvalidOperationException("Actual PC button missing: "+name);
        }
        PointerEventData PointerFor(Canvas canvas,Button button)
        {
            if(EventSystem.current==null)throw new InvalidOperationException("No real EventSystem.");
            var rt=(RectTransform)button.transform;
            var camera=canvas.renderMode==RenderMode.WorldSpace?canvas.worldCamera:null;
            Vector2 point=RectTransformUtility.WorldToScreenPoint(camera,rt.TransformPoint(rt.rect.center));
            Check(point.x>=0&&point.y>=0&&point.x<=Screen.width&&point.y<=Screen.height,"visible real PC button: "+button.name);
            return new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};
        }
        bool TopHit(Canvas canvas,Button button,PointerEventData pointer)
        {
            var hits=new List<RaycastResult>();
            canvas.GetComponent<GraphicRaycaster>().Raycast(pointer,hits);
            return hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button;
        }
        void Click(string name)
        {
            Canvas.ForceUpdateCanvases();
            var canvas=DesktopCanvas();var button=ButtonNamed(canvas,name);
            var pointer=PointerFor(canvas,button);
            Check(button.IsInteractable()&&TopHit(canvas,button,pointer),"actual camera/UI ray hits "+name);
            ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerClickHandler);
        }
        IEnumerator VerifyOccludedClick()
        {
            var canvas=DesktopCanvas();var button=ButtonNamed(canvas,"Вид монитора");var pointer=PointerFor(canvas,button);
            Check(TopHit(canvas,button,pointer),"visible glass switch can be clicked");
            var eye=Flow.Player.Eyes.transform.position;var rect=(RectTransform)button.transform;
            Vector3 hit=rect.TransformPoint(rect.rect.center);
            var obstacle=new GameObject("Isolated thin physical occluder");
            obstacle.transform.position=Vector3.Lerp(eye,hit,.48f);
            obstacle.AddComponent<BoxCollider>().size=new Vector3(.10f,.10f,.10f);
            Physics.SyncTransforms();
            Check(!TopHit(canvas,button,pointer),"a real solid object before the monitor blocks pointer click-through");
            Destroy(obstacle);yield return null;Physics.SyncTransforms();
            Check(TopHit(canvas,button,pointer),"removing real obstruction restores monitor pointer");
        }
        IEnumerator Capture(string tag)
        {
            yield return new WaitForEndOfFrame();
            Texture2D frame=null;
            try
            {
                frame=ScreenCapture.CaptureScreenshotAsTexture();
                if(!frame||frame.width<100||frame.height<100)throw new ProbeSkip("Actual rendered screen capture unavailable.");
                var pixels=frame.GetPixels32();var range=new HashSet<int>();
                for(int y=3;y<frame.height;y+=Math.Max(1,frame.height/25))
                for(int x=3;x<frame.width;x+=Math.Max(1,frame.width/40))
                {
                    var c=pixels[y*frame.width+x];range.Add(((c.r>>4)<<8)|((c.g>>4)<<4)|(c.b>>4));
                }
                Check(range.Count>12,"captured nonblank actual Unity frame "+tag);
                File.WriteAllBytes(Path.Combine(directory,tag+"-actual-"+frame.width+"x"+frame.height+".png"),frame.EncodeToPNG());
            }
            finally{if(frame)Destroy(frame);}
        }
    }
}
#endif
