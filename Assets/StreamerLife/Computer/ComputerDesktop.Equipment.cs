using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private string viewedEquipment="pc_starter";
        private EquipmentPreviewStage gearPreview;
        private void OpenEquipment(){if(career.ActiveSession!=null)return;Cue("click");Show(Page.Equipment);}
        private void ViewEquipment(string id)
        {
            if(career.ActiveSession!=null||EquipmentCatalog.Get(id)==null)return;
            viewedEquipment=id;Cue("click");Show(Page.Equipment);
        }
        private void DropGearPreview(){gearPreview?.Dispose();gearPreview=null;}
        private static string EquipmentCategoryLabel(EquipmentCategory category)
        {
            switch(category){case EquipmentCategory.PC:return "Компьютер";case EquipmentCategory.Camera:return "Камера";
                case EquipmentCategory.Microphone:return "Микрофон";case EquipmentCategory.Monitor:return "Монитор";default:return "Пульт";}
        }
        private void SelectEquipmentCategory(EquipmentCategory category)
        {
            string equipped=career.Profile.EquippedEquipmentId(category);
            if(EquipmentCatalog.Get(equipped)!=null){ViewEquipment(equipped);return;}
            foreach(var item in EquipmentCatalog.Items)if(item.Category==category){ViewEquipment(item.Id);return;}
        }
        private void BuildEquipmentShop(bool review)
        {
            var item=EquipmentCatalog.Get(viewedEquipment)??EquipmentCatalog.Items[0];
            var p=career.Profile;var offer=DeskEquipmentOffer.For(p,item);
            Section(body,"ЛАВКА  /  ТЕХНИКА СТУДИИ",0,0,760);
            Title(body,review?"Подтверждение заказа":"Оборудование",0,25,760);
            ui.Button(body,"Из техники к коврикам",847,29,265,40,"Коврики",()=>{Cue("click");Show(Page.Mats);});
            if(review){BuildEquipmentReview(item,offer);return;}
            var list=DeskWidgets.Box(body,"Каталог устройств",0,88,431,410);
            ui.Fill(list,"Фон",0,0,431,410,DeskPalette.Base);
            EquipmentCategory[] categories={EquipmentCategory.PC,EquipmentCategory.Camera,EquipmentCategory.Microphone,EquipmentCategory.Controller,EquipmentCategory.Monitor};
            for(int i=0;i<categories.Length;i++){
                var kind=categories[i];float x=9+i%2*210,y=9+i/2*38;
                var tab=ui.Button(list,"Категория техники "+kind,x,y,203,34,EquipmentCategoryLabel(kind),()=>SelectEquipmentCategory(kind),item.Category==kind);
                tab.interactable=item.Category!=kind;
            }
            int row=0;
            foreach(var product in EquipmentCatalog.Items){
                if(product.Category!=item.Category)continue;
                var choice=product;bool compact=item.Category==EquipmentCategory.PC;
                // Five PC tiers must fit above the actual taskbar (the old 70px rows
                // put the Flagship entry outside this 410px catalogue panel).
                float rowHeight=compact?52:64,y=126+row++*(compact?55:70);
                Transform panel;
                if(choice.Id==item.Id){
                    panel=ui.Fill(list,"Текущее устройство",8,y,415,rowHeight,DeskPalette.Panel).transform;
                    ui.Fill(panel,"Маркер выбора",0,0,3,rowHeight,DeskPalette.White);
                }else panel=ui.Button(list,"Устройство "+choice.Id,8,y,415,rowHeight,"",()=>ViewEquipment(choice.Id)).transform;
                var title=ui.Label(panel,"Название",10,compact?0:2,395,compact?27:31,choice.Name,17,true);
                // Known short PC names keep responsive best-fit in the denser row, rather
                // than the arbitrary-title helper forcing a tall 130% line into 27px.
                if(!compact)SingleLineTitle(title,choice.Name);
                string label=p.EquippedEquipmentId(choice.Category)==choice.Id?"Выбрано":p.IsEquipmentOwned(choice.Id)?"В коллекции":p.PendingEquipmentId==choice.Id?"Оплачено":StreamRules.Rubles(choice.PriceRubles);
                ui.Label(panel,"Цена и состояние",10,compact?27:34,395,compact?24:29,label,compact?15:16,false,DeskPalette.Soft);
            }
            var detail=DeskWidgets.Box(body,"Паспорт устройства",447,88,665,410);
            ui.Fill(detail,"Фон",0,0,665,410,DeskPalette.Base);
            SingleLineTitle(ui.Label(detail,"Модель",15,3,635,52,item.Name,25,true),item.Name);
            ui.Fill(detail,"Поле настоящего превью",15,57,351,164,DeskPalette.Panel);
            RenderEquipment(detail,22,63,337,151,item.Id);
            ui.Label(detail,"Тип устройства",380,57,269,29,EquipmentCategoryLabel(item.Category),17,true,DeskPalette.Soft);
            string hardwareSpec=EquipmentActualSpec(item);
            ui.Label(detail,"Аппаратные параметры",380,90,269,130,hardwareSpec,16,false,DeskPalette.White,TextAnchor.UpperLeft);
            int? paid=p.EquipmentPaidRubles(item.Id);
            ui.Label(detail,"Цена",14,225,320,45,paid.HasValue&&paid.Value>0?"Оплачено: "+StreamRules.Rubles(paid.Value):StreamRules.Rubles(item.PriceRubles),20,true);
            ui.Label(detail,"Назначение",342,222,308,46,item.Description,14,false,DeskPalette.Soft);
            ui.Fill(detail,"Линия",14,274,636,1,DeskPalette.Rim);
            ui.Label(detail,"Доступность",14,278,636,69,offer.Description,16,false,DeskPalette.Soft);
            bool enabled=offer.CanAct;
            var order=ui.Button(detail,"Действие с устройством",14,352,636,44,offer.Action,()=>{
                if(offer.Kind==EquipmentOfferKind.Owned){
                    if(!career.EquipEquipment(item.Id)){Fail();return;}
                    Cue("click");Show(Page.Equipment);Hint("Выбрано: "+item.Name);
                }else{Cue("click");Show(Page.EquipmentReview);}
            },enabled);
            order.interactable=enabled;preferredFocus=enabled?(Selectable)order:back;
            footerDefault="Цены и владение принадлежат одной карьере. Параметры относятся к виртуальной технике, а не FPS компьютера игрока.";
        }
        private string EquipmentActualSpec(EquipmentProduct item)
        {
            switch(item.Category){
                case EquipmentCategory.PC:return "Игра: до "+item.GameRenderWidth+"×"+item.GameRenderHeight+" / "+item.GameFramesPerSecond+" к/с\nСцена камеры: до "+item.RenderWidth+"×"+item.RenderHeight+" / "+item.FramesPerSecond+" к/с";
                case EquipmentCategory.Camera:return item.RenderWidth<=0?"Без виртуальной камеры.":item.RenderWidth+"×"+item.RenderHeight+" / "+item.FramesPerSecond+" к/с\nРеальный игровой кадр комнаты, не камера Windows.";
                case EquipmentCategory.Monitor:return item.IsPurchasable?"Отдельный физический экран для чата и канала.":"Рабочий стол на одном мониторе.";
                case EquipmentCategory.Microphone:return "Нормальное усиление: "+Mathf.RoundToInt((float)item.MicLow*100)+"–"+Mathf.RoundToInt((float)item.MicHigh*100)+"%\nЗвук моделируется локально.";
                default:return item.IsPurchasable?"Три физические кнопки сцен. Программные сцены доступны и без пульта.":"Переключение доступно из программы.";
            }
        }
        private bool RenderEquipment(Transform parent,float x,float y,float width,float height,string sku)
        {
            DropGearPreview();
            try{
                gearPreview=EquipmentPreviewStage.TryCreate(transform,sku);
                if(gearPreview==null){
                    ui.Label(parent,"Предпросмотр",x,y,width,height,sku.EndsWith("_none",StringComparison.Ordinal)?"Без устройства":"Нет модели для предпросмотра",16,false,DeskPalette.Soft,TextAnchor.MiddleCenter);
                    return sku.EndsWith("_none",StringComparison.Ordinal);
                }
                float w=Mathf.Min(width,height*16f/9),h=w*9f/16;
                var raw=DeskWidgets.Box(parent,"Настоящий образец устройства",x+(width-w)*.5f,y+(height-h)*.5f,w,h).gameObject.AddComponent<RawImage>();
                raw.texture=gearPreview.Surface;raw.raycastTarget=false;return true;
            }catch(Exception e){Debug.LogError("Не удалось создать предпросмотр техники: "+e.Message);DropGearPreview();return false;}
        }
        private void BuildEquipmentReview(EquipmentProduct item,DeskEquipmentOffer offer)
        {
            var p=career.Profile;
            ui.Fill(body,"Образец",0,91,468,386,DeskPalette.Base);
            RenderEquipment(body,18,106,432,250,item.Id);
            ui.Label(body,"Подтверждение позиции",17,366,434,92,item.Name,23,true,DeskPalette.White,TextAnchor.MiddleCenter);
            ui.Label(body,"Позиция",491,91,607,68,item.Name,25,true);
            MoneyRow(body,"К оплате",StreamRules.Rubles(item.PriceRubles),165,491,606,true);
            MoneyRow(body,"Остаток кошелька",StreamRules.Rubles(Math.Max(0,p.Balance-item.PriceRubles)),228,491,606);
            ui.Label(body,"Доставка",491,293,606,88,offer.Kind==EquipmentOfferKind.Available?"После оплаты забери настоящую коробку у входа и установи оборудование у стола.":"Покупка сейчас недоступна: "+offer.Description,17,false,DeskPalette.Soft);
            var accept=ui.Button(body,"Оплатить устройство",491,398,350,55,"Подтвердить оплату",()=>{
                if(!career.PurchaseEquipment(item.Id)){Fail();return;}
                Cue("click");Show(Page.Equipment);Hint("Заказ оплачен. Коробка появилась у входной двери.");
            },true);accept.interactable=offer.Kind==EquipmentOfferKind.Available;preferredFocus=accept;
            ui.Button(body,"Отмена устройства",854,398,245,55,"Отмена",()=>Show(Page.Equipment));
        }
    }
}
