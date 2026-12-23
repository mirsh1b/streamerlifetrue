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
            DropFormatView();
            CloseAppMenu(false);
            if(page==Page.Browser)browser?.Unmount();
            if(page==Page.Entertainment)entertainment?.Unmount();
            if(next!=Page.Live){Capture(false);arenaStage?.Sleep();}
            FlushGain();page=next;updatePage=null;scrollPage=null;preferredFocus=null;timingFeedback=null;footerUntil=0;fullView=null;fullSight=smallSight=null;ui.TextScale=typeScale;
            Deselect();
            if(pageRoot!=null){pageRoot.gameObject.SetActive(false);Destroy(pageRoot.gameObject);}
            ui.FocusOrder.Clear();
            pageRoot=DeskWidgets.Box(viewport,"Тихая волна · "+next,0,0,1152,648);
            ui.Fill(pageRoot,"Фон",0,0,1152,648,DeskPalette.Ink).raycastTarget=true;
            ui.Fill(pageRoot,"Разделитель",0,73,1152,1,DeskPalette.Rim);
            ui.Fill(pageRoot,"Нижняя линия",0,598,1152,1,DeskPalette.Rim);
            BuildDesktopBar(next);
            bool live=next==Page.Live||next==Page.Pause||next==Page.RetrySave||((next==Page.Modules||next==Page.Finishes)&&career.ActiveSession!=null);
            if(!live) {
                studioTab=Nav("Студия",15,129,Page.Studio,next==Page.Studio||next==Page.Career||next==Page.Draft);
                shopTab=Nav("Лавка",149,119,Page.Shop,next==Page.Shop||next==Page.OrderReview||next==Page.Mats||next==Page.MatReview);
                journalTab=Nav("Журнал",273,133,Page.Journal,next==Page.Journal||next==Page.TransferReview||next==Page.DiaryWeek||((next==Page.Result||next==Page.ResultDetail||next==Page.FormatReview)&&(returnPage==Page.Journal||returnPage==Page.DiaryWeek)));
                Nav("Интерьер",411,148,Page.Interior,next==Page.Interior);
                if(DeskBrowserBridge.Create!=null)Nav("Браузер",564,139,Page.Browser,next==Page.Browser);
            } else {
                ui.Fill(pageRoot,"Эфирная метка",26,45,9,13,DeskPalette.Salmon);
                ui.Label(pageRoot,"Индикатор эфира",49,35,635,35,next==Page.Pause?"ЭФИР НА ПАУЗЕ":"В ЭФИРЕ   /   ПУЛЬТ ВЫПУСКА",17,true,DeskPalette.Salmon);
            }
            balance=ui.Label(pageRoot,"Кошелёк",720,35,162,36,"",20,true,DeskPalette.White,TextAnchor.MiddleRight);
            string backText=browserReturnFrom.HasValue&&browserReturnFrom.Value==next?"В браузер":next==Page.Studio?"Встать  ·  E":next==Page.Live?"Пауза  ·  Esc":next==Page.Pause?"Вернуться":"Назад";
            back=ui.Button(pageRoot,"Назад",915,37,220,32,backText,()=>{Cue("click");if(!HandleEscape())StandRequested?.Invoke();});
            if(next==Page.RetrySave){back.gameObject.SetActive(false);}
            body=DeskWidgets.Box(pageRoot,"Содержание",20,84,1112,505);
            footer=ui.Label(pageRoot,"Подсказка",23,601,1108,43,"",15,false,DeskPalette.Soft);
            footerDefault="Tab: выбрать   •   Enter: нажать   •   Esc: назад   •   F2: вид монитора";
            switch(next) {
                case Page.Studio:BuildStudio();break;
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
            Refresh();
            if(seated&&!suspended&&preferredFocus!=null&&preferredFocus.IsInteractable()&&UnityEngine.EventSystems.EventSystem.current!=null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(preferredFocus.gameObject);
        }

        private Button Nav(string text,float x,float width,Page to,bool current)
        {
            Transform parent=pageRoot;
            Button tab=null;
            if(current) {
                var cell=ui.Fill(parent,text+" · текущий раздел",x,34,width,37,DeskPalette.Panel);
                parent=cell.transform;
                ui.Fill(parent,"Активное приложение",0,35,width,2,DeskPalette.White);
            }else{
                tab=ui.Button(parent,text,x,34,width,37,"",()=>{
                    browserReturnFrom=null;Cue("click");
                    if(to==Page.Interior)OpenInterior();else if(to==Page.Browser)OpenBrowser();else Show(to);
                });
                parent=tab.transform;
                var c=tab.colors;c.normalColor=DeskPalette.Base;tab.colors=c;
            }
            var glyph=DeskWidgets.Box(parent,text+" · знак",9,7,23,23).gameObject.AddComponent<DeskSymbol>();
            glyph.Kind=to==Page.Studio?0:to==Page.Shop?1:to==Page.Journal?2:to==Page.Interior?3:4;glyph.raycastTarget=false;
            ui.Label(parent,text+" · подпись",39,0,width-43,36,text,16,true,DeskPalette.White);
            return tab;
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
            ui.Label(pageRoot,"Раздел системы",351,0,281,30,"СТОЛ 01    /    ЛОКАЛЬНЫЙ ПРОФИЛЬ",12,false,DeskPalette.Soft);
            string state=career.ActiveSession!=null?"В эфире":career.Profile.Evening?"Вечер":"18:20";
            ui.Label(pageRoot,"Время станции",638,0,242,30,state,13,false,DeskPalette.Soft,TextAnchor.MiddleRight);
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
            wasLive=false;ResetArena();
            if(!seated)return;
            Cue("end");
            if(hasResult){
                selectedResult=career.Profile.History[0];
                returnPage=Page.Studio;eventPageIndex=0;
                Show(Page.Result);
            } else {Show(Page.Studio);Hint("Эфир завершён без записи результата.",5);}
        }
    }
}
