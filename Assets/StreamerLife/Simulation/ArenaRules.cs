using System;
using System.Runtime.Serialization;

namespace StreamerLifeTrue
{
    // Fictional offline arena credits are never money and do not touch the streaming wallet.
    public enum ArenaUpgrade { AimAssist, WidePulse, Scanner, Turbo, AutoPulse, Rebound }

    public static class ArenaRules
    {
        public const int RoundSeconds = 35;
        public const int MinimumValidRoundSeconds = 30;
        public const int MaxUpgradeLevel = 3;
        public const int UpgradeCount = 6;
        public const int HighestLobby = 5;
        public const double MinimumShotInterval = 0.075;

        public static int UnlockedFinish(int wins)
        {
            if (wins >= 15) return 3;
            if (wins >= 7) return 2;
            if (wins >= 3) return 1;
            return 0;
        }

        public static int MaxLobby(int wins)
        {
            if (wins >= 60) return 5;
            if (wins >= 30) return 4;
            if (wins >= 15) return 3;
            if (wins >= 7) return 2;
            if (wins >= 3) return 1;
            return 0;
        }

        public static int RoundReward(int lobbyTier)
        {
            return lobbyTier < 0 || lobbyTier > HighestLobby ? 0 : 100 + lobbyTier * 45;
        }

        public static int UpgradeCost(ArenaUpgrade upgrade, int currentLevel)
        {
            if (!Enum.IsDefined(typeof(ArenaUpgrade), upgrade) || currentLevel < 0 || currentLevel >= MaxUpgradeLevel)
                return 0;
            int baseCost;
            switch (upgrade)
            {
                case ArenaUpgrade.AimAssist: baseCost = 180; break;
                case ArenaUpgrade.WidePulse: baseCost = 100; break;
                case ArenaUpgrade.Scanner: baseCost = 90; break;
                case ArenaUpgrade.Turbo: baseCost = 140; break;
                case ArenaUpgrade.AutoPulse: baseCost = 220; break;
                default: baseCost = 160; break;
            }
            return baseCost * (1 << currentLevel);
        }

        public static string UpgradeName(ArenaUpgrade upgrade)
        {
            switch (upgrade)
            {
                case ArenaUpgrade.AimAssist: return "Стабилизация";
                case ArenaUpgrade.WidePulse: return "Широкий импульс";
                case ArenaUpgrade.Scanner: return "Сканер";
                case ArenaUpgrade.Turbo: return "Турбо";
                case ArenaUpgrade.AutoPulse: return "Автоимпульс";
                case ArenaUpgrade.Rebound: return "Рикошет";
                default: return "Модификатор";
            }
        }
    }

    [DataContract]
    internal sealed class ArenaWallet
    {
        [DataMember(IsRequired = true)] public int Credits { get; private set; }
        [DataMember(IsRequired = true)] public int Wins { get; private set; }
        [DataMember] public int Finish { get; private set; }
        [DataMember(IsRequired = true)] public long TotalEarned { get; private set; }
        [DataMember(IsRequired = true)] public long TotalSpent { get; private set; }
        [DataMember(IsRequired = true)] private int[] _levels = new int[ArenaRules.UpgradeCount];

        public int Level(ArenaUpgrade upgrade)
        {
            if (!Enum.IsDefined(typeof(ArenaUpgrade), upgrade)) return 0;
            return _levels[(int)upgrade];
        }

        public ArenaWallet Copy()
        {
            var next = (ArenaWallet)MemberwiseClone();
            next._levels = (int[])_levels.Clone();
            return next;
        }

        public bool WinRound(int lobbyTier)
        {
            if (lobbyTier < 0 || lobbyTier > ArenaRules.MaxLobby(Wins)) return false;
            int reward = ArenaRules.RoundReward(lobbyTier);
            if (Credits > StreamRules.WealthLimit - reward || Wins == int.MaxValue) return false;
            Credits += reward;
            TotalEarned += reward;
            Wins++;
            return true;
        }

        public bool EquipFinish(int finish)
        {
            if (finish < 0 || finish > ArenaRules.UnlockedFinish(Wins)) return false;
            Finish = finish;
            return true;
        }

        public bool Purchase(ArenaUpgrade upgrade)
        {
            if (!Enum.IsDefined(typeof(ArenaUpgrade), upgrade)) return false;
            int level = Level(upgrade);
            int price = ArenaRules.UpgradeCost(upgrade, level);
            if (price <= 0 || Credits < price) return false;
            Credits -= price;
            TotalSpent += price;
            _levels[(int)upgrade]++;
            return true;
        }

        public bool IsValid()
        {
            if (Credits < 0 || Credits > StreamRules.WealthLimit || Wins < 0 || Finish < 0 || Finish > ArenaRules.UnlockedFinish(Wins) ||
                TotalEarned < (long)Wins * ArenaRules.RoundReward(0) ||
                TotalEarned > (long)Wins * ArenaRules.RoundReward(ArenaRules.HighestLobby) ||
                TotalSpent < 0 || TotalEarned - TotalSpent != Credits ||
                _levels == null || _levels.Length != ArenaRules.UpgradeCount) return false;
            long actualSpent = 0;
            for (int i = 0; i < _levels.Length; i++)
            {
                if (_levels[i] < 0 || _levels[i] > ArenaRules.MaxUpgradeLevel) return false;
                for (int level = 0; level < _levels[i]; level++)
                    actualSpent += ArenaRules.UpgradeCost((ArenaUpgrade)i, level);
            }
            return TotalSpent == actualSpent;
        }
    }
}
