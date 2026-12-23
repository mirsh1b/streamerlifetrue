using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private int lastQuestion=-1, lastMisses;
        private void BuildLive()
        {
            var s=career.ActiveSession;
            if(s==null){Show(Page.Studio);return;}
            var stats=ui.Label(body,"Счёт и зрители",0,0,1110,49,"",23,true);
            ui.Fill(body,"Рабочий стол игры",0,54,640,447,DeskPalette.Panel);
            Section(body,"НОЧНАЯ СОРТИРОВКА",16,63,402);
            var sequence=ui.Label(body,"Серия",357,64,267,30,"",16,true,DeskPalette.Peach,TextAnchor.MiddleRight);
            belt=DeskWidgets.Box(body,"Движущаяся лента",15,103,609,154).gameObject.AddComponent<ParcelConveyorGraphic>();
            belt.raycastTarget=false;belt.Session=s;belt.ReducedMotion=reduced;lastMisses=s.Misses;
            var instruction=ui.Label(body,"Передняя посылка",16,265,607,40,"",18,true);
            var shapeSet=new[]{ParcelShape.Circle,ParcelShape.Triangle,ParcelShape.Square};
            for(int i=0;i<3;i++){
                var option=shapeSet[i];int key=i+1;float x=15+i*205;
                var btn=ui.Button(body,"Жёлоб · "+option,x,313,196,48,key+"   "+ShapeName(option),()=>TrySort(option));
                var marker=DeskWidgets.Box(btn.transform,"Метка",3,16,15,15).gameObject.AddComponent<DeskSymbol>();marker.Set(option);
            }
            var mix=BuildMixer(body,16,385,605,false);
            var chat=DeskWidgets.Box(body,"Чат",655,54,457,447);
            ui.Fill(chat,"Фон",0,0,457,447,DeskPalette.Base);
            Section(chat,"ЧАТ ЭФИРА",15,8,414);
            var feed=new StreamChatView(ui,chat,15,48,427,181);scrollPage=feed.Page;
            ui.Fill(chat,"Разделитель",15,238,427,1,DeskPalette.Rim);
            var qheader=ui.Label(chat,"Запрос",16,246,425,32,"",16,true,DeskPalette.Iris);
            var qtext=ui.Label(chat,"Вопрос",16,283,425,87,"",18,false,DeskPalette.White,TextAnchor.UpperLeft);
            var answer=ui.Button(chat,"Ответ в чат",15,381,427,48,"Ответить   ·   R",TryAnswer);
            updatePage=()=>{
                var active=career.ActiveSession;
                if(active==null)return;
                DeskWidgets.Set(stats,"Зрители: "+active.Viewers+"      /      "+Timecode(active.ElapsedSeconds)+" из "+Timecode(active.DurationSeconds));
                DeskWidgets.Set(sequence,"Серия: "+active.Streak+"  /  Точно: "+active.Score);
                var parcels=active.Parcels;
                if(parcels.Count==0)DeskWidgets.Set(instruction,"Ожидание следующей посылки");
                else {
                    var item=parcels[0];
                    DeskWidgets.Set(instruction,(item.InWorkZone?"Сейчас:  ":"Подходит:  ")+ShapeName(item.Shape)+(item.IsPractice?"  ·  пробная":""));
                    instruction.color=item.InWorkZone?DeskPalette.Mint:DeskPalette.White;
                }
                if(active.Misses>lastMisses){lastMisses=active.Misses;Hint("Посылка пропущена. Следующая уже в пути.");}
                feed.Sync(active.Chat);
                var q=active.ActiveQuestion;
                answer.interactable=q!=null;
                DeskWidgets.Set(qheader,q==null?"ЗАПРОС ЗРИТЕЛЯ":q.Nick+"  ·  "+Math.Max(0,(int)Math.Ceiling(q.SecondsLeft))+" с");
                DeskWidgets.Set(qtext,q==null?"Когда зритель задаст вопрос, здесь появится ответ.":q.Text);
                if(q!=null&&q.Id!=lastQuestion){lastQuestion=q.Id;Cue("question");}
                mix();
            };
            footerDefault="1 / 2 / 3: сортировать   •   R: ответить   •   Esc: пауза";
        }

        private void TrySort(ParcelShape shape)
        {
            if(page!=Page.Live||suspended)return;
            var s=career.ActiveSession;if(s==null)return;
            if(s.Parcels.Count==0||!s.Parcels[0].InWorkZone){Hint("Подожди, пока посылка окажется под светлой скобой.",1.8f);return;}
            var item=s.Parcels[0];float at=(float)item.Progress;var actual=item.Shape;int before=s.Score;
            if(!career.Sort(shape)){Hint("Это пробная посылка. Выбери такую же метку: "+ShapeName(actual)+".");return;}
            bool good=s.Score>before;
            lastMisses=s.Misses;belt?.MarkSort(at,actual,shape,good);
            Cue(good?"sort":"miss");
            Hint(good?"Верно: "+ShapeName(shape)+(s.Streak>1?"  ·  серия "+s.Streak:""):"Не тот жёлоб. Попробуй на следующей посылке.",1.6f);
            Refresh();
        }

        private void TryAnswer()
        {
            if(page!=Page.Live||suspended||career.ActiveSession?.ActiveQuestion==null)return;
            string response=career.ActiveSession.ActiveQuestion.Reply;
            if(!career.AnswerQuestion()){Fail();return;}
            Cue("answer");Hint("Ты: "+response,4);Refresh();
        }
    }
}
