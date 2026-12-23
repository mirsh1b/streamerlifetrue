using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private RectTransform body;
        private void Show(Page next)
        {
            if(page==Page.Browser)browser?.Unmount();
            if(next!=Page.Live){Capture(false);arenaStage?.Sleep();}
            FlushGain();page=next;updatePage=null;scrollPage=null;preferredFocus=null;timingFeedback=null;footerUntil=0;fullView=null;fullSight=smallSight=null;ui.TextScale=typeScale;
            Deselect();
            if(pageRoot!=null){pageRoot.gameObject.SetActive(false);Destroy(pageRoot.gameObject);}
            ui.FocusOrder.Clear();
            pageRoot=DeskWidgets.Box(viewport,"Тихая волна · "+next,0,0,1152,648);
            ui.Fill(pageRoot,"Фон",0,0,1152,648,DeskPalette.Ink).raycastTarget=true;
            ui.Fill(pageRoot,"Разделитель",0,73,1152,1,DeskPalette.Rim);
            ui.Fill(pageRoot,"Нижняя линия",0,598,1152,1,DeskPalette.Rim);
            WaveLogo(pageRoot,21,24);
            ui.Label(pageRoot,"Бренд",73,9,175,54,"Тихая волна",22,true);
            bool live=next==Page.Live||next==Page.Pause||next==Page.RetrySave||((next==Page.Modules||next==Page.Finishes)&&career.ActiveSession!=null);
            if(!live) {
                studioTab=Nav("Студия",245,110,Page.Studio,next==Page.Studio||next==Page.Career);
                shopTab=Nav("Лавка",361,95,Page.Shop,next==Page.Shop||next==Page.OrderReview);
                journalTab=Nav("Журнал",462,110,Page.Journal,next==Page.Journal||next==Page.TransferReview);
                Nav("Интерьер",577,119,Page.Interior,next==Page.Interior);
            } else {
                ui.Fill(pageRoot,"Эфирная метка",256,27,10,19,DeskPalette.Salmon);
                ui.Label(pageRoot,"Индикатор эфира",280,14,310,48,next==Page.Pause?"ЭФИР НА ПАУЗЕ":"В ЭФИРЕ",19,true,DeskPalette.Salmon);
            }
            balance=ui.Label(pageRoot,"Кошелёк",706,11,169,50,"",21,true,DeskPalette.White,TextAnchor.MiddleRight);
            string backText=browserReturnFrom.HasValue&&browserReturnFrom.Value==next?"В браузер":next==Page.Studio?"Встать  ·  E":next==Page.Live?"Пауза  ·  Esc":next==Page.Pause?"Вернуться":"Назад";
            back=ui.Button(pageRoot,"Назад",893,16,236,42,backText,()=>{Cue("click");if(!HandleEscape())StandRequested?.Invoke();});
            if(next==Page.RetrySave){back.gameObject.SetActive(false);}
            body=DeskWidgets.Box(pageRoot,"Содержание",20,84,1112,505);
            footer=ui.Label(pageRoot,"Подсказка",23,601,1108,43,"",15,false,DeskPalette.Soft);
            footerDefault="Tab: выбрать   •   Enter: нажать   •   Esc: назад";
            switch(next) {
                case Page.Studio:BuildStudio();break;
                case Page.Live:BuildLive();break;
                case Page.Pause:BuildPause();break;
                case Page.Shop:BuildShop(false);break;
                case Page.OrderReview:BuildShop(true);break;
                case Page.Journal:BuildJournal(false);break;
                case Page.TransferReview:BuildJournal(true);break;
                case Page.Result:BuildResult();break;
                case Page.Modules:BuildModules();break;
                case Page.Finishes:BuildFinishes();break;
                case Page.Career:BuildCareer();break;
                case Page.RetrySave:BuildRetrySave();break;
                case Page.Interior:BuildInterior();break;
                case Page.Browser:BuildBrowser();break;
            }
            Refresh();
            if(seated&&!suspended&&preferredFocus!=null&&preferredFocus.IsInteractable()&&UnityEngine.EventSystems.EventSystem.current!=null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(preferredFocus.gameObject);
        }

        private Button Nav(string text,float x,float width,Page to,bool current)
        {
            if(current) {
                ui.Label(pageRoot,text+" · текущий раздел",x,18,width,37,text,17,true,DeskPalette.White,TextAnchor.MiddleCenter);
                ui.Fill(pageRoot,text+" · выбран",x,65,width,3,DeskPalette.Iris);
                return null;
            }
            return ui.Button(pageRoot,text,x,18,width,37,text,()=>{browserReturnFrom=null;Cue("click");if(to==Page.Interior)OpenInterior();else Show(to);});
        }
        private void WaveLogo(Transform p,float x,float y)
        {
            int[] heights={10,24,33,19,10};
            for(int i=0;i<heights.Length;i++)
                ui.Fill(p,"Волна "+i,x+i*8,y+(32-heights[i])/2f,5,heights[i],DeskPalette.Iris);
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
                returnPage=Page.Studio;
                Show(Page.Result);
            } else {Show(Page.Studio);Hint("Эфир завершён без записи результата.",5);}
        }
    }
}
