using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        bool receiptMode;int receiptPage;
        static string GameWindow(double start,int duration)
        {
            if(start<0)return "Не выбрано";
            int minute=(int)(start%1440),end=(minute+duration)%1440;
            string clock(int t)=>(t/60).ToString("00")+":"+(t%60).ToString("00");
            return "День "+((long)(start/1440)+1)+" · "+clock(minute)+"–"+clock(end);
        }
        static string OfferStageText(StudioDealStage stage)
        {
            switch(stage){
                case StudioDealStage.Offered:return "Приглашение";
                case StudioDealStage.Scheduled:return "Согласовано";
                case StudioDealStage.Disclosed:return "Маркировка опубликована";
                case StudioDealStage.Paid:return "Оплачено";
                case StudioDealStage.Declined:return "Отказ";
                default:return "Не выполнено";
            }
        }
        void OpenOffers()
        {
            career.RefreshStudioOffer();portalTab=5;receiptMode=false;receiptPage=0;RebuildPortal();
        }
        void BuildChannelPartnerships()
        {
            if(receiptMode){BuildStudioReceipts();return;}
            var headline=ui.Label(portalContent,"Партнёр",4,0,620,43,"",27,true);
            ui.Button(portalContent,"Квитанции прямых договоров",628,3,196,38,"Квитанции",()=>{receiptMode=true;receiptPage=0;RebuildPortal();});
            var status=ui.Label(portalContent,"Статус предложения",4,45,820,34,"",18,true,DeskPalette.Hex(0xc8b3e8));
            var brief=ui.Label(portalContent,"Условия партнёра",4,83,820,80,"",19,false,DeskPalette.White,TextAnchor.UpperLeft);
            var amount=ui.Label(portalContent,"Суммы предложения",4,166,820,46,"",18,true);
            long displayed=-1;
            var first=ui.Button(portalContent,"Выбрать первое окно",4,219,402,54,"",()=>Choose(1));
            var second=ui.Button(portalContent,"Выбрать второе окно",420,219,405,54,"",()=>Choose(2));
            var decline=ui.Button(portalContent,"Отказ от предложения",4,293,259,47,"Отказаться",()=>Change(id=>career.DeclineStudioOffer(id)));
            var disclose=ui.Button(portalContent,"Маркировать интеграцию",276,293,549,47,"Объявить рекламу в эфире",()=>Change(id=>career.DiscloseStudioOffer(id)),true);
            var reload=ui.Button(portalContent,"Проверить входящие предложения",4,344,291,38,"Проверить входящие",()=>{career.RefreshStudioOffer();drawPortal?.Invoke();});
            var feedback=ui.Label(portalContent,"Пояснение предложения",306,343,519,40,"",14,false,DeskPalette.Soft);
            drawPortal=()=>{
                var offer=career.Profile.StudioOffer;displayed=offer?.Id??-1;bool any=offer!=null;
                first.gameObject.SetActive(any);second.gameObject.SetActive(any);decline.gameObject.SetActive(any);disclose.gameObject.SetActive(any);
                DeskWidgets.Set(headline,any?offer.Partner:"Предложения партнёров");
                DeskWidgets.Set(status,any?OfferStageText(offer.Stage):"Входящие пока пусты");
                DeskWidgets.Set(brief,any?offer.Brief:"Локальные студии могут предложить необязательный совместный проект после содержательных совместных эфиров. Отказ не мешает обычной карьере.");
                DeskWidgets.Set(amount,any?"Гонорар: "+StreamRules.Rubles(offer.BaseRubles)+"   •   Бонус: "+StreamRules.Rubles(offer.BonusRubles):"");
                if(!any){DeskWidgets.Set(feedback,"Всё внутри игры, без внешней рекламы.");return;}
                bool offered=offer.Stage==StudioDealStage.Offered,scheduled=offer.Stage==StudioDealStage.Scheduled;
                bool canChoose=offered||scheduled&&!offer.Moved;
                Slot(first,1,offer.FirstWindow);Slot(second,2,offer.SecondWindow);
                decline.interactable=offered||scheduled;
                var live=career.ActiveSession;
                disclose.interactable=(scheduled||offer.Stage==StudioDealStage.Disclosed)&&live!=null&&live.IsFreeBroadcast&&live.DisclosedStudioOfferId!=offer.Id&&career.WorldMinutes>=offer.ScheduledWindow&&career.WorldMinutes<=offer.ScheduledWindow+offer.WindowMinutes;
                if(offer.Stage==StudioDealStage.Paid)DeskWidgets.Set(feedback,"Начислено: "+StreamRules.Rubles(offer.PaidBaseRubles+offer.PaidBonusRubles)+" напрямую. Смотри квитанцию.");
                else if(offer.Stage==StudioDealStage.Disclosed)DeskWidgets.Set(feedback,"Маркировка введена. Выполни реальные условия до конца эфира.");
                else if(scheduled)DeskWidgets.Set(feedback,career.WorldMinutes<offer.ScheduledWindow?"Окно ещё не началось.":live==null?"В выбранное окно начни обычный эфир самостоятельно.":"Объяви рекламу перед выполнением условий.");
                else if(offered)DeskWidgets.Set(feedback,"Выбери удобное игровое время или откажись.");
                else DeskWidgets.Set(feedback,"Штрафа за отказ или невыполненное предложение нет.");
                void Slot(Button b,int i,double start)
                {
                    string text=GameWindow(start,offer.WindowMinutes)+(offer.Slot==i?"  ·  Выбрано":"");
                    DeskWidgets.Set(b.GetComponentInChildren<Text>(),text);
                    b.interactable=canChoose&&offer.Slot!=i&&career.WorldMinutes<=start+offer.WindowMinutes;
                }
            };
            void Choose(int i)
            {
                var d=career.Profile.StudioOffer;if(d==null||d.Id!=displayed)return;
                Change(id=>d.Stage==StudioDealStage.Offered?career.AcceptStudioOffer(id,i):career.MoveStudioOffer(id,i));
            }
            void Change(Func<long,bool> action)
            {
                if(displayed<=0||career.Profile.StudioOffer?.Id!=displayed||!action(displayed)){Hint("Действие сейчас недоступно.");return;}
                Cue("click");drawPortal?.Invoke();
            }
        }
        void BuildStudioReceipts()
        {
            ui.Label(portalContent,"Заголовок квитанций",4,0,610,43,"Прямые договоры",27,true);
            ui.Button(portalContent,"Вернуться к предложениям",628,3,196,38,"К предложениям",()=>{receiptMode=false;RebuildPortal();});
            var p=career.Profile;int count=p.StudioReceipts.Count;int pages=Math.Max(1,(count+2)/3);receiptPage=Mathf.Clamp(receiptPage,0,pages-1);
            ui.Label(portalContent,"Прямой доход за карьеру",4,52,821,46,"Прямые начисления: "+StreamRules.Rubles(p.DirectIncomeRubles)+"   /   Без комиссии платформы",20,true);
            if(count==0)ui.Label(portalContent,"Нет квитанций",4,119,822,88,"Пока нет оплаченных договоров.",19,false,DeskPalette.Soft);
            else for(int i=0;i<3&&receiptPage*3+i<count;i++){
                var item=p.StudioReceipts[count-1-(receiptPage*3+i)];int y=108+i*65;
                var card=DeskShellSkin.RoundedPanel(ui.Fill(portalContent,"Квитанция",4,y,820,59,DeskPalette.Panel));
                ui.Label(card.transform,"Документ",12,2,796,28,"Договор №"+item.OfferId+"   ·   Эфир №"+item.StreamId,16,true);
                ui.Label(card.transform,"Проводка",12,29,796,28,"Гонорар "+StreamRules.Rubles(item.BaseRubles)+"  ·  Бонус "+StreamRules.Rubles(item.BonusRubles)+"   |   "+(item.Deferred?"Было отложено":"Кошелёк: "+StreamRules.Rubles(item.WalletAfter)),15,false,DeskPalette.Soft);
            }
            var back=ui.Button(portalContent,"Квитанции назад",4,310,183,39,"Назад",()=>{receiptPage--;RebuildPortal();});back.interactable=receiptPage>0;
            ui.Label(portalContent,"Страница квитанций",198,310,145,39,(receiptPage+1)+" / "+pages,16,true,DeskPalette.White,TextAnchor.MiddleCenter);
            var next=ui.Button(portalContent,"Квитанции дальше",356,310,183,39,"Дальше",()=>{receiptPage++;RebuildPortal();});next.interactable=receiptPage<pages-1;
            var collect=ui.Button(portalContent,"Забрать отложенные выплаты",553,310,272,39,"Забрать выплаты",()=>{if(!career.CollectDeferredStudioPayment()){Fail();return;}RebuildPortal();});collect.interactable=p.DeferredDirectRubles>0&&p.Balance<StreamRules.WealthLimit;
            ui.Label(portalContent,"Отложенные выплаты",4,354,820,32,p.DeferredDirectRubles>0?"Отложено из-за предела кошелька: "+StreamRules.Rubles(p.DeferredDirectRubles):"Платёж уже проведён один раз при завершении эфира.",15,false,DeskPalette.Soft);
        }
        void BuildChannelCommunity()
        {
            ui.Label(portalContent,"Заголовок сообщества",5,0,820,39,"Знакомые зрители",26,true);
            ui.Label(portalContent,"О выборке",5,40,820,37,"Только те, кого канал действительно запомнил. Не полный список подписчиков.",15,false,DeskPalette.Soft);
            var cards=new RectTransform[4];var title=new Text[4];var notes=new Text[4];
            for(int i=0;i<4;i++){
                int x=4+(i%2)*416,y=82+(i/2)*148;
                var card=DeskShellSkin.RoundedPanel(ui.Fill(portalContent,"Постоянный зритель",x,y,407,137,DeskPalette.Hex(0x25212d)));cards[i]=card.rectTransform;
                title[i]=ui.Label(card.transform,"Имя и интерес",14,3,380,37,"",20,true,DeskPalette.Hex(0xc8b3e8));
                notes[i]=ui.Label(card.transform,"Реальные воспоминания",14,43,380,87,"",15,false,DeskPalette.White,TextAnchor.UpperLeft);
            }
            var empty=ui.Label(portalContent,"Пока нет постоянных",6,120,818,125,"Пока нет знакомых зрителей с сохранёнными воспоминаниями. Это нормально для небольшого канала.",22,false,DeskPalette.Soft,TextAnchor.MiddleCenter);
            drawPortal=()=>{
                var viewers=career.Profile.RegularViewers;empty.gameObject.SetActive(viewers.Count==0);
                for(int i=0;i<4;i++){
                    cards[i].gameObject.SetActive(i<viewers.Count);
                    if(i>=viewers.Count)continue;var who=viewers[i];
                    DeskWidgets.Set(title[i],who.Nick+"   ·   "+who.Interest);
                    string details="";
                    foreach(var note in who.Notes){if(details.Length>0)details+="\n";details+="Эфир №"+note.BroadcastId+" · "+(note.Kind==ViewerMemoryKind.AnsweredMe?"Ответ на вопрос":note.Kind==ViewerMemoryKind.SawRoundWin?"Победа в раунде":"Исправили звук");}
                    DeskWidgets.Set(notes[i],details);
                }
            };
        }
    }
}
