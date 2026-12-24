using System;
using System.Collections.Generic;
using System.Globalization;

namespace StreamerLifeTrue
{
    // Pure domain state. The Unity controller supplies active gameplay time only.
    public sealed partial class StreamSession
    {
        private readonly ParcelGame _game;
        private readonly FpsStreamActivity _fps;
        private bool _useFps;
        private int _lastInteraction = -100000, _lastConversationAnswer=-100000;
        private double ConversationMomentum=>_chat.Answers<=0?0:StreamRules.Clamp((1-Math.Exp(-_chat.Answers/2.0))*Math.Exp(-Math.Max(0,(long)_tick-_lastConversationAnswer)/(36.0*StreamRules.TickRate)),0,1);
        internal bool PostChannelText(string text)=>HostAtDesk&&!IsComplete&&_chat.PostPlayerText(_tick,text);
        public bool HostAtDesk{get;private set;}=true;
        private int _awayStarted;
        private bool _awayReported;
        internal bool SetHostAtDesk(bool present)
        {
            if(IsComplete)return false;
            if(HostAtDesk==present)return true;
            if(!present)
            {
                _awayStarted=_tick;_awayReported=false;
                // Previously earned events remain recorded, but stale recent-interaction
                // windows must not continue generating money after a real departure.
                _lastInteraction=-100000;_lastConversationAnswer=-100000;
                _reach?.DismissRecentActivity(CreatorEvidence);
            }
            else if(_awayReported)_chat.HostReturned(_tick,_audience);
            HostAtDesk=present;return true;
        }
        private int _freeGameTicks;
        private int ArenaTick => IsFreeBroadcast ? _freeGameTicks : _tick;
        public bool IsFreeBroadcast => Draft.FormatId=="free_studio";
        private bool UsesParcelGame => !IsFreeBroadcast && !_useFps && !_usesEntertainment && !_usesPracticeFormat;
        internal bool SetFreeGame(bool enabled)
        {
            if (!IsFreeBroadcast || IsComplete || !HostAtDesk) return false;
            if (_useFps==enabled) return true;
            _useFps=enabled;
            _chat.SwitchFreeSource(enabled,_tick);
            return true;
        }
        private readonly bool _usesEntertainment;
        private readonly bool _usesPracticeFormat;
        private readonly AudienceModel _audience;
        private readonly ChatFeed _chat;
        private readonly ChannelReach _reach;
        private readonly RegularJournal _regulars;
        internal List<ChannelRegular> RegularSnapshot()=>_regulars?.Snapshot();
        private readonly Dictionary<long,int> _inheritedGroups;
        private int _combinedPeak;
        private readonly BroadcastTimeline _diaryTimeline;
        private int _entertainmentComments;
        private int _lastEntertainmentCommentTick=-20*StreamRules.TickRate;
        private int _tick;
        private double _requested;
        private long _viewerTicks;
        private int _normalSoundTicks;
        private StreamResult _result;
        private readonly Action<int> _onJoin;
        private readonly Action<int, int> _onDonate;
        private readonly Action<int> _onFollow;
        private readonly Action<int> _onMembership;
        private readonly long _membershipStart;
        public int PaidSubscribers
        {
            get
            {
                long now=_membershipStart+_tick;int n=_audience.Memberships.Count(now);
                if(_reach!=null)return n+_reach.PaidAt(now);
                if(_inheritedGroups!=null)foreach(var b in _inheritedGroups)if(b.Key>now)n+=b.Value;
                return n;
            }
        }
        internal long MembershipEndTick=>_membershipStart+_tick;
        internal Dictionary<long,int> GroupMembershipSnapshot()=>_reach?.MembershipSnapshot(MembershipEndTick);
        public int NewPaidSubscriptions=>_audience.Memberships.Joined+(_reach?.NewPaid??0);
        public int GrossPaidSubscriptionsRubles=>NewPaidSubscriptions*PaidMemberships.PriceRubles;
        internal Dictionary<int,long> MembershipSnapshot()=>_audience.Memberships.Snapshot(_membershipStart+_tick);


        internal StreamSession(int id, int seed, int subscribers, double reputation,
            long careerTime, bool upgraded, double microphoneGain,
            IEnumerable<int> known, IEnumerable<int> followers, ArenaWallet arenaWallet = null, bool useFps = true,
            BroadcastDraft draft = null, IReadOnlyList<StreamResult> history = null, string microphoneId = null, IEnumerable<int> chatBans = null, Dictionary<int,long> memberships = null, long membershipStart=0, int anonymousFollowers=0,Dictionary<long,int> groupMemberships=null,IReadOnlyList<ChannelRegular> regulars=null)
        {
            Id = id;
            Seed = seed;
            MicrophoneProductId = microphoneId ?? (upgraded?EquipmentCatalog.LegacyMic:EquipmentCatalog.StarterMic);
            UpgradedMicrophone = MicrophoneProductId!=EquipmentCatalog.StarterMic;
            MicGain = microphoneGain;
            Draft = draft ?? BroadcastRules.DefaultDraft();
            _diaryTimeline = new BroadcastTimeline(MicQuality == MicQuality.Clipping);
            _game = new ParcelGame(unchecked(seed ^ 0x3236A81));
            _usesEntertainment = Draft.FormatId=="virtual_entertainment";
            _usesPracticeFormat = BroadcastRules.IsPracticeFormat(Draft.FormatId);
            _useFps = !IsFreeBroadcast&&useFps&&!_usesEntertainment&&!_usesPracticeFormat;
            _fps = new FpsStreamActivity(arenaWallet ?? new ArenaWallet());
            if(regulars!=null)_regulars=new RegularJournal(id,regulars);
            _membershipStart=membershipStart;_inheritedGroups=groupMemberships;
            if(IsFreeBroadcast)_reach=new ChannelReach(seed,subscribers,anonymousFollowers,reputation,groupMemberships,membershipStart,history);
            _audience = new AudienceModel(seed, subscribers, reputation, careerTime, known, followers, startEmpty:IsFreeBroadcast,memberships:memberships,membershipStart:membershipStart);
            _chat = new ChatFeed(seed, _useFps, _usesEntertainment, _usesPracticeFormat?Draft.FormatId:null, free:IsFreeBroadcast, bans:chatBans);
            InitializeFormats(seed,history);
            _onJoin = viewer => _chat.Joined(_tick, _audience, viewer,_regulars?.Recall(viewer));
            _onDonate = (viewer, amount) => _chat.Donation(_tick, viewer, amount);
            _onMembership=viewer=>_chat.Membership(_tick,viewer);
            _onFollow = viewer => _chat.Followed(_tick, viewer);
        }

        internal string ActualCreatorId{get;private set;}
        internal long ActualCreatorInvite{get;private set;}
        internal void SetActualGuest(string id,long number){ActualCreatorId=id;ActualCreatorInvite=number;}
        internal long DisclosedStudioOfferId{get;private set;}
        internal int ChannelAnswerCount=>_chat.Answers;
        internal void AnnounceStudioPartner(long offerId,string partner)
        {
            if(DisclosedStudioOfferId!=0||offerId<=0||!IsFreeBroadcast||IsComplete)return;
            DisclosedStudioOfferId=offerId;_chat.AnnounceStudioPartner(_tick,partner);
            _diaryTimeline.Add(BroadcastEventKind.StudioPartnerDisclosed,_tick,0,offerId);
        }
        public BroadcastDraft Draft { get; }
        public IReadOnlyList<BroadcastEvent> DiaryEvents => _diaryTimeline.Events;
        internal List<BroadcastEvent> FinalDiaryEvents()=>_diaryTimeline.Finish(_tick);
        internal long CreatorEvidence=>(long)_chat.Answers+_fps.Kills+_fps.Rounds+FormatAnswered;
        public int Id { get; }
        public int Seed { get; }
        public double ElapsedSeconds => _tick / (double)StreamRules.TickRate;
        // Free broadcasts have no gameplay countdown. The bound only protects integer tick arithmetic.
        public double DurationSeconds => IsFreeBroadcast ? double.PositiveInfinity : StreamRules.DurationSeconds;
        private int LastTick => IsFreeBroadcast ? StreamRules.MaxRecordedTicks : StreamRules.DurationSeconds * StreamRules.TickRate;
        public int Viewers => _audience.Count+(_reach?.Watching??0);
        public long RecommendedVisits=>_reach?.RecommendedVisits??0;
        public int RecommendationFollows=>_reach?.RecommendationFollows??0;
        public int AnonymousViewers=>_reach?.Watching??0;
        public int PeakViewers => _reach==null?_audience.Peak:_combinedPeak;
        public double AverageViewers => _tick == 0 ? 0 : _viewerTicks / (double)_tick;
        public IReadOnlyList<ChatMessage> Chat => _chat.Messages;
        internal bool CanModerateChatAuthor(int viewerId)=>_chat.HasVisibleAuthor(viewerId);
        internal void ApplyChatBan(int viewerId,bool banned)
        {
            _chat.ChangeBan(viewerId,banned);
            if(banned && _formatQuestions?.CurrentViewerId==viewerId)_formatQuestions.WithdrawViewer(viewerId);
        }
        public StreamQuestion ActiveQuestion => _chat.Question;
        public IReadOnlyList<Parcel> Parcels => _game.Parcels;
        public bool UsesFps => _useFps;
        public bool UsesEntertainment=>_usesEntertainment;
        public int Score => _useFps ? _fps.Kills : (!UsesParcelGame)?0:_game.Score;
        public int Streak => _useFps ? _fps.KillStreak : (!UsesParcelGame)?0:_game.Streak;
        public int Misses => _useFps ? _fps.Shots - _fps.Hits : (!UsesParcelGame)?0:_game.Misses;
        public int FpsShots => _fps.Shots;
        public int FpsHits => _fps.Hits;
        public int FpsKills => _fps.Kills;
        public int FpsHeadshots => _fps.Headshots;
        public int FpsRounds => _fps.Rounds;
        public int FpsWins => _fps.Wins;
        public double FpsAccuracy => _fps.Accuracy;
        public int ArenaCredits => _fps.Wallet.Credits;
        public int ArenaWins => _fps.Wallet.Wins;
        public int ArenaFinish => _fps.Wallet.Finish;
        internal bool EquipArenaFinish(int finish) => _useFps && !IsComplete && _fps.Wallet.EquipFinish(finish);
        public int ArenaLevel(ArenaUpgrade upgrade) => _fps.Wallet.Level(upgrade);
        internal ArenaWallet ArenaSnapshot() => _fps.Wallet.Copy();
        public double MicGain { get; private set; }
        public bool UpgradedMicrophone { get; }
        public string MicrophoneProductId { get; }
        public MicQuality MicQuality => StreamRules.EvaluateMic(MicGain, MicrophoneProductId);
        public double MicLevel => StreamRules.SignalLevel(MicGain, MicrophoneProductId);
        public int GrossDonationsRubles => _audience.GrossDonations+(_reach?.Donations??0);
        public int NewSubscribers => ElapsedSeconds >= StreamRules.MinimumFollowerSeconds ? _audience.NewSubscribers+(_reach?.New??0) : 0;
        public bool IsComplete => _result != null || _tick >= LastTick;
        public int LostSubscribers => ElapsedSeconds >= StreamRules.MinimumFollowerSeconds ? _audience.LostSubscribers+(_reach?.Lost??0) : 0;
        internal IEnumerable<int> LostFollowerIds => _audience.LostFollowerIds;
        internal IEnumerable<int> SeenIds => _audience.SeenIds;
        internal IEnumerable<int> NewFollowerIds => _audience.NewFollowerIds;

        internal void Advance(double activeSeconds)
        {
            if (IsComplete || !StreamRules.IsFinite(activeSeconds) || activeSeconds <= 0) return;
            _requested = Math.Min(LastTick / (double)StreamRules.TickRate, _requested + activeSeconds);
            int target = Math.Min(LastTick,
                (int)Math.Floor(_requested * StreamRules.TickRate + 1e-8));
            while (_tick < target)
            {
                _tick++;
                // Area under the viewer curve counts the preceding interval, not the next sample.
                _viewerTicks += Viewers;
                if (MicQuality == MicQuality.Normal) _normalSoundTicks++;
                _diaryTimeline.AudioTick(_tick, MicQuality);
                if (_useFps) { _fps.Tick(); if (IsFreeBroadcast&&HostAtDesk) _freeGameTicks++; }
                else if (UsesParcelGame && _game.Tick(_tick)) _chat.Sorted(_tick, _audience, false, 0);
                double delivery=_useFps?_fps.Momentum:_usesEntertainment?.10:_usesPracticeFormat?FormatMomentum:IsFreeBroadcast?ConversationMomentum:_game.Momentum;
                // The recorded shot/round and installed mic still have their exact real outcome; only presentation loses pace.
                delivery=Math.Max(-1,delivery-PresenterStrain*(.13+.25*Math.Max(0,delivery)));
                bool awayLong=!HostAtDesk&&(long)_tick-_awayStarted>=12*StreamRules.TickRate;
                if(awayLong)delivery=Math.Min(delivery,-.35);
                _audience.Tick(_tick, MicQuality, StreamRules.MicClarity(MicrophoneProductId), delivery, _chat.Question?.Viewer ?? -1,
                    _onJoin, _onDonate, _onFollow, allowSupport: HostAtDesk&&(!IsFreeBroadcast || ((_chat.Answers>0||_fps.Hits>0||_fps.Rounds>0)&&(long)_tick-_lastInteraction<=40*StreamRules.TickRate)),
                    allowMembership:HostAtDesk&&IsFreeBroadcast && (long)_tick-_lastInteraction<=40*StreamRules.TickRate &&
                        (_chat.Answers>0||_fps.Kills>0||_fps.Rounds>0),membership:_onMembership);
                _chat.Tick(_tick, _audience, MicQuality);
                if(awayLong&&!_awayReported&&_audience.Count>0)
                {_awayReported=true;_chat.HostAway(_tick,_audience);}
                AdvanceActivity();
                _reach?.Tick(_tick,_audience.Count,CreatorEvidence,MicQuality,!_useFps&&(long)_tick-_lastConversationAnswer<=18*StreamRules.TickRate,
                    awayLong?Math.Max(PresenterStrain,.65):PresenterStrain,HostAtDesk);if(_reach!=null)_combinedPeak=Math.Max(_combinedPeak,Viewers);
            }
        }

        internal bool Sort(ParcelShape lane)
        {
            if (!UsesParcelGame || IsComplete || !HostAtDesk || !_game.Sort(lane, out bool correct, out bool practice)) return false;
            if (!practice || correct) _chat.Sorted(_tick, _audience, correct, _game.Streak);
            return true;
        }

        internal bool RecordFpsShot(bool hit, bool killed, bool headshot)
        {
            if (!_useFps || IsComplete || !HostAtDesk || !_fps.RecordShot(ArenaTick, hit, killed, headshot)) return false;
            if(hit) _lastInteraction=_tick;
            _chat.FpsShot(_tick, _audience, hit, killed, headshot, _fps.KillStreak);
            if(killed){_diaryTimeline.Add(BroadcastEventKind.FirstTag,_tick);ApplyVarietyAfterRealAction();}
            return true;
        }

        internal bool RecordFpsRound(bool won, int lobbyTier)
        {
            if (!_useFps || IsComplete || !HostAtDesk || !_fps.RecordRound(ArenaTick, won, lobbyTier)) return false;
            _lastInteraction=_tick;
            _chat.FpsRound(_tick, _audience, won);
            _diaryTimeline.Add(BroadcastEventKind.RoundCompleted,_tick,_fps.Rounds);
            ApplyVarietyAfterRealAction();
            if(won){_diaryTimeline.Add(BroadcastEventKind.RoundWon,_tick,_fps.Wins);_regulars?.Witness(_audience,ViewerMemoryKind.SawRoundWin); }
            return true;
        }

        internal bool PurchaseArenaUpgrade(ArenaUpgrade upgrade)
        {
            if (!_useFps || IsComplete || !_fps.Purchase(upgrade)) return false;
            _chat.FpsUpgrade(_tick, _audience, upgrade);
            return true;
        }

        internal void RecordStudioScene(BroadcastScene previous,BroadcastScene next,bool oldCamera,bool newCamera)
        {
            if(IsComplete)return;
            if(previous!=next)_diaryTimeline.Add(BroadcastEventKind.SceneChanged,_tick,(int)next);
            if(oldCamera!=newCamera)_diaryTimeline.Add(BroadcastEventKind.CameraStateChanged,_tick,newCamera?1:0);
        }

        internal void RecordEntertainmentOutcome(EntertainmentReceipt receipt)
        {
            if(IsComplete||!HostAtDesk||receipt==null||!receipt.DuringBroadcast)return;
            _diaryTimeline.Add(BroadcastEventKind.EntertainmentPlayed,_tick,(int)receipt.Kind+1,receipt.Id);
            if(_usesEntertainment)ApplyVarietyAfterRealAction();
            // Supervising audience sees actual content. Stakes/wins do NOT buy followers or donations;
            // reactions are throttled, the separate donation RNG still only runs with active time.
            if(_audience.Count<=0||_entertainmentComments>=3||
                _tick-_lastEntertainmentCommentTick<20*StreamRules.TickRate)return;
            _lastEntertainmentCommentTick=_tick;_entertainmentComments++;
            _chat.Entertainment(_tick,_audience,receipt);
            _audience.AddEngagement(_entertainmentComments==3?-.015:.015);
        }

        internal bool AnswerQuestion()
        {
            int answeredViewer=_chat.Question?.Viewer??-1;
            if(IsComplete||!HostAtDesk||HostAnswerWaitSeconds>0||!_chat.Answer(_tick,_audience))return false;
            _lastActualAnswer=_tick;
            _regulars?.ActualReply(answeredViewer,_audience);
            _lastInteraction=_tick;
            _lastConversationAnswer=_tick;
            _diaryTimeline.Add(BroadcastEventKind.ViewerAnswered,_tick,_chat.Answers);
            return true;
        }

        internal bool SetMicGain(double gain)
        {
            if (IsComplete || !StreamRules.IsFinite(gain) || gain < 0 || gain > 1) return false;
            MicQuality old = MicQuality;
            MicGain = gain;
            _chat.OnAudioChanged(_tick, _audience, old, MicQuality);
            if(old==MicQuality.Clipping&&MicQuality==MicQuality.Normal)_regulars?.Witness(_audience,ViewerMemoryKind.HeardMixRepair);
            // Correcting gain is useful but repeatedly toggling it is not audience-producing content.
            if(old!=MicQuality.Clipping&&MicQuality==MicQuality.Clipping)
                _diaryTimeline.Add(BroadcastEventKind.ClippingStarted,_tick);
            return true;
        }

        internal StreamResult Freeze()
        {
            if (_result != null) return _result;
            FreezeFormat();
            double normal = _tick == 0 ? 0 : _normalSoundTicks / (double)_tick;
            int gross = GrossDonationsRubles;
            int fee = StreamRules.PlatformFee(gross+GrossPaidSubscriptionsRubles);
            var results = new StreamResult
            {
                IsFreeBroadcast = IsFreeBroadcast, GuestCreatorId=ActualCreatorId, GuestInviteNumber=ActualCreatorInvite, RecommendedVisits=RecommendedVisits, RecommendationFollows=RecommendationFollows, PaidPriceAtSettlement=NewPaidSubscriptions>0?(int?)PaidMemberships.PriceRubles:null, AnonymousPeakViewers=_reach?.Peak??0, NewAnonymousFollowers=_reach?.New??0, LostAnonymousFollowers=_reach?.Lost??0, Id = Id, Seed = Seed, UpgradedMicrophone = UpgradedMicrophone, MicrophoneProductIdAtSettlement=MicrophoneProductId,
                ElapsedSeconds = ElapsedSeconds, PeakViewers = PeakViewers,
                AverageViewers = AverageViewers, NewSubscribers = NewSubscribers, LostSubscribers = LostSubscribers,
                GrossDonationsRubles = gross, PlatformFeeRubles = fee, FeePercentAtSettlement = StreamRules.PlatformFeePercent,
                PayoutRubles = gross + GrossPaidSubscriptionsRubles - fee, NewPaidSubscriptions=NewPaidSubscriptions, GrossPaidSubscriptionsRubles=GrossPaidSubscriptionsRubles,
                DonorCount = _audience.DonorCount+(_reach?.Donors??0), AnonymousDonorCount=_reach?.Donors??0, AnonymousPaidSignups=_reach?.NewPaid??0,
                CorrectSorts = !UsesParcelGame ? 0 : _game.Score, Misses = !UsesParcelGame ? 0 : _game.Misses,
                FpsShots = _fps.Shots, FpsHits = _fps.Hits, FpsKills = _fps.Kills,
                FpsHeadshots = _fps.Headshots, FpsRounds = _fps.Rounds, FpsWins = _fps.Wins,
                ArenaCreditsEarned = _fps.CreditsEarned, ArenaCreditsSpent = _fps.CreditsSpent,
                Answers = _chat.Answers, BestStreak = !UsesParcelGame ? 0 : _game.BestStreak, MissedQuestions = _chat.MissedQuestions,
                AudioComplaints = _chat.AudioComplaints, AudioRecoveries = _chat.AudioRecoveries,
                NormalSoundFraction = normal, Summary = Summary(normal, gross),
                FormatAnswered=FormatAnswered,FormatCorrect=FormatCorrect,FormatMissed=FormatMissed,
                FormatQuestionAnswers=FormatQuestionAnswers,FormatVarietyApplied=VarietyBonusApplied
            };
            _diaryTimeline.Finish(_tick);
            _result = results;
            return _result;
        }

        private string Summary(double normal, int gross)
        {
            if (ElapsedSeconds < StreamRules.MinimumFollowerSeconds)
                return "Эфир завершён рано. Такой короткий выпуск не даёт прироста аудитории. " +
                    (gross == 0 ? "Поддержки от зрителей не было." : "Полученная поддержка учтена.");
            string sound = "Звук был в норме " + (normal * 100).ToString("0", CultureInfo.InvariantCulture) + " % эфира.";
            if (_chat.AudioComplaints > 0) sound += $" Жалоб на звук: {_chat.AudioComplaints}.";
            if (_chat.AudioRecoveries > 0) sound += $" Удалось поправить уровень: {_chat.AudioRecoveries}.";
            if (_chat.Answers > 0 || _chat.MissedQuestions > 0)
                sound += $" Ответов в чате: {_chat.Answers}; пропущено: {_chat.MissedQuestions}.";
            if (_fps.Shots > 0)
                sound += $" Арена: {_fps.Kills} выбиваний, точность {_fps.Accuracy.ToString("P0", CultureInfo.GetCultureInfo("ru-RU"))}, побед {_fps.Wins}/{_fps.Rounds}.";
            if(_formatActivity!=null) sound += $" Заданий формата: {FormatAnswered} отвечено, {FormatCorrect} верно, {FormatMissed} пропущено.";
            if (LostSubscribers > 0) sound += $" Отписалось зрителей: {LostSubscribers}.";
            sound += gross == 0 ? " Донатов в этот раз не было." : $" Поддержка от {_audience.DonorCount} зрителей.";
            return sound;
        }
    }
}
