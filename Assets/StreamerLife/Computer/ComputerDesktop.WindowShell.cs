using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private RectTransform appWindow;
        private bool appMinimized,liveGameOpen;
        private Text systemLive;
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
            if(primary&&page==Page.Live)frame.anchoredPosition=liveWindowPosition;
            var backing=ui.Fill(frame,"Рамка окна",0,0,width,height,DeskPalette.Rim);backing.raycastTarget=true;
            backing.gameObject.AddComponent<DeskWindowControl>().Configure(this);
            ui.Fill(frame,"Подложка окна",1,1,width-2,height-2,DeskPalette.Ink);
            var chrome=ui.Fill(frame,"Перемещение окна",1,1,width-2,30,DeskPalette.Panel);
            chrome.raycastTarget=true;
            var movement=chrome.gameObject.AddComponent<DeskWindowDrag>();
            movement.Configure(frame,primary&&page==Page.Live?(Action<Vector2>)(p=>liveWindowPosition=p):null,this);
            var mark=DeskWidgets.Box(chrome.transform,"Знак приложения",9,6,20,20).gameObject.AddComponent<DeskSymbol>();
            mark.Kind=0;mark.raycastTarget=false;
            ui.Label(chrome.transform,"Имя окна",36,0,width-290,30,title,13,true,DeskPalette.White);
            ui.Fill(frame,"Граница заголовка",1,31,width-2,1,DeskPalette.Rim);
            if(primary){
                ui.Button(frame,"Свернуть окно",width-58,3,49,25,"−",()=>{
                    if(page==Page.RetrySave)return;
                    Capture(false);appMinimized=true;frame.gameObject.SetActive(false);if(page==Page.Live)arenaStage?.Sleep();
                    Deselect();RefreshWindowGates();Hint("Окно свёрнуто. Нажми его значок на панели задач.");
                });
            }
            return frame;
        }
        private void RestorePrimary()
        {
            if(appWindow==null)return;
            appMinimized=false;appWindow.gameObject.SetActive(true);RaisePrimary();
            if(page==Page.Live&&liveGameOpen){if(career.ActiveSession!=null)arenaClock=career.ActiveSession.ElapsedSeconds;RefreshArena();}
            if(preferredFocus!=null&&preferredFocus.IsInteractable()&&EventSystem.current!=null)
                EventSystem.current.SetSelectedGameObject(preferredFocus.gameObject);
        }
        private void Task(string id,string label,float x,float width,int icon,bool current,Action action,bool enabled=true)
        {
            var button=ui.Button(pageRoot,id,x,611,width,34,"",action);
            var colors=button.colors;colors.normalColor=current?DeskPalette.Deep:DeskPalette.Base;button.colors=colors;
            var glyph=DeskWidgets.Box(button.transform,"Знак приложения",7,7,20,20).gameObject.AddComponent<DeskSymbol>();
            glyph.Kind=icon;glyph.raycastTarget=false;
            ui.Label(button.transform,"Имя",32,0,width-36,34,label,14,true,DeskPalette.White);
            if(current)ui.Fill(button.transform,"Метка окна",5,31,width-10,2,DeskPalette.White);
            button.interactable=enabled;
        }
        private void BuildTaskbar(Page next)
        {
            bool live=career.ActiveSession!=null;
            bool canSwitch=next!=Page.Pause&&next!=Page.RetrySave;
            ui.Fill(pageRoot,"Панель задач",0,610,1152,38,DeskPalette.Base);
            ui.Fill(pageRoot,"Граница панели задач",0,609,1152,1,DeskPalette.Rim);
            bool studio=next==Page.Studio||next==Page.Live||next==Page.Draft||next==Page.Career;
            Task("Студия","Пульт",7,130,0,studio,()=>{
                if(next==Page.Live||next==Page.Studio)RestorePrimary();else {Show(live?Page.Live:Page.Studio);RaisePrimary();}
            },canSwitch||next==Page.Pause);
            Task("Окно игры","Контур",142,130,0,liveGameOpen&&live,()=>{
                if(live){OpenLiveGame();RaisePrimary();}else if(InPractice)RestorePrimary();else {OpenOfflinePractice();RaisePrimary();}
            },canSwitch);
            Task("Окно чата","Чат",277,112,4,live&&chatWanted,ToggleChatWindow,live&&canSwitch);
            Task("Браузер","Тракт",394,130,4,next==Page.Browser,()=>{
                if(next==Page.Browser)RestorePrimary();else {OpenBrowser();RaisePrimary();}
            },canSwitch&&DeskBrowserBridge.Create!=null);
            Task("Лавка","Лавка",529,124,1,next==Page.Shop||next==Page.OrderReview||next==Page.Mats||next==Page.MatReview,()=>{Show(Page.Shop);RaisePrimary();},!live&&canSwitch);
            Task("Журнал","Дневник",658,151,2,next==Page.Journal||next==Page.DiaryWeek,()=>{Show(Page.Journal);RaisePrimary();},canSwitch);
            Task("Интерьер","Интерьер",814,147,3,next==Page.Interior,()=>{OpenInterior();RaisePrimary();},!live&&canSwitch);
            Task("Режиссёрская","Режиссёрская",966,179,5,next==Page.Director,()=>{if(next==Page.Director)RestorePrimary();else {Show(Page.Director);RaisePrimary();}},canSwitch);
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
            int minute=(int)(career.WorldMinutes%1440);DeskWidgets.Set(systemLive,s==null?(minute/60).ToString("00")+":"+(minute%60).ToString("00"):"ЭФИР   "+Timecode(s.ElapsedSeconds));
            if(systemLive!=null)systemLive.color=s==null?DeskPalette.Soft:DeskPalette.Salmon;
        }
    }

    internal sealed class DeskWindowDrag : MonoBehaviour,IPointerDownHandler,IBeginDragHandler,IDragHandler
    {
        private RectTransform window;
        private ComputerDesktop owner;
        private Vector2 press,origin;
        private Action<Vector2> moved;
        internal void Configure(RectTransform actual,Action<Vector2> changed,ComputerDesktop desktop)
        {window=actual;moved=changed;owner=desktop;}
        private RectTransform Parent=>window!=null?window.parent as RectTransform:null;
        private bool Point(PointerEventData e,out Vector2 p)
        {p=default;return Parent!=null&&RectTransformUtility.ScreenPointToLocalPointInRectangle(Parent,e.position,e.pressEventCamera,out p);}
        public void OnPointerDown(PointerEventData e)
        {if(e.button==PointerEventData.InputButton.Left&&Point(e,out press)){origin=window.anchoredPosition;owner?.RaiseOwningWindow(window);}}
        public void OnBeginDrag(PointerEventData e){}
        public void OnDrag(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left||window==null||!Point(e,out var now))return;
            Vector2 value=origin+now-press;
            value.x=Mathf.Clamp(value.x,0,Mathf.Max(0,1152-window.rect.width));
            value.y=-Mathf.Clamp(-value.y,31,Mathf.Max(31,585-window.rect.height));
            window.anchoredPosition=value;moved?.Invoke(value);owner?.RefreshWindowGates();
        }
    }
}
