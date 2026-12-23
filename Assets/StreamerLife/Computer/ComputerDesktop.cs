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
        private enum Page { Studio, Shop, Journal, Live, Result, Pause, OrderReview, TransferReview, Modules, Finishes, Career, RetrySave, Interior, Browser, Mats, MatReview, Draft, ResultDetail, DiaryWeek, Entertainment }
        private CareerService career;
        private DeskWidgets ui;
        private Canvas overlay, monitor;
        private RectTransform viewport, pageRoot;
        private Text monitorTitle, monitorDetail, monitorClock, balance, footer;
        private Button studioTab, shopTab, journalTab, back;
        private CanvasGroup input;
        private Page page, returnPage;
        private bool seated, suspended, reduced, largeContrast;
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
        public bool MayStandFromKeyboard => seated && !suspended && page==Page.Studio && !HasSystemPopup && career?.ActiveSession==null;
        public bool StreamPaused => seated && (suspended || (page==Page.Pause || page==Page.RetrySave));

        public void Initialize(CareerService service, Transform screenCenter, Camera worldCamera)
        {
            if(service==null) throw new ArgumentNullException(nameof(service));
            if(screenCenter==null) throw new ArgumentNullException(nameof(screenCenter));
            TearDown();stageUnavailable=false;pendingGain=null;lastQuestion=-1;viewedMat="mat_small_ink";
            career=service; resetDraftView=true; diaryPageIndex=0; weekIndex=0;weekWindow=0; ui=new DeskWidgets();
            ui.HighContrast=largeContrast;
            screenAnchor=screenCenter; roomCamera=worldCamera; viewMode=ComputerViewMode.Physical;
            BuildMonitor(screenCenter,worldCamera);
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
            seated=false;suspended=false;selectedResult=null;
            Show(wasLive?Page.Live:Page.Studio);
            overlay.gameObject.SetActive(false);
            RefreshMonitor();
        }

        public void SetSeated(bool value)
        {
            if(career==null||seated==value)return;
            FlushGain();seated=value;
            if(!value){Capture(false);arenaStage?.Sleep();SetViewMode(ComputerViewMode.Physical);}
            overlay.gameObject.SetActive(value);monitor.gameObject.SetActive(!value);
            if(value) { ApplyCanvasMode();Show(career.ActiveSession!=null?Page.Live:Page.Studio); }
            else { Deselect();RefreshMonitor(); }
        }

        public void SetSuspended(bool value)
        {
            if(value)FlushGain();suspended=value;formatView?.SetSuspended(value);if(value){Capture(false);arenaStage?.Sleep();}else if(seated&&page==Page.Live&&career.ActiveSession?.Draft.FormatId=="contour")RefreshArena();else if(seated&&page==Page.Studio&&arenaStage!=null&&career.Profile.BroadcastDraft.FormatId=="contour")arenaStage.Present(CurrentMap(),true,reduced);
            if(input!=null){input.interactable=!value;input.blocksRaycasts=!value;}
            if(value) Deselect();
        }

        public void SetPresentation(bool reduceMotion, bool highContrast)
        {
            if(reduced==reduceMotion&&largeContrast==highContrast)return;
            reduced=reduceMotion;largeContrast=highContrast;
            if(ui!=null){ui.HighContrast=highContrast;Show(page);}
        }

        public void SetTextScale(float scale)
        {
            float next=Mathf.Clamp(scale,1,1.3f);
            if(Mathf.Approximately(next,typeScale))return;
            typeScale=next;if(ui!=null){ui.TextScale=next;Show(page);}
        }

        // A false return at the studio means the caller may stand up once. The event is only for
        // the clickable stand button; never both emit the event and return false for one key.
        public bool HandleEscape()
        {
            if(!seated||suspended)return false;
            if(DismissApplications())return true;
            if(page==Page.Entertainment){if(entertainment==null||!entertainment.Back())Show(Page.Studio);return true;}
            if(page==Page.Browser){if(browser==null||!browser.Back())Show(Page.Studio);return true;}
            if(browserReturnFrom.HasValue&&page==browserReturnFrom.Value&&browser!=null){browserReturnFrom=null;Show(Page.Browser);return true;}
            if(page==Page.Studio)return false;
            if(page==Page.RetrySave)return true;
            if(page==Page.Finishes){Show(Page.Modules);return true;}
            if(page==Page.Modules){Show(showModsFromLive&&career.ActiveSession!=null?Page.Live:Page.Studio);return true;}
            if(page==Page.Live){if(formatView!=null&&formatView.HandleEscape())return true;Show(Page.Pause);return true;}
            if(page==Page.Pause){Show(Page.Live);return true;}
            if(page==Page.OrderReview){Show(Page.Shop);return true;}
            if(page==Page.MatReview){Show(Page.Mats);return true;}
            if(page==Page.Mats){Show(Page.Shop);return true;}
            if(page==Page.TransferReview){Show(Page.Journal);return true;}
            if(page==Page.Result){Show(returnPage);return true;}
            if(page==Page.ResultDetail){Show(Page.Result);return true;}
            if(page==Page.DiaryWeek){Show(Page.Journal);return true;}
            if(page==Page.Draft){Show(Page.Studio);return true;}
            Show(Page.Studio);return true;
        }

        private void Update()
        {
            if(career==null)return;
            bool live=career.ActiveSession!=null;int newest=NewestId();
            if(wasLive&&!live) OnEnded(newest!=lastResultId);
            wasLive=live;lastResultId=newest;
            if(live && seated && !suspended && career.ActiveSession.IsComplete && page!=Page.RetrySave)Show(Page.RetrySave);
            if(!seated){if(Time.unscaledTime>=refreshAt){RefreshMonitor();refreshAt=Time.unscaledTime+.5f;}return;}
            if(previousWidth!=Screen.width||previousHeight!=Screen.height)Fit();
            if(suspended)return;
            if(!captured&&Input.GetKeyDown(KeyCode.Tab))ui.Cycle(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift));
            if(Input.GetKeyDown(KeyCode.PageUp))scrollPage?.Invoke(-1);
            if(Input.GetKeyDown(KeyCode.PageDown))scrollPage?.Invoke(1);
            if(page==Page.Live&&live){
                if(Input.GetKeyDown(KeyCode.F))TryAnswer();
                if(career.ActiveSession.Draft.FormatId=="contour")TickArena();
            }
            if(Time.unscaledTime<refreshAt)return;
            refreshAt=Time.unscaledTime+.1f;
            Refresh();
        }

        private int NewestId()=>career.Profile.History.Count>0?career.Profile.History[0].Id:-1;
        private static readonly ProfilerMarker DesktopRefreshMarker=new ProfilerMarker("StreamerLife.PC.Refresh");
        private void Refresh()
        {
            using var scope=DesktopRefreshMarker.Auto();
            DeskWidgets.Set(balance,StreamRules.Rubles(career.Profile.Balance));
            if(Time.unscaledTime>=footerUntil)DeskWidgets.Set(footer,timingFeedback?.Invoke()??footerDefault);
            updatePage?.Invoke();
            RefreshMonitor();
        }
        private void Fit()
        {
            previousWidth=Screen.width;previousHeight=Screen.height;
            float scale=IsDirectMonitor?Mathf.Min(Screen.width/1152f,Screen.height/648f):1f;
            viewport.localScale=Vector3.one*Mathf.Max(.01f,scale);
            arenaStage?.SetSurfaceDemand(captured,IsDirectMonitor);
        }
        private Canvas NewCanvas(Transform parent,string title,RenderMode mode)
        {
            var o=new GameObject(title,typeof(RectTransform),typeof(Canvas));
            o.transform.SetParent(parent,false);
            var c=o.GetComponent<Canvas>();c.renderMode=mode;return c;
        }
        private void BuildMonitor(Transform anchor,Camera cam)
        {
            monitor=NewCanvas(anchor,"Монитор · состояние студии",RenderMode.WorldSpace);
            monitor.worldCamera=cam;
            var r=(RectTransform)monitor.transform;
            r.sizeDelta=new Vector2(1152,648);
            r.localRotation=Quaternion.identity;r.localScale=Vector3.one*(.578f/1152f);
            r.localPosition=new Vector3(0,0,-.0015f);
            ui.Fill(r,"Фон",0,0,1152,648,DeskPalette.Ink);
            ui.Fill(r,"Цвет студии",0,0,6,648,DeskPalette.Iris);
            ui.Label(r,"Платформа",64,58,810,68,"Тихая волна",40,true,DeskPalette.Iris);
            monitorClock=ui.Label(r,"Часы",889,68,205,44,"",30,false,DeskPalette.Soft,TextAnchor.MiddleRight);
            monitorTitle=ui.Label(r,"Состояние",64,177,1024,110,"",64,true);
            monitorDetail=ui.Label(r,"Журнал",68,300,1000,92,"",32,false,DeskPalette.Soft);
            var art=DeskWidgets.Box(r,"КОНТУР • заставка",64,428,1024,151).gameObject.AddComponent<ContourPoster>();
            art.raycastTarget=false;
        }
        private void RefreshMonitor()
        {
            if(monitor==null)return;
            var s=career.ActiveSession;var p=career.Profile;
            DeskWidgets.Set(monitorClock,p.Evening?"Вечер":"18:20");
            DeskWidgets.Set(monitorTitle,s!=null?"В ЭФИРЕ":p.History.Count>0?"Эфир завершён":"Студия готова");
            DeskWidgets.Set(monitorDetail,s!=null?"Зрители: "+s.Viewers+"    /    "+Timecode(s.ElapsedSeconds)
                :p.History.Count==0?"КОНТУР    /    Первый выход в эфир":"Последний эфир: "+Timecode(p.History[0].ElapsedSeconds)+"    /    Пик: "+p.History[0].PeakViewers);
        }
        private void Deselect(){if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(null);}
        private void TearDown()
        {
            CloseAppMenu(false);DropFormatView();entertainment?.Unmount();entertainment=null;browser?.Unmount();browser=null;browserReturnFrom=null;Capture(false);arenaStage?.Dispose();arenaStage=null;round=preview=null;
            if(overlay!=null){overlay.gameObject.SetActive(false);Destroy(overlay.gameObject);}
            if(monitor!=null){monitor.gameObject.SetActive(false);Destroy(monitor.gameObject);}
            overlay=null;monitor=null;pageRoot=null;
        }
        private void OnDestroy()=>TearDown();
        private void Cue(string id)=>ApartmentAudio.Instance?.PlayInterface(id);
        private void Hint(string text,float seconds=3)
        { DeskWidgets.Set(footer,text);footerUntil=Time.unscaledTime+seconds; }
        private void Fail()=>Hint(string.IsNullOrEmpty(career.LastError)?"Действие сейчас недоступно.":career.LastError,5);
        private static string Timecode(double t){int s=(int)Math.Max(0,t);return (s/60).ToString("00")+":"+(s%60).ToString("00");}
    }
}
