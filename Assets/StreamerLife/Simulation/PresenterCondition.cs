using System;
namespace StreamerLifeTrue
{
    // The host can always stream. Only strong hunger/exhaustion affect visible delivery.
    // No money multiplier, equipment restriction or changes to the actual arena player input.
    public readonly struct PresenterCondition
    {
        public double Strain{get;}
        public bool Exhausted{get;}
        public bool Hungry{get;}
        public PresenterCondition(double energy,double hunger)
        {
            double rest=StreamRules.Clamp((.22-energy)/.22,0,1),meal=StreamRules.Clamp((hunger-.80)/.20,0,1);
            Exhausted=rest>0;Hungry=meal>0;Strain=Math.Min(1,Math.Max(rest,meal)+.20*Math.Min(rest,meal));
        }
        public string Notice=>Exhausted&&Hungry?"Сильная усталость и голод: подача замедлилась. Можно поесть сейчас, поспать — после эфира.":
            Exhausted?"Сильная усталость: труднее поддерживать темп. Можно продолжать; сон поможет восстановиться.":
            Hungry?"Сильный голод: труднее поддерживать темп. Поешь из холодильника; эфир не прервётся.":string.Empty;
    }
    public sealed partial class StreamSession
    {
        private PresenterCondition _host;
        private int _lastActualAnswer=-100000;
        public string HostConditionNotice=>_host.Notice;
        public double PresenterStrain=>_host.Strain;
        public double HostAnswerWaitSeconds=>_host.Strain<=0?0:Math.Max(0,(_lastActualAnswer+28.0*_host.Strain*StreamRules.TickRate-_tick)/StreamRules.TickRate);
        internal void SetHostNeeds(double energy,double hunger){if(StreamRules.IsFinite(energy)&&StreamRules.IsFinite(hunger))_host=new PresenterCondition(energy,hunger);}
    }
    public sealed partial class CareerService
    {
        public string HostConditionNotice=>HasSave?new PresenterCondition(Energy01,Hunger01).Notice:string.Empty;
        private void RefreshHostCondition(){ActiveSession?.SetHostNeeds(Energy01,Hunger01);}
    }
}
