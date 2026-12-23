using System;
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

        private void OpenApplications()
        {
            if(!seated||suspended||career.ActiveSession!=null)return;
            if(HasSystemPopup){DismissApplications();return;}
            priorControls=ui.FocusOrder.ToArray();
            priorSelected=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
            ui.FocusOrder.Clear();Deselect();
            // A sibling surface, not a child of the disabled page. Selectable automatic arrow
            // navigation must not reach a purchase/start button hidden under this popup.
            behindApps=pageRoot.GetComponent<CanvasGroup>()??pageRoot.gameObject.AddComponent<CanvasGroup>();
            behindApps.interactable=false;behindApps.blocksRaycasts=false;
            apps=DeskWidgets.Box(viewport,"Меню приложений",0,0,1152,648);
            var backdrop=ui.Fill(apps,"Закрыть вне меню",0,0,1152,648,new Color(0,0,0,.62f));
            backdrop.raycastTarget=true;backdrop.gameObject.AddComponent<DeskMenuBackdrop>().Press=()=>DismissApplications();
            float menuHeight=DeskEntertainmentBridge.Create!=null?529:466;
            ui.Fill(apps,"Падающая тень",13,35,469,menuHeight,new Color(0,0,0,.52f));
            var frame=ui.Fill(apps,"Панель приложений",8,30,469,menuHeight,DeskPalette.Rim);
            frame.raycastTarget=true;
            var panel=ui.Fill(frame.transform,"Станция",1,1,467,menuHeight-2,DeskPalette.Base);
            panel.raycastTarget=true;
            ui.Label(panel.transform,"Система",15,7,320,36,"Приложения",23,true);
            ui.Label(panel.transform,"Сеанс",16,47,306,25,"ЛОКАЛЬНАЯ СТАНЦИЯ    /    01",12,true,DeskPalette.Soft);
            var close=ui.Button(panel.transform,"Закрыть приложения",351,12,100,30,"Закрыть",()=>DismissApplications());
            ui.Fill(panel.transform,"Граница",15,79,437,1,DeskPalette.Rim);
            AppRow(panel.transform,0,0,"Студия","Пульт эфира и настройки звука",()=>Show(Page.Studio));
            if(DeskBrowserBridge.Create!=null)AppRow(panel.transform,1,4,"Браузер","Локальные сайты и закладки",OpenBrowser);
            AppRow(panel.transform,2,1,"Лавка","Оборудование и коврики",()=>Show(Page.Shop));
            AppRow(panel.transform,3,2,"Журнал","Итоги эфиров и переводы",()=>Show(Page.Journal));
            AppRow(panel.transform,4,3,"Интерьер","Отделка квартиры",OpenInterior);
            if(DeskEntertainmentBridge.Create!=null)AppRow(panel.transform,5,4,"Развлечения","Игровая площадка без сети",OpenEntertainment);
            var p=career.Profile;
            string ledger=p.PendingDeliveryKind==DeliveryKind.None?"Доставка: нет активного заказа":p.ActiveDeliveryStatus==OrderStatus.Carried?"Доставка: коробка у тебя":"Доставка: коробка у двери";
            ui.Label(panel.transform,"Состояние",15,menuHeight-52,437,38,ledger,15,false,DeskPalette.Soft);
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(close.gameObject);
            Cue("click");
        }
        private void AppRow(Transform parent,int slot,int icon,string name,string detail,Action open)
        {
            float y=90+slot*63;
            var row=ui.Button(parent,"Открыть из меню "+name,12,y,442,56,"",()=>{
                CloseAppMenu(false);browserReturnFrom=null;Cue("click");open();
            });
            var colors=row.colors;colors.normalColor=DeskPalette.Panel;row.colors=colors;
            var glyph=DeskWidgets.Box(row.transform,"Знак "+name,10,12,30,30).gameObject.AddComponent<DeskSymbol>();
            glyph.Kind=icon;glyph.raycastTarget=false;
            ui.Label(row.transform,"Имя",53,1,151,53,name,18,true);
            ui.Label(row.transform,"Назначение",205,1,226,53,detail,14,false,DeskPalette.Soft,TextAnchor.MiddleRight);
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
            priorSelected=null;
        }
    }

    internal sealed class DeskMenuBackdrop : MonoBehaviour,IPointerClickHandler
    {
        internal Action Press;
        public void OnPointerClick(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)Press?.Invoke();}
    }
}
