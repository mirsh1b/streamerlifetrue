using System;
using System.Runtime.Serialization;

namespace StreamerLifeTrue
{
    // One aggregation unit by *settlement* week, not a calendar fabricated from wall-clock time.
    // Viewer visits are per-broadcast sums, never claimed as unique people over the entire week.
    [DataContract]
    public sealed class BroadcastWeek
    {
        [DataMember(IsRequired=true)] public int WeekIndex { get; private set; }
        [DataMember(IsRequired=true)] public int FirstStreamId { get; private set; }
        [DataMember(IsRequired=true)] public int LastStreamId { get; private set; }
        [DataMember(IsRequired=true)] public int CompletedStreams { get; private set; }
        [DataMember(IsRequired=true)] private long _activeTicks;
        [DataMember(IsRequired=true)] private long _viewerTicks;
        [DataMember(IsRequired=true)] public int PeakViewers { get; private set; }
        [DataMember(IsRequired=true)] public long GrossDonationsRubles { get; private set; }
        [DataMember(EmitDefaultValue=false)] public long GrossPaidSubscriptionsRubles {get;private set;}
        [DataMember(IsRequired=true)] public long PlatformFeeRubles { get; private set; }
        [DataMember(IsRequired=true)] public long PayoutRubles { get; private set; }
        [DataMember(IsRequired=true)] public long NewSubscribers { get; private set; }
        [DataMember(IsRequired=true)] public long LostSubscribers { get; private set; }
        [DataMember(IsRequired=true)] public long NewViewerVisits { get; private set; }
        [DataMember(IsRequired=true)] public long ReturningViewerVisits { get; private set; }
        [DataMember(IsRequired=true)] public bool HasHistoricalGap { get; private set; }
        [DataMember(IsRequired=true)] public bool ViewerHistoryComplete { get; private set; }
        public double ActiveSeconds=>_activeTicks/(double)StreamRules.TickRate;
        public double AverageViewers=>_activeTicks==0?0:_viewerTicks/(double)_activeTicks;
        internal long ActiveTicks=>_activeTicks;

        internal static BroadcastWeek Begin(StreamResult entry,bool historicalGap)
        {
            var week=new BroadcastWeek{WeekIndex=entry.Recap.WeekIndex,FirstStreamId=entry.Id,
                LastStreamId=entry.Id-1,HasHistoricalGap=historicalGap,ViewerHistoryComplete=true};
            return week.Add(entry);
        }
        internal BroadcastWeek Add(StreamResult entry)
        {
            if(entry==null||entry.Recap==null||entry.Recap.WeekIndex!=WeekIndex||entry.Id!=LastStreamId+1)
                throw new InvalidOperationException("Journal weekly settlement out of order.");
            var next=(BroadcastWeek)MemberwiseClone();
            next.LastStreamId=entry.Id;next.CompletedStreams++;
            long ticks=entry.Recap.EndCareerTick-entry.Recap.StartCareerTick;
            next._activeTicks+=ticks;
            next._viewerTicks+=(long)Math.Round(entry.AverageViewers*ticks);
            next.PeakViewers=Math.Max(PeakViewers,entry.PeakViewers);
            next.GrossDonationsRubles+=entry.GrossDonationsRubles;
            next.GrossPaidSubscriptionsRubles+=entry.GrossPaidSubscriptionsRubles;
            next.PlatformFeeRubles+=entry.PlatformFeeRubles;
            next.PayoutRubles+=entry.PayoutRubles;
            next.NewSubscribers+=entry.NewSubscribers;next.LostSubscribers+=entry.LostSubscribers;
            next.NewViewerVisits+=entry.Recap.NewViewers;next.ReturningViewerVisits+=entry.Recap.ReturningViewers;
            next.ViewerHistoryComplete &= entry.Recap.ViewerHistoryComplete;
            return next;
        }
        internal bool IsValid()
        {
            return WeekIndex>0&&FirstStreamId>0&&LastStreamId>=FirstStreamId&&
                CompletedStreams==LastStreamId-FirstStreamId+1&&
                StreamRules.ValidCareerTicks(_activeTicks,CompletedStreams)&&
                PeakViewers>=0&&PeakViewers<=StreamRules.MaxViewers+ChannelReach.AudienceLimit&&_viewerTicks>=0&&
                _viewerTicks<=(decimal)_activeTicks*PeakViewers&&GrossDonationsRubles>=0&&
                GrossPaidSubscriptionsRubles>=0&&PlatformFeeRubles>=0&&PlatformFeeRubles<=GrossDonationsRubles+GrossPaidSubscriptionsRubles&&
                PayoutRubles==GrossDonationsRubles+GrossPaidSubscriptionsRubles-PlatformFeeRubles&&
                NewSubscribers>=0&&LostSubscribers>=0&&NewViewerVisits>=0&&ReturningViewerVisits>=0&&
                NewViewerVisits+ReturningViewerVisits<=(long)CompletedStreams*StreamRules.MaxViewerIdentity;
        }
    }
}
