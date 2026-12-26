using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace StreamerLifeTrue
{
    [DataContract]
    public sealed partial class CareerProfile
    {
        public const int CurrentVersion = 6;
        [DataMember(IsRequired = true)] public int Version { get; internal set; }
        [DataMember(IsRequired = true)] public string CareerId { get; internal set; }
        [DataMember(IsRequired = true)] public long Revision { get; internal set; }
        [DataMember(IsRequired = true)] public long Balance { get; internal set; }
        [DataMember(Name = "InitialSavingsRubles")] private int? _initialSavingsRubles;
        [DataMember(Name = "MicrophonePaidRubles")] private int? _microphonePaidRubles;
        public int InitialSavingsRubles => _initialSavingsRubles ?? StreamRules.LegacyV1InitialBalance;
        public int MicrophonePaidRubles => _microphonePaidRubles ??
            (OrderStatus == OrderStatus.Available ? 0 : StreamRules.LegacyV1MicrophonePrice);
        [DataMember(IsRequired = true)] public long PendingDonations { get; internal set; }
        [DataMember(IsRequired = true)] public long TotalGrossDonations { get; internal set; }
        [DataMember(IsRequired = true)] public long TotalPlatformFees { get; internal set; }
        [DataMember(IsRequired = true)] public long TotalTransferFees { get; internal set; }
        [DataMember(IsRequired = true)] public long TotalCashTransferred { get; internal set; }
        [DataMember] public long LifetimeFollows { get; internal set; }
        [DataMember] public long LifetimeUnfollows { get; internal set; }
        [DataMember(IsRequired = true)] public int CompletedStreams { get; internal set; }
        [DataMember(IsRequired = true)] public long TotalStreamTicks { get; internal set; }
        [DataMember(IsRequired = true)] public double Reputation { get; internal set; }
        [DataMember(IsRequired = true)] public OrderStatus OrderStatus { get; internal set; }
        [DataMember(IsRequired = true)] public bool HasSatAtDesk { get; internal set; }
        [DataMember(IsRequired = true)] public bool Evening { get; internal set; }
        // Legacy save member is accepted, but no desk lamp gameplay/state is exposed.
        [DataMember(Name = "LampOn")] private bool LegacyLampOn { get; set; }
        [DataMember] public int WallPaintIndex { get; internal set; }
        [DataMember] public int DeskFinishIndex { get; internal set; }
        [DataMember] public int FloorFinishIndex { get; internal set; }
        [DataMember] public int CeilingPaintIndex { get; internal set; }
        [DataMember] public int CurtainFinishIndex { get; internal set; }
        [DataMember(IsRequired = true)] public bool GoalComplete { get; internal set; }
        [DataMember(IsRequired = true)] public double MicGain { get; internal set; }

        [DataMember(IsRequired = true, Name = "History")] private List<StreamResult> _history;
        [IgnoreDataMember] private IReadOnlyList<StreamResult> _historyView;
        [DataMember(IsRequired = true, Name = "KnownViewerIds")] private List<int> _known;
        [DataMember(IsRequired = true, Name = "FollowerIds")] private List<int> _followers;

        [DataMember(Name = "ArenaWallet")] private ArenaWallet _arenaWallet = new ArenaWallet();

        [DataMember(Name="EncoderHeight",EmitDefaultValue=false)] private int? _encoderHeight;
        [DataMember(Name="EncoderFps",EmitDefaultValue=false)] private int? _encoderFps;
        [DataMember(Name="EncoderKbps",EmitDefaultValue=false)] private int? _encoderKbps;
        // An older v6 Player accepts only 10/15/24 in EncoderFps. Keep that field
        // valid on downgrade; it ignores this optional high-rate preference rather
        // than rejecting the whole saved career. A later v6 reads the requested rate.
        [DataMember(Name="EncoderHighFps",EmitDefaultValue=false)] private int? _encoderHighFps;
        public int EncoderHeight=>_encoderHeight??360;
        public int EncoderFps=>_encoderHighFps??_encoderFps??15;
        public int EncoderKbps=>_encoderKbps??1200;
        internal static bool ValidEncoder(int height,int fps,int kbps)=>StudioEncoder.Valid(height,fps,kbps);
        private bool ValidStoredEncoder()=>ValidEncoder(EncoderHeight,EncoderFps,EncoderKbps)&&
            (!_encoderFps.HasValue||StudioEncoder.LegacyRate(_encoderFps.Value))&&
            (!_encoderHighFps.HasValue||(_encoderFps==24&&StudioEncoder.ExtendedRate(_encoderHighFps.Value)));
        internal void SetEncoder(int height,int fps,int kbps)
        {
            _encoderHeight=height;_encoderKbps=kbps;
            _encoderHighFps=StudioEncoder.ExtendedRate(fps)?(int?)fps:null;
            _encoderFps=_encoderHighFps.HasValue?24:fps;
        }

        public const string StarterHomeId="dorm", ComfortHomeId="comfort";
        [DataMember(Name="CurrentHome",EmitDefaultValue=false)] private string _homeId;
        // Absence means the player's actual old apartment, never a forced move after updating.
        public string CurrentHomeId=>_homeId??ComfortHomeId;
        internal void SetCurrentHome(string id)=>_homeId=id;

        // Optional v5 member: older careers have never blocked a viewer.
        [DataMember(Name="ChatBans",EmitDefaultValue=false)] private List<int> _chatBans;
        public bool IsChatBanned(int viewerId) => _chatBans != null && _chatBans.Contains(viewerId);
        public IReadOnlyList<int> BannedChatViewerIds => _chatBans==null?(IReadOnlyList<int>)System.Array.Empty<int>():_chatBans.AsReadOnly();
        internal void ChangeChatBan(int viewerId,bool banned)
        {
            if(_chatBans==null)_chatBans=new List<int>();
            if(banned){if(!_chatBans.Contains(viewerId))_chatBans.Add(viewerId);}
            else _chatBans.Remove(viewerId);
        }

        [OnDeserialized]
        private void RestoreArenaWallet(StreamingContext context)
        {
            // Previous v1 prototype slots did not have an arena.
            if (_arenaWallet == null) _arenaWallet = new ArenaWallet();
            LegacyLampOn = false;
            RestoreDeskMatState();
            if (LifetimeFollows == 0 && LifetimeUnfollows == 0 && _followers != null && _followers.Count > 0)
                LifetimeFollows = _followers.Count;
            RestoreDiary();
            RestoreEntertainment();
            if(Version==3)Version=4; // optional format evidence, legacy results stay unchanged
            RestoreEquipment();
            // JSON integer members retain their exact values; v6 widens accounts and
            // historical balance snapshots, without converting prices, recalculating
            // fees or replaying transactions from old saves.
            if(Version==5&&LegacyWalletBoundsValid())Version=6;
        }

        private bool LegacyWalletBoundsValid()
        {
            // Reject values a genuine v1..v5 writer could not represent. Preserve its
            // valid histories verbatim, rather than reading a malformed old slot as v6.
            int cap=StreamRules.WealthLimit;
            if(Balance<0||Balance>cap||PendingDonations<0||PendingDonations>cap||
                TotalGrossDonations>(long)cap*100||TotalGrossPaidSubscriptions>(long)cap*100||TotalCashTransferred>(long)cap*100)return false;
            if(_history!=null)foreach(var result in _history)
                if(result?.Recap!=null&&result.Recap.PendingAfterSettlementRubles>cap)return false;
            if(_entertainmentHistory!=null)foreach(var receipt in _entertainmentHistory)
                if(receipt!=null&&receipt.BalanceAfterRubles>cap)return false;
            if(_studioReceipts!=null)foreach(var receipt in _studioReceipts)
                if(receipt!=null&&receipt.WalletAfter>cap)return false;
            return true;
        }

        public long MaximumWithdrawalRubles=>StreamRules.MaximumWithdrawal(Balance,PendingDonations,TotalCashTransferred,TotalTransferFees);

        public int ArenaCredits => _arenaWallet.Credits;
        public int ArenaWins => _arenaWallet.Wins;
        public int ArenaFinish => _arenaWallet.Finish;
        internal bool EquipArenaFinish(int finish) => _arenaWallet.EquipFinish(finish);
        public int ArenaLevel(ArenaUpgrade upgrade) => _arenaWallet.Level(upgrade);
        internal ArenaWallet ArenaSnapshot() => _arenaWallet.Copy();
        internal bool PurchaseArenaUpgrade(ArenaUpgrade upgrade) => _arenaWallet.Purchase(upgrade);

        public IReadOnlyList<StreamResult> History => _historyView ?? (_historyView = _history.AsReadOnly());
        [DataMember(Name="LocalMemberships",EmitDefaultValue=false)] private Dictionary<int,long> _memberships;
        [DataMember(EmitDefaultValue=false)] public long TotalGrossPaidSubscriptions {get;private set;}
        [DataMember(Name="SubscriptionGroups",EmitDefaultValue=false)] private Dictionary<long,int> _groupPasses;
        [DataMember(Name="MembershipClock",EmitDefaultValue=false)] private double? _membershipClock;
        internal double SavedMembershipClock=>_membershipClock??TotalStreamTicks;
        internal Dictionary<long,int> GroupPassSnapshot()=>_groupPasses==null?null:new Dictionary<long,int>(_groupPasses);
        public int PaidSubscribers
        {
            get
            {
                long n=_memberships?.Count??0;if(_groupPasses!=null)foreach(var b in _groupPasses)n+=b.Value;
                return (int)Math.Max(0,Math.Min(int.MaxValue,n));
            }
        }
        private void AgePasses(double clock)
        {
            _membershipClock=Math.Max(SavedMembershipClock,clock);long now=(long)SavedMembershipClock;
            if(_memberships!=null)
            {
                List<int> dead=null;foreach(var b in _memberships)if(b.Value<=now)(dead??(dead=new List<int>())).Add(b.Key);
                if(dead!=null){_memberships=new Dictionary<int,long>(_memberships);foreach(int id in dead)_memberships.Remove(id);}
            }
            if(_groupPasses!=null)
            {
                List<long> dead=null;foreach(var b in _groupPasses)if(b.Key<=now)(dead??(dead=new List<long>())).Add(b.Key);
                if(dead!=null){_groupPasses=new Dictionary<long,int>(_groupPasses);foreach(long id in dead)_groupPasses.Remove(id);}
            }
        }
        internal Dictionary<int,long> MembershipsSnapshot()=>_memberships==null?null:new Dictionary<int,long>(_memberships);
        private bool ValidMemberships()
        {
            if(TotalGrossPaidSubscriptions<0 ||
                PaidSubscribers>ChannelReach.FollowingLimit+StreamRules.MaxViewerIdentity||PaidSubscribers>TotalGrossPaidSubscriptions||
                !StreamRules.IsFinite(SavedMembershipClock)||SavedMembershipClock<0||SavedMembershipClock>StreamRules.MaxCareerTicks||(_memberships?.Count??0)>StreamRules.MaxViewerIdentity||(_groupPasses?.Count??0)>722)return false;
            if(_groupPasses!=null)foreach(var b in _groupPasses)
                if(b.Value<=0||b.Value>ChannelReach.FollowingLimit||b.Key<=(long)SavedMembershipClock||b.Key>(long)SavedMembershipClock+PaidMemberships.TermTicks+PaidMemberships.TermTicks/(30*24))return false;
            if(_memberships!=null)foreach(var p in _memberships)
                if(p.Key<0||p.Key>=StreamRules.MaxViewerIdentity||p.Value<=(long)SavedMembershipClock||p.Value>(long)SavedMembershipClock+PaidMemberships.TermTicks)return false;
            return true;
        }
        [DataMember(EmitDefaultValue=false)] public int AnonymousFollowers{get;internal set;}
        public int Subscribers=>_followers.Count+AnonymousFollowers;
        public long TotalStreamSeconds => TotalStreamTicks / StreamRules.TickRate;
        public CareerTier Tier => AudienceProgression.Tier(TotalStreamSeconds, Subscribers, Reputation);
        internal IEnumerable<int> KnownViewerIds => _known;
        internal IEnumerable<int> FollowerIds => _followers;
        public bool UpgradedMicrophone => EquippedEquipmentId(EquipmentCategory.Microphone)!=EquipmentCatalog.StarterMic;

        internal static CareerProfile New()
        {
            var profile = new CareerProfile
            {
                Version = CurrentVersion, _homeId=StarterHomeId, CareerId = Guid.NewGuid().ToString("N"),
                Balance = StreamRules.InitialBalance, _initialSavingsRubles = StreamRules.InitialBalance, Reputation = 20,
                OrderStatus = OrderStatus.Available, MicGain = StreamRules.DefaultMicGain,
                _history = new List<StreamResult>(), _known = new List<int>(), _followers = new List<int>()
            };
            profile.NewDiary();profile.NewEntertainment();profile.NewEquipment();return profile;
        }

        internal CareerProfile Copy()
        {
            var candidate = (CareerProfile)MemberwiseClone();
            candidate._history = new List<StreamResult>(_history);
            candidate._historyView = null;
            candidate._chatBans=_chatBans==null?null:new List<int>(_chatBans);
            candidate._known = new List<int>(_known);
            candidate._followers = new List<int>(_followers);
            candidate._arenaWallet = _arenaWallet.Copy();
            CopyDeskMatState(candidate);
            CopyDiaryState(candidate);
            CopyEntertainmentState(candidate);
            CopyEquipmentState(candidate);CopyCreators(candidate);CopyStudioPartnership(candidate);candidate.CopyRegularsFrom(this);
            return candidate;
        }

        internal bool ApplyFinished(StreamSession stream, StreamResult result)
        {
            if (stream == null || result == null || result.Id != CompletedStreams + 1 ||
                !result.IsValid() || result.UpgradedMicrophone != UpgradedMicrophone ||
                result.AppliedMicrophoneId!=EquippedEquipmentId(EquipmentCategory.Microphone))
                return false;

            if(PendingDonations>long.MaxValue-result.PayoutRubles||
                TotalGrossDonations>long.MaxValue-result.GrossDonationsRubles||
                TotalGrossPaidSubscriptions>long.MaxValue-result.GrossPaidSubscriptionsRubles||
                TotalPlatformFees>long.MaxValue-result.PlatformFeeRubles)return false;
            long pending=checked(PendingDonations+result.PayoutRubles);
            if (!ApplyDiary(stream,result,pending)) return false;
            var existing = new HashSet<int>(_followers);
            int added = 0;
            int lost = 0;
            if (result.ElapsedSeconds >= StreamRules.MinimumFollowerSeconds)
            {
                foreach (int id in stream.LostFollowerIds)
                    if (existing.Remove(id)) { _followers.Remove(id); lost++; }
                foreach (int id in stream.NewFollowerIds)
                    if (existing.Add(id)) { _followers.Add(id); added++; }
            }
            long an=(long)AnonymousFollowers+result.NewAnonymousFollowers-result.LostAnonymousFollowers;
            if(an<0||an>ChannelReach.FollowingLimit||result.NewSubscribers!=added+result.NewAnonymousFollowers||
                result.LostSubscribers!=lost+result.LostAnonymousFollowers)return false;
            AnonymousFollowers=(int)an;LifetimeFollows+=result.NewSubscribers;LifetimeUnfollows+=result.LostSubscribers;
            var known = new HashSet<int>(_known);
            foreach (int id in stream.SeenIds)
                if (known.Add(id)) _known.Add(id);
            if (_known.Count > 256) _known.RemoveRange(0, _known.Count - 256);
            ArenaWallet arena = stream.ArenaSnapshot();
            if (!arena.IsValid() || arena.Wins < _arenaWallet.Wins || arena.TotalEarned < _arenaWallet.TotalEarned ||
                arena.TotalSpent < _arenaWallet.TotalSpent) return false;
            _arenaWallet = arena;
            _history.Insert(0, result);
            if (_history.Count > StreamRules.HistoryLimit)
                _history.RemoveAt(_history.Count - 1);

            _memberships=stream.MembershipSnapshot();if(stream.IsFreeBroadcast)_groupPasses=stream.GroupMembershipSnapshot();AgePasses(stream.MembershipEndTick);
            TotalGrossPaidSubscriptions=checked(TotalGrossPaidSubscriptions+result.GrossPaidSubscriptionsRubles);
            TotalGrossDonations=checked(TotalGrossDonations+result.GrossDonationsRubles);
            TotalPlatformFees=checked(TotalPlatformFees+result.PlatformFeeRubles);
            PendingDonations = pending;
            MicGain = stream.MicGain;
            TotalStreamTicks += (long)Math.Round(result.ElapsedSeconds * StreamRules.TickRate);
            Reputation = AudienceProgression.AfterStream(Reputation, result);
            CompletedStreams = result.Id;var notes=stream.RegularSnapshot();if(notes!=null)_channelRegulars=notes;

            if (result.ElapsedSeconds >= StreamRules.MinimumFollowerSeconds)
            {
                Evening = true;
                if (OrderStatus==OrderStatus.Installed&&UpgradedMicrophone&&result.ElapsedSeconds>=StreamRules.DurationSeconds) GoalComplete=true;
            }
            return true;
        }

        internal bool Purchase()
        {
            if (OrderStatus != OrderStatus.Available || Balance < StreamRules.MicrophonePrice || PendingDeliveryKind != DeliveryKind.None) return false;
            Balance -= StreamRules.MicrophonePrice;
            _microphonePaidRubles = StreamRules.MicrophonePrice;
            OrderStatus = OrderStatus.AtDoor;
            return true;
        }

        internal bool Withdraw()=>Withdraw(MaximumWithdrawalRubles);
        internal bool Withdraw(long amount)
        {
            if(amount<StreamRules.MinimumWithdrawalRubles||amount>MaximumWithdrawalRubles)return false;
            long fee=StreamRules.WithdrawalFee(amount),transfer=amount-fee;
            if(TotalTransferFees>long.MaxValue-fee||TotalCashTransferred>long.MaxValue-transfer)return false;
            TotalTransferFees=checked(TotalTransferFees+fee);
            TotalCashTransferred=checked(TotalCashTransferred+transfer);
            Balance=checked(Balance+transfer);PendingDonations-=amount;
            return true;
        }

        internal bool IsValid()
        {
            if (!ValidCreators() || !ValidHousehold() || !ValidStoredEncoder() || !CanSelectGameQualityHeight(GameQualityHeight) || (_homeId!=null&&_homeId!=StarterHomeId&&_homeId!=ComfortHomeId) || Version != CurrentVersion || !Guid.TryParseExact(CareerId, "N", out _) ||
                Revision < 0 || CompletedStreams < 0 || CompletedStreams == int.MaxValue ||
                Balance < 0 || InitialSavingsRubles < 0 ||
                InitialSavingsRubles > StreamRules.WealthLimit || MicrophonePaidRubles < 0 ||
                MicrophonePaidRubles > StreamRules.WealthLimit ||
                (OrderStatus == OrderStatus.Available ? MicrophonePaidRubles != 0 : MicrophonePaidRubles <= 0) ||
                PendingDonations < 0 ||
                TotalGrossDonations < 0 ||
                TotalPlatformFees < 0 || TotalPlatformFees > (decimal)TotalGrossDonations + TotalGrossPaidSubscriptions ||
                TotalTransferFees < 0 || TotalCashTransferred < 0 ||
                !ValidRegulars() || !ValidStudioPartnership() || !ValidMemberships() || TotalTransferFees > (decimal)TotalGrossDonations + TotalGrossPaidSubscriptions - TotalPlatformFees ||
                LifetimeFollows < 0 || LifetimeUnfollows < 0 || LifetimeFollows < LifetimeUnfollows ||
                !StreamRules.ValidCareerTicks(TotalStreamTicks,CompletedStreams) ||
                !StreamRules.IsFinite(Reputation) || Reputation < 0 || Reputation > 100 ||
                !Enum.IsDefined(typeof(OrderStatus), OrderStatus) ||
                !InteriorRules.IsValidFinish(WallPaintIndex) || !InteriorRules.IsValidFinish(DeskFinishIndex) ||
                !InteriorRules.IsValidFinish(FloorFinishIndex) || !InteriorRules.IsValidFinish(CeilingPaintIndex) ||
                !InteriorRules.IsValidFinish(CurtainFinishIndex) ||
                !StreamRules.IsFinite(MicGain) || MicGain < 0 || MicGain > 1 ||
                GoalComplete && OrderStatus != OrderStatus.Installed ||
                _history == null || _known == null || _followers == null ||
                _history.Count != ExpectedDiaryHistoryCount ||
                AnonymousFollowers<0||AnonymousFollowers>ChannelReach.FollowingLimit||LifetimeFollows - LifetimeUnfollows != Subscribers ||
                _arenaWallet == null || !_arenaWallet.IsValid() || (_chatBans!=null&&!ValidIds(_chatBans,4096)) || !ValidIds(_known, 256) || !ValidIds(_followers, StreamRules.SubscribersLimit))
                return false;

            if (!ValidateDeskMatState(out long paidMats) || !ValidDiary() || !ValidateEntertainmentState() ||
                !ValidateEquipmentState(out long paidEquipment)) return false;
            long spend = MicrophonePaidRubles + paidMats + paidEquipment;
            if (Balance != (decimal)InitialSavingsRubles + TotalCashTransferred + DirectIncomeRubles - DeferredDirectRubles - spend - FoodSpentRubles - EntertainmentSpentRubles + EntertainmentReturnedRubles ||
                PendingDonations != (decimal)TotalGrossDonations + TotalGrossPaidSubscriptions - TotalPlatformFees - TotalTransferFees - TotalCashTransferred)
                return false;

            int expected = CompletedStreams;
            long recentGross = 0;
            long recentFees = 0, recentPaid=0;
            long recentSubscribers = 0;
            long recentUnfollows = 0;
            foreach (StreamResult entry in _history)
            {
                if (entry == null || !entry.IsValid() || entry.Id != expected--) return false;
                recentGross += entry.GrossDonationsRubles;recentPaid+=entry.GrossPaidSubscriptionsRubles;
                recentFees += entry.PlatformFeeRubles;
                recentSubscribers += entry.NewSubscribers;
                recentUnfollows += entry.LostSubscribers;
            }
            return recentPaid<=TotalGrossPaidSubscriptions && recentGross <= TotalGrossDonations && recentFees <= TotalPlatformFees &&
                recentSubscribers <= LifetimeFollows && recentUnfollows <= LifetimeUnfollows;
        }

        private static bool ValidIds(List<int> ids, int max)
        {
            if (ids.Count > max) return false;
            var distinct = new HashSet<int>();
            foreach (int id in ids)
                if (id < 0 || id >= StreamRules.MaxViewerIdentity || !distinct.Add(id)) return false;
            return true;
        }
    }
}
