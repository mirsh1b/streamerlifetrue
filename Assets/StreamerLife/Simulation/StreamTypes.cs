using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.Serialization;

namespace StreamerLifeTrue
{
    public enum ParcelShape { Circle = 0, Triangle = 1, Square = 2 }
    public enum MicQuality { Quiet = 0, Normal = 1, Clipping = 2 }
    public enum OrderStatus { Available = 0, AtDoor = 1, Carried = 2, Installed = 3 }

    // One authoritative, editable location for early-career tuning.
    public static class StreamRules
    {
        public const int TickRate = 20;
        public const int DurationSeconds = 150;
        // Room for deadline arithmetic, even at the representational limit of a single session.
        internal const int MaxRecordedTicks = int.MaxValue - 4095;
        internal const long MaxCareerTicks = 6000000000000L;
        internal static bool ValidCareerTicks(long ticks,int streams) =>
            ticks>=0 && ticks<=MaxCareerTicks && ticks<=(long)streams*MaxRecordedTicks;
        public const int MinimumFollowerSeconds = 30;
        public const int InitialBalance = 1850;
        public const int MicrophonePrice = 1999;
        public const string MicrophoneProductId = "mic_mk02";
        public const int MinimumWithdrawalRubles = 150;
        public const int PlatformFeePercent = 12;
        public const int WithdrawalFeePermille = 19;
        public const int WithdrawalFixedRubles = 20;
        // Fixed references for previously written v1 profiles if later market updates change current defaults.
        public const int LegacyV1InitialBalance = 1850;
        public const int LegacyV1MicrophonePrice = 1999;
        public const int LegacyV1PlatformFeePercent = 12;
        public const int SimulatedMinutesPerFullStream = 90;
        public const int MaxDonationPerViewer = 150;
        public const int MaxViewers = 2500;
        public const int MaxViewerIdentity = 40000;
        public const double WorkZoneStart = 0.625;
        public const int HistoryLimit = BroadcastRules.HistoryLimit;
        public const int WealthLimit = 1000000000;
        public const int SubscribersLimit = MaxViewerIdentity;
        public const double DefaultMicGain = 0.39;

        public static string ViewerNickname(int viewerId)=>viewerId>=0&&viewerId<MaxViewerIdentity?AudienceModel.Nick(viewerId):null;
        public static string Rubles(int amount) => Rubles((long)amount);
        public static string Rubles(long amount)
        {
            return amount.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", "\u00A0") + "\u00A0₽";
        }

        public static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        public static double Clamp(double value, double minimum, double maximum)
        {
            return Math.Min(maximum, Math.Max(minimum, value));
        }

        public static double MicLow(bool upgraded) => upgraded ? 0.31 : 0.46;
        public static double MicHigh(bool upgraded) => upgraded ? 0.80 : 0.66;
        // Both models can sound decent when adjusted; the new microphone has less noise at identical level.
        public static double MicClarity(bool upgraded) => upgraded ? 1.0 : 0.90;

        public static MicQuality EvaluateMic(double gain, bool upgraded)
        {
            double low = MicLow(upgraded);
            double high = MicHigh(upgraded);
            if (gain < low) return MicQuality.Quiet;
            return gain > high ? MicQuality.Clipping : MicQuality.Normal;
        }

        public static double SignalLevel(double gain, bool upgraded)
        {
            // The gauge represents only the simulated test tone, not actual microphone input.
            return Clamp(gain * (upgraded ? 1.1 : 1.28), 0, 1);
        }

        // Mic-specific overloads are authoritative for installed studio equipment, while the
        // earlier bool methods retain identical behavior for older callers and replay fixtures.
        private static EquipmentProduct Mic(string id)
        {
            var item=EquipmentCatalog.Get(id);
            return item!=null&&item.Category==EquipmentCategory.Microphone?item:EquipmentCatalog.Get(EquipmentCatalog.StarterMic);
        }
        public static double MicLow(string id)=>Mic(id).MicLow;
        public static double MicHigh(string id)=>Mic(id).MicHigh;
        public static double MicClarity(string id)=>Mic(id).MicClarity;
        public static MicQuality EvaluateMic(double gain,string id)
        {
            var mic=Mic(id);
            return gain<mic.MicLow?MicQuality.Quiet:gain>mic.MicHigh?MicQuality.Clipping:MicQuality.Normal;
        }
        public static double SignalLevel(double gain,string id)=>Clamp(gain*Mic(id).MicSignalScale,0,1);

        // December 2026 small-creator donation/withdrawal reference. Integer rubles, midpoint away from zero.
        public static int PlatformFee(int gross) => PlatformFeeAtRate(gross, PlatformFeePercent);
        internal static int PlatformFeeAtRate(int gross, int ratePercent) =>
            (int)(((long)Math.Max(0, gross) * ratePercent + 50) / 100);
        // Preserve the historical rate and rounding in whole rubles. Quotient/remainder
        // arithmetic avoids overflow even when pending is Int64.MaxValue.
        public static int WithdrawalFee(int pending) => (int)WithdrawalFee((long)pending);
        public static long WithdrawalFee(long pending)
        {
            if(pending<MinimumWithdrawalRubles)return 0;
            return WithdrawalFixedRubles+(pending/1000)*WithdrawalFeePermille+
                ((pending%1000)*WithdrawalFeePermille+500)/1000;
        }
        public static long MinimumPendingForPrice(long cash,long price)
        {
            if(cash<0||price<0)return -1;
            if(cash>=price)return 0;
            long needed=price-cash;
            if(long.MaxValue-WithdrawalFee(long.MaxValue)<needed)return -1;
            long lo=MinimumWithdrawalRubles,hi=long.MaxValue;
            while(lo<hi)
            {
                long mid=lo+(hi-lo)/2;
                if(mid-WithdrawalFee(mid)>=needed)hi=mid;else lo=mid+1;
            }
            return lo;
        }
        // Amount refers to gross funds removed from the platform, including fee.
        public static long MaximumWithdrawal(long cash,long pending,long transferred=0,long fees=0)
        {
            if(cash<0||pending<MinimumWithdrawalRubles||transferred<0||fees<0)return 0;
            long room=Math.Min(long.MaxValue-cash,long.MaxValue-transferred),feeRoom=long.MaxValue-fees;
            bool Fits(long amount){long fee=WithdrawalFee(amount);return amount-fee<=room&&fee<=feeRoom;}
            if(Fits(pending))return pending;
            if(!Fits(MinimumWithdrawalRubles))return 0;
            long lo=MinimumWithdrawalRubles,hi=pending;
            while(lo<hi)
            {
                long gap=hi-lo,mid=lo+gap/2+gap%2;
                if(Fits(mid))lo=mid;else hi=mid-1;
            }
            return lo;
        }

    }

    // Explicit PRNG keeps a recorded seed reproducible across Unity and CLR versions.
    internal sealed class StreamRandom
    {
        private uint _state;
        public StreamRandom(int seed)
        {
            _state = unchecked((uint)seed) ^ 0x9E3779B9u;
            if (_state == 0) _state = 0xA341316Cu;
        }

        public uint NextUInt()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return _state;
        }

        public int Next(int maximum) => (int)(NextUInt() % (uint)maximum);
        public double Unit() => NextUInt() / 4294967296.0;
    }

    public sealed class Parcel
    {
        internal Parcel(int id, ParcelShape shape, int arrivalTick)
        {
            Id = id;
            Shape = shape;
            ArrivalTick = arrivalTick;
        }

        internal int ArrivalTick { get; }
        public int Id { get; }
        public ParcelShape Shape { get; }
        public double Progress { get; internal set; }
        public bool InWorkZone { get; internal set; }
        public double SecondsLeft { get; internal set; }
        public bool IsPractice => Id <= 3;
    }

    public sealed class ChatMessage
    {
        internal ChatMessage(int id, int viewerId, string nick, string text, double seconds)
        {
            Id = id;
            ViewerId = viewerId;
            Nick = nick;
            Text = text;
            Seconds = seconds;
        }
        public int Id { get; }
        public string Nick { get; }
        public string Text { get; }
        public double Seconds { get; }
        // -1 is the broadcaster, never a moderation target.
        public int ViewerId { get; }
    }

    public sealed class StreamQuestion
    {
        internal StreamQuestion(int id, int viewer, string nick, string text,
            string reply, bool audioQuestion, int deadline)
        {
            Id = id;
            Viewer = viewer;
            Nick = nick;
            Text = text;
            Reply = reply;
            IsAudioQuestion = audioQuestion;
            Deadline = deadline;
        }
        internal int Viewer { get; }
        internal int Deadline { get; }
        public int Id { get; }
        public string Nick { get; }
        public string Text { get; }
        public string Reply { get; }
        public bool IsAudioQuestion { get; }
        public double SecondsLeft { get; internal set; }
    }

    [DataContract]
    public sealed class StreamResult
    {
        [DataMember(IsRequired = true)] public int Id { get; internal set; }
        [DataMember(IsRequired = true)] public int Seed { get; internal set; }
        [DataMember(IsRequired = true)] public double ElapsedSeconds { get; internal set; }
        // Statistical viewers/follows are reported separately from known interactive chat identities.
        [DataMember(EmitDefaultValue=false)] public string GuestCreatorId{get;internal set;}
        [DataMember(EmitDefaultValue=false)] public long GuestInviteNumber{get;internal set;}
        [DataMember(EmitDefaultValue=false)] public long RecommendedVisits { get; internal set; }
        [DataMember(EmitDefaultValue=false)] public int RecommendationFollows { get; internal set; }
        [DataMember(EmitDefaultValue=false)] public int AnonymousPeakViewers{get;internal set;}
        [DataMember(EmitDefaultValue=false)] public int NewAnonymousFollowers{get;internal set;}
        [DataMember(EmitDefaultValue=false)] public int LostAnonymousFollowers{get;internal set;}
        [DataMember(IsRequired = true)] public int PeakViewers { get; internal set; }
        [DataMember(IsRequired = true)] public double AverageViewers { get; internal set; }
        [DataMember(IsRequired = true)] public int NewSubscribers { get; internal set; }
        [DataMember] public int LostSubscribers { get; internal set; }
        public int SubscriberDelta => NewSubscribers - LostSubscribers;
        [DataMember(EmitDefaultValue=false)] internal int? PaidPriceAtSettlement {get;set;}
        public int AppliedPaidPriceRubles=>PaidPriceAtSettlement??149; // original published basis for old receipts
        [DataMember(EmitDefaultValue=false)] public int AnonymousPaidSignups {get;internal set;}
        [DataMember(EmitDefaultValue=false)] public int AnonymousDonorCount {get;internal set;}
        [DataMember(EmitDefaultValue=false)] public int NewPaidSubscriptions {get;internal set;}
        [DataMember(EmitDefaultValue=false)] public int GrossPaidSubscriptionsRubles {get;internal set;}
        [DataMember(IsRequired = true)] public int GrossDonationsRubles { get; internal set; }
        [DataMember(IsRequired = true)] public int PlatformFeeRubles { get; internal set; }
        [DataMember] internal int? FeePercentAtSettlement { get; set; }
        public int AppliedPlatformFeePercent => FeePercentAtSettlement ?? StreamRules.LegacyV1PlatformFeePercent;
        [DataMember(IsRequired = true)] public int DonorCount { get; internal set; }
        [DataMember(IsRequired = true)] public int PayoutRubles { get; internal set; }
        [DataMember(IsRequired = true)] public int CorrectSorts { get; internal set; }
        [DataMember(IsRequired = true)] public int Misses { get; internal set; }
        [DataMember(IsRequired = true)] public int Answers { get; internal set; }
        [DataMember(IsRequired = true)] public int BestStreak { get; internal set; }
        [DataMember(IsRequired = true)] public int MissedQuestions { get; internal set; }
        [DataMember(IsRequired = true)] public double NormalSoundFraction { get; internal set; }
        [DataMember(IsRequired = true)] public int AudioComplaints { get; internal set; }
        [DataMember(IsRequired = true)] public int AudioRecoveries { get; internal set; }
        [DataMember(IsRequired = true)] public bool UpgradedMicrophone { get; internal set; }
        [DataMember(EmitDefaultValue=false)] public string MicrophoneProductIdAtSettlement { get; internal set; }
        public string AppliedMicrophoneId=>MicrophoneProductIdAtSettlement??(UpgradedMicrophone?EquipmentCatalog.LegacyMic:EquipmentCatalog.StarterMic);
        // Optional additions keep previous unreleased profile format readable.
        [DataMember] public int FpsShots { get; internal set; }
        [DataMember] public int FpsHits { get; internal set; }
        [DataMember] public int FpsKills { get; internal set; }
        [DataMember] public int FpsHeadshots { get; internal set; }
        [DataMember] public int FpsRounds { get; internal set; }
        [DataMember] public int FpsWins { get; internal set; }
        [DataMember] public int ArenaCreditsEarned { get; internal set; }
        [DataMember] public int ArenaCreditsSpent { get; internal set; }
        public double FpsAccuracy => FpsShots == 0 ? 0 : FpsHits / (double)FpsShots;
        [DataMember(IsRequired = true)] public string Summary { get; internal set; }
        [DataMember(EmitDefaultValue=false)] public bool IsFreeBroadcast { get; internal set; }
        [DataMember(EmitDefaultValue=false)] public BroadcastRecap Recap { get; internal set; }
        [DataMember(EmitDefaultValue=false)] public int FormatAnswered { get; internal set; }
        [DataMember(EmitDefaultValue=false)] public int FormatCorrect { get; internal set; }
        [DataMember(EmitDefaultValue=false)] public int FormatMissed { get; internal set; }
        [DataMember(EmitDefaultValue=false)] public int FormatQuestionAnswers { get; internal set; }
        [DataMember(EmitDefaultValue=false)] public bool FormatVarietyApplied { get; internal set; }

        internal bool IsValid()
        {
            return Id > 0 && StreamRules.IsFinite(ElapsedSeconds) &&
                ElapsedSeconds >= 0 && ElapsedSeconds <= (IsFreeBroadcast ? StreamRules.MaxRecordedTicks/(double)StreamRules.TickRate : StreamRules.DurationSeconds) && (Recap==null || IsFreeBroadcast==(Recap.FormatId=="free_studio")) &&
                PeakViewers >= 0 && PeakViewers <= StreamRules.MaxViewers+(IsFreeBroadcast?ChannelReach.AudienceLimit:0) &&
                AnonymousPeakViewers>=0&&AnonymousPeakViewers<=ChannelReach.AudienceLimit&&AnonymousPeakViewers<=PeakViewers&&
                NewAnonymousFollowers>=0&&NewAnonymousFollowers<=ChannelReach.FollowingLimit&&LostAnonymousFollowers>=0&&LostAnonymousFollowers<=ChannelReach.FollowingLimit&&
                (GuestCreatorId==null?GuestInviteNumber==0:IsFreeBroadcast&&CareerProfile.CreatorIndex(GuestCreatorId)>=0&&GuestInviteNumber>0&&GuestInviteNumber<=1000000000)&&
                RecommendedVisits>=0&&RecommendedVisits<=((long)StreamRules.MaxRecordedTicks/100+1)*ChannelReach.AudienceLimit&&RecommendationFollows>=0&&RecommendationFollows<=RecommendedVisits&&RecommendationFollows<=NewAnonymousFollowers&&
                (IsFreeBroadcast||RecommendedVisits==0&&RecommendationFollows==0&&AnonymousPeakViewers==0&&NewAnonymousFollowers==0&&LostAnonymousFollowers==0) &&
                StreamRules.IsFinite(AverageViewers) && AverageViewers >= 0 &&
                AverageViewers <= PeakViewers && NewSubscribers >= 0 &&
                NewSubscribers>=NewAnonymousFollowers && NewSubscribers-NewAnonymousFollowers<=StreamRules.MaxViewerIdentity &&
                LostSubscribers>=LostAnonymousFollowers && LostSubscribers-LostAnonymousFollowers<=StreamRules.MaxViewerIdentity &&
                AnonymousDonorCount>=0&&AnonymousDonorCount<=ChannelReach.MaxGroupPayments&&AnonymousPaidSignups>=0&&AnonymousPaidSignups<=ChannelReach.MaxGroupPayments&&
                (IsFreeBroadcast||AnonymousDonorCount==0&&AnonymousPaidSignups==0)&&DonorCount>=AnonymousDonorCount&&DonorCount-AnonymousDonorCount<=StreamRules.MaxViewerIdentity&&
                GrossDonationsRubles >= DonorCount * 30 && GrossDonationsRubles <= DonorCount * StreamRules.MaxDonationPerViewer &&
                NewPaidSubscriptions>=AnonymousPaidSignups && NewPaidSubscriptions-AnonymousPaidSignups<=StreamRules.MaxViewerIdentity && AppliedPaidPriceRubles>=1&&AppliedPaidPriceRubles<=10000&&GrossPaidSubscriptionsRubles==NewPaidSubscriptions*(long)AppliedPaidPriceRubles &&
                AppliedPlatformFeePercent >= 0 && AppliedPlatformFeePercent <= 100 &&
                PlatformFeeRubles == StreamRules.PlatformFeeAtRate(GrossDonationsRubles+GrossPaidSubscriptionsRubles, AppliedPlatformFeePercent) &&
                PayoutRubles == GrossDonationsRubles + GrossPaidSubscriptionsRubles - PlatformFeeRubles &&
                CorrectSorts >= 0 && CorrectSorts <= 120 && Misses >= 0 && Misses <= 120 &&
                BestStreak >= 0 && BestStreak <= CorrectSorts && Answers >= 0 && Answers <= (IsFreeBroadcast ? Math.Max(30,ElapsedSeconds*StreamRules.TickRate) : 30) &&
                MissedQuestions >= 0 && MissedQuestions <= (IsFreeBroadcast ? Math.Max(30,ElapsedSeconds*StreamRules.TickRate) : 30) &&
                StreamRules.IsFinite(NormalSoundFraction) && NormalSoundFraction >= 0 &&
                NormalSoundFraction <= 1 && AudioComplaints >= 0 && AudioComplaints <= (IsFreeBroadcast ? Math.Max(30,ElapsedSeconds*StreamRules.TickRate) : 30) &&
                AudioRecoveries >= 0 && AudioRecoveries <= AudioComplaints &&
                FpsShots >= 0 && FpsShots <= (IsFreeBroadcast ? Math.Max(2000,ElapsedSeconds*StreamRules.TickRate) : 2000) &&
                FpsHits >= 0 && FpsHits <= FpsShots && FpsKills >= 0 && FpsKills <= FpsHits &&
                FpsHeadshots >= 0 && FpsHeadshots <= FpsHits &&
                FpsRounds >= 0 && FpsRounds <= ElapsedSeconds / ArenaRules.MinimumValidRoundSeconds && FpsWins >= 0 && FpsWins <= FpsRounds &&
                ArenaCreditsEarned >= FpsWins * ArenaRules.RoundReward(0) &&
                ArenaCreditsEarned <= FpsWins * ArenaRules.RoundReward(ArenaRules.HighestLobby) &&
                ArenaCreditsSpent >= 0 && ArenaCreditsSpent <= 20000 &&
                EquipmentCatalog.Get(AppliedMicrophoneId)?.Category==EquipmentCategory.Microphone &&
                UpgradedMicrophone==(AppliedMicrophoneId!=EquipmentCatalog.StarterMic) &&
                FormatAnswered >= 0 && FormatCorrect >= 0 && FormatMissed >= 0 &&
                FormatAnswered + FormatMissed <= 4 && FormatCorrect <= FormatAnswered &&
                FormatQuestionAnswers >= 0 && FormatQuestionAnswers <= FormatAnswered &&
                Summary != null && Summary.Length <= 600 && (Recap==null || Recap.IsValid(this)) &&
                (ElapsedSeconds >= StreamRules.MinimumFollowerSeconds || (NewSubscribers == 0 && LostSubscribers == 0));
        }

    }
}
