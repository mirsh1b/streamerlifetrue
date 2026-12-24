using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
namespace StreamerLifeTrue
{
    public enum StudioDealStage{Offered,Scheduled,Disclosed,Paid,Declined,Missed}
    [DataContract] public sealed class StudioOffer
    {
        [DataMember] public long Id{get;internal set;}
        [DataMember] public StudioDealStage Stage{get;internal set;}
        [DataMember] public int Variant{get;internal set;}
        [DataMember] public int IssuedAfterStream{get;internal set;}
        [DataMember] public int BaseRubles{get;internal set;}
        [DataMember] public int BonusRubles{get;internal set;}
        [DataMember] public int PaidBaseRubles{get;internal set;}
        [DataMember] public int PaidBonusRubles{get;internal set;}
        [DataMember] public double FirstWindow{get;internal set;}
        [DataMember] public double SecondWindow{get;internal set;}
        [DataMember] public int WindowMinutes{get;internal set;}
        [DataMember] public int Slot{get;internal set;}
        [DataMember] public bool Moved{get;internal set;}
        [DataMember] public int StreamId{get;internal set;}
        [DataMember] internal int BeforeAnswers,BeforeRounds;
        [DataMember] internal double DisclosedAt;
        public string Partner=>Variant==0?"Студия «Монтажная»":"Мастерская «Тихий кадр»";
        public string Brief=>Variant==0?"После маркировки покажи один законченный раунд «Контур». Бонус: ответь двум зрительским вопросам.":"После маркировки ответь на два вопроса чата. Бонус: заверши один раунд «Контур».";
        public double ScheduledWindow=>Slot==1?FirstWindow:Slot==2?SecondWindow:-1;
        internal StudioOffer Copy()=>(StudioOffer)MemberwiseClone();
    }
    [DataContract] public sealed class StudioReceipt
    {
        [DataMember] public long OfferId{get;internal set;}
        [DataMember] public int StreamId{get;internal set;}
        [DataMember] public int BaseRubles{get;internal set;}
        [DataMember] public int BonusRubles{get;internal set;}
        [DataMember] public long WalletAfter{get;internal set;}
        [DataMember] public bool Deferred{get;internal set;}
        public int TotalRubles=>BaseRubles+BonusRubles;
    }
    public sealed partial class CareerProfile
    {
        [DataMember(Name="StudioOffer",EmitDefaultValue=false)] private StudioOffer _studioDeal;
        [DataMember(Name="StudioReceipts",EmitDefaultValue=false)] private List<StudioReceipt> _studioReceipts;
        [DataMember(EmitDefaultValue=false)] private long _archivedStudioRubles;
        [DataMember(EmitDefaultValue=false)] public long DirectIncomeRubles{get;private set;}
        [DataMember(EmitDefaultValue=false)] public long DeferredDirectRubles{get;private set;}
        [DataMember(EmitDefaultValue=false)] public int SuccessfulCreatorCollaborations{get;private set;}
        public StudioOffer StudioOffer=>_studioDeal;
        public IReadOnlyList<StudioReceipt> StudioReceipts=>_studioReceipts==null?(IReadOnlyList<StudioReceipt>)Array.Empty<StudioReceipt>():_studioReceipts.AsReadOnly();
        internal void CompleteStudioCollaboration(){if(SuccessfulCreatorCollaborations<int.MaxValue)SuccessfulCreatorCollaborations++;}
        private void CopyStudioPartnership(CareerProfile next)
        {
            next._studioDeal=_studioDeal?.Copy();
            if(_studioReceipts!=null)next._studioReceipts=new List<StudioReceipt>(_studioReceipts); // receipts immutable once appended
        }
        internal bool ReadyForStudioOffer()
        {
            // Paid work isn't a goal; only invitation eligibility. No hardware, follower threshold, or wall clock.
            if(SuccessfulCreatorCollaborations<2||(_studioDeal!=null&&(CompletedStreams-_studioDeal.IssuedAfterStream<3||
                _studioDeal.Stage==StudioDealStage.Offered||_studioDeal.Stage==StudioDealStage.Scheduled||_studioDeal.Stage==StudioDealStage.Disclosed)))return false;
            int suitable=0;foreach(var h in History)if(h.IsFreeBroadcast&&h.ElapsedSeconds>=30&&(h.Answers>0||h.FpsRounds>0||h.FpsKills>0))suitable++;
            return suitable>=2&&(_studioDeal==null||_studioDeal.Id<1000000000L);
        }
        internal void IssueStudioOffer(double now)
        {
            long id=(_studioDeal?.Id??0)+1;double first=Math.Floor(now/30)*30;
            _studioDeal=new StudioOffer{Id=id,Stage=StudioDealStage.Offered,Variant=(int)((id-1)%2),IssuedAfterStream=CompletedStreams,
                BaseRubles=1800,BonusRubles=400,FirstWindow=first,SecondWindow=first+240,WindowMinutes=90};
        }
        internal bool SettleStudioOffer(StreamSession live,StreamResult result)
        {
            var d=_studioDeal;if(d==null||d.Stage!=StudioDealStage.Disclosed)return true;
            if(live.DisclosedStudioOfferId!=d.Id||!result.IsFreeBroadcast||result.Id!=d.StreamId)
            {
                // Restarted after disclosure: same ordinal is NOT proof that a different live recording showed the label.
                d.Stage=StudioDealStage.Scheduled;d.StreamId=0;d.BeforeAnswers=d.BeforeRounds=0;d.DisclosedAt=0;return true;
            }
            int asks=result.Answers-d.BeforeAnswers,rounds=result.FpsRounds-d.BeforeRounds;
            bool baseDone=(d.Variant==0?rounds>=1:asks>=2);
            bool bonusDone=(d.Variant==0?asks>=2:rounds>=1);
            if(!baseDone||result.ElapsedSeconds<d.DisclosedAt){d.Stage=StudioDealStage.Missed;return true;}
            int amount=d.BaseRubles+(bonusDone?d.BonusRubles:0);
            if(_studioReceipts!=null&&_studioReceipts.Exists(x=>x.OfferId==d.Id))return false;
            d.Stage=StudioDealStage.Paid;d.PaidBaseRubles=d.BaseRubles;d.PaidBonusRubles=bonusDone?d.BonusRubles:0;
            DirectIncomeRubles=checked(DirectIncomeRubles+amount);bool defer=Balance>long.MaxValue-amount;
            if(defer)DeferredDirectRubles=checked(DeferredDirectRubles+amount);else Balance=checked(Balance+amount);
            if(_studioReceipts==null)_studioReceipts=new List<StudioReceipt>();
            _studioReceipts.Add(new StudioReceipt{OfferId=d.Id,StreamId=result.Id,BaseRubles=d.PaidBaseRubles,BonusRubles=d.PaidBonusRubles,WalletAfter=Balance,Deferred=defer});
            if(_studioReceipts.Count>20){_archivedStudioRubles+=_studioReceipts[0].TotalRubles;_studioReceipts.RemoveAt(0);}
            return true;
        }
        internal bool RedeemStudio()
        {
            long transfer=Math.Min(DeferredDirectRubles,long.MaxValue-Balance);
            if(transfer<=0)return false;Balance=checked(Balance+transfer);DeferredDirectRubles-=transfer;return true;
        }
        private bool ValidStudioPartnership()
        {
            if(SuccessfulCreatorCollaborations<0||SuccessfulCreatorCollaborations>CompletedStreams||DirectIncomeRubles<0||DirectIncomeRubles>2200000000000L||DeferredDirectRubles<0||
                DeferredDirectRubles>DirectIncomeRubles||_archivedStudioRubles<0||_archivedStudioRubles>DirectIncomeRubles||(_studioReceipts?.Count??0)>20)return false;
            long sum=_archivedStudioRubles,prev=0;int last=0;
            if(_studioReceipts!=null)foreach(var r in _studioReceipts)
            {
                if(r==null||r.OfferId<=prev||r.StreamId<=last||r.StreamId>CompletedStreams||r.WalletAfter<0||
                    r.BaseRubles<=0||r.BaseRubles>1000000||r.BonusRubles<0||r.BonusRubles>1000000)return false;
                prev=r.OfferId;last=r.StreamId;sum+=r.TotalRubles;
            }
            if(sum!=DirectIncomeRubles)return false;
            var d=_studioDeal;if(d==null)return sum==0;
            if(d.Id<=0||d.Id>1000000000L||d.Id<prev||!Enum.IsDefined(typeof(StudioDealStage),d.Stage)||d.Variant<0||d.Variant>1||
               d.IssuedAfterStream<0||d.IssuedAfterStream>CompletedStreams||d.BaseRubles<=0||d.BaseRubles>1000000||d.BonusRubles<0||d.BonusRubles>1000000||
               !StreamRules.IsFinite(d.FirstWindow)||!StreamRules.IsFinite(d.SecondWindow)||d.FirstWindow<0||d.SecondWindow<=d.FirstWindow||d.SecondWindow>1e12+1440||
               d.WindowMinutes<1||d.WindowMinutes>1440||d.Slot<0||d.Slot>2||d.BeforeAnswers<0||d.BeforeRounds<0||
               !StreamRules.IsFinite(d.DisclosedAt)||d.DisclosedAt<0||d.StreamId<0||d.StreamId>(long)CompletedStreams+1)return false;
            if(d.Stage==StudioDealStage.Offered&&d.Slot!=0||
               (d.Stage==StudioDealStage.Scheduled||d.Stage==StudioDealStage.Disclosed||d.Stage==StudioDealStage.Paid)&&d.Slot==0||
               (d.Stage==StudioDealStage.Disclosed||d.Stage==StudioDealStage.Paid)&&d.StreamId<=0)return false;
            if(d.Stage!=StudioDealStage.Paid)return d.PaidBaseRubles==0&&d.PaidBonusRubles==0&&prev!=d.Id;
            if(_studioReceipts==null||_studioReceipts.Count==0)return false;var receipt=_studioReceipts[_studioReceipts.Count-1];
            return d.Id==prev&&d.StreamId==last&&d.PaidBaseRubles==d.BaseRubles&&(d.PaidBonusRubles==0||d.PaidBonusRubles==d.BonusRubles)
                &&receipt.BaseRubles==d.PaidBaseRubles&&receipt.BonusRubles==d.PaidBonusRubles;
        }
    }
    public sealed partial class CareerService
    {
        public bool RefreshStudioOffer()
        {
            if(!HasSave||HasPendingSettlement)return false;
            var d=Profile.StudioOffer;
            if(d!=null&&(d.Stage==StudioDealStage.Offered||d.Stage==StudioDealStage.Scheduled||d.Stage==StudioDealStage.Disclosed&&ActiveSession==null)&&WorldMinutes>d.SecondWindow+d.WindowMinutes)
            {var expired=HouseholdCandidate();expired.StudioOffer.Stage=StudioDealStage.Missed;return Save(expired);}
            if(!Profile.ReadyForStudioOffer())return false;
            var c=HouseholdCandidate();c.IssueStudioOffer(WorldMinutes);return Save(c);
        }
        public bool AcceptStudioOffer(long id,int slot)=>ChooseStudioWindow(id,slot,false);
        public bool MoveStudioOffer(long id,int slot)=>ChooseStudioWindow(id,slot,true);
        private bool ChooseStudioWindow(long id,int slot,bool move)
        {
            if(!HasSave||HasPendingSettlement||(slot!=1&&slot!=2))return false;
            var d=Profile.StudioOffer;if(d==null||d.Id!=id)return false;
            if(d.Stage==StudioDealStage.Scheduled&&d.Slot==slot)return true;
            if(move?(d.Stage!=StudioDealStage.Scheduled||d.Moved):d.Stage!=StudioDealStage.Offered)return false;
            double window=slot==1?d.FirstWindow:d.SecondWindow;if(WorldMinutes>window+d.WindowMinutes)return false;
            var c=HouseholdCandidate();c.StudioOffer.Slot=slot;c.StudioOffer.Moved=move;c.StudioOffer.Stage=StudioDealStage.Scheduled;return Save(c);
        }
        public bool DeclineStudioOffer(long id)
        {
            if(!HasSave||HasPendingSettlement)return false;var d=Profile.StudioOffer;
            if(d==null||d.Id!=id)return false;if(d.Stage==StudioDealStage.Declined)return true;
            if(d.Stage!=StudioDealStage.Offered&&d.Stage!=StudioDealStage.Scheduled)return false;
            var c=HouseholdCandidate();c.StudioOffer.Stage=StudioDealStage.Declined;return Save(c);
        }
        public bool DiscloseStudioOffer(long id)
        {
            if(!HasSave||HasPendingSettlement||ActiveSession==null||ActiveSession.IsComplete||!ActiveSession.IsFreeBroadcast)return false;
            var d=Profile.StudioOffer;if(d==null||d.Id!=id||d.Stage!=StudioDealStage.Scheduled&&d.Stage!=StudioDealStage.Disclosed)return false;
            if(ActiveSession.DisclosedStudioOfferId==id)return true;
            if(WorldMinutes<d.ScheduledWindow||WorldMinutes>d.ScheduledWindow+d.WindowMinutes)return false;
            var c=HouseholdCandidate();var next=c.StudioOffer;next.Stage=StudioDealStage.Disclosed;next.StreamId=ActiveSession.Id;
            next.BeforeAnswers=ActiveSession.ChannelAnswerCount;next.BeforeRounds=ActiveSession.FpsRounds;next.DisclosedAt=ActiveSession.ElapsedSeconds;
            if(!Save(c))return false;ActiveSession.AnnounceStudioPartner(id,next.Partner);return true;
        }
        public bool CollectDeferredStudioPayment(){if(!HasSave||HasPendingSettlement)return false;var c=HouseholdCandidate();return c.RedeemStudio()&&Save(c);}
    }
}
