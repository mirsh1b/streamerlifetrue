using System;
using System.Collections.Generic;
using System.Globalization;

namespace StreamerLifeTrue
{
    /// <summary>A text analysis of actual persisted events, explicitly not a gameplay replay.</summary>
    public sealed class ResultReviewRun : TimedFormatActivity
    {
        public const int ReviewSeconds=72;
        public ResultReviewRun(int seed,IReadOnlyList<StreamResult> history):base(ReviewSeconds,Build(seed,history)){}
        public static bool IsAvailable(IReadOnlyList<StreamResult> history)=>ReadMoments(history).Count>0;
        private sealed class Moment
        {
            internal StreamResult Result;
            internal BroadcastEvent Event;
            internal string At=>TimeSpan.FromSeconds(Event.Seconds).ToString(@"mm\:ss",CultureInfo.InvariantCulture)+" • эфир №"+Result.Id;
        }
        private static List<Moment> ReadMoments(IReadOnlyList<StreamResult> history)
        {
            var moments=new List<Moment>();if(history==null)return moments;
            // A newer non-Contour episode must not hide a prior actual match, and a legacy
            // summary without persisted events cannot be passed off as a replay/timeline.
            foreach(var r in history)
            {
                if(r?.Recap?.FormatId!="contour"||r.Recap.Events==null)continue;
                foreach(var e in r.Recap.Events)
                {
                    if(e==null)continue;
                    if(e.Kind==BroadcastEventKind.FirstTag&&r.FpsKills>0 ||
                        e.Kind==BroadcastEventKind.RoundCompleted&&e.Value>0&&e.Value<=r.FpsRounds ||
                        e.Kind==BroadcastEventKind.RoundWon&&e.Value>0&&e.Value<=r.FpsWins)
                        moments.Add(new Moment{Result=r,Event=e});
                }
                if(moments.Count>0)break;
            }
            return moments;
        }
        private static FormatTask[] Build(int seed,IReadOnlyList<StreamResult> history)
        {
            var events=ReadMoments(history);if(events.Count==0)throw new InvalidOperationException("Нет сохранённых событий КОНТУРА для разбора.");
            var rng=new FormatRandom(seed);var order=events.ToArray();rng.Shuffle(order);
            int count=Math.Min(3,order.Length);var result=new FormatTask[count];
            for(int i=0;i<count;i++)
            {
                var moment=order[i];string focus,good,bad,reason,incorrect;
                switch(moment.Event.Kind)
                {
                    case BroadcastEventKind.FirstTag:focus="Первые успешные действия";good="Отметить первое подтверждённое выбивание.";bad="Назвать первое выбивание выигранным раундом.";reason="Выбивание действительно записано; оно не доказывает победу во всём раунде.";incorrect="Запись подтверждает выбивание, а не победу в раунде.";break;
                    case BroadcastEventKind.RoundWon:focus="Подтверждённая победа";good="Рассказать о реально выигранном раунде №"+moment.Event.Value+" по числу побед.";bad="Объявить результат гарантией побед во всех будущих матчах.";reason="Запись подтверждает конкретную победу. Следующие матчи остаются открытыми.";incorrect="Одна победа не даёт обещания о следующих матчах.";break;
                    default:focus="Завершение раунда";good="Обсудить завершённый раунд №"+moment.Event.Value+" без выдуманного результата.";bad="Назвать каждый завершённый раунд выигранным.";reason="Завершение раунда — факт. Отдельная запись победы или итоговый счёт подтверждают победы.";incorrect="Само завершение не является подтверждением победы.";break;
                }
                var valid=new FormatOption(good,moment.At+"\n"+moment.Event.Text,null,true,reason,moment.Result.Id,moment.Event.Id);
                // When possible, contrast two *real* moments with truthful explanations of their
                // own facts. Only one addresses the announced topic. With a single kind, contrast
                // its supported interpretation with an overclaim of that same recorded moment.
                Moment other=null;
                foreach(var candidate in order)
                    if(candidate.Event.Kind!=moment.Event.Kind){other=candidate;break;}
                if(other!=null)
                {
                    switch(other.Event.Kind)
                    {
                        case BroadcastEventKind.FirstTag:bad="Отметить первое подтверждённое выбивание.";break;
                        case BroadcastEventKind.RoundWon:bad="Рассказать о подтверждённой победе №"+other.Event.Value+".";break;
                        default:bad="Обсудить завершение раунда №"+other.Event.Value+".";break;
                    }
                    incorrect="Этот момент действительно был, но объясняет другую тему эфира.";
                }
                else other=moment;
                var wrong=new FormatOption(bad,other.At+"\n"+other.Event.Text,null,false,incorrect,other.Result.Id,other.Event.Id);
                bool swap=rng.Next(2)==1;
                string evidence="Журнал: выбиваний "+moment.Result.FpsKills+", побед "+moment.Result.FpsWins+"/"+moment.Result.FpsRounds+". Есть только события, не видеоповтор.";
                result[i]=new FormatTask(i+1,focus,"Какой сохранённый момент и объяснение подходят этому разбору?",evidence,false,
                    i*(double)ReviewSeconds/count,(i+1)*(double)ReviewSeconds/count,swap?wrong:valid,swap?valid:wrong);
            }
            return result;
        }
    }
}
