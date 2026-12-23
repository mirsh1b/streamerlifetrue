using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private int weekWindow;
        private void BuildDiaryWeek()
        {
            var profile=career.Profile;var weeks=profile.BroadcastWeeks;
            Section(body,"ДНЕВНИК  /  ФАКТИЧЕСКИЕ ИГРОВЫЕ НЕДЕЛИ",0,0,1110);
            Title(body,"Итоги по неделям",0,25,1090);
            if(weeks.Count==0){
                ui.Label(body,"Пустой недельный журнал",14,116,1068,95,"Ещё нет недельных записей.",28,true);
                ui.Label(body,"Почему нет данных",16,213,1068,138,profile.DiaryIntroducedAfterStream>0?
                    "Эта карьера начата до появления дневника. Старые сохранённые результаты доступны, но недельные показатели до записи событий неизвестны.":
                    "Завершённый эфир создаст первую запись. Здесь не прогноз, а фактическое игровое время и результаты.",20,false,DeskPalette.Soft);
                footerDefault="Никаких обязательных недельных задач. Играй в своём темпе.";return;
            }
            // Stable ordering, regardless of the domain's collection order. Sort only on opening
            // or explicit navigation, not each refresh; weekly figures are already computed by core.
            var ordered=new List<BroadcastWeek>(weeks);ordered.Sort((a,b)=>b.WeekIndex.CompareTo(a.WeekIndex));
            int windows=Math.Max(1,(ordered.Count+5)/6);weekWindow=Math.Clamp(weekWindow,0,windows-1);
            int start=weekWindow*6,end=Math.Min(start+6,ordered.Count);
            weekIndex=Math.Clamp(weekIndex,start,end-1);
            var selected=ordered[weekIndex];
            var left=DeskWidgets.Box(body,"Недельные данные",0,88,545,410);
            ui.Fill(left,"Фон",0,0,545,410,DeskPalette.Base);
            Section(left,"ВЫПУСКИ ПО НЕДЕЛЯМ",15,3,514);
            int maximum=1;
            for(int k=start;k<end;k++)maximum=Math.Max(maximum,ordered[k].CompletedStreams);
            var right=DeskWidgets.Box(body,"Недельные показатели",561,88,551,410);
            ui.Fill(right,"Фон",0,0,551,410,DeskPalette.Base);
            var selectedLabel=ui.Label(right,"Выбранная неделя",14,7,523,53,"",25,true);
            var facts=ui.Label(right,"Агрегаты",15,65,521,146,"",16,true,DeskPalette.White,TextAnchor.UpperLeft);
            var gap=ui.Label(right,"Охват",15,217,521,61,"",15,false,DeskPalette.Soft);
            ui.Fill(right,"Граница",15,281,521,1,DeskPalette.Rim);
            var sourceLabel=ui.Label(right,"Источник",15,291,521,29,"",14,true,DeskPalette.Soft);
            var source=ui.Button(right,"Открыть источник недели",15,350,521,46,"Открыть запись",()=>{
                foreach(var entry in profile.History)if(entry.Recap!=null&&entry.Recap.WeekIndex==selected.WeekIndex){
                    selectedResult=entry;returnPage=Page.DiaryWeek;eventPageIndex=0;
                    for(int i=0;i<entry.Recap.Events.Count;i++)if(entry.Recap.Events[i].Id==entry.Recap.InsightEventId){eventPageIndex=i/EventRows;break;}
                    Show(Page.ResultDetail);return;
                }
            });
            var sourceText=ui.Label(right,"Доступность источника",15,320,521,28,"",15,false,DeskPalette.Soft);
            int current=weekIndex;
            void Reveal(int index){
                weekIndex=index;selected=ordered[index];
                DeskWidgets.Set(selectedLabel,"Неделя "+selected.WeekIndex);
                DeskWidgets.Set(facts,"Эфиры: "+selected.CompletedStreams+"   /   Активно: "+Timecode(selected.ActiveSeconds)+"\n"+
                    "Средняя аудитория: "+selected.AverageViewers.ToString("0.0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+"   /   Пик: "+selected.PeakViewers+"\n"+
                    "Донаты: "+StreamRules.Rubles(selected.GrossDonationsRubles)+"   /   Комиссия: "+StreamRules.Rubles(selected.PlatformFeeRubles)+"\n"+
                    "На счёт: "+StreamRules.Rubles(selected.PayoutRubles)+"\nПодписки: +"+selected.NewSubscribers+"   /   −"+selected.LostSubscribers);
                DeskWidgets.Set(gap,(selected.HasHistoricalGap?"Часть старых данных отсутствует. ":"")+(selected.ViewerHistoryComplete?"Новые визиты: ":"Впервые учтённые: ")+selected.NewViewerVisits+"   /   Повторные: "+selected.ReturningViewerVisits+".");
                StreamResult kept=null;foreach(var entry in profile.History)
                    if(entry.Recap!=null&&entry.Recap.WeekIndex==selected.WeekIndex){kept=entry;break;}
                source.interactable=kept!=null;
                DeskWidgets.Set(sourceLabel,kept==null?"ПОДРОБНОСТИ":"ИСТОЧНИК  /  ЭФИР №"+kept.Id);
                string sourceInfo=kept==null?"Эта запись вышла за пределы последних 20.":"Сохранённая хронология этого выпуска.";
                if(kept!=null)foreach(var e in kept.Recap.Events)if(e.Id==kept.Recap.InsightEventId){sourceInfo="Записанное событие "+Timecode(e.Seconds)+". Открыть детали.";break;}
                DeskWidgets.Set(sourceText,sourceInfo);
            }
            for(int k=start;k<end;k++){
                int index=k;var item=ordered[k];float y=42+(k-start)*51;
                var button=ui.Button(left,"Неделя "+item.WeekIndex,13,y,519,46,"",()=>Reveal(index));
                ui.Label(button.transform,"Номер",12,0,142,46,"Неделя "+item.WeekIndex,16,true);
                ui.Fill(button.transform,"Основа",160,20,214,6,DeskPalette.Rim);
                ui.Fill(button.transform,"Количество",160,20,214*item.CompletedStreams/(float)maximum,6,DeskPalette.White);
                ui.Label(button.transform,"Выпусков",382,0,125,46,item.CompletedStreams+" эф.",16,false,DeskPalette.Soft,TextAnchor.MiddleRight);
                var hover=button.gameObject.AddComponent<DeskHoverInfo>();hover.Reveal=()=>Reveal(index);
            }
            var later=ui.Button(left,"Недели позднее",14,352,184,44,"Позднее",()=>{
                weekWindow=Math.Max(0,weekWindow-1);weekIndex=weekWindow*6;Show(Page.DiaryWeek);
            });later.interactable=weekWindow>0;
            ui.Label(left,"Страницы недель",204,352,136,44,(weekWindow+1)+" / "+windows,16,true,DeskPalette.Soft,TextAnchor.MiddleCenter);
            var earlier=ui.Button(left,"Недели раньше",346,352,185,44,"Раньше",()=>{
                weekWindow=Math.Min(windows-1,weekWindow+1);weekIndex=weekWindow*6;Show(Page.DiaryWeek);
            });earlier.interactable=weekWindow+1<windows;
            Reveal(current);
            footerDefault="Неделя = время карьеры, не реальный календарь. Визиты суммируются по эфирам; это не число уникальных людей за неделю.";
        }
    }
}
