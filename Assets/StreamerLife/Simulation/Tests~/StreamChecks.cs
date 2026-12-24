using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    private static StreamResult Play(CareerProfile profile, int seed, int style, int fps = 20)
    {
        // Scripted *inputs*, not scripted results. At style 2 player is reliably skilled,
        // style 1 sometimes misses and responds selectively, style 0 leaves quiet audio and no input.
        double gain = style == 0 ? 0.2 : 0.55;
        var stream = new StreamSession(profile.CompletedStreams + 1, seed, profile.Subscribers,
            profile.Reputation, profile.TotalStreamSeconds, profile.UpgradedMicrophone, gain,
            profile.KnownViewerIds, profile.FollowerIds, profile.ArenaSnapshot());
        var random = new Random(seed ^ 10315);
        int killsAtRound = 0;
        var asked = new HashSet<int>();
        for (int step = 0; step < 1500; step++)
        {
            // Decisions at identical 0.1s timestamps; substeps represent different frame rates.
            int slices = Math.Max(1, fps / 10);
            for (int f = 0; f < slices; f++) stream.Advance(0.1 / slices);
            if (style != 0 && !stream.IsComplete)
            {
                if (style == 1 && step % 100 == 0)
                    stream.SetMicGain(random.NextDouble() < 0.23 ? 0.39 : 0.55);
                if (step % 5 == 0)
                {
                    bool hit = random.NextDouble() < (style == 2 ? 0.87 : 0.48);
                    bool killed = hit && random.NextDouble() < (style == 2 ? 0.37 : 0.15);
                    bool headshot = hit && random.NextDouble() < 0.20;
                    Check(stream.RecordFpsShot(hit, killed, headshot), "valid timed FPS shot");
                }
                if ((step + 1) % 350 == 0)
                {
                    int kills = stream.FpsKills - killsAtRound;
                    bool won = kills > (style == 2 ? 12 : 7);
                    Check(stream.RecordFpsRound(won, 0), "round result recorded once at 35s");
                    killsAtRound = stream.FpsKills;
                }
                StreamQuestion question = stream.ActiveQuestion;
                if (question != null && asked.Add(question.Id) &&
                    (style == 2 || random.NextDouble() < 0.55))
                    stream.AnswerQuestion();
            }
        }
        Check(stream.IsComplete && stream.ElapsedSeconds == 150, "full session tick duration");
        var result = stream.Freeze();
        Check(result.IsValid(), "valid session result");
        Check(profile.ApplyFinished(stream, result), "ledger applies exactly once");
        Check(!profile.ApplyFinished(stream, result), "duplicate ID refused");
        Check(profile.IsValid(), "profile invariants after settlement");
        return result;
    }


    private static void CompareFramerates()
    {
        CareerProfile a = CareerProfile.New(), b = CareerProfile.New(), c = CareerProfile.New();
        StreamResult x = Play(a, 20261223, 1, 30);
        StreamResult y = Play(b, 20261223, 1, 60);
        StreamResult z = Play(c, 20261223, 1, 120);
        foreach (StreamResult other in new[] { y, z })
            Check(x.ElapsedSeconds == other.ElapsedSeconds && x.CorrectSorts == other.CorrectSorts &&
                x.FpsShots == other.FpsShots && x.FpsHits == other.FpsHits && x.FpsKills == other.FpsKills &&
                x.FpsRounds == other.FpsRounds && x.FpsWins == other.FpsWins && x.Answers == other.Answers && x.NewSubscribers == other.NewSubscribers &&
                x.AverageViewers == other.AverageViewers && x.LostSubscribers == other.LostSubscribers && x.GrossDonationsRubles == other.GrossDonationsRubles &&
                x.Summary == other.Summary, "30/60/120 fps invariant output");
    }


    private static void CompareQuality()
    {
        var good = new List<StreamResult>(); var poor = new List<StreamResult>();
        for (int i = 0; i < 180; i++)
        {
            good.Add(Play(CareerProfile.New(), i + 7000, 2));
            poor.Add(Play(CareerProfile.New(), i + 7000, 0));
        }
        Console.WriteLine($"180 seeds, first stream: good avg viewers={good.Average(x=>x.AverageViewers):F2}, poor={poor.Average(x=>x.AverageViewers):F2}, good followers={good.Sum(x=>x.NewSubscribers)}, poor={poor.Sum(x=>x.NewSubscribers)}");
        Console.WriteLine($"Good zero donation={good.Count(x=>x.GrossDonationsRubles==0)}/180, total gross={good.Sum(x=>x.GrossDonationsRubles)} ₽; poor zero donation={poor.Count(x=>x.GrossDonationsRubles==0)}/180, total gross={poor.Sum(x=>x.GrossDonationsRubles)} ₽");
        Check(good.Average(x=>x.AverageViewers) > poor.Average(x=>x.AverageViewers), "good sound/form retains more viewers");
        Check(good.Sum(x=>x.NewSubscribers) > poor.Sum(x=>x.NewSubscribers), "quality matters to follower acquisition");
        Check(good.Any(x=>x.GrossDonationsRubles==0) && good.Any(x=>x.GrossDonationsRubles>0), "real zero and nonzero voluntary support");
        Check(good.Sum(x=>x.GrossDonationsRubles) > poor.Sum(x=>x.GrossDonationsRubles), "donation odds depend on actual quality");
        foreach (StreamResult entry in good.Concat(poor))
            Check(entry.PayoutRubles == entry.GrossDonationsRubles - entry.PlatformFeeRubles, "integer fee/credit equality");
        StreamResult historical = good.First(x => x.GrossDonationsRubles > 0);
        int originalFee = historical.PlatformFeeRubles;
        int originalPercent = historical.AppliedPlatformFeePercent;
        var originalRecap=historical.Recap; historical.Recap=null; // legacy rate fixture, prior to recorded recap
        historical.FeePercentAtSettlement = 9;
        historical.PlatformFeeRubles = StreamRules.PlatformFeeAtRate(historical.GrossDonationsRubles, 9);
        historical.PayoutRubles = historical.GrossDonationsRubles - historical.PlatformFeeRubles;
        Check(historical.IsValid() && historical.AppliedPlatformFeePercent == 9,
            "historical settlement remains valid with recorded rate rather than a future current tariff");
        historical.FeePercentAtSettlement = originalPercent;
        historical.PlatformFeeRubles = originalFee;
        historical.PayoutRubles = historical.GrossDonationsRubles-originalFee;
        historical.Recap=originalRecap;
    }


    private static void CompareMicrophones()
    {
        // Isolated seeded sessions, same player inputs and calibrated gain; only signal/noise differs.
        var old = new List<double>();
        var fresh = new List<double>();
        for (int seed = 0; seed < 180; seed++)
        {
            var a = new StreamSession(1, seed+9900, 0, 20, 0, false, 0.55, new int[0], new int[0]);
            var b = new StreamSession(1, seed+9900, 0, 20, 0, true, 0.55, new int[0], new int[0]);
            for (int i = 0; i < 1500; i++)
            {
                a.Advance(0.1); b.Advance(0.1);
                if (i % 5 == 0 && !a.IsComplete)
                {
                    bool hit = i % 20 != 0, tag = hit && i % 15 == 0;
                    a.RecordFpsShot(hit, tag, false); b.RecordFpsShot(hit, tag, false);
                }
                if ((i+1) % 350 == 0)
                { a.RecordFpsRound(true, 0); b.RecordFpsRound(true, 0); }
                if (a.ActiveQuestion != null) a.AnswerQuestion();
                if (b.ActiveQuestion != null) b.AnswerQuestion();
            }
            old.Add(a.AverageViewers);
            fresh.Add(b.AverageViewers);
        }
        Console.WriteLine($"Equal-gain old/new microphone, 180 seeds: {old.Average():F3} vs {fresh.Average():F3} viewers");
        Check(fresh.Average() > old.Average(), "better microphone gives modest actual retention improvement at same normalized gain");
    }


    private static void RunCareerPacing()
    {
        for (int scenario = 0; scenario < 6; scenario++)
        {
            var profile = CareerProfile.New();
            int style = scenario < 3 ? 2 : scenario < 5 ? 1 : 0;
            int firstMic = -1, legend = -1;
            var tiers = new List<string>();
            CareerTier last = profile.Tier;
            double minAfterGood = 100;
            for (int i = 1; i <= 720; i++)
            {
                // In scenario 2/4, one difficult block forces bad sound and no interaction,
                // to verify reputation dips and recovery instead of monotonic scripted progress.
                int activeStyle = (scenario == 2 || scenario == 4) && i >= 250 && i < 285 ? 0 : style;
                Play(profile, scenario * 100000 + i, activeStyle, 10);
                if (i >= 250 && i < 285) minAfterGood = Math.Min(minAfterGood, profile.Reputation);
                if (firstMic < 0 && profile.PendingDonations >= StreamRules.MinimumWithdrawalRubles &&
                    profile.Balance + profile.PendingDonations - StreamRules.WithdrawalFee(profile.PendingDonations) >= StreamRules.MicrophonePrice)
                {
                    Check(profile.Withdraw() && profile.Purchase(), "saved + organic donation purchase");
                    Check(profile.PickUpDelivery()&&profile.InstallDelivery(),"actual legacy microphone delivery/install");
                    firstMic = i;
                }
                if (profile.Tier != last)
                {
                    tiers.Add($"{i}:{profile.Tier}");
                    last = profile.Tier;
                }
                if (legend < 0 && profile.Tier == CareerTier.Legend) legend = i;
            }
            Console.WriteLine($"Career scenario {scenario} style {style}: mic={firstMic} ({firstMic*2.5:F1} min), legend={legend}, tiers={string.Join(",",tiers)}, followers={profile.Subscribers}, rep={profile.Reputation:F1}, gross={profile.TotalGrossDonations} ₽, low-reputation block={minAfterGood:F1}, lost followers={profile.LifetimeUnfollows}");
            Check(legend < 0 || legend >= 600, "no legend before active-time gate");
            if (style == 0) Check(profile.Tier != CareerTier.Legend, "bad creator cannot time-farm Legend");
            if (style == 2) Check(firstMic > 0 && firstMic < 250, "skilled player has a legitimate mic upgrade path");
            if (scenario == 2) Check(minAfterGood < 70 && profile.Reputation > minAfterGood && profile.LifetimeUnfollows > 0, "reputation falls, actual followers leave, and recovery is possible");
        }
    }


    private static void MatureAudienceStress()
    {
        // Synthetic isolated late-career records, not a bypass in the real new-career flow.
        // Verify finite bounds and active-time performance beyond the currently calibrated 30h horizon.
        int[] followers = Enumerable.Range(0, 25000).ToArray();
        var stopwatch = Stopwatch.StartNew();
        int highestPeak = 0;
        for (int seed = 0; seed < 12; seed++)
        {
            var stream = new StreamSession(1, 7700 + seed, followers.Length, seed % 2 == 0 ? 95 : 15,
                100000L, true, seed % 2 == 0 ? 0.55 : 0.2, followers.Take(256), followers);
            double integral = 0;
            for (int step = 0; step < 3000; step++)
            {
                integral += stream.Viewers;
                stream.Advance(0.05);
                Check(stream.Viewers >= 0 && stream.Viewers <= StreamRules.MaxViewers,
                    "mature audience cap and nonnegative count");
                Check(stream.Chat.Count <= 22, "bounded chat buffer at mature scale");
                if (step % 10 == 0 && !stream.IsComplete)
                    stream.RecordFpsShot(true, step % 30 == 0, false);
                if (stream.ActiveQuestion != null && seed % 2 == 0)
                    stream.AnswerQuestion();
            }
            StreamResult r = stream.Freeze();
            highestPeak = Math.Max(highestPeak, r.PeakViewers);
            Check(r.IsValid() && r.AverageViewers == integral / 3000,
                "mature viewer-seconds integral and valid summary");
            Check(!stream.NewFollowerIds.Intersect(followers).Any() &&
                stream.LostFollowerIds.All(i => Array.BinarySearch(followers, i) >= 0),
                "unique new followers, genuine unfollows");
        }
        stopwatch.Stop();
        Console.WriteLine($"Mature synthetic audience stress: 12 sessions, max current peak {highestPeak}, {stopwatch.Elapsed.TotalMilliseconds:F0} ms total pure CLR runtime (not Unity FPS).");
    }

}
