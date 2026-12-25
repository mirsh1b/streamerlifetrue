using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private RectTransform appWindow;
        private bool appMinimized,primaryClosed,liveGameOpen;
        private Text systemLive,trayClock,trayNotice,conditionCaption;
        private Button standButton;
        readonly Dictionary<string,Image> taskMarkers=new Dictionary<string,Image>();
        private Vector2 liveWindowPosition=new Vector2(10,-39);
        private void BuildDesktopWallpaper()
        {
            ui.Fill(pageRoot,"Рабочий стол",0,0,1152,648,DeskPalette.Ink).raycastTarget=true;
            var wallpaper=DeskWidgets.Box(pageRoot,"Обои станции",0,0,1152,648).gameObject.AddComponent<DeskWallpaper>();
            wallpaper.raycastTarget=false;
        }
        private string AppTitle(Page p)
        {
            switch(p){
                case Page.Equipment:case Page.EquipmentReview:return "ЛАВКА   /   ТЕХНИКА";
                case Page.Groceries:return "ЛАВКА   /   ДОМ И ПРОДУКТЫ";
                case Page.Practice:return "КОНТУР   /   ТРЕНИРОВКА";
                case Page.Director:return "ВЕЩАТЕЛЬНАЯ   /   РЕЖИССЁРСКАЯ";
                case Page.Live:return "ВОЛНА   /   ПУЛЬТ ЭФИРА";
                case Page.Studio:return "ВОЛНА   /   СТУДИЯ";
                case Page.Browser:return "ТРАКТ   /   БРАУЗЕР";
                case Page.Shop:case Page.OrderReview:case Page.Mats:case Page.MatReview:return "ЛАВКА   /   ОБОРУДОВАНИЕ";
                case Page.Interior:return "КВАРТИРА   /   ИНТЕРЬЕР";
                case Page.Entertainment:return "ЛОКАЛЬНЫЕ РАЗВЛЕЧЕНИЯ";
                case Page.Modules:case Page.Finishes:return "КОНТУР   /   КОЛЛЕКЦИЯ";
                case Page.Pause:return "ВОЛНА   /   ЭФИР НА ПАУЗЕ";
                case Page.RetrySave:return "ВОЛНА   /   ВОССТАНОВЛЕНИЕ ЗАПИСИ";
                default:return "ВОЛНА   /   КАНАЛ";
            }
        }
        private RectTransform BuildAppWindow(Transform parent,string title,float x,float y,float width,float height,bool primary)
        {
            var frame=DeskWidgets.Box(parent,title,x,y,width,height);
            DeskShellSkin.WindowMask(frame);
            var pose=frame.gameObject.AddComponent<DeskWindowPose>();pose.Configure(frame,this);
            if(primary&&page==Page.Live)frame.anchoredPosition=liveWindowPosition;
            var backing=ui.Fill(frame,"Рамка окна",0,0,width,height,DeskPalette.Rim);backing.raycastTarget=true;
            backing.gameObject.AddComponent<DeskWindowControl>().Configure(this);
            ui.Fill(frame,"Подложка окна",1,1,width-2,height-2,DeskPalette.Ink);
            var chrome=ui.Fill(frame,"Перемещение окна",1,1,width-2,30,DeskPalette.Panel);
            chrome.raycastTarget=true;
            var movement=chrome.gameObject.AddComponent<DeskWindowDrag>();
            movement.Configure(frame,primary&&page==Page.Live?(Action<Vector2>)(p=>liveWindowPosition=p):null,this);
            var mark=DeskWidgets.Box(chrome.transform,"Знак приложения",9,6,20,20).gameObject.AddComponent<DeskSymbol>();
            var accent=DeskShellSkin.Accent(title);mark.Kind=DeskShellSkin.Icon(title);mark.Tint=accent;mark.raycastTarget=false;
            ui.Fill(chrome.transform,"Акцент окна",0,0,3,30,accent);
            ui.Label(chrome.transform,"Имя окна",36,0,width-(primary?360:290),30,title,13,true,DeskPalette.White);
            ui.Fill(frame,"Граница заголовка",1,31,width-2,1,DeskPalette.Rim);
            if(primary){
                bool closable=page!=Page.Pause&&page!=Page.RetrySave;
                ChromeButton(frame,"Развернуть окно",width-165,3,49,25,15,pose.Toggle);
                ChromeButton(frame,"Свернуть окно",width-110,3,49,25,14,()=>{
                    if(page==Page.RetrySave||page==Page.Pause)return;
                    Capture(false);appMinimized=true;frame.gameObject.SetActive(false);if(page==Page.Live)arenaStage?.Sleep();
                    Deselect();RefreshWindowGates();Hint("Окно свёрнуто. Нажми его значок на панели задач.");
                },closable);
                ChromeButton(frame,"Закрыть окно",width-55,3,49,25,16,ClosePrimary,closable);
            }
            return frame;
        }
        private void ChromeButton(Transform parent,string id,float x,float y,float width,float h,int icon,Action action,bool enabled=true)
        {
            var button=ui.Button(parent,id,x,y,width,h,"",action);button.interactable=enabled;
            var mark=DeskWidgets.Box(button.transform,"Управление окном",(width-16)*.5f,(h-16)*.5f,16,16).gameObject.AddComponent<DeskSymbol>();
            mark.Kind=icon;mark.raycastTarget=false;
        }
        private void ClosePrimary()
        {
            if(appWindow==null||page==Page.RetrySave||page==Page.Pause)return;
            // Closing a presentation is not a career action. Preserve the broadcast, saved
            // equipment, browser session, etc. Explicitly release hidden render/UI work.
            if(page==Page.Draft&&draftDirty&&!CommitDraft())return;
            FlushGain();Capture(false);DropGearPreview();DropFormatView();
            if(page==Page.Browser)browser?.Unmount();
            if(page==Page.Entertainment)entertainment?.Unmount();
            browserReturnFrom=null;arenaStage?.Sleep();primaryClosed=true;appMinimized=true;
            var frame=appWindow;frame.gameObject.SetActive(false);ui.FocusOrder.RemoveAll(v=>!v||v.transform.IsChildOf(frame));Destroy(frame.gameObject);appWindow=null;body=null;
            updatePage=null;scrollPage=null;timingFeedback=null;preferredFocus=null;Deselect();RefreshWindowGates();
            Hint(career.ActiveSession==null?"Приложение закрыто. Открыть можно из меню.":"Приложение закрыто. Эфир продолжает идти.");
        }
        private void RestorePrimary()
        {
            if(primaryClosed){Show(page==Page.Live&&career.ActiveSession==null?Page.Studio:page);RaisePrimary();return;}
            if(appWindow==null)return;
            appMinimized=false;appWindow.gameObject.SetActive(true);RaisePrimary();
            if(page==Page.Live&&liveGameOpen){if(career.ActiveSession!=null)arenaClock=career.ActiveSession.ElapsedSeconds;RefreshArena();}
            if(preferredFocus!=null&&preferredFocus.IsInteractable()&&EventSystem.current!=null)
                EventSystem.current.SetSelectedGameObject(preferredFocus.gameObject);
        }
        private void Task(string id,string label,float x,float width,int icon,bool current,Action action,bool enabled=true,Color? accent=null)
        {
            var button=ui.Button(pageRoot,id,x,611,width,35,"",action);
            var colors=button.colors;colors.normalColor=current?DeskPalette.Deep:DeskPalette.Base;button.colors=colors;
            // The native 0.1.3-rc.1 frame showed icons but no captions: even a 12px
            // VolnaBold line needs 17px including font ascenders/descenders. Reserve 19
            // actual text pixels, instead of the truncated 16px rectangle.
            var glyph=DeskWidgets.Box(button.transform,"Знак приложения",(width-15)*.5f,0,15,15).gameObject.AddComponent<DeskSymbol>();
            glyph.Kind=icon;glyph.Tint=enabled?accent??DeskPalette.White:DeskPalette.Soft;glyph.raycastTarget=false;
            ui.Label(button.transform,"Имя",2,14,width-4,19,label,12,true,enabled?DeskPalette.White:DeskPalette.Soft,TextAnchor.MiddleCenter);
            var marker=DeskShellSkin.RoundedPanel(ui.Fill(button.transform,"Метка окна",width*.5f-10,33,20,2,accent??DeskPalette.White));marker.gameObject.SetActive(current);taskMarkers[id]=marker;
            button.interactable=enabled;
        }
        bool ShopWindow(Page p)=>p==Page.Shop||p==Page.OrderReview||p==Page.Mats||p==Page.MatReview||p==Page.Equipment||p==Page.EquipmentReview||p==Page.Groceries;
        bool JournalWindow(Page p)=>p==Page.Journal||p==Page.DiaryWeek;
        private void BuildTaskbar(Page next)
        {
            taskMarkers.Clear();bool live=career.ActiveSession!=null;
            bool canSwitch=next!=Page.Pause&&next!=Page.RetrySave;
            ui.Fill(pageRoot,"Панель задач",0,610,1152,38,DeskPalette.Hex(0x15171b));
            ui.Fill(pageRoot,"Граница панели задач",0,609,1152,1,DeskPalette.Rim);
            bool studio=next==Page.Studio||next==Page.Live||next==Page.Draft||next==Page.Career;
            const float dockWidth=67,dockGap=4,dockStart=187;
            float X(int i)=>dockStart+i*(dockWidth+dockGap);
            Task("Приложения","Пуск",X(0),dockWidth,12,false,OpenApplications,canSwitch);
            Task("Студия","Пульт",X(1),dockWidth,0,studio,()=>{
                if(next==Page.Live||next==Page.Studio||appMinimized&&studio)RestorePrimary();else {Show(live?Page.Live:Page.Studio);RaisePrimary();}
            },canSwitch||next==Page.Pause);
            Task("Режиссёрская","Студия",X(2),dockWidth,11,next==Page.Director,()=>{if(next==Page.Director)RestorePrimary();else {Show(Page.Director);RaisePrimary();}},canSwitch,DeskPalette.Hex(0xc7d4da));
            Task("Окно игры","Контур",X(3),dockWidth,9,liveGameOpen&&live||next==Page.Practice,()=>{
                if(live){if(page==Page.Live&&liveGameOpen)RestorePrimary();else{OpenLiveGame();RaisePrimary();}}else if(InPractice)RestorePrimary();else {OpenOfflinePractice();RaisePrimary();}
            },canSwitch,DeskPalette.Hex(0xa8cc9d));
            Task("Платформа Волна","Волна",X(4),dockWidth,7,portalWanted,OpenPortal,canSwitch,DeskPalette.Hex(0xc8b3e8));
            Task("Связь с авторами","Связь",X(5),dockWidth,8,messengerWanted,()=>OpenMessenger(),canSwitch,DeskPalette.Hex(0xa6b9ee));
            Task("Окно чата","Чат",X(6),dockWidth,8,live&&chatWanted,ToggleChatWindow,live&&canSwitch);
            Task("Браузер","Тракт",X(7),dockWidth,10,next==Page.Browser,()=>{
                if(next==Page.Browser)RestorePrimary();else {OpenBrowser();RaisePrimary();}
            },canSwitch&&DeskBrowserBridge.Create!=null,DeskPalette.Hex(0x9fbdce));
            Task("Лавка","Лавка",X(8),dockWidth,1,ShopWindow(next),()=>{if(ShopWindow(next))RestorePrimary();else{Show(Page.Shop);RaisePrimary();}},!live&&canSwitch,DeskPalette.Hex(0xd8c3a0));
            Task("Журнал","Дневник",X(9),dockWidth,2,JournalWindow(next),()=>{if(JournalWindow(next))RestorePrimary();else{Show(Page.Journal);RaisePrimary();}},canSwitch);
            Task("Интерьер","Дом",X(10),dockWidth,3,next==Page.Interior,()=>{if(next==Page.Interior)RestorePrimary();else{OpenInterior();RaisePrimary();}},!live&&canSwitch,DeskPalette.Hex(0xc4b0a6));
            ui.Label(pageRoot,"Станция",10,615,157,27,"ТИХАЯ ВОЛНА",12,true,DeskPalette.Soft);
            ui.Fill(pageRoot,"Разделитель трея",975,614,1,27,DeskPalette.Rim);
            trayClock=ui.Label(pageRoot,"Часы станции",985,612,73,34,"",15,true,DeskPalette.White,TextAnchor.MiddleCenter);
            var bell=ui.Button(pageRoot,"Уведомления станции",1068,613,72,32,"",OpenNotifications);
            var mark=DeskWidgets.Box(bell.transform,"Колокол",8,6,20,20).gameObject.AddComponent<DeskSymbol>();mark.Kind=13;mark.raycastTarget=false;
            trayNotice=ui.Label(bell.transform,"Новые события",34,0,32,32,"",13,true,DeskPalette.White,TextAnchor.MiddleCenter);
            bell.interactable=canSwitch;
        }
        private void OpenLiveGame()
        {
            if(career.ActiveSession==null)return;
            if(career.ActiveSession.IsFreeBroadcast){
                if(!career.SetFreeStreamGame(true)){Fail();return;}
            }else if(!career.ActiveSession.UsesFps){
                Show(Page.Live);Hint("Сейчас в эфире другой источник. Его действия доступны в пульте.");return;
            }
            liveGameOpen=true;arenaClock=career.ActiveSession.ElapsedSeconds;
            Show(Page.Live);Cue("click");
        }
        private void RefreshSystemBar()
        {
            var s=career.ActiveSession;
            int minute=(int)(career.WorldMinutes%1440);string clock=(minute/60).ToString("00")+":"+(minute%60).ToString("00");
            DeskWidgets.Set(trayClock,clock);DeskWidgets.Set(systemLive,s==null?"СТАНЦИЯ":s.HostAtDesk?"ЭФИР "+Timecode(s.ElapsedSeconds):"ЭФИР ИДЁТ");
            if(standButton!=null)standButton.interactable=MayStandFromKeyboard;
            int notifications=NotificationCount();DeskWidgets.Set(trayNotice,notifications==0?"":notifications.ToString());
            Mark("Платформа Волна",portalWanted);Mark("Связь с авторами",messengerWanted);Mark("Окно чата",s!=null&&chatWanted);
            bool open=!primaryClosed;
            Mark("Студия",open&&(page==Page.Studio||page==Page.Live||page==Page.Draft||page==Page.Career));
            Mark("Режиссёрская",open&&page==Page.Director);
            Mark("Окно игры",liveGameOpen&&s!=null||open&&page==Page.Practice);
            Mark("Браузер",open&&page==Page.Browser);
            Mark("Лавка",open&&(page==Page.Shop||page==Page.OrderReview||page==Page.Mats||page==Page.MatReview||page==Page.Equipment||page==Page.EquipmentReview||page==Page.Groceries));
            Mark("Журнал",open&&(page==Page.Journal||page==Page.DiaryWeek));Mark("Интерьер",open&&page==Page.Interior);
            void Mark(string key,bool on){if(taskMarkers.TryGetValue(key,out var marker)&&marker!=null)marker.gameObject.SetActive(on);}
            bool strained=!string.IsNullOrEmpty(career.HostConditionNotice);
            DeskWidgets.Set(conditionCaption,strained?"Самочувствие !":"Самочувствие");
            if(conditionCaption!=null)conditionCaption.color=strained?DeskPalette.Peach:DeskPalette.White;
            if(systemLive!=null)systemLive.color=s==null?DeskPalette.Soft:DeskPalette.Salmon;
        }
    }

    internal sealed class DeskWindowDrag : MonoBehaviour,IPointerDownHandler,IPointerClickHandler,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        private RectTransform window;
        private ComputerDesktop owner;
        private DeskWindowPose pose;
        private Vector2 press,origin;
        private Action<Vector2> moved;
        internal void Configure(RectTransform actual,Action<Vector2> changed,ComputerDesktop desktop)
        {window=actual;moved=changed;owner=desktop;pose=actual.GetComponent<DeskWindowPose>()??actual.gameObject.AddComponent<DeskWindowPose>();pose.Configure(actual,desktop);}
        private RectTransform Parent=>window!=null?window.parent as RectTransform:null;
        private bool Point(PointerEventData e,out Vector2 p)
        {p=default;return Parent!=null&&RectTransformUtility.ScreenPointToLocalPointInRectangle(Parent,e.position,e.pressEventCamera,out p);}
        public void OnPointerDown(PointerEventData e)
        {if(e.button==PointerEventData.InputButton.Left&&Point(e,out press)){origin=window.anchoredPosition;owner?.RaiseOwningWindow(window);}}
        public void OnPointerClick(PointerEventData e){if(e.button==PointerEventData.InputButton.Left&&e.clickCount==2)pose?.Toggle();}
        public void OnBeginDrag(PointerEventData e){if(e.button==PointerEventData.InputButton.Left&&Point(e,out var at)&&pose!=null&&pose.Maximized){pose.StartDrag(at);press=at;origin=window.anchoredPosition;}}
        public void OnDrag(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left||window==null||!Point(e,out var now))return;
            Vector2 value=origin+now-press;
            if(pose!=null)value=pose.Clamp(value);
            window.anchoredPosition=value;moved?.Invoke(value);owner?.RefreshWindowGates();
        }
        public void OnEndDrag(PointerEventData e){if(e.button==PointerEventData.InputButton.Left&&Point(e,out var at)&&Parent!=null){pose?.Snap(at,Parent.rect);if(pose!=null&&!pose.Maximized)moved?.Invoke(window.anchoredPosition);}}
    }
}
