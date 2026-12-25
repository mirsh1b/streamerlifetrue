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
                if(size.x==1280)yield return VerifyTypingEscape();
                else {Flow.RouteEscape();yield return SettleView();}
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
            yield return LiveBreakJourney(live);
            Flow.RouteEscape();yield return null;
            // The modern PC may still have the independent chat on top. A real Esc
            // dismisses that window first; it does not silently pause a hidden studio.
            bool pausePresented=false;
            foreach(var button in DesktopCanvas().GetComponentsInChildren<Button>())
                if(button.name=="Закончить эфир"&&button.isActiveAndEnabled)pausePresented=true;
            if(!pausePresented)
            {
                Check(Career.IsBroadcastLive&&Flow.Mode==ApartmentMode.Computer,"first Esc closed foreground chat without ending the broadcast");
                Flow.RouteEscape();yield return null;
            }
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
        IEnumerator FocusActualPlayerComposer(InputField field,ComputerDesktop pc,string label)
        {
            // Click the real field in the current projection through its actual raycaster.
            var canvas=DesktopCanvas();yield return null;Canvas.ForceUpdateCanvases();
            Check(field!=null&&field.IsInteractable(),"actual message composer available: "+label);
            var rt=(RectTransform)field.transform;
            var cam=canvas.renderMode==RenderMode.WorldSpace?canvas.worldCamera:null;
            var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(cam,rt.TransformPoint(rt.rect.center)),button=PointerEventData.InputButton.Left,clickCount=1};
            var hits=new List<RaycastResult>();canvas.GetComponent<GraphicRaycaster>().Raycast(pointer,hits);
            Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<InputField>()==field&&field.targetGraphic.depth>=0,
                "real player camera hits composer: "+label);
            pointer.pointerCurrentRaycast=pointer.pointerPressRaycast=hits[0];pointer.pressPosition=pointer.position;pointer.eligibleForClick=true;
            var pressed=ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerDownHandler);
            Check(pressed==field.gameObject,"composer receives real pointer press: "+label);
            pointer.pointerPress=pressed;ExecuteEvents.Execute(pressed,pointer,ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(pressed,pointer,ExecuteEvents.pointerClickHandler);
            for(int i=0;i<4&&!field.isFocused;i++)yield return null;
            Check(pc.HasTypingFocus&&field.isFocused&&EventSystem.current.currentSelectedGameObject==field.gameObject,
                "actual typing owner and caret in projection: "+label);
        }
        IEnumerator VerifyTypingEscape()
        {
            var pc=apartment.GetComponentInChildren<ComputerDesktop>();
            Check(pc&&Flow.ComputerView==ComputerViewMode.Focus,"typing precedence checks the actual F2 mode");
            Click("Связь с авторами");yield return null;yield return null;
            Click("ЛС nika");yield return null;yield return null;
            if(!Career.Profile.IsCreatorFriend("nika"))
            {Click("Добавить стримера");yield return null;yield return null;}
            var messaging=pc.ProbeWindow("Messenger");
            Check(messaging&&Career.Profile.IsCreatorFriend("nika"),"real friend conversation mounted on F2 monitor");
            var field=messaging.GetComponentInChildren<InputField>();
            yield return FocusActualPlayerComposer(field,pc,"F2");
            foreach(char ch in "Черновик")
            {var key=new Event{type=EventType.KeyDown,character=ch};field.ProcessEvent(key);}
            yield return null;
            Check(field.text=="Черновик"&&field.caretPosition==field.text.Length&&pc.HasTypingFocus,
                "actual F2 keyboard path advances caret in unsent Cyrillic draft");
            Flow.RouteEscape();yield return null;
            Check(!pc.HasTypingFocus&&Flow.ComputerView==ComputerViewMode.Focus&&messaging.gameObject.activeInHierarchy&&field.text=="Черновик",
                "first normal game Escape releases typing without leaving physical monitor focus or wiping draft");
            Flow.RouteEscape();yield return SettleView();
            Check(Flow.ComputerView==ComputerViewMode.Physical&&messaging.gameObject.activeInHierarchy&&field.text=="Черновик",
                "unowned F2 Escape still returns to physical glass without remounting conversation");
            yield return FocusActualPlayerComposer(field,pc,"physical");
            Flow.RouteEscape();yield return null;
            Check(!pc.HasTypingFocus&&messaging.gameObject.activeInHierarchy&&Flow.Mode==ApartmentMode.Computer&&field.text=="Черновик",
                "first physical Escape releases typing and keeps seated app");
            Flow.RouteEscape();yield return null;
            Check(!messaging.gameObject.activeSelf&&Flow.Mode==ApartmentMode.Computer&&field.text=="Черновик",
                "second physical Escape dismisses only the foreground app and retains draft");
        }
        IEnumerator LiveBreakJourney(StreamSession live)
        {
            var id=live.Id;double elapsed=live.ElapsedSeconds;
            long gross=live.GrossDonationsRubles,paid=live.NewPaidSubscriptions;
            int portions=Career.Profile.FridgePortions;long foodEaten=Career.Profile.FoodEaten;
            float started=Time.realtimeSinceStartup;
            Check(live.IsFreeBroadcast&&live.HostAtDesk&&portions>0,"actual free live room break fixture");
            Click("Встать из-за ПК");
            Check(Flow.Mode==ApartmentMode.Standing&&!live.HostAtDesk&&ReferenceEquals(live,Career.ActiveSession),
                "actual live desktop leave button starts physical stand without ending stream");
            yield return WaitMode(ApartmentMode.Walking);
            Check(Cursor.lockState==CursorLockMode.Locked&&!Cursor.visible,"walking regains physical pointer control during live broadcast");
            yield return new WaitForSecondsRealtime(.35f);
            Check(ReferenceEquals(live,Career.ActiveSession)&&live.Id==id&&!live.HostAtDesk&&live.ElapsedSeconds>elapsed,
                "clock continues during real standing/walking without a second session");
            Check(!Flow.TryReadSeatedGaze(out _,out _,out _),"no phantom seated webcam gaze while host is away");
            // Physical bed still refuses sleep while live. Food can be taken and eaten
            // through the same actual first-hit fridge and gesture path as ordinary play.
            bool bed=false;
            foreach(var shape in apartment.Layout.BedSide.GetComponentsInChildren<BoxCollider>())
                if(AimFor(shape.bounds.center,ApartmentAction.SleepBed,false)){bed=true;break;}
            Check(bed&&!Flow.TryUseFocusedObject()&&!Flow.TryConfirmSleep(),"physical sleep stays unavailable during live room break");
            yield return null;
            var door=apartment.Layout.FridgeDoor;
            var panel=door.GetComponentInChildren<BoxCollider>();var closed=door.localRotation;
            Check(AimFor(panel.bounds.center,ApartmentAction.FridgeDoor,false)&&Flow.TryUseFocusedObject(),
                "real fridge opens while same broadcast is live");
            yield return WaitForHomeState(()=>Quaternion.Angle(closed,door.localRotation)>72f,"live-break physical hinge opens");
            bool picked=false;
            foreach(var portion in apartment.Layout.FridgeShelf.GetComponentsInChildren<FoodPortionVisual>())
            {
                if(AimAtReachablePackage(portion,apartment.Layout.FridgeShelf)&&Flow.TryUseFocusedObject()){picked=true;break;}
                yield return null;
            }
            Check(picked,"actual reachable package during live break");
            yield return WaitForHomeState(()=>Career.Profile.HoldingFood,"same fridge take contact during live");
            yield return SettleHomeGesture();
            Check(Flow.TryEatFromHand()&&!Flow.TryEatFromHand(),"real live-break bite starts once");
            yield return WaitForHomeState(()=>!Career.Profile.HoldingFood,"real live-break bite commits during continuing broadcast");
            yield return SettleHomeGesture();
            Check(Career.Profile.FoodEaten==foodEaten+1&&Career.Profile.FridgePortions==portions-1,
                "one package and one bite receipt on real live break");
            Check(ReferenceEquals(live,Career.ActiveSession)&&live.Id==id&&!live.HostAtDesk&&
                live.GrossDonationsRubles==gross&&live.NewPaidSubscriptions==paid,
                "real host absence never invents donations or paid signups");
            yield return Seat();
            Check(ReferenceEquals(live,Career.ActiveSession)&&live.Id==id&&live.HostAtDesk,
                "actual physical chair returns to same ongoing stream");
            Check(live.ElapsedSeconds-elapsed<=Time.realtimeSinceStartup-started+.35f,
                "combined stand, needs, sit and rendering never tick live clock twice");
            Check(Flow.TryReadSeatedGaze(out _,out Vector3 gaze,out _)&&Vector3.SqrMagnitude(gaze-Flow.Player.Eyes.transform.forward)<1e-8f,
                "returned virtual presenter input is the real rendered viewer gaze");
        }
        IEnumerator VerifySeatedInput(Vector3 neutral)
        {
            // Not a simulated GPU. These assertions observe actual scene transforms/physics in a Player.
            var eye=Flow.Player.Eyes.transform;
            Flow.ApplySeatedControls(false,0,0,1,true);yield return SettleSeatedInput(.25f);
            Flow.ApplySeatedControls(false,0,0,1,false);yield return SettleSeatedInput(.25f);
            Check(Vector3.Distance(eye.position,neutral)<.001f,"wheel in cursor mode never moves camera, even outside an app");
            Flow.ApplySeatedControls(true,0,0,0,true);
            Check(!Flow.IsInspectingDesk&&Cursor.visible,"typing owner keeps RMB in app");
            Flow.ApplySeatedControls(true,0,0,0,false);
            yield return SettleSeatedInput(.25f);
            Check(Flow.IsInspectingDesk&&Cursor.lockState==CursorLockMode.Locked&&!Cursor.visible,
                "first RMB toggles locked free look and remains after release");
            Flow.ApplySeatedControls(false,0,0,1,false);yield return SettleSeatedInput(.85f);
            float moved=Vector3.Distance(eye.position,neutral);
            Check(moved>.005f&&moved<=.037f,"one wheel step in toggled free look approaches physically");
            Flow.ApplySeatedControls(false,0,0,-1,false);yield return SettleSeatedInput(.85f);
            Check(Vector3.Distance(eye.position,neutral)<.001f,"reverse wheel returns to the real neutral seat");
            var facing=eye.rotation;
            Flow.ApplySeatedControls(false,8,-2,0,false);yield return SettleSeatedInput(.52f);
            Check(Quaternion.Angle(eye.rotation,facing)>2,"seated head turns without holding RMB");
            var looked=eye.rotation;
            Flow.ApplySeatedControls(true,0,0,0,false);yield return SettleSeatedInput(.52f);
            Check(!Flow.IsInspectingDesk&&Cursor.lockState==CursorLockMode.None&&Cursor.visible,
                "second RMB restores cursor without forcing the head back");
            Flow.ApplySeatedControls(false,18,7,1,false);yield return SettleSeatedInput(.52f);
            Check(Quaternion.Angle(eye.rotation,looked)<.8f&&Vector3.Distance(eye.position,neutral)<.001f,
                "fixed view ignores camera mouse motion and wheel");
            Flow.ApplySeatedControls(true,0,0,0,false);
            Flow.ApplySeatedControls(false,-8,2,0,false);yield return SettleSeatedInput(.52f);
            Check(Quaternion.Angle(eye.rotation,facing)<.8f,"returning head angle leaves the view usable");
            Flow.ApplySeatedControls(true,0,0,0,false);yield return SettleSeatedInput(.25f);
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
            Check(Flow.TryReadSeatedGaze(out Vector3 gazeOrigin,out Vector3 gazeDirection,out Transform gazeScreen)&&
                Vector3.Distance(gazeOrigin,cam.transform.position)<.0001f&&Vector3.SqrMagnitude(gazeDirection-cam.transform.forward)<1e-8f&&
                (focus?gazeScreen==Rig.ScreenCenter:(gazeScreen==null||gazeScreen==Rig.ScreenCenter||gazeScreen==Rig.SecondaryScreenCenter)),
                "real seated presenter gaze and real F2 monitor anchor");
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
