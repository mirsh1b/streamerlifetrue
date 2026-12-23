using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private const int EventRows=5;
        private void BuildRecapDetail()
        {
            var result=selectedResult;
            if(result==null){Show(Page.Journal);return;}
            var recap=result.Recap;
            Section(body,"АРХИВ  /  ЭФИР №"+result.Id,0,0,1040);
            Title(body,"Подробности эфира",0,25,1090);
            var events=DeskWidgets.Box(body,"Лента событий",0,88,655,410);
            ui.Fill(events,"Фон",0,0,655,410,DeskPalette.Base);
            Section(events,"ХРОНОЛОГИЯ",16,5,623);
            var summary=DeskWidgets.Box(body,"Сведения",671,88,441,410);
            ui.Fill(summary,"Фон",0,0,441,410,DeskPalette.Base);
            Section(summary,"ПАСПОРТ ВЫПУСКА",16,5,409);
            var nameView=new DeskScrollableNote(ui,summary,16,40,409,76,recap?.Title??("Эфир №"+result.Id));
            ui.Label(summary,"Контекст",16,121,409,101,recap==null?
                "Ранняя запись. Журнал событий ещё не вёлся.":
                OptionName(BroadcastRules.Formats,recap.FormatId)+"   /   "+Timecode(result.ElapsedSeconds)+"\nИгровая неделя "+recap.WeekIndex,17,false,DeskPalette.Soft);
            if(recap!=null&&recap.GoalId!="none"){
                ui.Label(summary,"Личный план",16,228,409,62,
                    OptionName(BroadcastRules.Goals,recap.GoalId)+": "+(recap.GoalAchieved?"наблюдение выполнено":"без отметки выполнения"),16,false,DeskPalette.Soft);
            }else ui.Label(summary,"План",16,228,409,62,"Свободный выпуск. Обязательных заданий нет.",16,false,DeskPalette.Soft);
            ui.Fill(summary,"Граница",16,299,409,1,DeskPalette.Rim);
            var evidence=ui.Label(summary,"Подробность события",16,307,409,89,recap?.Insight??result.Summary,16,false,DeskPalette.White);
            int total=recap?.Events?.Count??0;
            int pages=Math.Max(1,(total+EventRows-1)/EventRows);
            eventPageIndex=Math.Clamp(eventPageIndex,0,pages-1);
            if(total==0)ui.Label(events,"Нет события",16,80,623,138,"Подробная хронология для этой записи отсутствует. Мы не придумываем события прошлых эфиров.",20,false,DeskPalette.Soft);
            else {
                int start=eventPageIndex*EventRows;
                for(int i=0;i<EventRows&&start+i<total;i++){
                    var item=recap.Events[start+i];float y=40+i*59;
                    bool source=recap.InsightEventId==item.Id;
                    var row=ui.Button(events,"Событие "+item.Id,14,y,627,53,"",()=>DeskWidgets.Set(evidence,Timecode(item.Seconds)+"   /   "+item.Text));
                    ui.Label(row.transform,"Время",11,0,78,52,Timecode(item.Seconds),17,true);
                    ui.Label(row.transform,"Тип",96,0,515,52,item.Text,16,source,source?DeskPalette.White:DeskPalette.Soft);
                    if(source)ui.Fill(row.transform,"Источник наблюдения",0,0,3,53,DeskPalette.Mint);
                    var hover=row.gameObject.AddComponent<DeskHoverInfo>();hover.Reveal=()=>DeskWidgets.Set(evidence,Timecode(item.Seconds)+"   /   "+item.Text);
                }
            }
            var prev=ui.Button(events,"События назад",14,353,182,43,"Назад",()=>{eventPageIndex=Math.Max(0,eventPageIndex-1);Show(Page.ResultDetail);});
            prev.interactable=eventPageIndex>0;
            ui.Label(events,"Страница",200,353,252,43,(eventPageIndex+1)+" / "+pages,17,true,DeskPalette.White,TextAnchor.MiddleCenter);
            var next=ui.Button(events,"События дальше",459,353,182,43,"Дальше",()=>{eventPageIndex=Math.Min(pages-1,eventPageIndex+1);Show(Page.ResultDetail);});
            next.interactable=eventPageIndex+1<pages;
            scrollPage=nameView.Page;
            footerDefault="Наведи курсор или выбери событие клавиатурой для деталей. Только записанные факты; это не полный лог чата.";
        }

        private string SingleLineTitle(Text label,string value)
        {
            // Titles can be 72 UTF-16 chars, including long words. Never cut an arbitrary scalar or
            // show half a glyph: exact text remains in the details panel/authoring field.
            label.horizontalOverflow=HorizontalWrapMode.Overflow;label.resizeTextForBestFit=false;
            label.text=value??"";
            if(label.preferredWidth<=label.rectTransform.rect.width+.5f)return label.text;
            var ends=System.Globalization.StringInfo.ParseCombiningCharacters(label.text);
            string original=label.text;
            int low=0,high=ends.Length-1,fit=0;
            while(low<=high){
                int middle=(low+high)/2;label.text=original.Substring(0,ends[middle])+"…";
                if(label.preferredWidth<=label.rectTransform.rect.width+.5f){fit=middle;low=middle+1;}
                else high=middle-1;
            }
            label.text=ends.Length>0?original.Substring(0,ends[fit])+"…":"…";return label.text;
        }
    }

    internal sealed class DeskHoverInfo : MonoBehaviour,IPointerEnterHandler,ISelectHandler
    {
        internal Action Reveal;
        public void OnPointerEnter(PointerEventData e)=>Reveal?.Invoke();
        public void OnSelect(BaseEventData e)=>Reveal?.Invoke();
    }
}
