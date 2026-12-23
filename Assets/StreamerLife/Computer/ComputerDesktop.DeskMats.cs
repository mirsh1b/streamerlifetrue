using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private string viewedMat="mat_small_ink";

        private void ViewMat(string id,bool fromBrowser=false)
        {
            var item=DeskMatCatalog.Get(id);if(item==null||!item.IsPurchasable||career.ActiveSession!=null)return;
            viewedMat=id;if(fromBrowser)browserReturnFrom=Page.Mats;
            Cue("click");Show(Page.Mats);
        }
        private void SizeTab(Transform parent,DeskMatSize kind,DeskMatProduct selected,float x,string label)
        {
            if(selected.Size==kind){
                ui.Label(parent,label+" · выбран",x,0,195,43,label,17,true,DeskPalette.White,TextAnchor.MiddleCenter);
                ui.Fill(parent,"Активный размер",x,41,195,2,DeskPalette.White);
                return;
            }
            ui.Button(parent,"Размер "+kind,x,0,195,43,label,()=>{
                foreach(var candidate in DeskMatCatalog.Items)
                    if(candidate.Size==kind && candidate.Style==selected.Style){ViewMat(candidate.Id);return;}
            });
        }
        private void BuildDeskMatShop(bool review)
        {
            var selected=DeskMatCatalog.Get(viewedMat)??DeskMatCatalog.Items[0];
            var p=career.Profile;
            Section(body,"У СТОЛА  /  ЛАВКА ОБОРУДОВАНИЯ",0,0,725);
            Title(body,review?"Подтверждение заказа":"Коврики для стола",0,24,796);
            ui.Button(body,"К микрофону",848,28,264,40,"Микрофон",()=>{Cue("click");Show(Page.Shop);});
            if(review){BuildMatReview(selected);return;}

            var list=DeskWidgets.Box(body,"Каталог ковриков",0,88,405,410);
            SizeTab(list,DeskMatSize.Small,selected,0,"Для мыши");
            SizeTab(list,DeskMatSize.Large,selected,204,"На весь стол");
            int row=0;
            foreach(var item in DeskMatCatalog.Items){
                if(item.Size!=selected.Size)continue;
                var product=item;float y=54+row++*65;
                bool chosen=item.Id==selected.Id;
                Transform cell;
                if(chosen){
                    cell=ui.Fill(list,"Выбрано "+item.Id,0,y,399,58,DeskPalette.Panel).transform;
                    ui.Fill(cell,"Маркер выбора",0,0,3,58,DeskPalette.White);
                }else cell=ui.Button(list,"Товар "+item.Id,0,y,399,58,"",()=>ViewMat(product.Id)).transform;
                ShowMatFabric(cell,10,8,66,42,item,false);
                ui.Label(cell,"Дизайн",83,0,139,58,item.Style,17,true);
                string owned=p.EquippedDeskMatId==item.Id?"На столе":p.IsDeskMatOwned(item.Id)?"Куплен":p.PendingDeskMatId==item.Id?"Оплачен":StreamRules.Rubles(item.PriceRubles);
                ui.Label(cell,"Цена или статус",224,0,162,58,owned,16,chosen,DeskPalette.Soft,TextAnchor.MiddleRight);
            }
            bool original=p.EquippedDeskMatId==DeskMatCatalog.StarterId;
            var reset=ui.Button(list,"Базовый коврик",0,333,399,48,original?"Сейчас: базовый коврик":"Вернуть базовый коврик",()=>{
                if(!career.EquipDeskMat(DeskMatCatalog.StarterId)){Fail();return;}
                Cue("click");Show(Page.Mats);Hint("Базовый коврик снова на столе.");
            });reset.interactable=!original;

            var sheet=DeskWidgets.Box(body,"Карточка коврика",416,88,696,410);
            ui.Fill(sheet,"Бумага",0,0,696,410,DeskPalette.Base);
            ui.Label(sheet,"Название товара",15,3,665,49,selected.Name,23,true);
            ui.Fill(sheet,"Поле образца",13,55,670,156,DeskPalette.Hex(0x282826));
            ShowMatFabric(sheet,35,63,628,140,selected,true);
            ui.Label(sheet,"Размер изделия",15,217,416,41,selected.WidthCm+" × "+selected.DepthCm+" см   /   "+selected.Style,17,true);
            int? paid=p.DeskMatPaidRubles(selected.Id);
            ui.Label(sheet,"Цена изделия",438,216,239,43,StreamRules.Rubles(paid??selected.PriceRubles),23,true,DeskPalette.White,TextAnchor.MiddleRight);
            ui.Fill(sheet,"Линия",15,261,665,1,DeskPalette.Rim);
            string state,action;bool enabled=false,equip=false;
            if(p.EquippedDeskMatId==selected.Id){state="Коврик уже лежит на твоём столе.";action="Установлен";}
            else if(p.IsDeskMatOwned(selected.Id)){state="Уже куплен. Можно расстелить снова бесплатно.";action="Постелить";enabled=true;equip=true;}
            else if(p.PendingDeskMatId==selected.Id){
                bool carried=p.ActiveDeliveryStatus==OrderStatus.Carried;
                state=carried?"Коробка у тебя. Подойди к рабочему столу.":"Заказ оплачен. Забери коробку у входной двери.";
                action=carried?"Нужно установить":"Доставлен";
            }else if(p.PendingDeliveryKind!=DeliveryKind.None){state="Сначала заверши предыдущую доставку: у квартиры одна входящая коробка.";action="Идёт другая доставка";}
            else if(p.Balance<selected.PriceRubles){state="В кошельке не хватает "+StreamRules.Rubles(selected.PriceRubles-p.Balance)+".";action="Не хватает средств";}
            else{state="Фактура и размер совпадают с предметом в квартире. Доставка включена.";action="Заказать";enabled=true;}
            ui.Label(sheet,"Описание заказа",16,264,662,63,state,16,false,DeskPalette.Soft);
            var order=ui.Button(sheet,"Действие с ковриком",15,336,665,54,action,()=>{
                if(equip){
                    if(!career.EquipDeskMat(selected.Id)){Fail();return;}
                    Cue("click");Show(Page.Mats);Hint("Выбранный коврик уже на столе.");
                }else{Cue("click");Show(Page.MatReview);}
            },enabled);order.interactable=enabled;preferredFocus=enabled?(Selectable)order:back;
            footerDefault="Образцы показывают настоящую фактуру изделия. Коврики меняют интерьер, а не навыки в мини-игре.";
        }

        private void BuildMatReview(DeskMatProduct item)
        {
            var p=career.Profile;
            ui.Fill(body,"Образец",0,93,430,374,DeskPalette.Base);
            ShowMatFabric(body,18,142,395,223,item,true);
            ui.Label(body,"Размер заказа",13,385,405,62,item.WidthCm+" × "+item.DepthCm+" см",20,true,DeskPalette.Soft,TextAnchor.MiddleCenter);
            ui.Label(body,"Позиция",457,91,648,66,item.Name,25,true);
            MoneyRow(body,"К оплате",StreamRules.Rubles(item.PriceRubles),166,457,642,true);
            MoneyRow(body,"Останется в кошельке",StreamRules.Rubles(Math.Max(0,p.Balance-item.PriceRubles)),225,457,642);
            ui.Label(body,"Адрес",457,291,642,70,"Одна коробка у двери. Встань, забери её и установи коврик на рабочем столе.",17,false,DeskPalette.Soft);
            var accept=ui.Button(body,"Оплатить коврик",457,385,361,57,"Подтвердить оплату",()=>{
                if(!career.PurchaseDeskMat(item.Id)){Fail();return;}
                Cue("click");Show(Page.Mats);Hint("Заказ оплачен. Коробка у входной двери.",5);
            },true);
            accept.interactable=p.PendingDeliveryKind==DeliveryKind.None && !p.IsDeskMatPurchased(item.Id) && p.Balance>=item.PriceRubles;
            preferredFocus=accept;
            int cashAfter=Math.Max(0,p.Balance-item.PriceRubles),micGap=StreamRules.MicrophonePrice-cashAfter;
            if(p.OrderStatus==OrderStatus.Available && micGap>0)
                ui.Label(body,"Цена выбора",10,464,1089,34,"Коврик меняет только вид стола. После покупки до микрофона не хватит "+StreamRules.Rubles(micGap)+".",16,false,DeskPalette.Peach);
            ui.Button(body,"Отмена коврика",835,385,264,57,"Отмена",()=>{Cue("click");Show(Page.Mats);});
        }

        private void ShowMatFabric(Transform parent,float x,float y,float width,float height,DeskMatProduct item,bool measure)
        {
            // Same photographic image as the physical HDRP material, not a catalog-only mock.
            string suffix=item.Id.StartsWith("mat_",StringComparison.Ordinal)?item.Id.Substring(4):"";
            var texture=Resources.Load<Texture2D>("Workstation/Mats/"+suffix+"_albedo");
            float w=Mathf.Min(width,height*item.WidthCm/item.DepthCm),h=w*item.DepthCm/item.WidthCm;
            if(texture==null){if(measure)ui.Label(parent,"Нет образца",x,y,width,height,"Не удалось загрузить образец",16,false,DeskPalette.Soft,TextAnchor.MiddleCenter);return;}
            float left=x+(width-w)*.5f,top=y+(height-h)*.5f;
            if(measure)ui.Fill(parent,"Кромка",left-1f,top-1f,w+2f,h+2f,DeskPalette.Rim);
            var face=DeskWidgets.Box(parent,"Ткань "+item.Id,left,top,w,h).gameObject.AddComponent<RawImage>();
            face.texture=texture;face.raycastTarget=false;
        }
    }
}
