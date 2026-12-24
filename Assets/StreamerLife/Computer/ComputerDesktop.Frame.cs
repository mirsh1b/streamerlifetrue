using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private RectTransform body;
        private void Show(Page next)
        {
            if(page==Page.Draft&&next!=Page.Draft&&!resetDraftView&&draftDirty&&!CommitDraft())return;
            DropGearPreview();DropFormatView();
            CloseAppMenu(false);
            if(page==Page.Browser)browser?.Unmount();
            if(page==Page.Entertainment)entertainment?.Unmount();
            if(next!=Page.Live&&next!=Page.Practice){Capture(false);arenaStage?.Sleep();}
            FlushGain();page=next;updatePage=null;scrollPage=null;preferredFocus=null;timingFeedback=null;footerUntil=0;fullView=null;fullSight=smallSight=null;ui.TextScale=typeScale;
            Deselect();RememberFloatingStack();
            if(chatWindow!=null)chatWindow.SetParent(viewport,false);DetachPortal();if(messenger!=null)messenger.SetParent(viewport,false);
            if(pageRoot!=null){pageRoot.gameObject.SetActive(false);Destroy(pageRoot.gameObject);}
            ui.FocusOrder.Clear();
            pageRoot=DeskWidgets.Box(viewport,"Тихая волна · "+next,0,0,1152,648);
            BuildDesktopWallpaper();
            BuildDesktopBar(next);
            BuildTaskbar(next);
            bool livePanel=next==Page.Live;
            appMinimized=false;
            appWindow=BuildAppWindow(pageRoot,AppTitle(next),10,39,livePanel?708:1132,546,true);
            body=DeskWidgets.Box(appWindow,"Содержание",10,33,livePanel?688:1112,505);
            string backText=browserReturnFrom.HasValue&&browserReturnFrom.Value==next?"В браузер":next==Page.Studio?"Встать · E":next==Page.Live?"Пауза · Esc":next==Page.Pause?"Вернуться":"Назад";
            float appWidth=livePanel?708:1132;
            back=ui.Button(appWindow,"Назад",appWidth-242,3,179,25,backText,()=>{Cue("click");if(!HandleEscape())StandRequested?.Invoke();});
            if(next==Page.RetrySave)back.gameObject.SetActive(false);
            ui.Fill(pageRoot,"Строка состояния",0,585,1152,25,DeskPalette.Base);
            footer=ui.Label(pageRoot,"Подсказка",14,585,1124,25,"",13,false,DeskPalette.Soft);
            footerDefault="Tab: выбрать   •   Enter: нажать   •   Esc: назад   •   F2: вид монитора";
            switch(next) {
                case Page.Studio:BuildStudio();break;
                case Page.Director:BuildDirector();break;
                case Page.Practice:BuildPractice();break;
                case Page.Groceries:BuildGroceries();break;
                case Page.Equipment:BuildEquipmentShop(false);break;
                case Page.EquipmentReview:BuildEquipmentShop(true);break;
                case Page.Live:BuildLive();break;
                case Page.Pause:BuildPause();break;
                case Page.Shop:BuildShop(false);break;
                case Page.OrderReview:BuildShop(true);break;
                case Page.Mats:BuildDeskMatShop(false);break;
                case Page.MatReview:BuildDeskMatShop(true);break;
                case Page.Journal:BuildJournal(false);break;
                case Page.TransferReview:BuildJournal(true);break;
                case Page.Result:BuildResult();break;
                case Page.Modules:BuildModules();break;
                case Page.Finishes:BuildFinishes();break;
                case Page.Career:BuildCareer();break;
                case Page.RetrySave:BuildRetrySave();break;
                case Page.Interior:BuildInterior();break;
                case Page.Browser:BuildBrowser();break;
                case Page.Draft:BuildDraft();break;
                case Page.ResultDetail:BuildRecapDetail();break;
                case Page.DiaryWeek:BuildDiaryWeek();break;
                case Page.FormatReview:BuildFormatReview();break;
                case Page.Entertainment:BuildEntertainment();break;
            }
            SyncChatWindow();SyncPortal();SyncMessenger();RestoreFloatingStack();Refresh();
            if(seated&&!suspended&&preferredFocus!=null&&preferredFocus.IsInteractable()&&UnityEngine.EventSystems.EventSystem.current!=null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(preferredFocus.gameObject);
        }

        private void BuildDesktopBar(Page next)
        {
            ui.Fill(pageRoot,"Системная панель",0,0,1152,31,DeskPalette.Base);
            ui.Fill(pageRoot,"Граница системы",0,30,1152,1,DeskPalette.Rim);
            Transform station=pageRoot;
            bool available=career.ActiveSession==null;
            if(available){
                var appsButton=ui.Button(pageRoot,"Приложения",11,2,316,26,"",OpenApplications);
                var appTone=appsButton.colors;appTone.normalColor=DeskPalette.Base;appsButton.colors=appTone;station=appsButton.transform;
            }
            var mark=DeskWidgets.Box(station,"Знак станции",available?7:19,available?2:5,21,21).gameObject.AddComponent<DeskSymbol>();
            mark.Kind=5;mark.raycastTarget=false;
            ui.Label(station,"Рабочая станция",available?36:48,available?0:1,275,available?26:29,available?"ТИХАЯ ВОЛНА   /   ПРИЛОЖЕНИЯ":"ТИХАЯ ВОЛНА   /   РАБОЧАЯ СТАНЦИЯ",12,true,DeskPalette.White);
            ui.Fill(pageRoot,"Разрыв строки",339,8,1,13,DeskPalette.Rim);
            ui.Button(pageRoot,"Платформа Волна",346,2,88,26,"Волна",OpenPortal);
            ui.Button(pageRoot,"Связь с авторами",437,2,89,26,"Связь",()=>OpenMessenger());
            systemLive=ui.Label(pageRoot,"Время станции",530,0,192,30,"",13,true,DeskPalette.Soft,TextAnchor.MiddleRight);
            balance=ui.Label(pageRoot,"Кошелёк",731,0,165,30,"",17,true,DeskPalette.White,TextAnchor.MiddleRight);
            var toggle=ui.Button(pageRoot,"Вид монитора",915,3,220,24,"",ToggleMonitor);
            var tone=toggle.colors;tone.normalColor=DeskPalette.Panel;toggle.colors=tone;
            var full=DeskWidgets.Box(toggle.transform,"Вид",9,3,18,18).gameObject.AddComponent<DeskSymbol>();
            full.Kind=6;full.raycastTarget=false;
            modeCaption=ui.Label(toggle.transform,"Проекция",32,0,176,24,"",14,true,DeskPalette.White,TextAnchor.MiddleCenter);
            UpdateViewCaption();
        }
        private void Section(Transform p, string tag,float x,float y,float width)
        {ui.Label(p,tag,x,y,width,29,tag,14,true,DeskPalette.Iris);}
        private void Title(Transform p,string text,float x,float y,float width)
        {ui.Label(p,"Заголовок",x,y,width,60,text,31,true);}
        private void OnEnded(bool hasResult)
        {
            wasLive=false;liveGameOpen=false;DropChatWindow();ResetArena();
            if(seated)Cue("end");
            if(hasResult){
                selectedResult=career.Profile.History[0];
                returnPage=Page.Studio;eventPageIndex=0;
                Show(Page.Result);
            } else {Show(Page.Studio);Hint("Эфир завершён без записи результата.",5);}
        }
    }
}
