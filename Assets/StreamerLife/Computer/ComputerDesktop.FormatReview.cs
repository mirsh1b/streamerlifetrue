using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private void BuildFormatReview()
        {
            var result=selectedResult;var recap=result?.Recap;
            if(recap==null||!BroadcastRules.IsPracticeFormat(recap.FormatId)){Show(Page.Result);return;}
            Section(body,"АРХИВ  /  ЭФИР №"+result.Id,0,0,1110);
            Title(body,"Результаты формата",0,25,1090);
            var left=DeskWidgets.Box(body,"Ответы",0,88,589,410);
            ui.Fill(left,"Фон",0,0,589,410,DeskPalette.Base);
            Section(left,"ФАКТИЧЕСКИЕ РЕШЕНИЯ",15,2,557);
            Metric(left,15,32,175,"Ответы",result.FormatAnswered.ToString());
            Metric(left,206,32,175,"Верно",result.FormatCorrect.ToString());
            Metric(left,398,32,175,"Пропущено",result.FormatMissed.ToString());
            ui.Fill(left,"Линия",14,127,561,1,DeskPalette.Rim);
            var right=DeskWidgets.Box(body,"Подробность ответа",606,88,506,410);
            ui.Fill(right,"Фон",0,0,506,410,DeskPalette.Base);
            Section(right,"ОПИСАНИЕ РЕШЕНИЯ",14,2,478);
            var status=ui.Label(right,"Статус",14,37,478,54,"",23,true);
            RectTransform noteHost=DeskWidgets.Box(right,"Текст подробностей",14,100,478,185);
            DeskScrollableNote activeNote=null;
            ui.Fill(right,"Линия",14,292,478,1,DeskPalette.Rim);
            var source=ui.Label(right,"Источник",14,303,478,92,"",15,false,DeskPalette.Soft,TextAnchor.UpperLeft);
            var outcomes=recap.FormatOutcomes;
            void Reveal(BroadcastFormatOutcome entry)
            {
                DeskWidgets.Set(status,entry.Option<0?"Окно ответа завершилось":entry.Correct?"Верное решение":"Другое решение");
                foreach(Transform child in noteHost){child.gameObject.SetActive(false);Destroy(child.gameObject);}
                activeNote=new DeskScrollableNote(ui,noteHost,0,0,478,185,entry.Feedback);scrollPage=activeNote.Page;
                string detail="Время записи: "+Timecode(entry.AtSeconds)+".";
                if(entry.SourceStreamId>0&&entry.SourceEventId>0){
                    detail+=" Источник: эфир №"+entry.SourceStreamId+", событие №"+entry.SourceEventId+".";
                    StreamResult previous=null;
                    foreach(var prior in career.Profile.History)if(prior.Id==entry.SourceStreamId){previous=prior;break;}
                    if(previous?.Recap!=null){
                        foreach(var e in previous.Recap.Events)if(e.Id==entry.SourceEventId){detail+=" "+e.Text;break;}
                    }else detail+=" Подробность исходного эфира больше не хранится.";
                }
                DeskWidgets.Set(source,detail);
            }
            if(outcomes.Count==0){
                ui.Label(left,"Нет результатов",15,164,558,134,"В этом выпуске не записано ни одного завершённого задания.",22,true);
                DeskWidgets.Set(status,"Нет данных");
                activeNote=new DeskScrollableNote(ui,noteHost,0,0,478,185,"Если в эфире не было вопроса или окно решения не наступило, здесь не появится выдуманный ответ.");scrollPage=activeNote.Page;
            }else{
                for(int i=0;i<outcomes.Count;i++){
                    var outcome=outcomes[i];float y=136+i*65;
                    var row=ui.Button(left,"Решение "+outcome.TaskId,14,y,561,58,"",()=>Reveal(outcome));
                    ui.Label(row.transform,"Время",10,0,105,58,Timecode(outcome.AtSeconds),17,true);
                    ui.Label(row.transform,"Решение",117,0,420,58,outcome.Option<0?"Пропущено":outcome.Correct?"Верное решение":"Другой ответ",17,true,
                        outcome.Option<0?DeskPalette.Soft:DeskPalette.White);
                    var hover=row.gameObject.AddComponent<DeskHoverInfo>();hover.Reveal=()=>Reveal(outcome);
                    if(i==0){preferredFocus=row;Reveal(outcome);}
                }
            }
            footerDefault="Здесь только сохранённые результаты формата, без повторного начисления и без выдуманной видеозаписи.";
        }
    }
}
