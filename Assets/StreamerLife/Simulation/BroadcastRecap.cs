using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace StreamerLifeTrue
{
    // One immutable supplement to the existing StreamResult. Financial totals remain its single authority.
    [DataContract]
    public sealed class BroadcastRecap
    {
        [DataMember(IsRequired=true)] public string Title { get; private set; }
        [DataMember(IsRequired=true)] public string FormatId { get; private set; }
        [DataMember(IsRequired=true)] public string GoalId { get; private set; }
        [DataMember(IsRequired=true)] public bool GoalAchieved { get; private set; }
        [DataMember(IsRequired=true)] public long StartCareerTick { get; private set; }
        [DataMember(IsRequired=true)] public long EndCareerTick { get; private set; }
        [DataMember(IsRequired=true)] public int DistinctViewers { get; private set; }
        [DataMember(IsRequired=true)] public int NewViewers { get; private set; }
        [DataMember(IsRequired=true)] public int ReturningViewers { get; private set; }
        [DataMember(IsRequired=true)] public bool ViewerHistoryComplete { get; private set; }
        [DataMember(IsRequired=true)] public int PendingAfterSettlementRubles { get; private set; }
        [DataMember(IsRequired=true)] public int WithdrawalThresholdAtSettlementRubles { get; private set; }
        [DataMember(IsRequired=true)] public int WithdrawalFeeAtSettlementRubles { get; private set; }
        [DataMember(IsRequired=true)] public int WithdrawableAfterSettlementRubles { get; private set; }
        [DataMember(IsRequired=true)] public string Insight { get; private set; }
        [DataMember(IsRequired=true)] public int InsightEventId { get; private set; }
        [DataMember(EmitDefaultValue=false)] public bool VarietyBonusApplied { get; private set; }
        [DataMember(Name="FormatOutcomes",EmitDefaultValue=false)] private List<BroadcastFormatOutcome> _formatOutcomes;
        [IgnoreDataMember] private IReadOnlyList<BroadcastFormatOutcome> _formatView;
        public IReadOnlyList<BroadcastFormatOutcome> FormatOutcomes=>_formatOutcomes==null?Array.Empty<BroadcastFormatOutcome>():_formatView??(_formatView=_formatOutcomes.AsReadOnly());
        [DataMember(Name="Events",IsRequired=true)] private List<BroadcastEvent> _events;
        [IgnoreDataMember] private IReadOnlyList<BroadcastEvent> _view;
        public IReadOnlyList<BroadcastEvent> Events=>_view??(_view=_events.AsReadOnly());
        public long SimulatedStartMinute=>BroadcastRules.SimulatedMinute(StartCareerTick);
        public long SimulatedEndMinute=>BroadcastRules.SimulatedMinute(EndCareerTick);
        public int WeekIndex=>BroadcastRules.WeekAtTick(EndCareerTick);

        internal BroadcastRecap(BroadcastDraft draft,StreamResult result,long startCareerTick,int distinct,int returning,
            bool historyComplete,int pending,List<BroadcastEvent> events,List<BroadcastFormatOutcome> formatOutcomes)
        {
            Title=draft.Title;FormatId=draft.FormatId;GoalId=draft.GoalId;
            GoalAchieved=BroadcastRules.GoalAchieved(GoalId,result);
            StartCareerTick=startCareerTick;EndCareerTick=startCareerTick+(long)Math.Round(result.ElapsedSeconds*StreamRules.TickRate);
            DistinctViewers=distinct;ReturningViewers=returning;NewViewers=distinct-returning;
            ViewerHistoryComplete=historyComplete;PendingAfterSettlementRubles=pending;
            WithdrawalThresholdAtSettlementRubles=StreamRules.MinimumWithdrawalRubles;
            WithdrawalFeeAtSettlementRubles=StreamRules.WithdrawalFee(pending);
            WithdrawableAfterSettlementRubles=pending>=WithdrawalThresholdAtSettlementRubles?pending-WithdrawalFeeAtSettlementRubles:0;
            _events=events;_formatOutcomes=formatOutcomes;VarietyBonusApplied=result.FormatVarietyApplied;
            InsightEventId=-1;
            // Each observation is from recorded data, not a guessed reason for audience fluctuations.
            if(result.ElapsedSeconds<StreamRules.MinimumFollowerSeconds)
            {
                Insight="Эфир длился менее 30 секунд. Прирост подписок за такой выпуск не начисляется.";
                InsightEventId=events[events.Count-1].Id;
            }
            else if(TryEvent(BroadcastEventKind.ClippingStarted,out var clip))
            {
                Insight="В эфире зафиксирован перегруз микрофона. Проверь уровень сигнала перед следующим запуском.";
                InsightEventId=clip.Id;
            }
            else if(TryEvent(BroadcastEventKind.CleanMinute,out var clean))
            {
                Insight="Подтверждена минута непрерывно нормального звука.";
                InsightEventId=clean.Id;
            }
            else if(TryEvent(BroadcastEventKind.RoundWon,out var win))
            {
                Insight="Засчитана настоящая победа на арене: "+result.FpsWins+" из "+result.FpsRounds+" раундов.";
                InsightEventId=win.Id;
            }
            else if(TryEvent(BroadcastEventKind.ViewerAnswered,out var answer))
            {
                Insight="Ответы на вопросы зрителей: "+result.Answers+".";
                InsightEventId=answer.Id;
            }
            else if(TryEvent(BroadcastEventKind.FormatTaskCorrect,out var formatCorrect))
            {
                Insight="Верно выполнено заданий: "+result.FormatCorrect+" из "+result.FormatAnswered+" отвеченных.";
                InsightEventId=formatCorrect.Id;
            }
            else if(TryEvent(BroadcastEventKind.FormatTaskMissed,out var formatMissed))
            {
                Insight="Заданий без ответа: "+result.FormatMissed+". Это фактические неотвеченные окна.";
                InsightEventId=formatMissed.Id;
            }
            else if(TryEvent(BroadcastEventKind.EntertainmentPlayed,out var entertainment))
            {
                Insight="В эфире зарегистрирована операция виртуального развлечения; это не донат и не доход канала.";
                InsightEventId=entertainment.Id;
            }
            else if(result.GrossDonationsRubles==0&&result.GrossPaidSubscriptionsRubles==0)
                Insight="В этот раз донатов не было. Доход от эфира не гарантирован.";
            else Insight="Зафиксировано "+DistinctViewers+" разных зрителей за эфир; поддержка учтена в выписке.";
        }
        private bool TryEvent(BroadcastEventKind kind,out BroadcastEvent match)
        {
            foreach(var e in _events)if(e.Kind==kind){match=e;return true;}
            match=null;return false;
        }

        internal bool IsValid(StreamResult result)
        {
            if(result==null||!BroadcastRules.ValidTitle(Title)||!BroadcastRules.IsFormatKnown(FormatId)||
                !BroadcastRules.IsGoalAvailable(FormatId,GoalId)||GoalAchieved!=BroadcastRules.GoalAchieved(GoalId,result)||
                StartCareerTick<0||EndCareerTick<StartCareerTick||EndCareerTick>StreamRules.MaxCareerTicks||
                EndCareerTick-StartCareerTick!=(long)Math.Round(result.ElapsedSeconds*StreamRules.TickRate)||
                DistinctViewers<result.PeakViewers-result.AnonymousPeakViewers||DistinctViewers>StreamRules.MaxViewerIdentity||
                NewViewers<0||ReturningViewers<0||NewViewers+ReturningViewers!=DistinctViewers||
                PendingAfterSettlementRubles<result.PayoutRubles||PendingAfterSettlementRubles>StreamRules.WealthLimit||
                WithdrawalThresholdAtSettlementRubles<1||WithdrawalThresholdAtSettlementRubles>StreamRules.WealthLimit||
                WithdrawalFeeAtSettlementRubles<0||WithdrawalFeeAtSettlementRubles>PendingAfterSettlementRubles||
                (PendingAfterSettlementRubles<WithdrawalThresholdAtSettlementRubles&&WithdrawalFeeAtSettlementRubles!=0)||
                WithdrawableAfterSettlementRubles!=(PendingAfterSettlementRubles>=WithdrawalThresholdAtSettlementRubles?
                    PendingAfterSettlementRubles-WithdrawalFeeAtSettlementRubles:0)||
                string.IsNullOrEmpty(Insight)||Insight.Length>320||_events==null||_events.Count<2||
                _events.Count>BroadcastRules.EventsLimit||InsightEventId<-1||InsightEventId==0||InsightEventId>_events.Count)
                return false;
            if(VarietyBonusApplied!=result.FormatVarietyApplied)return false;
            if(BroadcastRules.IsPracticeFormat(FormatId))
            {
                if(_formatOutcomes==null||_formatOutcomes.Count!=result.FormatAnswered+result.FormatMissed||
                    result.FormatQuestionAnswers!=(FormatId=="channel_questions"?result.FormatAnswered:0))return false;
                int answered=0,correct=0,missed=0,lastTask=0;double previousSecond=-1;
                foreach(var outcome in _formatOutcomes)
                {
                    if(outcome==null||!outcome.IsValid(result)||outcome.TaskId<=lastTask||
                        outcome.AtSeconds<previousSecond)return false;
                    if(outcome.Option<0)missed++;else{answered++;if(outcome.Correct)correct++;}
                    lastTask=outcome.TaskId;previousSecond=outcome.AtSeconds;
                }
                if(answered!=result.FormatAnswered||correct!=result.FormatCorrect||missed!=result.FormatMissed)return false;
            }
            else if(result.FormatAnswered!=0||result.FormatCorrect!=0||result.FormatMissed!=0||
                result.FormatQuestionAnswers!=0||(_formatOutcomes!=null&&_formatOutcomes.Count!=0))return false;
            int finalTick=(int)Math.Round(result.ElapsedSeconds*StreamRules.TickRate);
            int previous=-1,expected=1;
            foreach(var e in _events)
            {
                if(e==null||!e.IsValid(expected++,finalTick)||e.Tick<previous)return false;
                if(e.Kind==BroadcastEventKind.Started&&e.Id!=1||e.Kind==BroadcastEventKind.Ended&&e.Id!=_events.Count)return false;
                if(e.Kind==BroadcastEventKind.CleanMinute&&e.Tick<60*StreamRules.TickRate||
                    e.Kind==BroadcastEventKind.FirstTag&&result.FpsKills<1||
                    e.Kind==BroadcastEventKind.RoundCompleted&&(e.Value<1||e.Value>result.FpsRounds)||
                    e.Kind==BroadcastEventKind.RoundWon&&(e.Value<1||e.Value>result.FpsWins)||
                    e.Kind==BroadcastEventKind.ViewerAnswered&&(e.Value<1||e.Value>result.Answers)||
                    e.Kind==BroadcastEventKind.VarietyObserved&&!VarietyBonusApplied||
                    (e.Kind==BroadcastEventKind.FormatTaskAnswered||e.Kind==BroadcastEventKind.FormatTaskCorrect||e.Kind==BroadcastEventKind.FormatTaskMissed)&&
                    (!BroadcastRules.IsPracticeFormat(FormatId)||e.Value<1||e.Value>4))return false;
                previous=e.Tick;
            }
            return _events[0].Kind==BroadcastEventKind.Started&&_events[0].Tick==0&&
                _events[_events.Count-1].Kind==BroadcastEventKind.Ended&&previous==finalTick;
        }
    }
}
