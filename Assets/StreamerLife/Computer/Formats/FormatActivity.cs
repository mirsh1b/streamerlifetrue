using System;
using System.Collections.Generic;

namespace StreamerLifeTrue
{
    // StreamSession owns the elapsed clock and the activity. UI only reads and commits one action.
    public interface IFormatActivity
    {
        int DurationSeconds { get; }
        FormatTask Current { get; }
        double ElapsedSeconds { get; }
        double SecondsLeft { get; }
        int Answered { get; }
        int Correct { get; }
        int Missed { get; }
        bool IsComplete { get; }
        bool CanChoose { get; }
        int InspectedMask { get; }
        IReadOnlyList<FormatOutcome> Outcomes { get; }
        void AdvanceTo(double activeElapsed);
        bool Inspect(int taskId,int option);
        bool Choose(int taskId,int option);
        void Freeze();
    }

    public sealed class FormatOption
    {
        public string Label { get; }
        public string Evidence { get; }
        public string ClipId { get; }
        public int SourceStreamId { get; }
        public int SourceEventId { get; }
        internal bool Appropriate { get; }
        internal string Explanation { get; }
        internal FormatOption(string label,string evidence,string clipId,bool appropriate,string explanation,int sourceStreamId=0,int sourceEventId=0)
        {
            Label=label;Evidence=evidence;ClipId=clipId;Appropriate=appropriate;Explanation=explanation;
            SourceStreamId=sourceStreamId;SourceEventId=sourceEventId;
        }
    }

    public sealed class FormatTask
    {
        public int Id { get; }
        public string Title { get; }
        public string Prompt { get; }
        public string Evidence { get; }
        public bool RequiresComparison { get; }
        public IReadOnlyList<FormatOption> Options { get; }
        internal double Start { get; }
        internal double End { get; }
        internal FormatTask(int id,string title,string prompt,string evidence,bool compare,double start,double end,params FormatOption[] options)
        {
            if(id<=0||end<=start||options==null||options.Length!=2)throw new ArgumentException("Invalid format task");
            Id=id;Title=title;Prompt=prompt;Evidence=evidence;RequiresComparison=compare;
            Start=start;End=end;Options=Array.AsReadOnly((FormatOption[])options.Clone());
        }
    }

    public sealed class FormatOutcome
    {
        public int TaskId { get; }
        public double AtSeconds { get; }
        /// <summary>-1 means the actual time window expired unattempted; no invented answer.</summary>
        public int Option { get; }
        public bool Correct { get; }
        public string Feedback { get; }
        public int SourceStreamId { get; }
        public int SourceEventId { get; }
        internal FormatOutcome(int taskId,double atSeconds,int option,bool correct,string feedback,int sourceStreamId=0,int sourceEventId=0)
        { TaskId=taskId;AtSeconds=atSeconds;Option=option;Correct=correct;Feedback=feedback;SourceStreamId=sourceStreamId;SourceEventId=sourceEventId; }
    }

    // Explicit deterministic PRNG, not Unity Random nor a global seed. No ordered answer is always right.
    internal struct FormatRandom
    {
        private uint state;
        internal FormatRandom(int seed)
        { state=unchecked((uint)seed)^0x4c3a743bu;if(state==0)state=0xa341316cu; }
        internal int Next(int maximum)
        {
            state^=state<<13;state^=state>>17;state^=state<<5;
            return (int)(state%(uint)maximum);
        }
        internal void Shuffle<T>(T[] items)
        {
            for(int i=items.Length-1;i>0;i--){int j=Next(i+1);T hold=items[i];items[i]=items[j];items[j]=hold;}
        }
    }
}
