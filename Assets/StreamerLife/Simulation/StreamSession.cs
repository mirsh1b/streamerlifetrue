using System;
using System.Collections.Generic;
using System.Globalization;

namespace StreamerLifeTrue
{
    // Pure domain state. The Unity controller supplies active gameplay time only.
    public sealed class StreamSession
    {
        private readonly ParcelGame _game;
        private readonly AudienceModel _audience;
        private readonly ChatFeed _chat;
        private int _tick;
        private double _requested;
        private long _viewerTicks;
        private int _normalSoundTicks;
        private StreamResult _result;
        private readonly Action<int> _onJoin;
        private readonly Action<int, int> _onDonate;
        private readonly Action<int> _onFollow;

        internal StreamSession(int id, int seed, int subscribers, double reputation,
            long careerTime, bool upgraded, double microphoneGain,
            IEnumerable<int> known, IEnumerable<int> followers)
        {
            Id = id;
            Seed = seed;
            UpgradedMicrophone = upgraded;
            MicGain = microphoneGain;
            _game = new ParcelGame(unchecked(seed ^ 0x3236A81));
            _audience = new AudienceModel(seed, subscribers, reputation, careerTime, known, followers);
            _chat = new ChatFeed(seed);
            _onJoin = viewer => _chat.Joined(_tick, _audience, viewer);
            _onDonate = (viewer, amount) => _chat.Donation(_tick, viewer, amount);
            _onFollow = viewer => _chat.Followed(_tick, viewer);
        }

        public int Id { get; }
        public int Seed { get; }
        public double ElapsedSeconds => _tick / (double)StreamRules.TickRate;
        public double DurationSeconds => StreamRules.DurationSeconds;
        public int Viewers => _audience.Count;
        public int PeakViewers => _audience.Peak;
        public double AverageViewers => _tick == 0 ? 0 : _viewerTicks / (double)_tick;
        public IReadOnlyList<ChatMessage> Chat => _chat.Messages;
        public StreamQuestion ActiveQuestion => _chat.Question;
        public IReadOnlyList<Parcel> Parcels => _game.Parcels;
        public int Score => _game.Score;
        public int Streak => _game.Streak;
        public int Misses => _game.Misses;
        public double MicGain { get; private set; }
        public bool UpgradedMicrophone { get; }
        public MicQuality MicQuality => StreamRules.EvaluateMic(MicGain, UpgradedMicrophone);
        public double MicLevel => StreamRules.SignalLevel(MicGain, UpgradedMicrophone);
        public int GrossDonationsRubles => _audience.GrossDonations;
        public int NewSubscribers => ElapsedSeconds >= StreamRules.MinimumPayableSeconds ? _audience.NewSubscribers : 0;
        public bool IsComplete => _result != null || _tick >= StreamRules.DurationSeconds * StreamRules.TickRate;
        internal IEnumerable<int> SeenIds => _audience.SeenIds;
        internal IEnumerable<int> NewFollowerIds => _audience.NewFollowerIds;

        internal void Advance(double activeSeconds)
        {
            if (IsComplete || !StreamRules.IsFinite(activeSeconds) || activeSeconds <= 0) return;
            _requested = Math.Min(DurationSeconds, _requested + activeSeconds);
            int target = Math.Min(StreamRules.DurationSeconds * StreamRules.TickRate,
                (int)Math.Floor(_requested * StreamRules.TickRate + 1e-8));
            while (_tick < target)
            {
                _tick++;
                // Area under the viewer curve counts the preceding interval, not the next sample.
                _viewerTicks += Viewers;
                if (MicQuality == MicQuality.Normal) _normalSoundTicks++;
                if (_game.Tick(_tick)) _chat.Sorted(_tick, _audience, false, 0);
                _audience.Tick(_tick, MicQuality, _game.Momentum, _chat.Question?.Viewer ?? -1,
                    _onJoin, _onDonate, _onFollow);
                _chat.Tick(_tick, _audience, MicQuality);
            }
        }

        internal bool Sort(ParcelShape lane)
        {
            if (IsComplete || !_game.Sort(lane, out bool correct, out bool practice)) return false;
            if (!practice || correct) _chat.Sorted(_tick, _audience, correct, _game.Streak);
            return true;
        }

        internal bool AnswerQuestion()
        {
            return !IsComplete && _chat.Answer(_tick, _audience);
        }

        internal bool SetMicGain(double gain)
        {
            if (IsComplete || !StreamRules.IsFinite(gain) || gain < 0 || gain > 1) return false;
            MicQuality old = MicQuality;
            MicGain = gain;
            _chat.OnAudioChanged(_tick, _audience, old, MicQuality);
            return true;
        }

        internal StreamResult Freeze()
        {
            if (_result != null) return _result;
            double normal = _tick == 0 ? 0 : _normalSoundTicks / (double)_tick;
            int gross = GrossDonationsRubles;
            int fee = StreamRules.PlatformFee(gross);
            var results = new StreamResult
            {
                Id = Id, Seed = Seed, UpgradedMicrophone = UpgradedMicrophone,
                ElapsedSeconds = ElapsedSeconds, PeakViewers = PeakViewers,
                AverageViewers = AverageViewers, NewSubscribers = NewSubscribers,
                GrossDonationsRubles = gross, PlatformFeeRubles = fee, PayoutRubles = gross - fee,
                DonorCount = _audience.DonorCount,
                CorrectSorts = Score, Misses = Misses, Answers = _chat.Answers,
                BestStreak = _game.BestStreak, MissedQuestions = _chat.MissedQuestions,
                AudioComplaints = _chat.AudioComplaints, AudioRecoveries = _chat.AudioRecoveries,
                NormalSoundFraction = normal, Summary = Summary(normal, gross)
            };
            _result = results;
            return _result;
        }

        private string Summary(double normal, int gross)
        {
            if (ElapsedSeconds < StreamRules.MinimumPayableSeconds)
                return "Эфир завершён рано. Такой короткий выпуск не даёт прироста аудитории. " +
                    (gross == 0 ? "Поддержки от зрителей не было." : "Полученная поддержка учтена.");
            string sound = "Звук был в норме " + (normal * 100).ToString("0", CultureInfo.InvariantCulture) + " % эфира.";
            if (_chat.AudioComplaints > 0) sound += $" Жалоб на звук: {_chat.AudioComplaints}.";
            if (_chat.AudioRecoveries > 0) sound += $" Удалось поправить уровень: {_chat.AudioRecoveries}.";
            if (_chat.Answers > 0 || _chat.MissedQuestions > 0)
                sound += $" Ответов в чате: {_chat.Answers}; пропущено: {_chat.MissedQuestions}.";
            sound += gross == 0 ? " Донатов в этот раз не было." : $" Поддержка от {_audience.DonorCount} зрителей.";
            return sound;
        }
    }
}
