using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Unity.Profiling;

namespace StreamerLifeTrue
{
    /// <summary>Presentation only. The caller owns focus/cursor, the chair transition and the one simulation clock.</summary>
    public sealed partial class ComputerDesktop : MonoBehaviour
    {
        private enum Page { Studio, Shop, Journal, Live, Result, Pause, OrderReview, TransferReview, Modules, Finishes, Career, RetrySave, Interior, Browser, Mats, MatReview, Draft, ResultDetail, DiaryWeek, Entertainment, FormatReview, Director, Practice, Groceries, Equipment, EquipmentReview }
        private CareerService career;
        private DeskWidgets ui;
        private Canvas overlay;
        private RectTransform viewport, pageRoot;
        private Text balance, footer;
        private Button back;
        private CanvasGroup input;
        private Page page, returnPage;
        private bool seated, suspended, reduced, largeContrast, enteredDesk;
        private float typeScale=1, refreshAt, footerUntil;
        private bool wasLive;
        private int lastResultId=-1;
        private int previousWidth, previousHeight;
        private StreamResult selectedResult;
        private string footerDefault;
        private Action updatePage;
        private Selectable preferredFocus;
        private Action<int> scrollPage;
        private Func<string> timingFeedback;
        public event Action StandRequested;
        public bool MayStandFromKeyboard => seated&&!suspended&&!lookingAway&&!captured&&!IsTyping&&!HasSystemPopup&&page!=Page.Pause&&page!=Page.RetrySave&&
            ((career?.ActiveSession?.IsFreeBroadcast==true&&career.IsBroadcastLive)||(career?.ActiveSession==null&&(page==Page.Studio||primaryClosed)&&!IsDisplayed(portal)&&!IsDisplayed(messenger)));
        public bool HasTypingFocus=>IsTyping;
        public bool StreamPaused => seated && (suspended || (page==Page.Pause || page==Page.RetrySave));

        public void Initialize(CareerService service, Transform screenCenter, Camera worldCamera)
        {
            if(service==null) throw new ArgumentNullException(nameof(service));
            if(screenCenter==null) throw new ArgumentNullException(nameof(screenCenter));
            TearDown();stageUnavailable=false;pendingGain=null;lastQuestion=-1;viewedMat="mat_small_ink";
            career=service; resetDraftView=true; diaryPageIndex=0; weekIndex=0;weekWindow=0; ui=new DeskWidgets{WindowOwner=this,TextScale=typeScale};
            ui.HighContrast=largeContrast;
            screenAnchor=screenCenter; roomCamera=worldCamera; viewMode=ComputerViewMode.Physical;
            liveGameOpen=false;
            // One event surface changes render mode without rebuilding its windows or live game.
            overlay=NewCanvas(null,"Экран компьютера",RenderMode.ScreenSpaceOverlay);
            if(gameObject.scene.IsValid() && overlay.gameObject.scene!=gameObject.scene)
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(overlay.gameObject,gameObject.scene);
            overlay.sortingOrder=30;
            var raycaster=overlay.gameObject.AddComponent<PhysicalMonitorRaycaster>();raycaster.ExemptMonitor=exemptMonitor;
            input=overlay.gameObject.AddComponent<CanvasGroup>();
            matte=ui.Fill(overlay.transform,"Поля экрана",0,0,1,1,Color.black);matte.raycastTarget=true;
            matte.rectTransform.anchorMin=Vector2.zero;matte.rectTransform.anchorMax=Vector2.one;
            matte.rectTransform.pivot=new Vector2(.5f,.5f);matte.rectTransform.offsetMin=matte.rectTransform.offsetMax=Vector2.zero;
            viewport=DeskWidgets.Box(overlay.transform,"Рабочая область",0,0,1152,648);
            viewport.anchorMin=viewport.anchorMax=viewport.pivot=new Vector2(.5f,.5f);
            viewport.anchoredPosition=Vector2.zero;
            ApplyCanvasMode();
            if(EventSystem.current==null) {
                var events=new GameObject("Ввод компьютера",typeof(EventSystem),typeof(StandaloneInputModule));
                events.transform.SetParent(transform,false);
            }
            wasLive=career.ActiveSession!=null;
            lastResultId=NewestId();
            seated=false;suspended=false;enteredDesk=false;selectedResult=null;
            Show(wasLive?Page.Live:Page.Studio);
            GateInput();
        }

        // A successful NEW career owns none of the previous profile's open windows, draft,
        // pending UI gain, result selection or practice. Keep the same physical Canvas/hardware
        // bindings and presentation preferences. Ordinary resitting and Continue do not call this.
        internal void ResetForNewCareer()
        {
            pendingGain=null;resetDraftView=true;draftDirty=false;selectedResult=null;
            wasLive=false;lastResultId=NewestId();returnPage=Page.Studio;
            diaryPageIndex=eventPageIndex=weekIndex=weekWindow=0;lastQuestion=-1;
            viewedMat="mat_small_ink";viewedEquipment="pc_starter";
            CloseAppMenu(false);Deselect();DropChatWindow();DropPortal();DropMessenger();
            ResetArena();liveGameOpen=false;showModsFromLive=false;
            entertainment?.Unmount();entertainment=null;browser?.Unmount();browser=null;browserReturnFrom=null;
            SetSeated(false);enteredDesk=false;primaryClosed=false;appMinimized=false;Show(Page.Studio);
        }

        public void SetSeated(bool value)
        {
            if(career==null||seated==value)return;
            FlushGain();seated=value;lookingAway=false;
            if(!value){CloseAppMenu(false);Capture(false);arenaStage?.Sleep();SetViewMode(ComputerViewMode.Physical);}
            GateInput();
            if(value){
                ApplyCanvasMode();
                if(!enteredDesk){enteredDesk=true;Show(page);}
                else {GateInput();Refresh();if(!captured&&page==Page.Studio&&arenaStage==null&&!primaryClosed)Show(page);}
            }
            else { Deselect(); }
        }

        public void SetSuspended(bool value)
        {
            if(value)FlushGain();suspended=value;formatView?.SetSuspended(value);if(value){Capture(false);arenaStage?.Sleep();}else if(seated&&!appMinimized&&page==Page.Live&&liveGameOpen)RefreshArena();else if(seated&&page==Page.Studio&&arenaStage!=null&&career.Profile.BroadcastDraft.FormatId=="contour")RefreshArena();
            GateInput();
            if(value) Deselect();
        }

        public void SetPresentation(bool reduceMotion, bool highContrast)
        {
            if(reduced==reduceMotion&&largeContrast==highContrast)return;
            reduced=reduceMotion;largeContrast=highContrast;
            if(ui!=null){ui.HighContrast=highContrast;if(sideUI!=null){sideUI.HighContrast=highContrast;BuildSidePanel();}RefreshFloatingStyle();Show(page);}
        }

        public void SetTextScale(float scale)
        {
            float next=Mathf.Clamp(scale,1,1.3f);
            if(Mathf.Approximately(next,typeScale))return;
            typeScale=next;if(ui!=null){ui.TextScale=next;if(sideUI!=null){sideUI.TextScale=next;BuildSidePanel();}RefreshFloatingStyle();Show(page);}
        }

        // A false return at the studio means the caller may stand up once. The event is only for
        // the clickable stand button; never both emit the event and return false for one key.
        public bool HandleEscape()
        {
            if(!seated||suspended)return false;
            if(IsTyping){EventSystem.current.SetSelectedGameObject(null);return true;}
            if(TryDismissTopLayer())return true;
            if(page==Page.Entertainment){Show(Page.Studio);return true;}
            if(page==Page.Browser){if(browser==null||!browser.Back())Show(career.ActiveSession==null?Page.Studio:Page.Live);return true;}
            if(browserReturnFrom.HasValue&&page==browserReturnFrom.Value&&browser!=null){browserReturnFrom=null;Show(Page.Browser);return true;}
            if(page==Page.Studio&&career.ActiveSession==null)return false;
            if(appMinimized){if(primaryClosed&&career.ActiveSession==null)return false;RestorePrimary();return true;}
            if(page==Page.RetrySave)return true;
            if(page==Page.EquipmentReview){Show(Page.Equipment);return true;}
            if(page==Page.Equipment){Show(Page.Shop);return true;}
            if(page==Page.Groceries){Show(Page.Shop);return true;}
            if(InPractice){if(captured){Capture(false);return true;}Show(Page.Studio);return true;}
            if(page==Page.Finishes){Show(Page.Modules);return true;}
            if(page==Page.Modules){Show(showModsFromLive&&career.ActiveSession!=null?Page.Live:Page.Studio);return true;}
            if(page==Page.Live){Show(Page.Pause);return true;}
            if(page==Page.Pause){Show(Page.Live);return true;}
            if(page==Page.OrderReview){Show(Page.Shop);return true;}
            if(page==Page.MatReview){Show(Page.Mats);return true;}
            if(page==Page.Mats){Show(Page.Shop);return true;}
            if(page==Page.TransferReview){Show(Page.Journal);return true;}
            if(page==Page.Result){Show(returnPage);return true;}
            if(page==Page.ResultDetail||page==Page.FormatReview){Show(Page.Result);return true;}
            if(page==Page.DiaryWeek){Show(Page.Journal);return true;}
            if(page==Page.Draft){Show(Page.Studio);return true;}
            Show(career.ActiveSession!=null?Page.Live:Page.Studio);return true;
        }

        private bool IsTyping
        {
            get{var selected=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
                return selected!=null&&selected.TryGetComponent<InputField>(out var field)&&field.isFocused&&
                    ((overlay!=null&&field.transform.IsChildOf(overlay.transform))||(sideCanvas!=null&&field.transform.IsChildOf(sideCanvas.transform)));}
        }

        private void Update()
        {
            if(career==null)return;
            TickStudioCamera();
            bool live=career.ActiveSession!=null;int newest=NewestId();
            if(wasLive&&!live) OnEnded(newest!=lastResultId);
            wasLive=live;lastResultId=newest;
            if(live && seated && !suspended && career.ActiveSession.IsComplete && page!=Page.RetrySave)Show(Page.RetrySave);
            if(!PrimaryFrameInView)guestArena?.Sleep();
            if(!ArenaFrameRequested)arenaStage?.Sleep();
            if(!seated){
                if(live&&liveGameOpen&&!suspended)TickArena(false);
                if(Time.unscaledTime>=refreshAt){Refresh();refreshAt=Time.unscaledTime+.5f;}return;
            }
            if(previousWidth!=Screen.width||previousHeight!=Screen.height)Fit();
            if(suspended)return;
            if(lookingAway){
                if((live&&liveGameOpen)||InPractice)TickArena(false);
                if(Time.unscaledTime>=refreshAt){Refresh();refreshAt=Time.unscaledTime+.25f;}
                return;
            }
            if(!captured&&Input.GetKeyDown(KeyCode.Tab))(DirectSide?sideUI:ui).Cycle(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift));
            if(Input.GetKeyDown(KeyCode.PageUp)&&!ChatScroll(-1))scrollPage?.Invoke(-1);
            if(Input.GetKeyDown(KeyCode.PageDown)&&!ChatScroll(1))scrollPage?.Invoke(1);
            if(live&&!IsTyping&&!HasSystemPopup&&Input.GetKeyDown(KeyCode.F))TryAnswer();
            if((live&&liveGameOpen)||InPractice)TickArena();
            if(Time.unscaledTime<refreshAt)return;
            refreshAt=Time.unscaledTime+.1f;
            Refresh();
        }

        private int NewestId()=>career.Profile.History.Count>0?career.Profile.History[0].Id:-1;
        private static readonly ProfilerMarker DesktopRefreshMarker=new ProfilerMarker("StreamerLife.PC.Refresh");
        private void Refresh()
        {
            using var scope=DesktopRefreshMarker.Auto();
            DeskWidgets.Set(balance,StationWallet(career.Profile.Balance));
            if(Time.unscaledTime>=footerUntil){string owner=career.HostConditionNotice;DeskWidgets.Set(footer,timingFeedback?.Invoke()??(string.IsNullOrEmpty(owner)?footerDefault:owner));}
            updatePage?.Invoke();
            if(seated&&!suspended&&career.ActiveSession==null&&page==Page.Studio&&arenaStage!=null&&career.Profile.BroadcastDraft.FormatId=="contour")RefreshArena();
            RefreshSystemBar();RefreshCompanion();if(portal!=null&&portal.gameObject.activeInHierarchy)drawPortal?.Invoke();if(messenger!=null&&messenger.gameObject.activeInHierarchy)RefreshMessenger();
            if(chatWindow!=null&&chatWindow.gameObject.activeInHierarchy)refreshChat?.Invoke();
            RefreshWindowGates();
        }
        private void Fit()
        {
            previousWidth=Screen.width;previousHeight=Screen.height;
            if(sideCanvas!=null&&DirectSide)sidePanel.localScale=Vector3.one*Mathf.Max(.01f,Mathf.Min(Screen.width/1152f,Screen.height/648f));
            float scale=IsDirectMonitor&&!DirectSide?Mathf.Min(Screen.width/1152f,Screen.height/648f):1f;
            viewport.localScale=Vector3.one*Mathf.Max(.01f,scale);
            arenaStage?.SetSurfaceDemand(captured,IsDirectMonitor);
        }
        private Canvas NewCanvas(Transform parent,string title,RenderMode mode)
        {
            var o=new GameObject(title,typeof(RectTransform),typeof(Canvas));
            o.layer=5; // UI: visible to the player, never recursively captured by the virtual lens.
            o.transform.SetParent(parent,false);
            var c=o.GetComponent<Canvas>();c.renderMode=mode;return c;
        }
        private void GateInput()
        {
            if(input==null)return;
            input.interactable=input.blocksRaycasts=seated&&!suspended&&!lookingAway&&!DirectSide;
            if(sideGate!=null)sideGate.interactable=sideGate.blocksRaycasts=seated&&!suspended&&!lookingAway&&(!IsDirectMonitor||DirectSide);
        }
        private void Deselect(){if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(null);}
        private void TearDown()
        {
            virtualFeed?.Dispose();virtualFeed=null;studioLens=studioSubject=null;ClearCompanion();DropPortal();DropMessenger();DropGearPreview();CloseAppMenu(false);DropChatWindow();DropFormatView();entertainment?.Unmount();entertainment=null;browser?.Unmount();browser=null;browserReturnFrom=null;Capture(false);arenaStage?.Dispose();arenaStage=null;round=preview=null;
            if(overlay!=null){overlay.gameObject.SetActive(false);Destroy(overlay.gameObject);}
            overlay=null;pageRoot=null;appWindow=null;primaryClosed=false;appMinimized=false;
        }
        private void OnDestroy()=>TearDown();
        private void Cue(string id)=>ApartmentAudio.Instance?.PlayInterface(id);
        private void Hint(string text,float seconds=3)
        { DeskWidgets.Set(footer,text);footerUntil=Time.unscaledTime+seconds; }
        private void Fail()=>Hint(string.IsNullOrEmpty(career.LastError)?"Действие сейчас недоступно.":career.LastError,5);
        private static string Timecode(double t){int s=(int)Math.Max(0,t);return (s/60).ToString("00")+":"+(s%60).ToString("00");}
    }
}
