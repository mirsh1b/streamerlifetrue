using System;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StreamerLifeTrue
{
    // Sole owner of input mode, focus, camera and the career clock. The PC may issue commands;
    // it must not tick the same CareerService in a second Update loop.
    [DefaultExecutionOrder(-75)]
    public sealed partial class ApartmentGameFlow : MonoBehaviour
    {
        public CareerService Career { get; private set; }
        public ApartmentMode Mode { get; private set; }
        public ApartmentWalker Player { get; private set; }
        public bool IsPaused => menus != null && menus.Page != ShellPage.Hidden;
        ApartmentMenus menus;
        ApartmentOverlay overlay;
        ApartmentPresentation world;
        ApartmentPreferences prefs;
        WorkstationRig rig;
        StudioHardwareBinding hardware;
        ApartmentAudio roomAudio;
        ComputerDesktop desktop;
        Transform spawn;
        ApartmentHomes homes;
        partial void BindHomeLife(Transform bedSide,Transform fridgeShelf,Transform fridgeDoor);
        internal void ConfigureHomes(ApartmentHomes controller){homes=controller;}
        SeatTrajectory trajectory;
        Vector3 exitFloor, beforeSeatFloor;
        float exitYaw, exitPitch, transitionFov, framedAspect=-1;
        int framedPixels=-1;
        Vector3 framedScreenPoint;
        Quaternion framedScreenRotation, seatedAim;
        readonly SeatedViewMotion monitorMotion=new SeatedViewMotion();
        readonly InteractionHintCache aimHint=new InteractionHintCache();
        public ComputerViewMode ComputerView => desktop!=null?desktop.ViewMode:ComputerViewMode.Physical;
        Quaternion beforeSeatFacing;
        int skipUntilFrame, lastWorldUseFrame=-1;
        bool focused, initialized, exitApproved, detached, syncingInput;
        bool? desktopSuspended;
        ApartmentPauseCause pauseCause;
        float clockGapSeconds;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        int reportedSlowSession=-1;
        internal bool IsVerifiedClockGapPause=>IsPaused&&menus.Page==ShellPage.Pause&&pauseCause==ApartmentPauseCause.LongFrameGap&&
            ApartmentInputPolicy.IsLongFrameGap(clockGapSeconds);
        internal bool IsSettledComputerView(ComputerViewMode expected)=>initialized&&focused&&!IsPaused&&Mode==ApartmentMode.Computer&&
            ComputerView==expected&&!enteringMonitor&&!monitorMotion.Active&&Mathf.Approximately(framedAspect,Player.Eyes.aspect)&&framedPixels==Screen.height&&
            Mathf.Abs(Quaternion.Dot(Player.Eyes.transform.rotation,seatedAim))>=.999999f;
        internal string ComputerViewDiagnostic()=>System.FormattableString.Invariant(
            $"mode={Mode}; focused={focused}; osFocused={Application.isFocused}; paused={IsPaused}; pauseCause={pauseCause}; gap={clockGapSeconds:F3}s; currentView={ComputerView}; approach={enteringMonitor}; zoomMotion={monitorMotion.Active}; dt={Time.unscaledDeltaTime:F3}s");
#endif
        string notice;
        float noticeUntil;

        public static ApartmentGameFlow Build(Transform root, Transform spawn, Transform parcelAnchor,
            Transform lampSwitch, WorkstationRig rig, ApartmentAudio audio, ComputerDesktop desktop,
            Action<bool> setEvening, Action<bool> setLamp, string isolatedSaveDirectory = null, Action<int> setWallPaint = null,
            Action<int> setFloorFinish = null, Action<int> setCeilingPaint = null, Action<int> setCurtainFinish = null, Action refreshReflections = null)
        {
            if (root == null || spawn == null || parcelAnchor == null || rig == null || desktop == null)
                throw new ArgumentException("Квартире нужны точка входа, полка для посылки, стол и интерфейс компьютера.");
            if (root.GetComponentInChildren<ApartmentGameFlow>(true) != null)
                throw new InvalidOperationException("В одной квартире может работать только один контроллер игры.");
            var host = new GameObject("Ход игры");
            host.transform.SetParent(root, false);
            var app = host.AddComponent<ApartmentGameFlow>();
            app.spawn = spawn; app.rig = rig; app.roomAudio = audio; app.desktop = desktop;
            // Integration harnesses can supply their own career directory. In that case do not even read
            // the normal PlayerPrefs, let alone overwrite the owner's screen/audio/access preferences.
            // The launcher may choose the exact sibling Save; never silently fall back if it is invalid.
            string portableRoot=isolatedSaveDirectory==null?PortableCareerPaths.Resolve(Environment.GetCommandLineArgs(),Application.dataPath):null;
            bool windowsPlayer=Application.platform==RuntimePlatform.WindowsPlayer;
            string currentPath=Application.persistentDataPath;
            // Explicit portable or isolated slots never use the ordinary career selector.
            string ordinaryCareer=isolatedSaveDirectory==null&&portableRoot==null?StandaloneCareerPaths.Resolve(currentPath,windowsPlayer):null;
            string ordinarySettings=ordinaryCareer??Path.Combine(currentPath,"career");
            app.prefs=isolatedSaveDirectory==null?ApartmentPreferences.Read(portableRoot,ordinarySettings,
                ()=>StandaloneCareerPaths.LegacySettingsRoot(currentPath,windowsPlayer)):ApartmentPreferences.Isolated();
            string careerDirectory = isolatedSaveDirectory ?? portableRoot ?? ordinaryCareer;
            app.Career = new CareerService(new CareerStore(careerDirectory));
            app.Player = ApartmentWalker.Build(host.transform, spawn);
            // The former desk-light arguments remain accepted while old composition calls migrate.
            // Neither old preference nor a wall switch can restore the removed desk lamp.
            app.world=new ApartmentPresentation(parcelAnchor,app.Player,rig,setEvening,setWallPaint,setFloorFinish,setCeilingPaint,setCurtainFinish,refreshReflections);
            app.EnsureInputSystem();
            app.desktop.Initialize(app.Career, rig.ScreenCenter, app.Player.Eyes);
            app.desktop.ConfigurePhysicalMonitorOcclusion(rig.Monitor);
            app.hardware=new StudioHardwareBinding(rig,app.desktop,app.Player.Eyes);
            app.desktop.StandRequested += app.RequestStand;
            app.desktop.PointerLockChanged += app.SyncInput;
            app.desktop.ToggleViewRequested += app.ToggleComputerView;
            app.desktop.MonitorViewChanged += app.OnComputerViewChanged;
            app.desktop.SetSeated(false);
            app.Player.Stepped += app.Footstep;
            app.overlay = new ApartmentOverlay(host.transform, app.prefs);
            app.menus = new ApartmentMenus(app, app.overlay, app.prefs);
            app.prefs.ApplyFrameBudget();
            if (!Application.isEditor) app.prefs.ApplyDisplay();
            if (audio != null)
            {
                if(app.prefs.UsesFileSettings)audio.UsePortableVolumes(app.prefs.Master,app.prefs.Room,app.prefs.Interface);
                else {app.prefs.Master=audio.MasterVolume;app.prefs.Room=audio.RoomVolume;app.prefs.Interface=audio.UiVolume;}
            }
            app.ApplyPresentationSettings();
            app.focused = Application.isFocused;
            app.initialized = true;
            app.world.Sync(app.Career);app.hardware.Sync(app.Career.Profile,false);
            app.menus.Title(); app.SyncInput();
            Application.wantsToQuit += app.OnWantsToQuit;
            return app;
        }

        void EnsureInputSystem()
        {
            // An authored EventSystem (including one using InputSystemUIInputModule) takes precedence.
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
            var input = new GameObject("События интерфейса");
            input.transform.SetParent(transform, false);
            input.AddComponent<EventSystem>(); input.AddComponent<StandaloneInputModule>();
        }

        void Update()
        {
            if(!initialized)return;
            using var measured=ApartmentPerf.Update.Auto();
            string hint=null;
            float frameSeconds=Time.unscaledDeltaTime,activeFrameSeconds=ApartmentInputPolicy.ActiveFrameSeconds(frameSeconds);
            bool walking = focused && !IsPaused && Mode == ApartmentMode.Walking;
            if(Career.HasSave&&focused&&!IsPaused&&Time.frameCount>skipUntilFrame&&activeFrameSeconds>0f&&
                (Mode!=ApartmentMode.Computer||!desktop.StreamPaused))
            {
                Career.AdvanceWorldTime(activeFrameSeconds);
                TickHouseWorld(activeFrameSeconds);
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(focused&&!IsPaused&&Career.ActiveSession!=null&&activeFrameSeconds>0f&&frameSeconds>ApartmentInputPolicy.MaxSimulatedFrameSeconds&&
                reportedSlowSession!=Career.ActiveSession.Id)
            {
                reportedSlowSession=Career.ActiveSession.Id;
                Debug.Log(System.FormattableString.Invariant($"STL_ACTIVE_RENDER_FRAME_BOUNDED: real={frameSeconds:F3}s; credited<={activeFrameSeconds:F3}s; session={reportedSlowSession}"));
            }
#endif
            if(Mode!=ApartmentMode.Walking||IsPaused||!focused)PresentHands(false);
            if (focused && Time.frameCount > skipUntilFrame)
            {
                if (!IsPaused && ApartmentInputPolicy.IsLongFrameGap(frameSeconds) && Career.ActiveSession != null &&
                    (Mode!=ApartmentMode.Computer||!desktop.StreamPaused))
                {
                    // True discontinuity: do not credit hidden time or catch up audience events.
                    // Lower FPS alone is not a pause, and an already paused desktop needs no new menu.
                    clockGapSeconds=frameSeconds;
                    PausePlay(ApartmentPauseCause.LongFrameGap); SuppressThisFrame(); Notify("Эфир на паузе после длительного перерыва.");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    Debug.Log("STL_STREAM_CLOCK_LONG_GAP_PAUSE: "+ComputerViewDiagnostic());
#endif
                }
                else if (Input.GetKeyDown(KeyCode.Escape)){if(IsPaused||!HouseEsc())RouteEscape();}
                else if (IsPaused && Input.GetKeyDown(KeyCode.Tab))
                    overlay.CycleFocus(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
                else if (!IsPaused)
                {
                    if(Mode==ApartmentMode.Walking && HouseInput(Time.unscaledDeltaTime,ref hint)){}
                    else if (Mode == ApartmentMode.Walking)
                    {
                        Player.Move(Time.unscaledDeltaTime, prefs.Sensitivity);
                        if(Input.GetKeyDown(KeyCode.E)){aimHint.Invalidate();TryUseFocusedObject();}
                        else
                        {
                            var eye=Player.Eyes.transform;var p=eye.position;var r=eye.rotation;
                            if(aimHint.Due(new System.Numerics.Vector3(p.x,p.y,p.z),
                                new System.Numerics.Quaternion(r.x,r.y,r.z,r.w),Time.unscaledTimeAsDouble,world.PresentationVersion))
                            {
                                var target=WorldActionTarget.Aim(Player.Eyes);
                                aimHint.Hint=target!=null?HomeHint(target.Action):null;
                            }
                            hint=aimHint.Hint;
                        }
                    }
                    else if (Mode == ApartmentMode.Computer)
                    {
                        ReadSeatedLook();
                        if(Input.GetKeyDown(KeyCode.F2))ToggleComputerView();
                        else if(!enteringMonitor&&Input.GetKeyDown(KeyCode.E)&&desktop.MayStandFromKeyboard)
                        {
                            if(ComputerView==ComputerViewMode.Focus)RequestComputerView(ComputerViewMode.Physical);
                            else RequestStandAtComputer();
                        }
                        else ReadDeskSceneSwitch(ref hint);
                    }
                    else if (Mode == ApartmentMode.Seating || Mode == ApartmentMode.Standing) Travel();
                }
            }
            bool showWalking=walking&&!IsPaused&&Mode==ApartmentMode.Walking;
            if(!showWalking)aimHint.Invalidate();
            if(showWalking&&hint==null&&Career.Profile.HoldingFood)hint="F   Съесть порцию";
            overlay.SetHud(showWalking||CanInspectConsole,showWalking?HomeHudGoal(world.Goal):null,hint,Time.unscaledTime<noticeUntil?notice:null);
        }

        void LateUpdate()
        {
            if(!initialized)return;
            using var measured=ApartmentPerf.LateUpdate.Auto();
            if(Mode==ApartmentMode.Computer)
            {
                // Wide desk mats raise the real monitor a few millimetres. Track the physical
                // anchor, not a stale screen rectangle, without translating the seated camera.
                if(!Mathf.Approximately(framedAspect,Player.Eyes.aspect)||framedPixels!=Screen.height||
                    Vector3.SqrMagnitude(framedScreenPoint-rig.ScreenCenter.position)>1e-8f||
                    Mathf.Abs(Quaternion.Dot(framedScreenRotation,rig.ScreenCenter.rotation))<.99999995f)FrameComputer();
                if(focused&&!IsPaused)
                {
                    FinishMonitorApproach();PlaceSeatedEyes();seatedAim=SeatedRotation();
                    if(monitorMotion.Active)
                        Player.Eyes.fieldOfView=monitorMotion.Advance(Time.unscaledDeltaTime,prefs.ReducedMotion);
                    var current=Player.Eyes.transform.rotation;
                    if(Mathf.Abs(Quaternion.Dot(current,seatedAim))<.99999995f)
                        Player.Eyes.transform.rotation=prefs.ReducedMotion?seatedAim:
                            Quaternion.Slerp(current,seatedAim,1-Mathf.Exp(-(inspecting?24f:16f)*Mathf.Min(.1f,Time.unscaledDeltaTime)));
                }
            }
            SyncAudio();
            // All button/purchase input has already run. Snapshot the real service *after* its sole tick
            // so room paint, active mic pose and lighting follow the same frame's saved result.
            if (Policy().AllowStreamTime && Time.frameCount > skipUntilFrame && Career.ActiveSession != null)
            {
                float activeFrameSeconds=ApartmentInputPolicy.ActiveFrameSeconds(Time.unscaledDeltaTime);
                if(activeFrameSeconds>0f)using(ApartmentPerf.Career.Auto())Career.Advance(activeFrameSeconds);
            }
            world.Sync(Career);hardware.Sync(Career.Profile,Mode==ApartmentMode.Computer);
            SyncPhysicalDisplays();world.MoveParcel();PoseStudioPerformer();
        }

        // A public gameplay command for keyboard/accessibility/automated input. No remote target,
        // teleport or arbitrary transaction is accepted: the player must actually see it from nearby.
        public bool TryUseFocusedObject()
        {
            if(!initialized || !focused || IsPaused || Mode!=ApartmentMode.Walking || Time.frameCount<=skipUntilFrame ||
                Time.frameCount==lastWorldUseFrame||choosingSleep||gesture.Kind!=HomeGestureKind.None)return false;
            // Exact E reads the current collider pose (including a just moved hinged fridge).
            // The cheaper passive hint remains revision/raycast cached.
            Physics.SyncTransforms();
            var target=WorldActionTarget.Aim(Player.Eyes);
            if(target==null || HomeHint(target.Action)==null)return false;
            lastWorldUseFrame=Time.frameCount;
            var point=target.transform.position;
            switch (target.Action)
            {
                case ApartmentAction.FridgeDoor:case ApartmentAction.FridgeFood:case ApartmentAction.SleepBed:return HomeUse(target.Action,target.transform);
                case ApartmentAction.Workstation:
                    if(Career.Profile.ActiveDeliveryStatus!=OrderStatus.Carried)return RequestSit();
                    var mat=Career.Profile.PendingDeliveryKind==DeliveryKind.DeskMat;
                    string item=Career.Profile.DeliveryProductId;
                    if(!Saved(Career.InstallDelivery()))return false;
                    if(mat)
                        roomAudio?.PlayCue(item!=null&&item.StartsWith("mat_desk_",StringComparison.Ordinal)?"mat-unroll":"mat-place",
                            rig.DeskSurface.TransformPoint(new Vector3(.20f,.75f,-.1f)));
                    else roomAudio?.PlayCue("install",rig.MicrophoneMount.position);
                    Notify(DeliveryCard.For(item).Completed);return true;
                case ApartmentAction.TestHomeDoor:
                    if(homes==null || Career.ActiveSession!=null){Notify("Сначала заверши эфир.");return false;}
                    bool dorm=!homes.InDorm;
                    if(!ChooseHome(dorm,()=>Saved(Career.SetTestHome(dorm?CareerProfile.StarterHomeId:CareerProfile.ComfortHomeId)),out var entry))return false;
                    Player.Place(entry,spawn.eulerAngles.y);aimHint.Invalidate();SuppressThisFrame();
                    Notify(dorm?"Общежитие.":"Квартира.");return true;
                case ApartmentAction.Delivery:
                    if(!Saved(Career.PickUpDelivery()))return false;
                    roomAudio?.PlayCue("pickup",point);
                    Notify(DeliveryCard.For(Career.Profile.DeliveryProductId).InHands);return true;
                default:return false;
            }
        }

        bool Saved(bool ok)
        {
            if (!ok) Notify(string.IsNullOrEmpty(Career.LastError) ? "Сейчас это действие недоступно." : Career.LastError);
            world.Sync(Career); return ok;
        }

        bool RequestSit()
        {
            if (Mode != ApartmentMode.Walking || IsPaused) return false;
            var seat = rig.SeatEye;
            var aim = ComputerFraming.LookDirection(rig.ScreenCenter,seat.position,Player.Eyes.aspect);
            if (aim.sqrMagnitude < .01f || !SeatTrajectory.TryPlan(Player.Eyes.transform, seat.position,
                Quaternion.LookRotation(aim, Vector3.up), seat, prefs.ReducedMotion, out trajectory))
            { Notify("Не подойти к креслу с этой стороны. Обойди его сбоку."); return false; }
            beforeSeatFloor = Player.transform.position; beforeSeatFacing=Player.Eyes.transform.rotation;
            transitionFov = Player.Eyes.fieldOfView;
            Player.FreezeBody(); Mode = ApartmentMode.Seating;
            roomAudio?.PlayCue("chair", seat.position); SyncInput(); return true;
        }

        void RequestStand() => RequestStandAtComputer();
        public bool RequestStandAtComputer()
        {
            if (!initialized || !focused || enteringMonitor || Mode != ApartmentMode.Computer || IsPaused ||
                !desktop.MayStandFromKeyboard) return false;
            var live=Career.ActiveSession;
            // Legacy finite challenges still own their interaction. A real ongoing free
            // broadcast may continue while the host walks around and takes care of needs.
            if(live!=null&&(!Career.IsBroadcastLive||!live.IsFreeBroadcast))return false;
            var seat = rig.SeatEye;
            exitYaw = beforeSeatFacing.eulerAngles.y;
            exitPitch = Mathf.Clamp(Mathf.DeltaAngle(0f,beforeSeatFacing.eulerAngles.x),-85f,85f);
            var floor = seat.position - Vector3.up * 1.21f;
            Vector3[] exits = { beforeSeatFloor, rig.StandExit.position, floor - seat.right * .7f,
                floor + seat.right * .7f, floor - seat.forward * .9f, spawn.position };
            foreach (var target in exits)
            {
                if (!ApartmentWalker.TryFreeFloor(target, out var clear)) continue;
                if (!SeatTrajectory.TryPlan(Player.Eyes.transform, clear + Vector3.up * ApartmentWalker.EyeHeight,
                    Quaternion.Euler(exitPitch, exitYaw, 0), seat, prefs.ReducedMotion, out trajectory)) continue;
                if(live!=null&&!Career.SetHostAtDesk(false)){trajectory=null;return false;}
                exitFloor = clear; transitionFov = Player.Eyes.fieldOfView; Mode = ApartmentMode.Standing;
                desktop.SetSeated(false); roomAudio?.PlayCue("chair", seat.position); SyncInput();
                if(live!=null)Notify("Эфир продолжается. Зрители ждут твоего возвращения.");
                return true;
            }
            Notify("Рядом с креслом нет свободного места для выхода."); return false;
        }

        void Travel()
        {
            bool seating = Mode == ApartmentMode.Seating;
            bool done = trajectory.Advance(Player.Eyes.transform, Time.unscaledDeltaTime);
            float targetFov=seating?ComputerFraming.PhysicalVerticalFov(rig.ScreenCenter,rig.SeatEye.position,Player.Eyes.aspect,Screen.height):64f;
            Player.Eyes.fieldOfView = Mathf.MoveTowards(Player.Eyes.fieldOfView, targetFov,
                Mathf.Abs(targetFov-transitionFov) * Time.unscaledDeltaTime * (prefs.ReducedMotion ? 16f : 3.2f));
            if (!done) return;
            trajectory = null; Player.Eyes.fieldOfView = targetFov;
            if (seating)
            {
                Mode=ApartmentMode.Computer;framedAspect=-1;framedPixels=-1;
                seatLook.Reset();currentLean=0;approach.Cancel();focusAnchor=rig.ScreenCenter;
                if(Career.IsBroadcastLive&&Career.ActiveSession.IsFreeBroadcast)Career.SetHostAtDesk(true);
                desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Physical);
                FrameComputer(true);
                Notify("ПКМ: осмотр / курсор · колесо при осмотре: ближе / дальше · F2: монитор");
                if (!Career.Profile.HasSatAtDesk) Saved(Career.MarkSatAtDesk());
            }
            else { Player.Place(exitFloor, exitYaw, exitPitch); Mode = ApartmentMode.Walking; }
            SuppressThisFrame(); SyncInput();
        }

        internal void RouteEscape()
        {
            if(!initialized||!focused)return;
            if (IsPaused) { menus.Back(); SyncInput(); return; }
            if (Mode == ApartmentMode.Computer)
            {
                if(enteringMonitor){RequestComputerView(ComputerViewMode.Physical);return;}
                if(inspecting){SetInspecting(false);return;}
                if(SeatedViewPolicy.Escape(desktop.WantsPointerLock,ComputerView==ComputerViewMode.Focus,desktop.HasSystemPopup,desktop.HasTypingFocus)==SeatedEscape.PhysicalView)
                {RequestComputerView(ComputerViewMode.Physical);return;}
                if (!desktop.HandleEscape()) RequestStand();
                else SyncInput();
                return;
            }
            PausePlay();
        }

        // Both button and F2 use this validated command. It changes neither the seat position,
        // selected PC page, career session, game activity clock, nor animation of the real mic.
        void ToggleComputerView() => RequestComputerView(TargetIsMonitor?
            ComputerViewMode.Physical:ComputerViewMode.Focus);
        public bool RequestComputerView(ComputerViewMode next)
        {
            if(!SeatedViewPolicy.MayToggle(Mode,initialized,focused,IsPaused)||
                (next!=ComputerViewMode.Physical&&next!=ComputerViewMode.Focus))return false;
            if(next==ComputerViewMode.Physical&&enteringMonitor)
            {approach.Cancel();desktop.SetSeatedLookInput(false);FrameComputer();SyncInput();return true;}
            if(next==ComputerView||enteringMonitor)return false;
            if(next==ComputerViewMode.Focus)
            {
                SyncPhysicalDisplays();SelectAimedMonitor();SetInspecting(false);
                // First move through the physical scene towards this exact glass. Only then switch
                // its actual canvas to full-screen; do not snap to an unrelated overlay on key-down.
                if(!prefs.ReducedMotion)
                {
                    approach.Begin();desktop.SetSeatedLookInput(true);FrameComputer();return true;
                }
            }
            desktop.SetViewMode(next);return ComputerView==next;
        }
        void OnComputerViewChanged(ComputerViewMode next)
        {
            if(initialized&&Mode==ApartmentMode.Computer){FrameComputer();SyncInput();}
        }
        void FrameComputer(bool immediate=false)
        {
            framedAspect=Player.Eyes.aspect;framedPixels=Screen.height;
            framedScreenPoint=rig.ScreenCenter.position;framedScreenRotation=rig.ScreenCenter.rotation;
            var panel=focusAnchor!=null&&focusAnchor.gameObject.activeInHierarchy?focusAnchor:rig.ScreenCenter;
            physicalBaseAngles=Quaternion.LookRotation(ComputerFraming.LookDirection(rig.ScreenCenter,rig.SeatEye.position,framedAspect),Vector3.up).eulerAngles;
            focusRotation=Quaternion.LookRotation(ComputerFraming.LookDirection(panel,Player.Eyes.transform.position,framedAspect,PanelWidth(panel)),Vector3.up);
            seatedAim=SeatedRotation();
            if(immediate||prefs.ReducedMotion)Player.Eyes.transform.rotation=seatedAim;
            float next=TargetIsMonitor?
                ComputerFraming.VerticalFov(panel,Player.Eyes.transform.position,framedAspect,PanelWidth(panel)):
                ComputerFraming.PhysicalVerticalFov(rig.ScreenCenter,rig.SeatEye.position,framedAspect,framedPixels);
            monitorMotion.Aim(Player.Eyes.fieldOfView,next,immediate||prefs.ReducedMotion);
            Player.Eyes.fieldOfView=monitorMotion.Current;
        }

        void PausePlay(ApartmentPauseCause cause=ApartmentPauseCause.PlayerMenu)
        {
            pauseCause=cause;
            if(cause!=ApartmentPauseCause.LongFrameGap)clockGapSeconds=0f;
            Player.Stop(); menus.Pause(); SyncInput();
        }
        internal void ResumePlay()
        {
            if (!focused) return;
            menus.Close(); pauseCause=ApartmentPauseCause.None;clockGapSeconds=0f;SuppressThisFrame(); Player.Stop(); SyncInput();
        }
        internal void FinishAndResume()
        {
            if (Career.ActiveSession != null && !Saved(Career.FinishStream())) return;
            ResumePlay();
        }
        bool FindStart(out Vector3 free)
        {
            Physics.SyncTransforms();
            foreach (var p in new[] { spawn.position, spawn.position + spawn.forward * .40f,
                spawn.position + spawn.right * .40f, spawn.position - spawn.right * .40f, rig.StandExit.position })
                if (ApartmentWalker.TryFreeFloor(p, out free)) return true;
            free = default; Notify("Не удалось найти свободное место у входа."); return false;
        }
        bool ChooseHome(bool dorm,Func<bool> persist,out Vector3 free)
        {
            if(homes==null)return FindStart(out free)&&(persist==null||persist());
            if(!homes.Choose(dorm,persist,out free,out var reason)){
                if(reason!=null)Notify(reason);return false;
            }
            var home=homes.Active;spawn=home.Spawn;
            BindHomeLife(home.BedSide,home.FridgeShelf,home.FridgeDoor);
            world.MoveDeliveryShelf(home.DeliverySpot);roomAudio?.MoveRoomSources(home.Window);
            var p=Career.Profile;
            home.SetWallPaint(p.WallPaintIndex);home.SetFloorFinish(p.FloorFinishIndex);
            home.SetCeilingPaint(p.CeilingPaintIndex);home.SetCurtainFinish(p.CurtainFinishIndex);
            home.Lighting.SetEvening(p.Evening,true);home.RefreshReflections();
            Physics.SyncTransforms();return true;
        }
        internal void StartCareer(bool confirmed)
        {
            if (!ChooseHome(true,()=>Saved(Career.StartNewCareer(confirmed)),out var free)) return;
            desktop.ResetForNewCareer();
            EnterRoom(free);
        }
        internal void ContinuePlay()
        {
            if (Career.HasSave && ChooseHome(Career.Profile.CurrentHomeId==CareerProfile.StarterHomeId,null,out var free)) EnterRoom(free);
        }
        void EnterRoom(Vector3 floor)
        {
            ResetHousePresentation();Player.Place(floor, spawn.eulerAngles.y); Player.Eyes.fieldOfView = 64f;
            Mode = ApartmentMode.Walking; desktop.SetSeated(false);
            world.Sync(Career); ResumePlay();
        }
        internal void ReturnToTitle()
        {
            if (Career.ActiveSession != null) { PausePlay(); return; }
            if (!FindStart(out var free)) return;
            ResetHousePresentation();Player.Place(free,spawn.eulerAngles.y); Player.Eyes.fieldOfView=64f; trajectory=null; Mode=ApartmentMode.Walking;
            desktop.SetSeated(false); menus.Title(); prefs.Save(); SyncInput();
        }

        void Footstep(Vector3 where)
        {
            float hallDistance = Vector3.Dot(where - spawn.position,spawn.forward);
            roomAudio?.PlayStep(where,hallDistance < 1.12f);
        }
        void SyncInput()
        {
            if (syncingInput) return;
            syncingInput = true;
            try
            {
                if(inspecting&&(Mode!=ApartmentMode.Computer||ComputerView!=ComputerViewMode.Physical||!focused||IsPaused||desktop.WantsPointerLock||desktop.HasSystemPopup||desktop.HasTypingFocus))
                {inspecting=false;desktop.SetSeatedLookInput(false);}
                // GateInput also requires a seated user. Do not suspend the entire living
                // PC or its monitor preview simply because the user stood up.
                bool suspend = Policy().DesktopSuspended;
                if (desktopSuspended != suspend) { desktopSuspended = suspend; desktop.SetSuspended(suspend); }
                bool lockPointer = Policy().LockPointer || inspecting;
                Cursor.lockState = lockPointer ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !lockPointer;
                SyncAudio();
                if (IsPaused) overlay.RestoreMenuFocus();
            }
            finally { syncingInput = false; }
        }
        ApartmentInputPolicy Policy() => new ApartmentInputPolicy(Mode,initialized && focused,IsPaused,
            menus.Page == ShellPage.Title,desktop.WantsPointerLock,desktop.StreamPaused);
        void SyncAudio()
        {
            bool paused = Policy().PauseAudio;
            if (AudioListener.pause != paused) AudioListener.pause = paused;
        }
        void SuppressThisFrame() { skipUntilFrame = Time.frameCount; }
        internal void ApplyVolumes()
        {
            roomAudio?.SetVolumes(prefs.Master,prefs.Room,prefs.Interface);
            if(prefs.UsesFileSettings)prefs.Save();
        }
        internal void ApplyDisplaySettings() { if (!Application.isEditor) prefs.ApplyDisplay(); prefs.Save(); }
        internal void ApplyLookSensitivity() => desktop.SetLookSensitivity(prefs.Sensitivity);
        internal void ApplyPresentationSettings()
        { desktop.SetPresentation(prefs.ReducedMotion,prefs.HighContrast); desktop.SetTextScale(prefs.TextScale); ApplyLookSensitivity(); }
        void Notify(string message) { notice = message; noticeUntil = Time.unscaledTime + 4f; }

        void OnApplicationFocus(bool value)
        {
            focused = value;
            if (!initialized) return;
            SuppressThisFrame(); Player.Stop();
            if(!value&&enteringMonitor){approach.Cancel();desktop.SetSeatedLookInput(false);FrameComputer();}
            if (!value)
            {
                pauseCause=ApartmentPauseCause.FocusLost;clockGapSeconds=0f;
                if(Career.HasSave)Career.FlushWorldTime(); prefs.Save(); if (!IsPaused) menus.Pause();
            }
            SyncInput();
        }
        void OnApplicationPause(bool paused)
        {
            if (!initialized) return;
            if (paused) OnApplicationFocus(false);
            else { focused=Application.isFocused; SuppressThisFrame(); SyncInput(); }
        }
        bool OnWantsToQuit()
        {
            if (!initialized || exitApproved || Career.ActiveSession == null) return true;
            menus.Quit(); SyncInput(); return false;
        }
        internal void ConfirmQuit(bool finish)
        {
            if (finish && Career.ActiveSession != null && !Saved(Career.FinishStream())) return;
            prefs.Save(); exitApproved = true;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        void OnApplicationQuit() { if (initialized){if(Career.HasSave)Career.FlushWorldTime();prefs.Save();} }
        void OnDestroy()
        {
            if (detached || !initialized) return;
            detached = true; Application.wantsToQuit -= OnWantsToQuit;
            if (desktop != null) {
                desktop.StandRequested -= RequestStand; desktop.PointerLockChanged -= SyncInput;
                desktop.ToggleViewRequested -= ToggleComputerView;desktop.MonitorViewChanged -= OnComputerViewChanged;
            }
            UnbindStudioEditor();ResetHousePresentation();hardware?.Dispose();world?.Dispose();overlay.Dispose();
            if (Player != null) Player.Stepped -= Footstep;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true; AudioListener.pause = false;
        }
    }
}
