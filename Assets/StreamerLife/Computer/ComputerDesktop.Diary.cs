using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private const int DiaryRows=5;
        private int diaryPageIndex,weekIndex,eventPageIndex;
        private void BuildJournal(bool review)
        {
            var p=career.Profile;
            Section(body,"РЕДАКЦИЯ  /  ЖУРНАЛ КАНАЛА",0,0,660);
            Title(body,review?"Перевод в кошелёк":"Дневник эфиров",0,25,689);
            if(review){BuildTransfer();return;}
            ui.Button(body,"Открыть недели",815,29,297,42,"Итоги по неделям",()=>{weekIndex=weekWindow=0;Cue("click");Show(Page.DiaryWeek);});
            var left=DeskWidgets.Box(body,"Выпуски",0,88,686,410);
            ui.Fill(left,"Фон",0,0,686,410,DeskPalette.Base);
            Section(left,"ПОСЛЕДНИЕ 20 ВЫПУСКОВ",15,3,450);
            int total=p.History.Count;
            var slice=new DiaryPageSlice(total,diaryPageIndex,DiaryRows);int pages=slice.Pages;diaryPageIndex=slice.Page;
            ui.Label(left,"Записей",471,2,200,30,total+" записей",15,false,DeskPalette.Soft,TextAnchor.MiddleRight);
            if(total==0){
                ui.Label(left,"Пустой журнал",17,92,652,86,"Здесь появится твой первый эфир.",24,true);
                ui.Label(left,"Пояснение",17,185,652,114,"Можно играть свободно. Журнал записывает факты после завершения выпуска, даже если никто не отправит донат.",17,false,DeskPalette.Soft);
            }else{
                for(int at=slice.Start;at<slice.End;at++){
                    var result=p.History[at];float y=40+(at-slice.Start)*59;
                    var row=ui.Button(left,"Выпуск "+result.Id,13,y,660,54,"",()=>{
                        selectedResult=result;returnPage=Page.Journal;eventPageIndex=0;Cue("click");Show(Page.Result);
                    });
                    string title=result.Recap?.Title??("Эфир №"+result.Id);
                    string date=result.Recap==null?"Ранний выпуск":"Нед. "+result.Recap.WeekIndex;
                    SingleLineTitle(ui.Label(row.transform,"Название",12,0,389,31,title,17,true),title);
                    ui.Label(row.transform,"Время",12,31,389,22,"№"+result.Id+"   /   "+Timecode(result.ElapsedSeconds)+"   /   "+date,13,false,DeskPalette.Soft);
                    ui.Label(row.transform,"Пик",409,0,108,52,"Пик "+result.PeakViewers,15,false,DeskPalette.Soft);
                    ui.Label(row.transform,"Доход",516,0,130,52,StreamRules.Rubles(result.PayoutRubles),17,true,DeskPalette.White,TextAnchor.MiddleRight);
                }
            }
            var prev=ui.Button(left,"Раньше в журнале",14,353,184,43,"Позднее",()=>{
                diaryPageIndex=Math.Max(0,diaryPageIndex-1);Show(Page.Journal);
            });prev.interactable=diaryPageIndex>0;
            ui.Label(left,"Страница журнала",204,353,278,43,(diaryPageIndex+1)+" / "+pages,17,true,DeskPalette.White,TextAnchor.MiddleCenter);
            var next=ui.Button(left,"Дальше в журнале",487,353,184,43,"Раньше",()=>{
                diaryPageIndex=Math.Min(pages-1,diaryPageIndex+1);Show(Page.Journal);
            });next.interactable=diaryPageIndex+1<pages;
            var right=DeskWidgets.Box(body,"Счёт студии",703,88,409,410);
            ui.Fill(right,"Фон",0,0,409,410,DeskPalette.Base);
            Section(right,"СЧЁТ ПЛАТФОРМЫ",15,10,379);
            MoneyValue(right,"Резерв",15,41,379,54,StreamRules.Rubles(p.PendingDonations),29);
            ui.Label(right,"Средства",15,101,379,46,"После комиссии платформы. Кошелёк отдельно.",15,false,DeskPalette.Soft);
            long max=p.MaximumWithdrawalRubles;bool available=max>=StreamRules.MinimumWithdrawalRubles,ready=available&&career.ActiveSession==null;
            long withdraw=available?max-StreamRules.WithdrawalFee(max):0;
            ui.Label(right,"Вывод сейчас",15,151,379,34,career.ActiveSession!=null?"После завершения эфира":available?"Доступно после комиссии":"Сейчас вывод недоступен",16,true);
            MoneyValue(right,"Чистый вывод",15,188,379,43,available?StreamRules.Rubles(withdraw):"—",22,true);
            ui.Fill(right,"Линия",15,240,379,1,DeskPalette.Rim);
            ui.Label(right,"Кошелёк отдельно",15,249,379,28,"КОШЕЛЁК",15,true,DeskPalette.Soft);
            MoneyValue(right,"Точный кошелёк",15,283,379,54,StreamRules.Rubles(p.Balance),23);
            var transfer=ui.Button(right,"Перевод средств",15,351,379,45,"Перевести в кошелёк",()=>{Cue("click");Show(Page.TransferReview);},ready);
            transfer.interactable=ready;
            footerDefault="Последние 20 завершённых выпусков. Забытые подробности прошлых версий не восстанавливаются выдуманными данными.";
        }
        private void BuildResult()
        {
            var result=selectedResult;
            if(result==null&&career.Profile.History.Count>0)result=career.Profile.History[0];
            if(result==null){Show(Page.Journal);return;}
            selectedResult=result;var recap=result.Recap;
            Section(body,"ИТОГИ ВЫПУСКА №"+result.Id+"  /  "+Timecode(result.ElapsedSeconds),0,0,1110);
            string title=recap?.Title??("Эфир №"+result.Id);
            SingleLineTitle(ui.Label(body,"Название выпуска",0,28,1112,52,title,26,true),title);
            var left=DeskWidgets.Box(body,"Аудитория и выпуск",0,88,648,410);
            ui.Fill(left,"Фон",0,0,648,410,DeskPalette.Base);
            Section(left,"АУДИТОРИЯ",16,6,616);
            Metric(left,16,41,194,"Пик зрителей",result.PeakViewers.ToString());
            Metric(left,224,41,194,"В среднем",result.ElapsedSeconds>0?result.AverageViewers.ToString("0.0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU")):"—");
            Metric(left,432,41,196,"Подписчики",(result.SubscriberDelta>0?"+":"")+result.SubscriberDelta);
            ui.Fill(left,"Разделитель",16,136,616,1,DeskPalette.Rim);
            string visitors=recap==null?"До ведения журнала: данных о визитах нет":recap.ViewerHistoryComplete?
                "По известным зрителям: новые "+recap.NewViewers+"   /   Вернувшиеся: "+recap.ReturningViewers+"   /   Всего: "+recap.DistinctViewers:
                "Из известных: впервые "+recap.NewViewers+"   /   Вернувшиеся: "+recap.ReturningViewers+". Старая история неполная.";
            ui.Label(left,"Визиты",16,144,615,47,visitors,17,true);
            int quality=Mathf.RoundToInt((float)(result.NormalSoundFraction*100));
            ui.Label(left,"Качество звука",16,194,615,31,result.ElapsedSeconds>0?"Звук в норме: "+quality+"% времени":"Звук: нет измеренного времени",17,true);
            ui.Fill(left,"Шкала звука",16,232,616,7,DeskPalette.Rim);
            if(quality>0)ui.Fill(left,"Нормальный звук",16,232,616*quality/100f,7,DeskPalette.Mint);
            Section(left,"НАБЛЮДЕНИЕ",16,248,616);
            string note=recap?.Insight??result.Summary;
            var noteView=new DeskScrollableNote(ui,left,16,280,616,66,note);
            scrollPage=noteView.Page;
            bool hasFormat=recap!=null&&BroadcastRules.IsPracticeFormat(recap.FormatId);
            preferredFocus=ui.Button(left,"Подробности эфира",16,353,hasFormat?301:616,43,"Подробности записи",()=>{
                eventPageIndex=0;Cue("click");Show(Page.ResultDetail);
            },true);
            if(hasFormat)ui.Button(left,"Итоги формата",331,353,301,43,"Результаты формата",()=>{Cue("click");Show(Page.FormatReview);});
            var right=DeskWidgets.Box(body,"Выписка",666,88,446,410);
            ui.Fill(right,"Фон",0,0,446,410,DeskPalette.Base);
            Section(right,"СРЕДСТВА ПЛАТФОРМЫ  /  ПОСЛЕ ЭФИРА",14,8,416);
            RecapMoney(right,"Донаты",StreamRules.Rubles(result.GrossDonationsRubles),46);
            RecapMoney(right,"Платные подписки",StreamRules.Rubles(result.GrossPaidSubscriptionsRubles),94);
            RecapMoney(right,"Комиссия",StreamRules.Rubles(result.PlatformFeeRubles),142);
            RecapMoney(right,"Начислено на счёт",StreamRules.Rubles(result.PayoutRubles),190,true);
            RecapMoney(right,"Остаток на счёте",recap==null?"—":StreamRules.Rubles(recap.PendingAfterSettlementRubles),238);
            RecapMoney(right,"Можно было вывести",recap==null?"—":StreamRules.Rubles(recap.WithdrawableAfterSettlementRubles),286);
            ui.Label(right,"Примечание",14,346,416,46,"Снимок расчёта на момент завершения. Сейчас баланс может быть другим.",15,false,DeskPalette.Soft);
            footerDefault="Просмотр записи не меняет статистику, кошелёк или ход игры.";
        }
        private void RecapMoney(Transform p,string label,string value,float y,bool highlight=false)
        {
            ui.Label(p,label,15,y,159,43,label,15,false,DeskPalette.Soft);
            MoneyValue(p,"Сумма",174,y,257,43,value,18,highlight);
            ui.Fill(p,"Граница",15,y+45,416,1,DeskPalette.Rim);
        }
    }
}
