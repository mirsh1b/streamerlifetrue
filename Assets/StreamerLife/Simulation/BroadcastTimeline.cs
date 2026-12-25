using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace StreamerLifeTrue
{
    public enum BroadcastEventKind
    {
        Started=0,CleanMinute=1,FirstTag=2,RoundCompleted=3,RoundWon=4,
        ViewerAnswered=5,ClippingStarted=6,Ended=7,EntertainmentPlayed=8,
        FormatTaskAnswered=9,FormatTaskCorrect=10,FormatTaskMissed=11,VarietyObserved=12,SceneChanged=13,CameraStateChanged=14,StudioPartnerDisclosed=15
    }

    [DataContract]
    public sealed class BroadcastEvent
    {
        [DataMember(IsRequired=true)] public int Id { get; private set; }
        [DataMember(IsRequired=true)] public BroadcastEventKind Kind { get; private set; }
        [DataMember(IsRequired=true)] public int Tick { get; private set; }
        [DataMember] public int Value { get; private set; }
        [DataMember(EmitDefaultValue=false)] public long ReferenceId { get; private set; }
        public double Seconds=>Tick/(double)StreamRules.TickRate;
        public string Text
        {
            get
            {
                switch(Kind)
                {
                    case BroadcastEventKind.Started:return "Эфир начался.";
                    case BroadcastEventKind.CleanMinute:return "Минута подряд с нормальным уровнем звука.";
                    case BroadcastEventKind.FirstTag:return "Первое подтверждённое выбивание на арене.";
                    case BroadcastEventKind.RoundCompleted:return "Завершён раунд №"+Value+".";
                    case BroadcastEventKind.RoundWon:return "Победа на арене №"+Value+".";
                    case BroadcastEventKind.ViewerAnswered:return "Ответ зрителю №"+Value+".";
                    case BroadcastEventKind.ClippingStarted:return "Зафиксирован перегруз микрофона.";
                    case BroadcastEventKind.Ended:return "Эфир завершён.";
                    case BroadcastEventKind.FormatTaskAnswered:return "Ответ на задание формата №"+Value+".";
                    case BroadcastEventKind.FormatTaskCorrect:return "Верно выполнено задание формата №"+Value+".";
                    case BroadcastEventKind.FormatTaskMissed:return "Задание формата №"+Value+" осталось без ответа.";
                    case BroadcastEventKind.VarietyObserved:return "Зафиксирован реальный переход к другому содержанию эфира.";
                    case BroadcastEventKind.SceneChanged:return "Выбрана сцена: "+(Value==0?"Игра":Value==1?"Картинка в картинке":"Комната")+".";
                    case BroadcastEventKind.StudioPartnerDisclosed:return "Открыто объявлен рекламный партнёр. Договор №"+ReferenceId+".";
                    case BroadcastEventKind.CameraStateChanged:return Value==1?"Виртуальный видеовход включён.":"Виртуальный видеовход выключен.";
                    case BroadcastEventKind.EntertainmentPlayed:
                        return "Виртуальное развлечение: "+(Value==1?"рулетка":Value==2?"автомат":"коллекция")+"; операция №"+ReferenceId+" сохранена.";
                    default:return "Событие эфира.";
                }
            }
        }
        internal BroadcastEvent(int id,BroadcastEventKind kind,int tick,int value,long referenceId=0)
        {Id=id;Kind=kind;Tick=tick;Value=value;ReferenceId=referenceId;}
        internal bool IsValid(int id,int finalTick) => Id==id&&Tick>=0&&Tick<=finalTick&&
            Enum.IsDefined(typeof(BroadcastEventKind),Kind)&&Value>=0&&Value<=2000&&
            (Kind==BroadcastEventKind.EntertainmentPlayed?ReferenceId>0&&Value>=1&&Value<=3:Kind==BroadcastEventKind.StudioPartnerDisclosed?ReferenceId>0&&Value==0:ReferenceId==0)&&
            (Kind!=BroadcastEventKind.SceneChanged||Value<=2)&&(Kind!=BroadcastEventKind.CameraStateChanged||Value<=1);
    }

    // Capture only real accepted gameplay transitions. No per-shot log bloat or extra RNG.
    internal sealed class BroadcastTimeline
    {
        private readonly List<BroadcastEvent> _events=new List<BroadcastEvent>();
        private IReadOnlyList<BroadcastEvent> _view;
        private int _cleanTicks;
        private bool _ended;
        internal BroadcastTimeline(bool startsClipping)
        {
            Add(BroadcastEventKind.Started,0);
            if(startsClipping)Add(BroadcastEventKind.ClippingStarted,0);
        }
        internal IReadOnlyList<BroadcastEvent> Events=>_view??(_view=_events.AsReadOnly());
        internal void AudioTick(int tick,MicQuality quality)
        {
            if(quality==MicQuality.Normal)
            {
                _cleanTicks++;
                if(_cleanTicks==60*StreamRules.TickRate)Add(BroadcastEventKind.CleanMinute,tick);
            }
            else _cleanTicks=0;
        }
        internal void Add(BroadcastEventKind kind,int tick,int value=0,long referenceId=0)
        {
            if(_ended)return;
            if(kind==BroadcastEventKind.Ended){_ended=true;_events.Add(new BroadcastEvent(_events.Count+1,kind,tick,value,referenceId));return;}
            if(_events.Count>=BroadcastRules.EventsLimit-1)return; // reserve completion
            int limit=kind==BroadcastEventKind.RoundCompleted||kind==BroadcastEventKind.RoundWon||
                kind==BroadcastEventKind.ViewerAnswered||kind==BroadcastEventKind.ClippingStarted||kind==BroadcastEventKind.EntertainmentPlayed||
                kind==BroadcastEventKind.FormatTaskAnswered||kind==BroadcastEventKind.FormatTaskCorrect||kind==BroadcastEventKind.FormatTaskMissed||
                kind==BroadcastEventKind.SceneChanged||kind==BroadcastEventKind.CameraStateChanged?2:1;
            int count=0;foreach(var e in _events)if(e.Kind==kind)count++;
            if(count>=limit)return;
            _events.Add(new BroadcastEvent(_events.Count+1,kind,tick,value,referenceId));
        }
        internal List<BroadcastEvent> Finish(int elapsedTick)
        {
            Add(BroadcastEventKind.Ended,elapsedTick);
            return new List<BroadcastEvent>(_events);
        }
    }
}
