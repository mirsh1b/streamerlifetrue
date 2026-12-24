using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private RectTransform apps;
        private Selectable[] priorControls;
        private GameObject priorSelected;
        private CanvasGroup behindApps;
        public bool HasSystemPopup=>apps!=null && apps.gameObject.activeSelf;

        RectTransform BeginShellPopup(string title,float x,float y,float width,float height)
        {
            if(!seated||suspended||page==Page.RetrySave||page==Page.Pause)return null;
            if(HasSystemPopup){DismissApplications();return null;}
            priorControls=ui.FocusOrder.ToArray();
            priorSelected=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
            ui.FocusOrder.Clear();Deselect();
            behindApps=pageRoot.GetComponent<CanvasGroup>()??pageRoot.gameObject.AddComponent<CanvasGroup>();
            behindApps.interactable=false;behindApps.blocksRaycasts=false;
            apps=DeskWidgets.Box(viewport,title,0,0,1152,648);
            var backdrop=ui.Fill(apps,"Закрыть вне меню",0,0,1152,648,new Color(0,0,0,.62f));
            backdrop.raycastTarget=true;backdrop.gameObject.AddComponent<DeskMenuBackdrop>().Press=()=>DismissApplications();
            DeskShellSkin.RoundedPanel(ui.Fill(apps,"Падающая тень",x+5,y+7,width,height,new Color(0,0,0,.58f)));
            var frame=DeskShellSkin.RoundedPanel(ui.Fill(apps,"Панель меню",x,y,width,height,DeskPalette.Rim));frame.raycastTarget=true;
            var panel=DeskShellSkin.RoundedPanel(ui.Fill(frame.transform,"Поверхность станции",1,1,width-2,height-2,DeskPalette.Hex(0x202329)));panel.raycastTarget=true;
            return panel.rectTransform;
        }
        private void OpenApplications()
        {
            var panel=BeginShellPopup("Меню приложений",220,62,712,529);if(panel==null)return;
            ui.Label(panel,"Система",22,8,420,45,"Приложения",28,true);
            ui.Button(panel,"Закрыть приложения",597,15,94,31,"Закрыть",()=>DismissApplications());
            var searchFrame=DeskShellSkin.RoundedPanel(ui.Fill(panel,"Поиск приложений",22,63,667,45,DeskPalette.Hex(0x14171c)));searchFrame.raycastTarget=true;
            var searchText=ui.Label(searchFrame.transform,"Запрос",18,2,630,41,"",17);searchText.horizontalOverflow=HorizontalWrapMode.Overflow;
            var query=searchFrame.gameObject.AddComponent<InputField>();query.textComponent=searchText;query.targetGraphic=searchFrame;query.lineType=InputField.LineType.SingleLine;query.characterLimit=50;
            query.placeholder=ui.Label(searchFrame.transform,"Поисковая подсказка",18,2,630,41,"Найти приложение…",17,false,DeskPalette.Soft);query.customCaretColor=true;query.caretColor=DeskPalette.White;ui.Add(query);
            var empty=ui.Label(panel,"Нет результатов",22,150,667,100,"Ничего не найдено. Попробуй другое имя.",18,false,DeskPalette.Soft,TextAnchor.MiddleCenter);empty.gameObject.SetActive(false);
            var cards=new List<(Button card,string name,string info)>();
            bool live=career.ActiveSession!=null;
            Card(0,"Студия","Пульт эфира",()=>{Show(live?Page.Live:Page.Studio);RaisePrimary();},true);
            Card(11,"Режиссёрская","Видео и звук",()=>{Show(Page.Director);RaisePrimary();},true);
            Card(7,"Волна","Каналы и эфиры",OpenPortal,true,DeskPalette.Hex(0xc8b3e8));
            Card(8,"Связь","Друзья и встречи",()=>OpenMessenger(),true,DeskPalette.Hex(0xa6b9ee));
            Card(9,"Контур","Локальная игра",()=>{if(live)OpenLiveGame();else OpenOfflinePractice();RaisePrimary();},true,DeskPalette.Hex(0xa8cc9d));
            if(DeskBrowserBridge.Create!=null)Card(10,"Браузер","Локальные сайты",()=>{OpenBrowser();RaisePrimary();},true,DeskPalette.Hex(0x9fbdce));
            Card(1,"Лавка",live?"После эфира":"Техника и еда",()=>{Show(Page.Shop);RaisePrimary();},!live,DeskPalette.Hex(0xd8c3a0));
            Card(2,"Журнал","Статистика и переводы",()=>{Show(Page.Journal);RaisePrimary();},true);
            Card(3,"Интерьер",live?"После эфира":"Отделка комнаты",()=>{OpenInterior();RaisePrimary();},!live);
            if(DeskEntertainmentBridge.Create!=null)Card(5,"Развлечения",live?"После эфира":"Локальные игры",()=>{OpenEntertainment();RaisePrimary();},!live);
            ui.Fill(panel,"Нижняя линия",22,468,667,1,DeskPalette.Rim);
            ui.Label(panel,"Состояние",22,478,667,36,DeliveryNotice(),16,false,DeskPalette.Soft);
            query.onValueChanged.AddListener(Filter);Filter("");
            query.onEndEdit.AddListener(_=>{
                if(!query.wasCanceled&&string.IsNullOrEmpty(UnityEngine.Input.compositionString)&&(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)))
                    foreach(var row in cards)if(row.card.gameObject.activeInHierarchy&&row.card.IsInteractable()){row.card.onClick.Invoke();break;}
            });
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(query.gameObject);
            Cue("click");
            void Card(int icon,string name,string info,Action open,bool available,Color? color=null){
                var card=ui.Button(panel,"Открыть из меню "+name,22,126,216,77,"",()=>{
                    CloseAppMenu(false);browserReturnFrom=null;Cue("click");open();
                });
                var tones=card.colors;tones.normalColor=DeskPalette.Hex(0x2a2e36);card.colors=tones;card.interactable=available;
                var glyph=DeskWidgets.Box(card.transform,"Знак "+name,11,12,28,28).gameObject.AddComponent<DeskSymbol>();glyph.Kind=icon;glyph.Tint=color??DeskPalette.White;glyph.raycastTarget=false;
                ui.Label(card.transform,"Имя",48,4,158,35,name,17,true);
                ui.Label(card.transform,"Назначение",12,43,193,29,info,13,false,DeskPalette.Soft);
                cards.Add((card,name,info));
            }
            void Filter(string predicate){
                string value=(predicate??"").Trim();int shown=0;
                foreach(var row in cards){
                    bool ok=value.Length==0||row.name.IndexOf(value,StringComparison.OrdinalIgnoreCase)>=0||row.info.IndexOf(value,StringComparison.OrdinalIgnoreCase)>=0;
                    row.card.gameObject.SetActive(ok);
                    if(ok){var r=(RectTransform)row.card.transform;r.anchoredPosition=new Vector2(22+shown%3*227,-(126+shown/3*84));shown++;}
                }
                empty.gameObject.SetActive(shown==0);
            }
        }
        string DeliveryNotice()
        {
            var p=career.Profile;
            return p.PendingDeliveryKind==DeliveryKind.None?"Доставка: нет активного заказа":p.ActiveDeliveryStatus==OrderStatus.Carried?"Доставка: коробка у тебя":"Доставка: коробка у двери";
        }
        int NotificationCount()
        {
            if(career==null)return 0;
            int count=career.Profile.PendingDeliveryKind==DeliveryKind.None?0:1;
            foreach(var id in CreatorDirectory.All){var v=career.Profile.GetCreatorInvite(id.Id);if(v==CreatorInviteStage.AcceptedPlay||v==CreatorInviteStage.AcceptedStream||IsIncomingStage(v))count++;}
            return count;
        }
        void OpenNotifications()
        {
            var panel=BeginShellPopup("Уведомления станции",766,173,371,418);if(panel==null)return;
            ui.Label(panel,"Заголовок уведомлений",18,8,233,47,"Сейчас",27,true);ui.Button(panel,"Закрыть уведомления",252,13,101,32,"Закрыть",()=>DismissApplications());
            ui.Fill(panel,"Линия",17,62,336,1,DeskPalette.Rim);
            int y=75;
            if(career.Profile.PendingDeliveryKind!=DeliveryKind.None){
                ui.Label(panel,"Доставка",18,y,335,70,DeliveryNotice(),18,true);y+=80;
            }
            int invitations=0;
            foreach(var author in CreatorDirectory.All){var state=career.Profile.GetCreatorInvite(author.Id);if(state==CreatorInviteStage.AcceptedPlay||state==CreatorInviteStage.AcceptedStream||IsIncomingStage(state))invitations++;}
            if(invitations>0){ui.Label(panel,"Принятые встречи",18,y,335,62,"Приглашения и встречи: "+invitations,18,true);y+=63;
                ui.Button(panel,"Связь из уведомлений",18,y,335,41,"Открыть переписку",()=>{CloseAppMenu(false);int selected=-1;foreach(var author in CreatorDirectory.All)if(IsIncomingStage(career.Profile.GetCreatorInvite(author.Id))){selected=author.Index;break;}OpenMessenger(selected);});y+=55;}
            if(NotificationCount()==0){ui.Label(panel,"Пусто",18,y,335,73,"Новых событий нет.",20,true);y+=82;}
            ui.Label(panel,"Состояние канала",18,y,335,64,career.ActiveSession!=null?"Твой эфир продолжается.":"Сейчас ты не в эфире.",17,false,DeskPalette.Soft);
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(null);
        }
        public bool DismissApplications()
        {
            if(!HasSystemPopup)return false;
            CloseAppMenu(true);return true;
        }
        private void CloseAppMenu(bool restore)
        {
            if(apps==null)return;
            apps.gameObject.SetActive(false);Destroy(apps.gameObject);apps=null;
            if(behindApps!=null){behindApps.interactable=true;behindApps.blocksRaycasts=true;behindApps=null;}
            ui.FocusOrder.Clear();if(priorControls!=null)foreach(var old in priorControls)if(old!=null)ui.FocusOrder.Add(old);
            priorControls=null;
            if(restore && priorSelected!=null && priorSelected.activeInHierarchy && EventSystem.current!=null)
                EventSystem.current.SetSelectedGameObject(priorSelected);
            priorSelected=null;RefreshWindowGates();
        }
    }

    internal sealed class DeskMenuBackdrop : MonoBehaviour,IPointerClickHandler
    {
        internal Action Press;
        public void OnPointerClick(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)Press?.Invoke();}
    }
}
