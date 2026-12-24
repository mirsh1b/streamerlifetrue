using System;
using System.Collections.Generic;

namespace StreamerLifeTrue
{
    public sealed partial class StreamSession
    {
        private IFormatActivity _formatActivity;
        private ChannelQuestionsRun _formatQuestions;
        private StreamRandom _formatRandom;
        private int _nextQuestionOfferTick,_capturedFormatOutcomes;
        private bool _varietyEligible;
        public IFormatActivity FormatActivity=>_formatActivity;
        public bool UsesFormatActivity=>_formatActivity!=null;
        public bool VarietyBonusApplied { get; private set; }
        public int FormatAnswered=>_formatActivity?.Answered??0;
        public int FormatCorrect=>_formatActivity?.Correct??0;
        public int FormatMissed=>_formatActivity?.Missed??0;
        public int FormatQuestionAnswers=>_formatQuestions?.Answered??0;

        private void InitializeFormats(int seed,IReadOnlyList<StreamResult> history)
        {
            switch(Draft.FormatId)
            {
                case "sound_workshop":_formatActivity=new SoundWorkshopRun(seed);break;
                case "result_review":_formatActivity=new ResultReviewRun(seed,history);break;
                case "channel_questions":
                    _formatQuestions=new ChannelQuestionsRun(seed,history);
                    _formatActivity=_formatQuestions;_formatRandom=new StreamRandom(unchecked(seed^0x2647BCA1));break;
            }
            // Optional soft variety: compare actual recent content, not titles or speculative
            // milestones. Repeating a favorite format carries no mandatory penalty.
            if(history==null)return;
            int realRecent=0;
            foreach(var entry in history)
            {
                if(realRecent>=6)break;
                if(entry?.Recap==null||entry.ElapsedSeconds<StreamRules.MinimumFollowerSeconds||!Meaningful(entry))continue;
                if(realRecent==0)_varietyEligible=entry.Recap.FormatId!=Draft.FormatId;
                realRecent++;
                if(realRecent>=2&&entry.Recap.FormatId==Draft.FormatId)
                {
                    // A recent rotation has already exercised this content; no repeated novelty boost.
                    _varietyEligible=false;break;
                }
            }
        }

        private static bool Meaningful(StreamResult entry)
        {
            if(entry.Recap.FormatId=="contour")return entry.FpsKills>0||entry.FpsRounds>0;
            if(entry.Recap.FormatId=="virtual_entertainment")
            {foreach(var e in entry.Recap.Events)if(e.Kind==BroadcastEventKind.EntertainmentPlayed)return true;return false;}
            return entry.FormatAnswered>0;
        }

        private void ApplyVarietyAfterRealAction()
        {
            if(!_varietyEligible||VarietyBonusApplied)return;
            VarietyBonusApplied=true;
            _audience.AddEngagement(.055);
            _diaryTimeline.Add(BroadcastEventKind.VarietyObserved,_tick);
        }

        private double FormatMomentum
        {
            get
            {
                if(_formatActivity==null)return .10;
                int total=FormatAnswered+FormatMissed;
                if(total==0)return .10;
                // Based on actual accepted answers and missed windows, not time served or fees.
                return StreamRules.Clamp(.12+.68*FormatCorrect/(double)total,.06,.80);
            }
        }
        private void AdvanceActivity()
        {
            if(_formatActivity==null||_formatActivity.IsComplete)return;
            _formatActivity.AdvanceTo(ElapsedSeconds);
            if(_formatQuestions!=null&&!_formatQuestions.IsComplete)
            {
                int current=_formatQuestions.CurrentViewerId;
                if(current>=0&&!_audience.IsActive(current))_formatQuestions.WithdrawViewer(current);
                if(_formatQuestions.Current==null&&_tick>=_nextQuestionOfferTick&&_audience.Count>0)
                {
                    // This is a separate deterministic selection, never an invented user.
                    _nextQuestionOfferTick=_tick+2*StreamRules.TickRate;
                    int viewer=_audience.SelectActive(_formatRandom);
                    if(viewer>=0&&_audience.IsActive(viewer)&&!_chat.IsBanned(viewer)&&
                        _formatQuestions.TryOffer(viewer,AudienceModel.Nick(viewer),_audience.IsReturning(viewer)))
                        _chat.FormatQuestion(_tick,viewer,_formatQuestions.Current.Prompt);
                }
            }
            RecordActivityOutcomes();
        }
        private void RecordActivityOutcomes()
        {
            if(_formatActivity==null)return;
            var outcomes=_formatActivity.Outcomes;
            while(_capturedFormatOutcomes<outcomes.Count)
            {
                var outcome=outcomes[_capturedFormatOutcomes++];
                if(outcome.Option<0)
                {
                    _diaryTimeline.Add(BroadcastEventKind.FormatTaskMissed,_tick,outcome.TaskId);
                    _audience.AddEngagement(-.035);
                }
                else
                {
                    _diaryTimeline.Add(outcome.Correct?BroadcastEventKind.FormatTaskCorrect:BroadcastEventKind.FormatTaskAnswered,
                        _tick,outcome.TaskId);
                    _audience.AddEngagement(outcome.Correct ? .07 : -.035);
                    ApplyVarietyAfterRealAction();
                    if(_formatQuestions!=null)
                        _chat.FormatReply(_tick,_formatQuestions.Current?.Options[outcome.Option].Label);
                }
            }
        }
        internal bool InspectFormatOption(int taskId,int option)
        {
            return !IsComplete&&HostAtDesk&&_formatActivity!=null&&_formatActivity.Inspect(taskId,option);
        }
        internal bool ChooseFormatOption(int taskId,int option)
        {
            if(IsComplete||!HostAtDesk||_formatActivity==null)return false;
            if(_formatQuestions!=null&&!_audience.IsActive(_formatQuestions.CurrentViewerId))
            {
                _formatQuestions.WithdrawViewer(_formatQuestions.CurrentViewerId);RecordActivityOutcomes();return false;
            }
            if(!_formatActivity.Choose(taskId,option))return false;
            RecordActivityOutcomes();return true;
        }
        private void FreezeFormat()
        {
            if(_formatActivity==null)return;
            RecordActivityOutcomes();
            _formatActivity.Freeze();
        }
        internal List<BroadcastFormatOutcome> FinalFormatOutcomes()
        {
            var result=new List<BroadcastFormatOutcome>();
            if(_formatActivity!=null)
                foreach(var outcome in _formatActivity.Outcomes)result.Add(new BroadcastFormatOutcome(outcome));
            return result;
        }
    }
}
