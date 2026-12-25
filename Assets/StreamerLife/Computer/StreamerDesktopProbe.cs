#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // Opt in ONLY with -probeStreamerDesktop on a development player. Uses its own temporary slot;
    // does not change the player's profile, settings, existing UI or scene camera.
    public sealed partial class StreamerDesktopProbe : MonoBehaviour
    {
        private ComputerDesktop desktop;
        private CareerService service;
        private readonly StringBuilder report=new StringBuilder("Streamer desktop runtime probe\n");
        private string directory;
        private int checks;
        private readonly List<string> phaseFailures=new List<string>();
        private bool skipped, captureDashboard, originalBackground;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void TryRun()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-probeStreamerDesktop")<0)return;
            new GameObject("Изолированная проверка рабочего стола",typeof(StreamerDesktopProbe));
        }
        private IEnumerator Start()
        {
            originalBackground=Application.runInBackground;Application.runInBackground=true;
            directory=null;
            var steps=new Stack<IEnumerator>();steps.Push(Steps());
            double began=Time.realtimeSinceStartupAsDouble,seconds=440;
            string[] arguments=Environment.GetCommandLineArgs();int limit=Array.IndexOf(arguments,"-streamerDesktopProbeSeconds");
            if(limit>=0&&limit+1<arguments.Length&&int.TryParse(arguments[limit+1],out int supplied))seconds=Mathf.Clamp(supplied,30,1200);
            while(steps.Count>0){
                if(Time.realtimeSinceStartupAsDouble-began>seconds){DisposeSteps(steps);Complete("Desktop probe elapsed-time limit "+seconds+" s.");yield break;}
                bool more=false;object current=null;Exception error=null;
                var head=steps.Peek();
                try{more=head.MoveNext();if(more)current=head.Current;}catch(Exception e){error=e;}
                if(error!=null){
                    DisposeSteps(steps);
                    Complete(error.ToString());yield break;
                }
                if(!more){DisposeStep(steps.Pop());continue;}
                if(current is IEnumerator next){steps.Push(next);continue;}
                yield return current;
            }
            Complete(phaseFailures.Count==0?null:"Independent desktop phase failures: "+string.Join(" | ",phaseFailures));
        }
        void DisposeStep(IEnumerator step)
        {try{(step as IDisposable)?.Dispose();}catch(Exception e){report.AppendLine("Iterator cleanup: "+e);phaseFailures.Add("iterator cleanup: "+e.Message);}}
        void DisposeSteps(Stack<IEnumerator> steps){while(steps.Count>0)DisposeStep(steps.Pop());}
        private IEnumerator Steps()
        {
            var args=Environment.GetCommandLineArgs();int location=Array.IndexOf(args,"-streamerDesktopCaptureDir");
            captureDashboard=Array.IndexOf(args,"-captureStreamerDesktop")>=0||location>=0;
            string target=Path.Combine(Application.temporaryCachePath,"VolnaProbe-"+Guid.NewGuid().ToString("N"));
            if(location>=0){
                if(location+1>=args.Length||string.IsNullOrWhiteSpace(args[location+1])||args[location+1][0]=='-')throw new ArgumentException("Expected a new capture directory.");
                target=Path.GetFullPath(args[location+1]);
            }
            if(Directory.Exists(target)||File.Exists(target))throw new IOException("Capture directory already exists; refusing to overwrite: "+target);
            Directory.CreateDirectory(target);directory=target;
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null||!SystemInfo.supportsComputeShaders||SystemInfo.graphicsShaderLevel<45){
                skipped=true;report.AppendLine("SKIP GPU readback: HDRP graphics device unavailable ("+SystemInfo.graphicsDeviceType+").");yield break;
            }
            // Existing title/menu overlay remains untouched. Our test uses only its own graphic raycaster.
            service=new CareerService(new CareerStore(directory));
            Check("empty isolated slot",!service.HasSave);Check("create isolated career",service.StartNewCareer(false));
            var anchor=new GameObject("Стекло тестового монитора").transform;anchor.SetParent(transform,false);
            var view=new GameObject("Вид на монитор",typeof(Camera)).GetComponent<Camera>();
            view.transform.SetParent(transform,false);
            anchor.position=new Vector3(40,12,30);view.transform.position=anchor.position+new Vector3(0,0,-.8f);view.transform.rotation=Quaternion.identity;
            view.fieldOfView=36;view.nearClipPlane=.03f;view.farClipPlane=3;view.enabled=false;
            desktop=gameObject.AddComponent<ComputerDesktop>();desktop.Initialize(service,anchor,view);
            Check("actual desktop visible on glass while walking without stealing input",desktop.ProbeCanvas.gameObject.activeInHierarchy&&desktop.ProbeCanvas.transform.parent==anchor&&!desktop.ProbeCanvas.GetComponent<CanvasGroup>().blocksRaycasts);
            desktop.SetSeated(true);desktop.ProbeCanvas.sortingOrder=900;
            yield return null;yield return null;
            Check("real physical projection",desktop.ProbeCanvas.renderMode==RenderMode.WorldSpace && desktop.ProbeCanvas.worldCamera==view && desktop.ProbeCanvas.transform.parent==anchor &&desktop.ProbeCanvas.GetComponent<CanvasGroup>().interactable);
            for(int i=0;i<5&&desktop.ProbeRenderedFrames==0;i++)yield return null;
            int frozenFrames=desktop.ProbeRenderedFrames;
            Check("studio preview really rendered",frozenFrames>=1);
            yield return null;yield return null;yield return null;
            Check("idle studio preview does not render a second world continuously",desktop.ProbeRenderedFrames==frozenFrames);
            report.AppendLine("Studio idle actual second-camera render count: "+frozenFrames);
            if(captureDashboard){
                // Batch mode has no end-of-screen presentation. Render the *real world-space canvas*
                // through a second HDRP camera at both target resolutions instead of fabricating UI.
                foreach(int h in new[]{720,1080}){
                    BeginGlassCapture(view,h);
                    yield return null;yield return null;yield return null;
                    ProbeDockCaptionGeometry("physical studio "+h+"p");
                    SaveGlassCapture(h);EndGlassCapture();
                }
            }
            var heldButton=ButtonNamed("Начать эфир");
            VerifyGlassOcclusion(anchor,view,heldButton);
            yield return Click("Вид монитора");Check("F2 control switches to direct screen",desktop.IsDirectMonitor&&desktop.ProbeCanvas.renderMode==RenderMode.ScreenSpaceOverlay&&desktop.ProbeCanvas.transform.parent==null);
            Check("same studio hierarchy and selection",heldButton==ButtonNamed("Начать эфир"));
            if(captureDashboard && !Application.isBatchMode){
                // Our temporary desktop has an opaque fullscreen matte; only pixels of the test
                // game's window are read, never the user's OS desktop or a personal career.
                desktop.ProbeCanvas.sortingOrder=32000;yield return new WaitForEndOfFrame();
                Texture2D frame=ScreenCapture.CaptureScreenshotAsTexture();
                if(frame==null)throw new IOException("No direct desktop capture.");
                try{File.WriteAllBytes(Path.Combine(directory,"studio-"+frame.width+"x"+frame.height+".png"),frame.EncodeToPNG());}
                finally{Destroy(frame);}
            }
            yield return Click("Вид монитора");Check("physical mouse can select same buttons",!desktop.IsDirectMonitor && desktop.ProbeCanvas.worldCamera==view&&heldButton==ButtonNamed("Начать эфир"));
            Check("chair and studio keyboard ownership",desktop.MayStandFromKeyboard&&!desktop.WantsPointerLock);
            yield return Click("Приложения");Check("system menu owns focus not standing",desktop.HasSystemPopup&&!desktop.MayStandFromKeyboard);
            Check("covered start button cannot submit via automated arrow navigation",!ButtonNamed("Начать эфир").IsInteractable());
            Check("dismiss app drawer without losing current page",desktop.DismissApplications()&&!desktop.HasSystemPopup&&desktop.MayStandFromKeyboard);
            yield return Click("Приложения");yield return Click("Открыть из меню Журнал");Page("Journal");
            if(captureDashboard&&!desktop.IsDirectMonitor){
                ReleasePointerProjection();BeginGlassCapture(view,720);yield return null;yield return null;yield return null;
                SaveGlassCapture(720,"journal-glass");EndGlassCapture();
            }
            yield return Click("Студия");Page("Studio");
            if(DeskBrowserBridge.Create!=null){
                Check("included browser provides real UI journey",DeskBrowserBridge.ProbeJourney!=null);
                yield return DeskBrowserBridge.ProbeJourney(Click,Page,desktop.HandleEscape,()=>desktop.ProbePage);Page("Studio");
            }else report.AppendLine("SKIP browser journey: optional module not installed");
            yield return VerifyOptionalDraft();
            yield return Click("Прогресс канала");Page("Career");Check("analytics shows real facts without a required milestone",TextContains("Свободная игра")&&!TextContains("Дальше:"));
            yield return Click("Назад");Page("Studio");yield return Click("Журнал");Page("Journal");Check("empty journal",TextContains("первый эфир"));
            yield return Click("Интерьер");Page("Interior");yield return Click("Стены 5");yield return Click("Категория Столешница");yield return Click("Столешница 5");yield return Click("Категория Пол");yield return Click("Пол 5");yield return Click("Категория Потолок");yield return Click("Потолок 5");yield return Click("Категория Шторы");yield return Click("Шторы 5");
            Check("swatches only preview until apply",service.Profile.WallPaintIndex==0&&service.Profile.DeskFinishIndex==0);
            yield return Click("Применить отделку");Check("all five materials saved atomically",service.Profile.WallPaintIndex==5&&service.Profile.DeskFinishIndex==5&&service.Profile.FloorFinishIndex==5&&service.Profile.CeilingPaintIndex==5&&service.Profile.CurtainFinishIndex==5);
            Check("swatches reload",new CareerService(new CareerStore(directory)).Profile.DeskFinishIndex==5);
            yield return Click("Категория Стены");yield return Click("Стены 2");yield return Click("Назад");Page("Studio");Check("leaving discards uncommitted draft",service.Profile.WallPaintIndex==5);
            yield return Click("Лавка");Page("Shop");Check("new career cannot buy without funds",!ButtonNamed("Заказ").IsInteractable());Check("real price",TextContains(StreamRules.Rubles(StreamRules.MicrophonePrice)));
            yield return Click("Студия");yield return Click("Модули арены");Page("Modules");yield return Click("Коллекция");Page("Finishes");yield return Click("Осмотреть 2");Check("locked cosmetic cannot be equipped",!ButtonNamed("Надеть расцветку").IsInteractable());
            Check("escape collection",desktop.HandleEscape());Page("Modules");Check("escape modules",desktop.HandleEscape());Page("Studio");
            desktop.SetPresentation(true,true);desktop.SetTextScale(1.3f);yield return null;
            Canvas.ForceUpdateCanvases();Check("scaled interface remains on-screen",FitsViewport(ButtonNamed("Начать эфир")));
            yield return Click("Начать эфир");Page("Live");Check("free live core session permits explicit stand before entering game",service.ActiveSession!=null&&desktop.MayStandFromKeyboard);
            Check("direct start is unrestricted and retains the actual title",service.ActiveSession.IsFreeBroadcast&&!service.ActiveSession.UsesFps&&service.ActiveSession.Draft.Title=="Вечер, проверяем звук"&&service.ActiveSession.Draft.GoalId=="none");
            var started=service.ActiveSession;
            Check("no automatic match on broadcast",desktop.ProbeRound==null&&!desktop.WantsPointerLock&&ButtonNamed("Открыть КОНТУР")!=null);
            yield return Click("Свернуть окно");Check("independent chat remains visible while Studio minimized",ButtonNamed("Ответ в чат")!=null);
            yield return Click("Студия");
            if(DeskBrowserBridge.Create!=null){yield return Click("Браузер");Page("Browser");Check("same stream while browsing",ReferenceEquals(started,service.ActiveSession)&&ButtonNamed("Ответ в чат")!=null);yield return Click("Студия");Page("Live");}
            // Create a real second world-space canvas in this isolated test scene: the primary
            // remains on its physical glass while the chosen auxiliary monitor is focused.
            var aux=new GameObject("Изолированный центр второго экрана");
            aux.transform.SetParent(desktop.SelectedMonitorAnchor.parent,false);
            var primary=desktop.SelectedMonitorAnchor;
            desktop.SetCompanionScreen(aux.transform);Check("auxiliary source cannot select an unrelated transform",!desktop.SelectPhysicalMonitor(desktop.transform));
            Check("select actual auxiliary monitor",desktop.SelectPhysicalMonitor(aux.transform));
            desktop.SetViewMode(ComputerViewMode.Focus);
            Check("F2 selects actual side screen, primary stays in room",desktop.SelectedMonitorAnchor==aux.transform&&desktop.ProbeCanvas.renderMode==RenderMode.WorldSpace);
            Check("focus change leaves same broadcast running",ReferenceEquals(started,service.ActiveSession));
            desktop.SetViewMode(ComputerViewMode.Physical);desktop.SetSeatedLookInput(true);
            Check("seated look disables primary pointer input",!desktop.ProbeCanvas.GetComponent<CanvasGroup>().blocksRaycasts);
            desktop.SetSeatedLookInput(false);desktop.SelectPhysicalMonitor(primary);desktop.SetCompanionScreen(null);Destroy(aux);
            Check("clearing an installed companion preserves primary and active input",desktop.SelectedMonitorAnchor==primary&&desktop.ProbeCanvas.GetComponent<CanvasGroup>().blocksRaycasts);
            yield return Click("Открыть КОНТУР");Check("switching source keeps same real session and unlocks FPS",ReferenceEquals(started,service.ActiveSession)&&service.ActiveSession.UsesFps);
            Check("disabled primary match action remains readable",ButtonNamed("Войти в арену").colors.disabledColor.r>=.50f&&ButtonNamed("Войти в арену").GetComponentInChildren<Text>().color.r<.07f);
            double savedGain=service.Profile.MicGain;var actualFader=desktop.ProbeCanvas.GetComponentInChildren<Slider>();
            Check("actual live gain control exists",actualFader!=null);
            actualFader.value=67;
            Check("live fader changes active gain in same frame",Math.Abs(service.ActiveSession.MicGain-.67)<1e-5&&service.Profile.MicGain==savedGain);
            desktop.SetSuspended(true);Check("suspend blocks desktop raycasts",!desktop.ProbeCanvas.GetComponent<CanvasGroup>().blocksRaycasts&&desktop.StreamPaused);
            desktop.SetSuspended(false);yield return null;yield return null;yield return null;
            if(!skipped){
                Check("arena graphics surface",desktop.ProbeSurface!=null&&desktop.ProbeSurface.IsCreated());
                yield return null;yield return null;yield return null;
                yield return Click("Войти в арену");Check("real arena obtains input focus",desktop.WantsPointerLock);
                service.Advance(.45);yield return null;yield return null;yield return null;
                ReadSurface(); // Actual live first-person camera, not the pre-stream attract frame.
                Check("real sport participant models were submitted by the rendered arena",desktop.ProbeSportParticipants>0);
                Check("active match still renders real frames",desktop.ProbeRenderedFrames>frozenFrames);
                report.AppendLine("Live second-camera render count: "+desktop.ProbeRenderedFrames);
                if(captureDashboard){
                    BeginGlassCapture(view,720);yield return null;yield return null;yield return null;
                    SaveGlassCapture(720,"match-hud-glass");EndGlassCapture();
                }
                var session=service.ActiveSession;var firstRound=desktop.ProbeRound;
                desktop.SetViewMode(ComputerViewMode.Focus);
                Check("projection releases captured FPS but preserves stream and round",!desktop.WantsPointerLock && firstRound!=null && firstRound==desktop.ProbeRound && ReferenceEquals(session,service.ActiveSession));
                yield return Click("Войти в арену");Check("same round can recapture in full desktop",desktop.WantsPointerLock&&firstRound==desktop.ProbeRound);
            }else report.AppendLine("SKIP GPU readback / arena focus: null graphics device");
            service.Advance(1.25);yield return null;
            Check("pause via same Esc action as gameflow",desktop.HandleEscape());Page("Pause");
            Check("cursor restored and loop frozen",!desktop.WantsPointerLock&&desktop.StreamPaused);
            yield return Click("Продолжить эфир");Page("Live");Check("return to dashboard, not accidental fire",!desktop.WantsPointerLock);
            Check("gain slider still reflects live setting after pause and view switch",Math.Abs(desktop.ProbeCanvas.GetComponentInChildren<Slider>().value-67)<.001f&&TextContains("67%"));
            Check("escape first closes the foreground chat",desktop.HandleEscape());if(desktop.ProbePage=="Live")Check("escape reaches the underlying pause after the chat closes",desktop.HandleEscape());Page("Pause");yield return Click("Закончить эфир");Page("Result");
            Check("single settled result",service.ActiveSession==null&&service.Profile.CompletedStreams==1&&service.Profile.History.Count==1);
            Check("settled gain equals last active fader",Math.Abs(new CareerService(new CareerStore(directory)).Profile.MicGain-.67)<1e-5);
            yield return VerifySettledDiary();
            long balance=service.Profile.Balance;yield return Click("Журнал");Page("Journal");yield return Click("Выпуск 1");Page("Result");
            Check("opening replay never pays twice",balance==service.Profile.Balance&&service.Profile.CompletedStreams==1);
            Check("genuine isolated save can reload",new CareerService(new CareerStore(directory)).Profile.History.Count==1);
            yield return Click("Студия");yield return Click("Подготовить черновик");yield return Click("Запустить черновик");Page("Live");
            int settled=service.Profile.CompletedStreams;
            using(var guard=new FileStream(Path.Combine(directory,"career.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
                service.Advance(StreamRules.DurationSeconds);yield return null;yield return null;
                Page("RetrySave");Check("failed write freezes without paid duplicate",service.HasPendingSettlement&&service.Profile.CompletedStreams==settled);
                yield return Click("Повторить сохранение");Page("RetrySave");Check("retry blocked until disk available",service.Profile.CompletedStreams==settled);
            }
            yield return Click("Повторить сохранение");Page("Result");Check("retry commits once after releasing lock",!service.HasPendingSettlement&&service.Profile.CompletedStreams==settled+1);
            yield return VerifyMatCheckout();
            yield return VerifyEarnedMicrophone(anchor,view);
            yield return VerifyWideWithdrawal(anchor,view);
            yield return VerifyDiaryPagination(anchor,view);
            yield return VerifyEntertainment(anchor,view);
            yield return VerifyEntertainmentLive(anchor,view);
            yield return VerifyFormatJourneys(anchor,view);
            if(DeskFormatBridge.Has("sound_workshop"))yield return VerifyFormatReviewDisplay();
            yield return VerifyPlatformJourneys(anchor,view);yield return VerifySocialJourneys(anchor,view);yield return VerifyEquipmentMerchant(anchor,view);
            yield return VerifyPublicProgram();
            // The initial path above is intentionally one dependent career. Each following
            // scenario owns a different isolated profile and fresh desktop; its failure is
            // recorded permanently, but cannot erase evidence from other independent paths.
            yield return IndependentDesktopPhase("layout sweep",view,VerifyWindowUsability(anchor,view));
            yield return IndependentDesktopPhase("studio partnerships",view,VerifyPartnershipJourneys(anchor,view));
            yield return IndependentDesktopPhase("incoming creator",view,VerifyCreatorIncoming(anchor,view));
            yield return IndependentDesktopPhase("presenter condition",view,VerifyHostCondition(anchor,view));
            yield return IndependentDesktopPhase("window lifecycle",view,VerifyWindowLifecycle(anchor,view));
            yield return IndependentDesktopPhase("live departure",view,VerifyDepartureAndStanding(anchor,view));
            yield return IndependentDesktopPhase("installed game graphics",view,VerifyGameGraphicsSettings(anchor,view));
        }
        IEnumerator VerifyDepartureAndStanding(Transform anchor,Camera view)
        {
            yield return VerifyExplicitLiveLeave(anchor,view);
            desktop.SetSeated(false);Check("standing leaves the actual desktop on glass without input",desktop.ProbeCanvas.gameObject.activeInHierarchy&&desktop.ProbeCanvas.renderMode==RenderMode.WorldSpace&&!desktop.ProbeCanvas.GetComponent<CanvasGroup>().blocksRaycasts);
        }
        IEnumerator RenewProbeDesktop(Camera view)
        {
            EndGlassCapture();ReleasePointerProjection();
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(null);
            if(desktop!=null){desktop.enabled=false;Destroy(desktop);}
            desktop=null;
            // Wait until the previous scene-owned desktop destroyed its real Canvas,
            // render targets and callbacks. Never disable the actual game/menu under test.
            yield return null;
            view.enabled=false;view.targetTexture=null;view.ResetAspect();
            desktop=gameObject.AddComponent<ComputerDesktop>();
        }
        IEnumerator IndependentDesktopPhase(string name,Camera view,IEnumerator scenario)
        {
            yield return RenewProbeDesktop(view);
            yield return RecordedPhase(name,scenario);
        }
        IEnumerator RecordedPhase(string name,IEnumerator scenario,Action<bool> ended=null)
        {
            int before=checks,failuresBefore=phaseFailures.Count;
            report.AppendLine("PHASE BEGIN "+name+" at frame "+Time.frameCount);
            var local=new Stack<IEnumerator>();local.Push(scenario);
            try
            {
                while(local.Count>0)
                {
                    bool more=false;object current=null;Exception error=null;
                    var head=local.Peek();
                    try{more=head.MoveNext();if(more)current=head.Current;}catch(Exception e){error=e;}
                    if(error!=null)
                    {
                        phaseFailures.Add(name+": "+error.Message);
                        report.AppendLine("PHASE FAILURE "+name+" after "+(checks-before)+" passed assertions: "+error);
                        break;
                    }
                    if(!more){DisposeStep(local.Pop());continue;}
                    if(current is IEnumerator child){local.Push(child);continue;}
                    yield return current;
                }
            }
            finally {DisposeSteps(local);}
            bool ok=phaseFailures.Count==failuresBefore;
            report.AppendLine("PHASE "+(ok?"PASS ":"FAIL ")+name+"; "+(checks-before)+" actual passed assertions.");
            // Durable progress if runner later reaches the external timeout, never a PASS marker
            // or substitute for the final desktop-probe.txt and process exit status.
            File.WriteAllText(Path.Combine(directory,"desktop-progress.txt"),report.ToString());
            ended?.Invoke(ok);
        }
        private void ReadSurface(string name="arena-probe.png")
        {
            var surface=desktop.ProbeSurface;var previous=RenderTexture.active;Texture2D frame=null;
            try{
                RenderTexture.active=surface;
                frame=new Texture2D(surface.width,surface.height,TextureFormat.RGB24,false);
                frame.ReadPixels(new Rect(0,0,surface.width,surface.height),0,0,false);frame.Apply(false,false);
                var pixels=frame.GetPixels32();var inks=new HashSet<int>();int pink=0,n=0;
                for(int y=4;y<frame.height;y+=6)for(int x=4;x<frame.width;x+=6){
                    Color32 c=pixels[y*frame.width+x];inks.Add(((c.r>>4)<<8)|((c.g>>4)<<4)|(c.b>>4));if(c.r>220&&c.b>220&&c.g<40)pink++;n++;
                }
                // Save failure frames too: they diagnose an empty render or error material without guessing.
                // Only isolated graphics from this test; no capture of desktop, personal slot or other apps.
                File.WriteAllBytes(Path.Combine(directory,name),frame.EncodeToPNG());
                report.AppendLine("Captured "+frame.width+"x"+frame.height+"; coarse palette "+inks.Count+" colors.");
                Check("rendered arena is neither blank nor error shader",inks.Count>=7&&pink*100<n*2);
            }finally{RenderTexture.active=previous;if(frame!=null)Destroy(frame);}
        }
        Camera pointerCamera;
        RenderTexture pointerGlass;
        void PreparePointerProjection()
        {
            var view=EventCamera();
            if(view==null){
                if(pointerCamera!=null){pointerCamera.enabled=false;pointerCamera.targetTexture=null;}
                return;
            }
            // A real room camera renders the physical glass in the actual game. The isolated
            // click test must also render that glass, not raycast a never-rendered new canvas.
            if(pointerGlass==null||pointerGlass.width!=Screen.width||pointerGlass.height!=Screen.height){
                if(pointerGlass!=null){if(pointerCamera!=null)pointerCamera.targetTexture=null;pointerGlass.Release();Destroy(pointerGlass);}
                pointerGlass=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32){name="Desktop interaction proof",antiAliasing=1};
                pointerGlass.Create();
            }
            pointerCamera=view;view.targetTexture=pointerGlass;view.enabled=true;view.aspect=Screen.width/(float)Mathf.Max(1,Screen.height);
        }
        void ReleasePointerProjection()
        {
            if(pointerCamera!=null){pointerCamera.enabled=false;pointerCamera.targetTexture=null;pointerCamera.ResetAspect();}
            if(pointerGlass!=null){pointerGlass.Release();Destroy(pointerGlass);pointerGlass=null;}
            pointerCamera=null;
        }
        private IEnumerator Click(string name)
        {
            PreparePointerProjection();Canvas.ForceUpdateCanvases();
            var before=ButtonNamed(name);int depthBefore=before.targetGraphic!=null?before.targetGraphic.depth:-1;
            // uGUI ignores Graphic.depth==-1 until its geometry was submitted. Yield a real
            // player frame for newly opened windows and z-order changes; do not synthesize hits.
            yield return null;
            Canvas.ForceUpdateCanvases();
            var b=ButtonNamed(name);
            // A domain event can finish a broadcast during that Update: Show(Result) then
            // legitimately replaces the entire dock just before this coroutine resumes.
            // Only wait for a real Graphic which has not yet been submitted. A rendered
            // target that is hidden, covered or not clickable fails on the first hit below.
            int renderWait=0;
            while(b.targetGraphic!=null&&b.targetGraphic.depth<0&&renderWait<3)
            {
                report.AppendLine("Waiting for unsubmitted graphic "+name+" on "+desktop.ProbePage+
                    " at frame "+Time.frameCount+", replaced="+(!ReferenceEquals(before,b))+", priorDepth="+depthBefore);
                renderWait++;
                yield return null;
                Canvas.ForceUpdateCanvases();
                b=ButtonNamed(name);
            }
            Check(name+" interactable",b.isActiveAndEnabled&&b.IsInteractable());
            if(!FitsViewport(b))throw new InvalidOperationException(name+" outside viewport.");
            var rect=(RectTransform)b.transform;
            var hit=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(EventCamera(),rect.TransformPoint(rect.rect.center)),button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();desktop.ProbeCanvas.GetComponent<GraphicRaycaster>().Raycast(hit,hits);
            var actual=hits.Count==0?null:hits[0].gameObject.GetComponentInParent<Button>();
            int depthAfter=b.targetGraphic!=null?b.targetGraphic.depth:-1;
            if(depthBefore<0||renderWait>0||actual!=b||name=="Открыть из меню Журнал")
                report.AppendLine("Ray "+name+": priorDepth="+depthBefore+", renderedDepth="+depthAfter+", renderWait="+renderWait+", target="+(actual==null?"none":actual.name)+", graphic="+(hits.Count==0?"none":hits[0].gameObject.name)+", pixel="+hit.position+", hits="+hits.Count);
            Check(name+" top graphics hit",actual==b&&depthAfter>=0);
            hit.pointerCurrentRaycast=hits[0];hit.pointerPressRaycast=hits[0];hit.pressPosition=hit.position;hit.eligibleForClick=true;
            var pressed=ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,hit,ExecuteEvents.pointerDownHandler);
            Check(name+" actual pointer press",pressed==b.gameObject);
            hit.pointerPress=pressed;ExecuteEvents.Execute(pressed,hit,ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(pressed,hit,ExecuteEvents.pointerClickHandler);
        }
        private IEnumerator ClickCompanion(string name)
        {
            var canvas=desktop.ProbeSideOutput;Check("companion canvas present",canvas!=null&&canvas.renderMode==RenderMode.ScreenSpaceOverlay);
            ReleasePointerProjection();yield return null;Canvas.ForceUpdateCanvases();
            Button button=null;foreach(var b in canvas.GetComponentsInChildren<Button>())if(b.name==name){button=b;break;}
            Check("companion "+name+" interactable",button!=null&&button.IsInteractable());
            var r=(RectTransform)button.transform;var hit=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();canvas.GetComponent<GraphicRaycaster>().Raycast(hit,hits);
            var actual=hits.Count>0?hits[0].gameObject.GetComponentInParent<Button>():null;
            Check("companion "+name+" strict top hit",actual==button&&button.targetGraphic.depth>=0);
            hit.pointerPressRaycast=hits[0];hit.pointerCurrentRaycast=hits[0];hit.pressPosition=hit.position;hit.eligibleForClick=true;
            var pressed=ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,hit,ExecuteEvents.pointerDownHandler);Check("companion actual pointer press",pressed==button.gameObject);
            hit.pointerPress=pressed;ExecuteEvents.Execute(pressed,hit,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(pressed,hit,ExecuteEvents.pointerClickHandler);
        }
        private Camera EventCamera()=>desktop.ProbeCanvas.renderMode==RenderMode.WorldSpace?desktop.ProbeCanvas.worldCamera:null;
        private bool FitsViewport(Button b)
        {
            var corners=new Vector3[4];((RectTransform)b.transform).GetWorldCorners(corners);
            foreach(var p in corners){var screen=RectTransformUtility.WorldToScreenPoint(EventCamera(),p);if(screen.x<-.5f||screen.y<-.5f||screen.x>Screen.width+.5f||screen.y>Screen.height+.5f)return false;}
            return true;
        }
        private void Page(string expected)=>Check("page "+expected,desktop.ProbePage==expected);
        private Button ButtonNamed(string name){
            foreach(var b in desktop.ProbeCanvas.GetComponentsInChildren<Button>())if(b.name==name)return b;
            throw new InvalidOperationException("No active button "+name+" on "+desktop.ProbePage);
        }
        private bool TextContains(string text){foreach(var t in desktop.ProbeCanvas.GetComponentsInChildren<Text>())if(t.text.IndexOf(text,StringComparison.Ordinal)>=0)return true;return false;}
        private void Check(string test,bool ok)
        {
            if(!ok)throw new InvalidOperationException(test);
            checks++;report.AppendLine("PASS "+test);
        }
        private void Complete(string error)
        {
            int code=error!=null?1:skipped?2:0;
            EndGlassCapture();ReleasePointerProjection();
            if(error!=null)report.AppendLine("FAIL after "+checks+": "+error);
            else if(!skipped)report.AppendLine("PASS "+checks+" checks.");
            try{if(directory!=null)File.WriteAllText(Path.Combine(directory,"desktop-probe.txt"),report.ToString());}
            catch(Exception io){code=1;error="Could not write desktop-probe.txt: "+io.Message;}
            string marker=code==0?"STL_DESKTOP_PROBE_PASS":code==2?"STL_DESKTOP_PROBE_SKIP":"STL_DESKTOP_PROBE_FAIL";
            string end=marker+" "+(directory??"(no output directory created)");
            if(code==1)Debug.LogError(end+"\n"+error);else Debug.Log(end);
            Application.runInBackground=originalBackground;
            gameObject.SetActive(false);Destroy(gameObject);
            if(!Application.isEditor)Application.Quit(code);
        }
    }
    public sealed partial class ComputerDesktop
    {
        internal Canvas ProbeCanvas=>overlay;
        internal ContourRound ProbeRound=>round;
        internal int ProbeRenderedFrames=>arenaStage?.RenderedFrames??0;
        internal RenderTexture ProbeSurface=>arenaStage?.Surface as RenderTexture;
        internal string ProbePage=>page.ToString();
        internal string ProbeMat=>viewedMat;
    }
}
#endif
