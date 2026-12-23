using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace StreamerLifeTrue
{
    public sealed partial class CareerProfile
    {
        private const int LegacyHistoryLimit=5;
        private const int ViewerLedgerBytes=(StreamRules.MaxViewerIdentity+7)/8;
        [DataMember(Name="BroadcastDraft")] private BroadcastDraft _broadcastDraft;
        [DataMember(Name="BroadcastWeeks")] private List<BroadcastWeek> _broadcastWeeks;
        [DataMember(Name="DiaryIntroducedAfterStream")] private int _diaryIntroducedAfterStream;
        [DataMember(Name="DiaryIntroducedAtTick")] private long _diaryIntroducedAtTick;
        [DataMember(Name="ViewerLedger")] private byte[] _viewerLedger;
        [DataMember(Name="ViewerHistoryComplete")] private bool _viewerHistoryComplete;
        [IgnoreDataMember] private IReadOnlyList<BroadcastWeek> _weekView;

        public BroadcastDraft BroadcastDraft=>_broadcastDraft;
        public IReadOnlyList<BroadcastWeek> BroadcastWeeks=>_weekView??(_weekView=_broadcastWeeks.AsReadOnly());
        public int DiaryIntroducedAfterStream=>_diaryIntroducedAfterStream;
        public long SimulatedMinutes=>BroadcastRules.SimulatedMinute(TotalStreamTicks);
        public bool ViewerHistoryComplete=>_viewerHistoryComplete;
        internal int ExpectedDiaryHistoryCount=>Math.Min(BroadcastRules.HistoryLimit,
            CompletedStreams-Math.Max(0,_diaryIntroducedAfterStream-LegacyHistoryLimit));

        private void NewDiary()
        {
            _broadcastDraft=BroadcastRules.DefaultDraft();
            _broadcastWeeks=new List<BroadcastWeek>();
            _viewerLedger=new byte[ViewerLedgerBytes];
            _viewerHistoryComplete=true;
        }
        private void RestoreDiary()
        {
            // v1 retained only the last five outcomes and a recent-viewer window. Those real
            // outcomes remain visible; absence of older detailed data is explicitly represented.
            // No fake titles, viewing history or past weekly settlements are created.
            if(Version!=1)return;
            NewDiary();
            _diaryIntroducedAfterStream=CompletedStreams;
            _diaryIntroducedAtTick=TotalStreamTicks;
            _viewerHistoryComplete=CompletedStreams==0;
            if(_known!=null)foreach(int id in _known)MarkViewer(id);
            if(_followers!=null)foreach(int id in _followers)MarkViewer(id);
            Version=2; // chained migration before any newer optional systems
        }
        private void CopyDiaryState(CareerProfile candidate)
        {
            candidate._viewerLedger=(byte[])_viewerLedger.Clone();
            candidate._broadcastWeeks=new List<BroadcastWeek>(_broadcastWeeks);
            candidate._weekView=null;
        }
        internal void ChangeBroadcastDraft(BroadcastDraft next) => _broadcastDraft=next;
        internal bool HasObservedViewer(int id)=>id>=0&&id<StreamRules.MaxViewerIdentity&&
            (_viewerLedger[id>>3]&(1<<(id&7)))!=0;
        private void MarkViewer(int id)
        {
            if(id<0||id>=StreamRules.MaxViewerIdentity)return;
            _viewerLedger[id>>3]|=(byte)(1<<(id&7));
        }

        // Called once from existing atomic ApplyFinished, before the audience window/lifetime is advanced.
        private bool ApplyDiary(StreamSession session,StreamResult entry,int pendingAfter)
        {
            int distinct=0,returning=0;
            foreach(int id in session.SeenIds)
            {
                if(id<0||id>=StreamRules.MaxViewerIdentity)return false;
                distinct++;
                if(HasObservedViewer(id))returning++;
            }
            var recap=new BroadcastRecap(session.Draft,entry,TotalStreamTicks,distinct,returning,
                _viewerHistoryComplete,pendingAfter,session.FinalDiaryEvents(),session.FinalFormatOutcomes());
            if(!recap.IsValid(entry))return false;
            entry.Recap=recap;
            foreach(int id in session.SeenIds)MarkViewer(id);
            if(_broadcastWeeks.Count==0||_broadcastWeeks[0].WeekIndex!=recap.WeekIndex)
            {
                bool gap=_diaryIntroducedAfterStream>0&&recap.WeekIndex==BroadcastRules.WeekAtTick(_diaryIntroducedAtTick);
                _broadcastWeeks.Insert(0,BroadcastWeek.Begin(entry,gap));
                if(_broadcastWeeks.Count>BroadcastRules.WeeksLimit)_broadcastWeeks.RemoveAt(_broadcastWeeks.Count-1);
            }
            else _broadcastWeeks[0]=_broadcastWeeks[0].Add(entry);
            return true;
        }

        private bool ValidDiary()
        {
            if(_broadcastDraft==null||!_broadcastDraft.IsValid()||_broadcastWeeks==null||
                _broadcastWeeks.Count>BroadcastRules.WeeksLimit||_viewerLedger==null||_viewerLedger.Length!=ViewerLedgerBytes||
                _diaryIntroducedAfterStream<0||_diaryIntroducedAfterStream>CompletedStreams||_diaryIntroducedAtTick<0||
                _diaryIntroducedAtTick>TotalStreamTicks||
                _diaryIntroducedAtTick>(long)_diaryIntroducedAfterStream*StreamRules.DurationSeconds*StreamRules.TickRate||
                _viewerHistoryComplete!=(_diaryIntroducedAfterStream==0)||
                _history.Count!=ExpectedDiaryHistoryCount)return false;
            foreach(int id in _known)if(!HasObservedViewer(id))return false;
            foreach(int id in _followers)if(!HasObservedViewer(id))return false;

            long gross=0,fees=0,ticks=0,follows=0,unfollows=0;
            int last=CompletedStreams,previousWeek=int.MaxValue;
            if((_broadcastWeeks.Count==0)!=(CompletedStreams==_diaryIntroducedAfterStream))return false;
            foreach(var week in _broadcastWeeks)
            {
                if(week==null||!week.IsValid()||week.LastStreamId!=last||
                    week.WeekIndex>=previousWeek||week.FirstStreamId<=_diaryIntroducedAfterStream||
                    week.WeekIndex>BroadcastRules.WeekAtTick(TotalStreamTicks)||
                    week.HasHistoricalGap!=(_diaryIntroducedAfterStream>0&&week.WeekIndex==BroadcastRules.WeekAtTick(_diaryIntroducedAtTick))||
                    week.ViewerHistoryComplete!=_viewerHistoryComplete)return false;
                last=week.FirstStreamId-1;previousWeek=week.WeekIndex;
                gross+=week.GrossDonationsRubles;fees+=week.PlatformFeeRubles;ticks+=week.ActiveTicks;
                follows+=week.NewSubscribers;unfollows+=week.LostSubscribers;
            }
            if(_broadcastWeeks.Count<BroadcastRules.WeeksLimit&&last!=_diaryIntroducedAfterStream)return false;
            if(gross>TotalGrossDonations||fees>TotalPlatformFees||ticks>TotalStreamTicks-_diaryIntroducedAtTick||
                follows>LifetimeFollows||unfollows>LifetimeUnfollows)return false;
            long end=TotalStreamTicks;
            foreach(var entry in _history)
            {
                if(entry==null)return false;
                if(entry.Id<=_diaryIntroducedAfterStream)
                {
                    if(entry.Recap!=null)return false;
                    continue;
                }
                if(entry.Recap==null||!entry.Recap.IsValid(entry)||entry.Recap.EndCareerTick!=end||
                    entry.Recap.StartCareerTick<_diaryIntroducedAtTick||
                    entry.Recap.ViewerHistoryComplete!=_viewerHistoryComplete)return false;
                end=entry.Recap.StartCareerTick;
            }
            return true;
        }
    }
}
