using System;
using System.Globalization;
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
                        long target=StreamRules.MinimumPendingForPrice(p.Balance,price);
                        state=p.MaximumWithdrawalRubles>=target?"На счёте хватает. Переведи средства в кошелёк через журнал."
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
            var p=career.Profile;long pending=p.PendingDonations,maximum=p.MaximumWithdrawalRubles,revision=p.Revision;
            var available=DeskWidgets.Box(body,"Сумма вывода",0,94,631,402);
            ui.Fill(available,"Панель",0,0,631,402,DeskPalette.Base);
            Section(available,"СКОЛЬКО ПЕРЕВЕСТИ",16,4,598);
            ui.Label(available,"На платформе",16,38,290,30,"Баланс платформы",16,false,DeskPalette.Soft);
            MoneyValue(available,"Сумма на платформе",305,38,310,30,StreamRules.Rubles(pending),20);
            ui.Label(available,"Максимум",16,74,290,30,"Доступный вывод",16,false,DeskPalette.Soft);
            MoneyValue(available,"Максимальная сумма",305,74,310,30,StreamRules.Rubles(maximum),20);
            ui.Fill(available,"Линия",16,111,599,1,DeskPalette.Rim);
            ui.Label(available,"Подпись суммы",16,124,598,34,"Сумма к списанию с платформы, ₽",18,true);
            var box=ui.Fill(available,"Сумма для перевода",16,167,362,51,DeskPalette.Panel);box.raycastTarget=true;DeskShellSkin.RoundedPanel(box);
            var entered=ui.Label(box.transform,"Цифры суммы",10,0,342,51,"",20,true);
            entered.horizontalOverflow=HorizontalWrapMode.Wrap;
            var field=box.gameObject.AddComponent<InputField>();field.textComponent=entered;field.targetGraphic=box;
            field.lineType=InputField.LineType.SingleLine;field.characterLimit=19;
            field.onValidateInput=(string current,int index,char ch)=>ch>='0'&&ch<='9'?ch:'\0';
            field.customCaretColor=true;field.caretColor=DeskPalette.White;
            box.gameObject.AddComponent<DeskFocusMark>().Initialize(false);ui.Add(field);
            field.text=maximum.ToString(CultureInfo.InvariantCulture);
            ui.Button(available,"Вся доступная сумма",388,167,227,51,"Вся доступная",()=>field.text=maximum.ToString(CultureInfo.InvariantCulture));
            var state=ui.Label(available,"Условия вывода",16,232,599,70,"",16,false,DeskPalette.Soft);
            var quote=DeskWidgets.Box(body,"Расчёт перевода",646,94,466,402);
            ui.Fill(quote,"Фон",0,0,466,402,DeskPalette.Base);
            Section(quote,"РАСЧЁТ",16,4,434);
            var fee=MoneyRow(quote,"Комиссия","—",43,14,438);
            var received=MoneyRow(quote,"В кошелёк","—",105,14,438,true);
            var platformAfter=MoneyRow(quote,"Останется на платформе","—",167,14,438);
            var walletAfter=MoneyRow(quote,"Кошелёк после перевода","—",229,14,438);
            ui.Label(quote,"Справка",15,301,435,85,"Все суммы в игровых ₽. Перевод — только между внутренними счетами.",15,false,DeskPalette.Soft);
            var accept=ui.Button(available,"Принять перевод",16,331,369,53,"Подтвердить перевод",()=>{
                if(!ReadAmount(out long selected))return;
                if(!career.WithdrawDonations(selected,revision)){
                    string error=career.LastError;
                    if(career.Profile.Revision!=revision)Show(Page.TransferReview);
                    Hint(string.IsNullOrEmpty(error)?"Перевод сейчас недоступен.":error,5);return;
                }
                Cue("click");Show(Page.Journal);Hint("Перевод выполнен. Деньги доступны в кошельке.");
            },true);
            ui.Button(available,"Отмена перевода",397,331,218,53,"Отмена",()=>{Cue("click");Show(Page.Journal);});
            bool ReadAmount(out long amount)=>long.TryParse(field.text,NumberStyles.None,CultureInfo.InvariantCulture,out amount)&&
                amount>=StreamRules.MinimumWithdrawalRubles&&amount<=maximum;
            void UpdateQuote(){
                bool valid=ReadAmount(out long amount);accept.interactable=valid;
                long commission=valid?StreamRules.WithdrawalFee(amount):0,net=valid?amount-commission:0;
                DeskWidgets.Set(fee,valid?StreamRules.Rubles(commission):"—");
                DeskWidgets.Set(received,valid?StreamRules.Rubles(net):"—");
                DeskWidgets.Set(platformAfter,valid?StreamRules.Rubles(pending-amount):"—");
                DeskWidgets.Set(walletAfter,valid?StreamRules.Rubles(p.Balance+net):"—");
                DeskWidgets.Set(state,valid?"Сумма фиксируется до подтверждения. Изменение счёта потребует повторной проверки.":
                    maximum<StreamRules.MinimumWithdrawalRubles?"Сейчас вывод недоступен.":"Введите от "+StreamRules.Rubles(StreamRules.MinimumWithdrawalRubles)+" до "+StreamRules.Rubles(maximum)+".");
            }
            field.onValueChanged.AddListener(_=>UpdateQuote());UpdateQuote();preferredFocus=accept;
            footerDefault="Отдельно видны списание с платформы, комиссия и чистое поступление.";
        }

        private Text MoneyValue(Transform p,string name,float x,float y,float width,float height,string value,int size=19,bool highlight=false)
        {
            var label=ui.Label(p,name,x,y,width,height,value,size,true,highlight?DeskPalette.Mint:DeskPalette.White,TextAnchor.MiddleRight);
            // Exact 64-bit values remain readable. Do not clip grouped money at larger accessibility scales.
            label.resizeTextForBestFit=true;label.resizeTextMinSize=13;label.resizeTextMaxSize=label.fontSize;
            return label;
        }

        private Text MoneyRow(Transform p,string label,string value,float y,float x,float width,bool highlight=false)
        {
            ui.Label(p,label,x,y,width*.47f,51,label,16,highlight,DeskPalette.Soft);
            var amount=MoneyValue(p,"Сумма",x+width*.47f,y,width*.53f,51,value,19,highlight);
            ui.Fill(p,"Линия",x,y+51,width,1,DeskPalette.Rim);return amount;
        }

        private static string StationWallet(long value)
        {
            if(value<100000000L)return StreamRules.Rubles(value);
            var unit=value>=1000000000000000000L?("квинтлн",1000000000000000000m):
                value>=1000000000000000L?("квадрлн",1000000000000000m):
                value>=1000000000000L?("трлн",1000000000000m):
                value>=1000000000L?("млрд",1000000000m):("млн",1000000m);
            return "≈"+(value/unit.Item2).ToString("0.##",CultureInfo.GetCultureInfo("ru-RU"))+" "+unit.Item1+" ₽";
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
