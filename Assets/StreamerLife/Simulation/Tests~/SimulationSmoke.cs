using System;
using System.Linq;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    private static int _checks;

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new Exception("FAIL: " + description);
        _checks++;
    }


    public static int Main(string[] args)
    {
        try
        {
            if(args.Length==2&&args[0]=="--verify-wallet-v5"){VerifyWalletV5(args[1]);return 0;}
            if(args.Length==2&&args[0]=="--verify-release-save"){ReleaseSaveChecks(args[1]);return 0;}
            if(args.Contains("--organic-career")){OrganicCareer(args);return 0;}
            if(args.Contains("--reach-calibration")){ReachCalibration();return 0;}
            if(args.Contains("--game-quality-only")){GameQualityChecks();Console.WriteLine($"PASS: {_checks} installed game quality checks");return 0;}
            if(args.Contains("--friend-inbox-only")){CreatorInboxChecks();Console.WriteLine($"PASS: {_checks} creator inbox checks");return 0;}
            if(args.Contains("--wide-wallet-only")){WideWalletChecks();Console.WriteLine($"PASS: {_checks} wide-wallet checks");return 0;}
            if(args.Contains("--host-away-only")){HostAwayChecks();Console.WriteLine($"PASS: {_checks} host-away checks");return 0;}
            if(args.Contains("--encoder-only")){PremiumEncoderChecks();Console.WriteLine($"PASS: {_checks} premium encoder checks");return 0;}
            if(args.Contains("--needs-only")){PresenterNeedsChecks();Console.WriteLine($"PASS: {_checks} presenter-condition checks");return 0;}
            if(args.Contains("--regulars-only")){ReturningViewerChecks();Console.WriteLine($"PASS: {_checks} regular-viewer checks");return 0;}
            if(args.Contains("--deals-only")){StudioDealChecks();Console.WriteLine($"PASS: {_checks} deal checks");return 0;}
            if(args.Contains("--studio-only"))
            {
                FreeBroadcastChecks();Console.WriteLine($"PASS: {_checks} dedicated free studio/household checks");return 0;
            }
            CompareFramerates();
            CompareQuality();
            CompareMicrophones();
            CheckService();
            FailedSettlementRetry();
            WalletEdgeCases();
            CompatibilityAndIntegrity();
            BroadcastDiaryChecks();
            EntertainmentChecks();
            AlternativeFormatChecks();
            EquipmentChecks();
            GameQualityChecks();
            PremiumEncoderChecks();
            FreeBroadcastChecks();
            StudioDealChecks();
            ReturningViewerChecks();
            PresenterNeedsChecks();
            WideWalletChecks();
            HostAwayChecks();
            CreatorInboxChecks();
            BrowserChecks();
            DeskMatDeliveryChecks();
            VerifiedPurchaseFixture();
            VerifiedDualPurchaseFixture();
            if (args.Contains("--long")) { RunCareerPacing(); MatureAudienceStress(); }
            if (args.Contains("--cohorts")) RunBroadCohorts();
            if (args.Contains("--mat-cohort")) RunMatCohort();
            Check(StreamRules.PlatformFee(100) == 12 && StreamRules.PlatformFee(50) == 6 &&
                StreamRules.WithdrawalFee(150) == 23 && StreamRules.WithdrawalFee(149) == 0,
                "December 2026 integer settlement examples");
            CareerTierRequirement next = AudienceProgression.NextRequirement(CareerTier.Newcomer).Value;
            Check(next.Tier == CareerTier.Regular && next.MinStreamSeconds == 3600 && next.MinSubscribers == 18 && next.MinReputation == 30 &&
                AudienceProgression.NextRequirement(CareerTier.Legend) == null, "next tier display reads the authoritative milestones");
            Check(AudienceProgression.Tier(90000, 1800, 74) == CareerTier.Legend &&
                AudienceProgression.Tier(90000, 1800, 73.9) == CareerTier.Established &&
                AudienceProgression.Tier(89999, 1800, 100) == CareerTier.Established, "rank requirements exact; reputation decreases can demote");
            Check(AudienceProgression.ViewerCapForCareer(90000, 1800) == 2500 &&
                AudienceProgression.Tier(90000, 1800, 0) == CareerTier.Newcomer,
                "demoted badge does not erase earned reach capacity; actual retention still falls");
            Check(StreamRules.MinimumPendingForPrice(1850, 1999) == 172 && StreamRules.MinimumPendingForPrice(1999, 1999) == 0 && StreamRules.MinimumPendingForPrice(1980, 1999) == 150, "fee-aware purchase threshold");
            Console.WriteLine($"PASS: {_checks} checks");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }

}
