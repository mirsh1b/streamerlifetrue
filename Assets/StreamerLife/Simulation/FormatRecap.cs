using System;
using System.Runtime.Serialization;

namespace StreamerLifeTrue
{
    // Save compact immutable evidence of completed, missed or actually answered tasks.
    // Review references point to real prior outcome/event IDs, not generated video.
    [DataContract]
    public sealed class BroadcastFormatOutcome
    {
        [DataMember(IsRequired=true)] public int TaskId { get; private set; }
        [DataMember(IsRequired=true)] public double AtSeconds { get; private set; }
        [DataMember(IsRequired=true)] public int Option { get; private set; } // -1: actual expired/withdrawn window
        [DataMember(IsRequired=true)] public bool Correct { get; private set; }
        [DataMember(IsRequired=true)] public string Feedback { get; private set; }
        [DataMember] public int SourceStreamId { get; private set; }
        [DataMember] public int SourceEventId { get; private set; }
        internal BroadcastFormatOutcome(FormatOutcome outcome)
        {
            TaskId=outcome.TaskId;AtSeconds=outcome.AtSeconds;Option=outcome.Option;Correct=outcome.Correct;
            Feedback=outcome.Feedback;SourceStreamId=outcome.SourceStreamId;SourceEventId=outcome.SourceEventId;
        }
        internal bool IsValid(StreamResult result)
        {
            return TaskId>=1&&TaskId<=4&&StreamRules.IsFinite(AtSeconds)&&AtSeconds>=0&&AtSeconds<=result.ElapsedSeconds+1e-8&&
                Option>=-1&&Option<=1&&(Option>=0||!Correct)&&!string.IsNullOrEmpty(Feedback)&&Feedback.Length<=500&&
                SourceStreamId>=0&&SourceStreamId<result.Id&&SourceEventId>=0&&SourceEventId<=BroadcastRules.EventsLimit&&
                (SourceEventId==0||SourceStreamId>0);
        }
    }
}
