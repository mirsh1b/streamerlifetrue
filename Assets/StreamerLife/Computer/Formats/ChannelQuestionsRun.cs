using System;
using System.Collections.Generic;

namespace StreamerLifeTrue
{
    // Questions only originate from current, real simulated viewer identities supplied by
    // StreamSession. No anonymous filler, fake crowd, promised record or second economy.
    public sealed class ChannelQuestionsRun : IFormatActivity
    {
        public const int QuestionsSeconds=72;
        public const int OfferSeconds=14;
        private const int MaxQuestions=4;
        private readonly List<FormatOutcome> outcomes=new List<FormatOutcome>();
        private readonly IReadOnlyList<FormatOutcome> readOnlyOutcomes;
        private readonly HashSet<int> invited=new HashSet<int>();
        private readonly StreamResult recent;
        private readonly int recordedBestKills,recordedBestWins;
        private FormatRandom rng;
        private FormatTask current;
        private int offered,currentViewer,questionSerial;
        private bool frozen,answered;
        private double nextAllowed;
        public ChannelQuestionsRun(int seed,IReadOnlyList<StreamResult> history)
        {
            rng=new FormatRandom(seed);readOnlyOutcomes=outcomes.AsReadOnly();
            int maxKills=0,maxWins=0;
            if(history!=null)foreach(var entry in history)
            {
                if(entry==null||entry.Id<=0)continue;
                if(recent==null)recent=entry;
                maxKills=Math.Max(maxKills,entry.FpsKills);maxWins=Math.Max(maxWins,entry.FpsWins);
            }
            recordedBestKills=maxKills;recordedBestWins=maxWins;
        }
        public int DurationSeconds=>QuestionsSeconds;
        public FormatTask Current=>IsComplete?null:current;
        public int CurrentViewerId=>Current==null?-1:currentViewer;
        public bool CurrentAnswered=>answered;
        public double ElapsedSeconds {get;private set;}
        public double SecondsLeft=>Current==null?0:Math.Max(0,current.End-ElapsedSeconds);
        public int Answered {get;private set;}
        public int Correct {get;private set;}
        public int Missed {get;private set;}
        public bool IsComplete=>frozen||ElapsedSeconds>=DurationSeconds;
        public bool CanChoose=>Current!=null&&!answered;
        public int InspectedMask=>0;
        public IReadOnlyList<FormatOutcome> Outcomes=>readOnlyOutcomes;
        public bool TryOffer(int viewerId,string nick,bool returning)
        {
            // The domain (not the UI) validates IsActive(viewerId) and returning identity before
            // calling. Without that caller supplying a real identity no question exists at all.
            if(IsComplete||current!=null||viewerId<0||string.IsNullOrWhiteSpace(nick)||nick.Length>48||
                invited.Contains(viewerId)||offered>=MaxQuestions||ElapsedSeconds<nextAllowed||DurationSeconds-ElapsedSeconds<OfferSeconds)return false;
            foreach(char c in nick)if(char.IsControl(c))return false;
            var options=new List<int>{0};if(recent!=null)options.Add(1);if(recordedBestKills>0)options.Add(2);if(recordedBestWins>0)options.Add(3);
            int kind=returning&&recent!=null&&offered==0?1:options[rng.Next(options.Count)];
            string ask,evidence,yes,no,why,wrong;
            switch(kind)
            {
                case 1:
                    ask=returning?"Снова заглянул. Как закончился последний сохранённый выпуск?":"Какой был итог прошлого выпуска?";
                    evidence="Эфир №"+recent.Id+": "+recent.PayoutRubles+" ₽ зачислено на баланс платформы по итогу (после комиссии), подписок +"+recent.NewSubscribers+".";
                    yes="В итогах "+recent.PayoutRubles+" ₽ после комиссии. Доход не гарантирован.";
                    no="За следующий эфир мне гарантирована такая же выплата.";
                    why="Ответ совпадает с реальной выпиской и не обещает доход.";wrong="История показывает только прошедший расчёт, а не обещание следующего дохода.";break;
                case 2:
                    ask="Сколько выбиваний было лучшим результатом среди сохранённых эфиров КОНТУРА?";
                    evidence="Журнал сохранил максимум "+recordedBestKills+" выбиваний.";
                    yes="В записях максимум "+recordedBestKills+".";no="В записях максимум "+(recordedBestKills+1)+".";
                    why="Назван действительный максимум сохранённых выпусков.";wrong="Такого результата в сохранённых выпусках нет.";break;
                case 3:
                    ask="Какой максимум выигранных раундов за один из сохранённых эфиров?";
                    evidence="Подтверждённый максимум побед: "+recordedBestWins+".";
                    yes="Максимум "+recordedBestWins+" побед.";no="Максимум "+(recordedBestWins+1)+" побед.";
                    why="Ответ соответствует фактическим результатам.";wrong="В журнале нет подтверждения названному максимуму.";break;
                default:
                    ask=returning?"Снова заглянул. Что сегодня в эфире?":"Что за формат сегодня?";
                    evidence="Сейчас открыт формат «Вопросы каналу». Не разыгрывается матч и нет обещанной выплаты.";
                    yes="Сейчас коротко обсуждаю вопросы канала.";no="Сейчас идёт новый раунд КОНТУРА.";
                    why="Ты ответил про фактически запущенный формат.";wrong="Сейчас не запущена игровая арена.";break;
            }
            var good=new FormatOption(yes,"Ответ по фактическому контексту.",null,true,why);
            var bad=new FormatOption(no,"Проверь, подтверждается ли это событием.",null,false,wrong);
            bool swap=rng.Next(2)==1;
            currentViewer=viewerId;invited.Add(viewerId);offered++;answered=false;
            current=new FormatTask(++questionSerial,nick,ask,evidence,false,ElapsedSeconds,ElapsedSeconds+OfferSeconds,swap?bad:good,swap?good:bad);
            return true;
        }
        public void AdvanceTo(double activeElapsed)
        {
            if(frozen||double.IsNaN(activeElapsed)||double.IsInfinity(activeElapsed)||activeElapsed<=ElapsedSeconds)return;
            ElapsedSeconds=Math.Min(DurationSeconds,activeElapsed);
            if(current!=null&&ElapsedSeconds>=current.End)Close(current.End,"Зритель не получил ответ до конца окна.");
        }
        public void WithdrawViewer(int viewerId)
        {if(current!=null&&viewerId==currentViewer)Close(ElapsedSeconds,"Зритель ушёл до ответа.");}
        private void Close(double at,string reason)
        {
            if(!answered){Missed++;outcomes.Add(new FormatOutcome(current.Id,at,-1,false,reason));}
            current=null;answered=false;currentViewer=-1;nextAllowed=ElapsedSeconds+3.0;
        }
        public bool Inspect(int taskId,int option)=>false;
        public bool Choose(int taskId,int option)
        {
            if(!CanChoose||current.Id!=taskId||option<0||option>1)return false;
            var selected=current.Options[option];answered=true;Answered++;if(selected.Appropriate)Correct++;
            outcomes.Add(new FormatOutcome(current.Id,ElapsedSeconds,option,selected.Appropriate,selected.Explanation,selected.SourceStreamId,selected.SourceEventId));return true;
        }
        public void Freeze(){frozen=true;}
    }
}
