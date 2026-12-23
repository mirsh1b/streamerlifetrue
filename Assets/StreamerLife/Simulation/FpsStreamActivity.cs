using System;

namespace StreamerLifeTrue
{
    // Game UI owns aim/bot movement and real hit confirmation.
    // These are streaming statistics, consistency guards and the independent arena reward ledger.
    internal sealed class FpsStreamActivity
    {
        private int _lastShotTick = -100;
        private int _lastRoundTick;
        private int _killsAtLastRound;
        private double _momentum;
        public int Shots { get; private set; }
        public int Hits { get; private set; }
        public int Kills { get; private set; }
        public int Headshots { get; private set; }
        public int Rounds { get; private set; }
        public int Wins { get; private set; }
        public int KillStreak { get; private set; }
        public int BestKillStreak { get; private set; }
        public int CreditsEarned { get; private set; }
        public int CreditsSpent { get; private set; }
        public double Accuracy => Shots == 0 ? 0 : Hits / (double)Shots;
        public double Momentum => _momentum;
        public ArenaWallet Wallet { get; }

        internal FpsStreamActivity(ArenaWallet wallet)
        {
            Wallet = wallet.Copy();
        }

        public void Tick() { _momentum *= 0.9988; }

        public bool RecordShot(int tick, bool hit, bool killed, bool headshot)
        {
            if ((killed || headshot) && !hit) return false;
            if (tick - _lastShotTick < (int)Math.Ceiling(ArenaRules.MinimumShotInterval * StreamRules.TickRate))
                return false;
            _lastShotTick = tick;
            Shots++;
            if (hit) Hits++;
            if (headshot) Headshots++;
            if (killed)
            {
                Kills++;
                KillStreak++;
                BestKillStreak = Math.Max(BestKillStreak, KillStreak);
                _momentum = StreamRules.Clamp(_momentum + 0.095 + (headshot ? 0.035 : 0), -1, 1);
            }
            else if (hit) _momentum = StreamRules.Clamp(_momentum + 0.035, -1, 1);
            else
            {
                KillStreak = 0;
                _momentum = StreamRules.Clamp(_momentum - 0.025, -1, 1);
            }
            return true;
        }

        public bool RecordRound(int tick, bool won, int lobbyTier)
        {
            if (tick - _lastRoundTick < ArenaRules.MinimumValidRoundSeconds * StreamRules.TickRate ||
                lobbyTier < 0 || lobbyTier > ArenaRules.MaxLobby(Wallet.Wins) ||
                won && Kills <= _killsAtLastRound)
                return false;
            if (won)
            {
                if (!Wallet.WinRound(lobbyTier)) return false;
                Wins++;
                CreditsEarned += ArenaRules.RoundReward(lobbyTier);
            }
            Rounds++;
            _lastRoundTick = tick;
            _killsAtLastRound = Kills;
            _momentum = StreamRules.Clamp(_momentum + (won ? 0.20 : -0.18), -1, 1);
            return true;
        }

        public bool Purchase(ArenaUpgrade upgrade)
        {
            int cost = ArenaRules.UpgradeCost(upgrade, Wallet.Level(upgrade));
            if (!Wallet.Purchase(upgrade)) return false;
            CreditsSpent += cost;
            return true;
        }
    }
}
