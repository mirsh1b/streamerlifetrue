using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private void BuildShop(bool review)
        {
            var p=career.Profile;int price=StreamRules.MicrophonePrice;
            Section(body,"ЛАВКА   /   МАГАЗИН ТЕХНИКИ",10,0,1088);
            Title(body,review?"Проверь заказ":"Микрофон для эфира",10,25,1090);
            if(!review){
                ui.Button(body,"Витрина электроники",501,28,177,40,"Вся техника",OpenEquipment);
                ui.Button(body,"Продукты из магазина",692,28,140,40,"Продукты",()=>Show(Page.Groceries));
                ui.Button(body,"К коврикам",847,28,265,40,"Коврики для стола",()=>{Cue("click");Show(Page.Mats);});
            }
            var shot=DeskShellSkin.RoundedPanel(ui.Fill(body,"Карточка товара",0,91,493,406,DeskPalette.Hex(0x272520)));
            bool hasModel=RenderEquipment(shot.transform,8,65,477,270,EquipmentCatalog.LegacyMic);
            ui.Label(shot.transform,"Тип",16,11,454,33,"НАСТОЛЬНЫЙ  /  МК–02",15,true,DeskPalette.Soft);
            ui.Label(shot.transform,"Подпись",16,348,454,49,hasModel?"3D • оборудование со стола":"Образец недоступен",17,false,DeskPalette.Soft);
            var right=DeskWidgets.Box(body,"Заказ",509,91,603,406);
            DeskShellSkin.RoundedPanel(ui.Fill(right,"Фон",0,0,603,406,DeskPalette.Hex(0x25231f)));
            ui.Fill(right,"Маркер магазина",0,16,3,55,DeskPalette.Hex(0xd8c3a0));
            Section(right,review?"ПОДТВЕРЖДЕНИЕ":"ОБОРУДОВАНИЕ СТУДИИ",20,11,561);
            ui.Label(right,"Цена",19,48,564,67,StreamRules.Rubles(p.OrderStatus==OrderStatus.Available?price:p.MicrophonePaidRubles),37,true);
            ui.Label(right,"Описание",20,124,564,78,
                "Меньше шума. Более широкий рабочий диапазон усиления.",19,false,DeskPalette.Soft);
            bool purchasable=p.OrderStatus==OrderStatus.Available && p.PendingDeliveryKind==DeliveryKind.None && p.Balance>=price;
            string state,action;
            switch(p.OrderStatus){
                case OrderStatus.AtDoor:state="Доставлен. Встань и забери коробку у входной двери.";action="Коробка у двери";break;
                case OrderStatus.Carried:state="Коробка у тебя. Подойди к рабочему столу и установи микрофон.";action="Ожидает установки";break;
                case OrderStatus.Installed:state="Установлен на столе и уже используется в эфире.";action="Микрофон установлен";break;
                default:
                    if(p.PendingDeliveryKind!=DeliveryKind.None){state="Сначала заверши предыдущую доставку: одновременно можно получить одну коробку.";action="Идёт другая доставка";}
                    else if(!purchasable){
                        int target=StreamRules.MinimumPendingForPrice(p.Balance,price);
                        state=p.PendingDonations>=target?"На счёте хватает. Переведи средства в кошелёк через журнал."
                            :"Для покупки нужно "+StreamRules.Rubles(target)+" на счёте с учётом комиссии. Сейчас: "+StreamRules.Rubles(p.PendingDonations)+".";
                        action="Не хватает "+StreamRules.Rubles(Math.Max(0,price-p.Balance));
                    }
                    else if(review){state="После оплаты в кошельке останется "+StreamRules.Rubles(p.Balance-price)+". Коробка появится у двери.";action="Подтвердить оплату";}
                    else {state="В наличии. Доставка в квартиру включена в цену.";action="Заказать микрофон";}
                    break;
            }
            ui.Fill(right,"Линия",20,217,561,1,DeskPalette.Rim);
            ui.Label(right,"Статус",20,228,556,82,state,18,true,DeskPalette.White);
            var buy=ui.Button(right,"Заказ",20,328,review?322:561,54,action,()=>{
                if(!review){Cue("click");Show(Page.OrderReview);return;}
                if(!career.PurchaseMicrophone()){Fail();return;}
                Cue("click");Show(Page.Shop);Hint("Оплачено. Забери доставку у входной двери.",5);
            },purchasable);
            buy.interactable=purchasable;preferredFocus=purchasable?(Selectable)buy:back;
            if(review)ui.Button(right,"Отмена заказа",356,328,226,54,"Отмена",()=>{Cue("click");Show(Page.Shop);});
        }

        private void BuildTransfer()
        {
            int pending=career.Profile.PendingDonations,fee=StreamRules.WithdrawalFee(pending);
            Section(body,"ВНУТРИИГРОВОЙ ПЕРЕВОД",22,107,1062);
            MoneyRow(body,"На счёте платформы",StreamRules.Rubles(pending),154,24,826);
            MoneyRow(body,"Комиссия за перевод",StreamRules.Rubles(fee),212,24,826);
            MoneyRow(body,"В кошелёк поступит",StreamRules.Rubles(Math.Max(0,pending-fee)),270,24,826,true);
            var accept=ui.Button(body,"Принять перевод",24,362,363,56,"Подтвердить перевод",()=>{
                if(!career.WithdrawDonations()){Fail();return;}
                Cue("click");Show(Page.Journal);Hint("Перевод выполнен. Деньги доступны в кошельке.");
            },true);accept.interactable=pending>=StreamRules.MinimumWithdrawalRubles;preferredFocus=accept;
            ui.Button(body,"Отмена перевода",404,362,239,56,"Отмена",()=>{Cue("click");Show(Page.Journal);});
        }

        private void MoneyRow(Transform p,string label,string value,float y,float x,float width,bool highlight=false)
        {
            ui.Label(p,label,x,y,width*.60f,51,label,17,highlight,DeskPalette.Soft);
            ui.Label(p,"Сумма",x+width*.60f,y,width*.40f,51,value,19,true,highlight?DeskPalette.Mint:DeskPalette.White,TextAnchor.MiddleRight);
            ui.Fill(p,"Линия",x,y+51,width,1,DeskPalette.Rim);
        }

        private void Metric(Transform parent,float x,float y,float width,string title,string value)
        {
            ui.Label(parent,title,x,y,width,32,title,15,false,DeskPalette.Soft);
            ui.Label(parent,"Показатель",x,y+31,width,62,value,32,true);
        }
    }

    /// <summary>Original catalogue illustration, not a photograph of third-party hardware.</summary>
    internal sealed class DeskEquipmentPrint : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();Rect r=GetPixelAdjustedRect();float w=r.width,h=r.height;
            var g=new DeskMesh(v,r);
            g.Quad(0,0,w,h,DeskPalette.Hex(0x282e39));
            for(int i=0;i<12;i++)
                for(int j=0;j<8;j++)g.Quad(13+i*42,17+j*50,2,2,DeskPalette.Hex(0x404956));
            float x=w*.47f,y=h*.405f;
            g.Circle(x,y,67,DeskPalette.Ink);g.Quad(x-67,y,134,69,DeskPalette.Ink);
            g.Circle(x,y,57,DeskPalette.Hex(0x768291));g.Quad(x-57,y,114,52,DeskPalette.Hex(0x768291));
            for(int j=0;j<6;j++)for(int i=-4;i<=4;i++) {
                float dx=i*10+(j%2)*4,dy=j*12-29;
                if(dx*dx+dy*dy<2400)g.Circle(x+dx,y+dy,2.1f,DeskPalette.Ink);
            }
            g.Quad(x-62,y+44,124,21,DeskPalette.Hex(0x343c49));
            g.Quad(x-5,y+65,10,58,DeskPalette.Soft);g.Quad(x-51,y+122,102,8,DeskPalette.Iris);
            g.Quad(x+78,y-11,49,2,DeskPalette.Rim);g.Quad(x+125,y-34,2,25,DeskPalette.Rim);
            g.Quad(x+125,y-34,34,2,DeskPalette.Rim);
        }
    }
}
