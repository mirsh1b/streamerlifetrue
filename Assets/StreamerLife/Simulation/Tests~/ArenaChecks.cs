using System;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    private static void WalletEdgeCases()
    {
        var wallet = new ArenaWallet();
        Check(!wallet.WinRound(1) && !wallet.Purchase(ArenaUpgrade.Scanner), "locked lobby and unaffordable upgrade rejected");
        Check(!wallet.EquipFinish(1), "initial cosmetic locked");
        for (int i = 0; i < 80; i++)
            Check(wallet.WinRound(ArenaRules.MaxLobby(wallet.Wins)), "valid unlocked lobby win");
        Check(wallet.IsValid() && ArenaRules.MaxLobby(wallet.Wins) == ArenaRules.HighestLobby, "lobby milestones reached");
        Check(wallet.EquipFinish(3) && wallet.Finish == 3 && !wallet.EquipFinish(4),
            "cosmetic milestone and invalid option guarded");
        foreach (ArenaUpgrade upgrade in Enum.GetValues(typeof(ArenaUpgrade)))
        {
            for (int level = 0; level < ArenaRules.MaxUpgradeLevel; level++)
            {
                int before = wallet.Credits;
                int price = ArenaRules.UpgradeCost(upgrade, level);
                Check(wallet.Purchase(upgrade) && wallet.Level(upgrade) == level + 1 &&
                    wallet.Credits == before - price, "actual upgrade level/cost");
            }
            Check(!wallet.Purchase(upgrade), "upgrade max respected");
        }
        Check(wallet.IsValid() && wallet.TotalEarned - wallet.TotalSpent == wallet.Credits,
            "arena ledger exact after all upgrades");
    }

}
