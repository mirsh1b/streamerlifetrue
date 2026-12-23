using System;
using System.Collections.Generic;

namespace StreamerLifeTrue
{
    /// <summary>One finite sequence of action windows on the existing stream's authoritative active elapsed time.</summary>
    public class TimedFormatActivity : IFormatActivity
    {
        private readonly FormatTask[] tasks;
        private readonly List<FormatOutcome> outcomes=new List<FormatOutcome>();
        private readonly IReadOnlyList<FormatOutcome> readOnlyOutcomes;
        private int cursor,inspected;
        private bool answered,frozen;
        internal TimedFormatActivity(int duration,FormatTask[] tasks)
        {
            if(duration<=0||tasks==null||tasks.Length==0)throw new ArgumentException("Invalid format schedule");
            this.tasks=(FormatTask[])tasks.Clone();DurationSeconds=duration;
            double previous=0;var ids=new HashSet<int>();
            foreach(var task in this.tasks)
            {
                if(task==null||task.Start<previous||task.End>duration||!ids.Add(task.Id))throw new ArgumentException("Overlapping, invalid or duplicate format task");
                previous=task.End;
            }
            readOnlyOutcomes=outcomes.AsReadOnly();
        }
        public int DurationSeconds { get; }
        public double ElapsedSeconds { get; private set; }
        public FormatTask Current=>!IsComplete&&cursor<tasks.Length&&ElapsedSeconds>=tasks[cursor].Start?tasks[cursor]:null;
        public double SecondsLeft=>Current==null?0:Math.Max(0,Current.End-ElapsedSeconds);
        public int Answered { get; private set; }
        public int Correct { get; private set; }
        public int Missed { get; private set; }
        public bool IsComplete=>frozen||ElapsedSeconds>=DurationSeconds;
        public int InspectedMask=>inspected;
        public bool CanChoose=>Current!=null&&!answered&&(!Current.RequiresComparison||inspected==3);
        public IReadOnlyList<FormatOutcome> Outcomes=>readOnlyOutcomes;
        public void AdvanceTo(double activeElapsed)
        {
            // Focus loss, menu pause, backwards time and NaN cannot create fictitious actions.
            if(frozen||double.IsNaN(activeElapsed)||double.IsInfinity(activeElapsed)||activeElapsed<=ElapsedSeconds)return;
            ElapsedSeconds=Math.Min(DurationSeconds,activeElapsed);
            while(cursor<tasks.Length&&ElapsedSeconds>=tasks[cursor].End)
            {
                var previous=tasks[cursor++];
                if(!answered){Missed++;outcomes.Add(new FormatOutcome(previous.Id,previous.End,-1,false,"Окно ответа завершилось без выбора."));}
                answered=false;inspected=0;
            }
        }
        public bool Inspect(int taskId,int option)
        {
            // Replaying is allowed, but never produces more than an idempotent inspection bit.
            var task=Current;
            if(task==null||task.Id!=taskId||option<0||option>1||answered)return false;
            inspected|=1<<option;return true;
        }
        public bool Choose(int taskId,int option)
        {
            var task=Current;
            if(task==null||task.Id!=taskId||option<0||option>1||!CanChoose)return false;
            var choice=task.Options[option];answered=true;Answered++;
            if(choice.Appropriate)Correct++;
            outcomes.Add(new FormatOutcome(task.Id,ElapsedSeconds,option,choice.Appropriate,choice.Explanation,choice.SourceStreamId,choice.SourceEventId));
            return true;
        }
        public void Freeze()
        {
            // Early stop retains the real outcomes and elapsed misses. Unstarted future tasks are
            // not inserted as failures, completions or reward events. A finished activity is immutable.
            frozen=true;
        }
    }
}
