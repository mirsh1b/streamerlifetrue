using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using StreamerLifeTrue;

internal static class SimulationSmoke
{
    private static int _checks;

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new Exception("FAIL: " + description);
        _checks++;
    }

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
                    profile.OrderStatus = OrderStatus.Installed;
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

    private static void CheckService()
    {
        string directory = Path.Combine(Path.GetTempPath(), "streamer-pure-tests-" + Guid.NewGuid().ToString("N"));
        var store = new CareerStore(directory);
        var service = new CareerService(store);
        Check(service.LoadStatus == CareerLoadStatus.Missing && !service.HasSave, "missing profile");
        Check(service.StartNewCareer(false), "new profile without overwrite approval");
        Check(ReferenceEquals(service.Profile.History, service.Profile.History), "history view reused rather than allocated each frame");
        using (var held = new FileStream(Path.Combine(directory, "career.lock"), FileMode.Open,
            FileAccess.ReadWrite, FileShare.None))
        {
            long before = service.Profile.Revision;
            Check(!service.SetLampOn(true) && service.Profile.Revision == before && !service.Profile.LampOn,
                "failed lock acquisition leaves in-memory profile unchanged");
        }
        Check(service.SetLampOn(true), "retry after lock released succeeds");
        Check(service.SetLampOn(false), "optional daytime lamp switch off");
        Check(service.HasSave && service.Profile.Balance == StreamRules.InitialBalance, "new career saved");
        Check(!service.StartNewCareer(false), "reject unconfirmed overwrite");
        Check(!service.PurchaseMicrophone(), "starter budget below price");
        Check(!service.WithdrawDonations(), "withdraw minimum enforced");
        Check(service.MarkSatAtDesk(), "tutorial persisted");
        Check(service.Profile.WallPaintIndex == 0 && service.Profile.DeskFinishIndex == 0,
            "original wall/desk appearance defaults");
        int paintCash = service.Profile.Balance;
        Check(service.SetInteriorPaint(5, 5), "both matte dark finishes can be applied atomically");
        long paintRevision = service.Profile.Revision;
        Check(service.Profile.Balance == paintCash && service.Profile.WallPaintIndex == 5 && service.Profile.DeskFinishIndex == 5,
            "free visual customization changes no economy");
        Check(!service.SetInteriorPaint(2, 6) && service.Profile.Revision == paintRevision &&
            service.Profile.WallPaintIndex == 5 && service.Profile.DeskFinishIndex == 5, "invalid pair does not partially apply");
        Check(service.SetInteriorPaint(5, 5) && service.Profile.Revision == paintRevision, "same finishes idempotent");
        var paintReload = new CareerService(store);
        Check(paintReload.Profile.WallPaintIndex == 5 && paintReload.Profile.DeskFinishIndex == 5, "dark pair reloads");
        Check(service.SetWallPaint(1) && service.Profile.DeskFinishIndex == 5 &&
            service.SetDeskFinish(4) && service.Profile.WallPaintIndex == 1, "individual controls preserve other finish");
        Check(service.StartStream(19) && service.IsBroadcastLive, "first stream begins, actual microphone live pose");
        Check(!service.SetInteriorPaint(0,0), "interior changes cannot interrupt a live stream");
        var session = service.ActiveSession;
        service.Advance(12.0);
        Check(!service.Sort((ParcelShape)42), "invalid lane rejected");
        service.Advance(0);
        Check(session.ElapsedSeconds == 12, "no advance during paused time");
        Check(service.FinishStream() && !service.IsBroadcastLive, "explicit early finish clears actual broadcast state");
        Check(service.Profile.History[0].PayoutRubles == 0 && service.Profile.History[0].NewSubscribers == 0, "early finish no phantom income");
        Check(!service.FinishStream() && service.Profile.CompletedStreams == 1, "duplicate finish blocked");
        Check(service.StartStream(), "new stream");
        Check(!service.RecordFpsShot(false, true), "kill without hit rejected");
        Check(!service.RecordFpsRound(true, 0), "instant round credit exploit rejected");
        Check(service.RecordFpsShot(true, true), "legitimate first shot");
        Check(!service.RecordFpsShot(true, true), "same-tick duplicate shot rejected");
        int seed = service.ActiveSession.Seed;
        service.Advance(70);
        Check(service.RecordFpsRound(true, 0), "valid round after time and kill");
        Check(service.ArenaCredits == 100 && service.Profile.ArenaCredits == 0, "live arena wallet is transactional");
        Check(!service.RecordFpsRound(true, 0), "duplicate round not credited");
        Check(service.PurchaseArenaUpgrade(ArenaUpgrade.Scanner) && service.ArenaCredits == 10, "live upgrade on earned credits");
        var crash = new CareerService(store);
        Check(crash.Profile.ArenaCredits == 0 && crash.Profile.ArenaLevel(ArenaUpgrade.Scanner) == 0,
            "unfinished stream and arena changes discarded together");
        Check(crash.Profile.CompletedStreams == 1 && crash.ActiveSession == null, "crash discards unfinished stream");
        Check(crash.StartStream() && crash.ActiveSession.Seed == seed, "restart same unfinished seed; cannot reroll");
        Check(crash.SetMicGain(0.55), "valid gain");
        Check(!crash.SetMicGain(double.NaN), "invalid gain");
        for (int step = 0; step < 1500 && crash.ActiveSession != null; step++)
        {
            crash.Advance(0.1);
            var active = crash.ActiveSession;
            if (active == null) break;
            if (step % 5 == 0) crash.RecordFpsShot(true, step % 15 == 0, step % 25 == 0);
            if ((step + 1) % 350 == 0) crash.RecordFpsRound(true, 0);
            if (active.ActiveQuestion != null) crash.AnswerQuestion();
        }
        Check(crash.ActiveSession == null && crash.Profile.CompletedStreams == 2, "auto finish actual stream");
        Check(!service.FinishStream(), "stale service cannot overwrite another valid settlement");
        var applied = new CareerService(store);
        Check(applied.Profile.CompletedStreams == 2 && applied.Profile.HasSatAtDesk && applied.Profile.Evening &&
            applied.Profile.LampOn, "reload real persisted first evening with auto lamp");
        Check(applied.SetLampOn(false), "player can manually disable evening lamp");
        Check(applied.Profile.WallPaintIndex == 1 && applied.Profile.DeskFinishIndex == 4,
            "custom interior survives actual completed streams and reload");
        Check(applied.Profile.ArenaCredits == 400 && applied.Profile.ArenaWins == 4, "four earned round credits preserved");
        Check(!applied.EquipArenaFinish(2), "locked cosmetic cannot equip");
        int cashBeforeFinish = applied.Profile.Balance;
        Check(applied.EquipArenaFinish(1) && applied.Profile.ArenaFinish == 1 &&
            applied.Profile.ArenaCredits == 400 && applied.Profile.Balance == cashBeforeFinish,
            "earned cosmetic is free and does not change either currency");
        int cashBeforeUpgrade = applied.Profile.Balance;
        Check(applied.PurchaseArenaUpgrade(ArenaUpgrade.Scanner) && applied.Profile.ArenaCredits == 310,
            "authoritative upgrade cost, no arena-credit inflation");
        Check(applied.Profile.ArenaLevel(ArenaUpgrade.Scanner) == 1 && applied.Profile.Balance == cashBeforeUpgrade,
            "arena purchase does not debit rubles");
        var arenaReload = new CareerService(store);
        Check(arenaReload.Profile.ArenaLevel(ArenaUpgrade.Scanner) == 1 && arenaReload.Profile.ArenaCredits == 310 && arenaReload.Profile.ArenaFinish == 1,
            "arena upgrade persists");
        Check(applied.Profile.History[0].PayoutRubles == applied.Profile.PendingDonations &&
            applied.Profile.History[0].Id == 2, "wallet one settlement not double paid");

        // A separate isolated checkout uses legitimate simulated streams to reach the purchase.
        int played = 0;
        while (played < 250 && applied.Profile.Balance + applied.Profile.PendingDonations -
            StreamRules.WithdrawalFee(applied.Profile.PendingDonations) < StreamRules.MicrophonePrice)
        {
            played++;
            Check(applied.StartStream(19000 + played), "start another career stream");
            applied.SetMicGain(0.55);
            for (int step = 0; step < 1500 && applied.ActiveSession != null; step++)
            {
                applied.Advance(0.1);
                var active = applied.ActiveSession;
                if (active == null) break;
                if (step % 5 == 0) applied.RecordFpsShot(true, step % 15 == 0, step % 25 == 0);
                if ((step + 1) % 350 == 0) applied.RecordFpsRound(true, 0);
                if (active.ActiveQuestion != null) applied.AnswerQuestion();
            }
            Check(applied.ActiveSession == null, "full stream commits");
        }
        Check(!applied.Profile.LampOn, "subsequent evening streams do not override manual lamp switch");
        Check(applied.WithdrawDonations(), "withdraw genuine accrued wallet");
        Check(applied.Profile.PendingDonations == 0, "wallet decremented");
        Check(!applied.WithdrawDonations(), "repeat transfer rejected");
        int cash = applied.Profile.Balance;
        Check(applied.PurchaseMicrophone(), "microphone bought with existing funds");
        Check(applied.Profile.Balance == cash - StreamRules.MicrophonePrice, "cost debited once");
        Check(!applied.PurchaseMicrophone(), "duplicate purchase rejected");
        var delivery = new CareerService(store);
        Check(delivery.Profile.OrderStatus == OrderStatus.AtDoor, "one box survives save/reload");
        Check(delivery.PickUpMicrophone(), "pickup works");
        var carried = new CareerService(store);
        Check(carried.Profile.OrderStatus == OrderStatus.Carried, "carried save persists");
        Check(carried.InstallMicrophone(), "installation works");
        var installed = new CareerService(store);
        Check(installed.Profile.OrderStatus == OrderStatus.Installed && installed.Profile.UpgradedMicrophone, "new microphone persists");
        Check(!installed.InstallMicrophone(), "repeat installation rejected");
        Check(installed.StartStream(2237), "new microphone stream");
        installed.Advance(35);
        Check(installed.FinishStream() && !installed.Profile.GoalComplete, "early finish does not fake full upgraded stream objective");
        Check(installed.StartStream(2238), "complete upgraded microphone stream");
        installed.Advance(150);
        Check(installed.ActiveSession == null && installed.Profile.GoalComplete, "full new microphone stream objective");
        Check(installed.Profile.History.Count <= 5, "journal bounded");
        Check(installed.ArenaCredits >= 310 && installed.Profile.ArenaLevel(ArenaUpgrade.Scanner) == 1,
            "career and arena state persist together");
        Check(StreamRules.EvaluateMic(0.39, false) != MicQuality.Normal && StreamRules.EvaluateMic(0.39, true)==MicQuality.Normal, "upgrade modifies sound range");
        File.WriteAllText(store.SavePath, "corruption");
        var recovered = new CareerService(store);
        Check(recovered.LoadStatus == CareerLoadStatus.Recovered && recovered.HasSave, "checksum/corruption backup recovery");
        bool lamp = !recovered.Profile.LampOn;
        Check(recovered.SetLampOn(lamp), "can save recovered data");
        var repaired = new CareerService(store);
        Check(repaired.LoadStatus == CareerLoadStatus.Loaded && repaired.Profile.LampOn == lamp, "repaired primary valid");
        File.WriteAllText(store.SavePath, "broken");
        File.WriteAllText(store.BackupPath, "broken too");
        var invalid = new CareerService(store);
        Check(invalid.LoadStatus == CareerLoadStatus.Invalid && !invalid.HasSave, "two corrupt saves not missing");
        Check(!invalid.StartNewCareer(false), "do not erase corruption without confirmation");
        Check(invalid.StartNewCareer(true), "confirmed new save");
        Check(new CareerService(store).Profile.CompletedStreams == 0 && new CareerService(store).Profile.ArenaCredits == 0 && new CareerService(store).Profile.ArenaFinish == 0 && new CareerService(store).Profile.WallPaintIndex == 0 && new CareerService(store).Profile.DeskFinishIndex == 0,
            "new career resets prior arena and streaming progress");
        Console.WriteLine($"Actual legacy-free service workflow: {played} additional streams before purchase; all test files isolated in temporary folder.");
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

    private static void FailedSettlementRetry()
    {
        string directory = Path.Combine(Path.GetTempPath(), "stream-retry-" + Guid.NewGuid().ToString("N"));
        var store = new CareerStore(directory);
        var career = new CareerService(store);
        Check(career.StartNewCareer(false) && career.StartStream(7), "new isolated retry profile");
        var active = career.ActiveSession;
        using (var held = new FileStream(Path.Combine(directory, "career.lock"), FileMode.Open,
            FileAccess.ReadWrite, FileShare.None))
        {
            career.Advance(150);
            Check(career.HasPendingSettlement && !career.IsBroadcastLive && career.ActiveSession == active && active.IsComplete,
                "failed automatic result is frozen for explicit retry");
            Check(career.Profile.CompletedStreams == 0 && career.Profile.PendingDonations == 0,
                "failed result has no premature money or history");
            string failure = career.LastError;
            Check(!career.AnswerQuestion() && !career.SetMicGain(0.55) && career.LastError == failure,
                "frozen session cannot mutate or override save failure");
            career.Advance(99999);
            Check(active.ElapsedSeconds == 150 && career.HasPendingSettlement,
                "no hidden ticking or repeat automatic write after completion");
        }
        Check(career.FinishStream() && !career.HasPendingSettlement && career.ActiveSession == null,
            "explicit retry commits the frozen result");
        Check(!career.FinishStream() && new CareerService(store).Profile.CompletedStreams == 1,
            "retry commits exactly once across reload");
    }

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

    private static void CompatibilityAndIntegrity()
    {
        string path = Path.Combine(Path.GetTempPath(), "streamer-compat-" + Guid.NewGuid().ToString("N"));
        var store = new CareerStore(path);
        var service = new CareerService(store);
        Check(service.StartNewCareer(false), "fixture generated by current serializer");
        var envelope = JsonNode.Parse(File.ReadAllText(store.SavePath)).AsObject();
        var body = JsonNode.Parse(envelope["Data"].GetValue<string>()).AsObject();
        body.Remove("ArenaWallet");
        body.Remove("LifetimeFollows");
        body.Remove("LifetimeUnfollows");
        body.Remove("WallPaintIndex");
        body.Remove("DeskFinishIndex");
        body["CurtainsClosed"] = true; // optional prototype field now intentionally ignored
        string previousBody = body.ToJsonString();
        envelope["Data"] = previousBody;
        envelope["Checksum"] = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(previousBody)));
        File.WriteAllText(store.SavePath, envelope.ToJsonString());
        var previous = new CareerService(store);
        Check(previous.LoadStatus == CareerLoadStatus.Loaded && previous.Profile.ArenaCredits == 0 &&
            previous.Profile.ArenaFinish == 0 && previous.Profile.WallPaintIndex == 0 && previous.Profile.DeskFinishIndex == 0, "legacy optional-field migration and removed field tolerance");
        Check(previous.MarkSatAtDesk(), "migration saved in current schema");
        envelope = JsonNode.Parse(File.ReadAllText(store.SavePath)).AsObject();
        body = JsonNode.Parse(envelope["Data"].GetValue<string>()).AsObject();
        body["Balance"] = 9999;
        envelope["Data"] = body.ToJsonString(); // valid JSON but checksum deliberately not updated
        File.WriteAllText(store.SavePath, envelope.ToJsonString());
        Check(new CareerService(store).LoadStatus == CareerLoadStatus.Recovered,
            "syntactically valid but altered payload fails checksum and recovers backup");
    }

    public static int Main(string[] args)
    {
        try
        {
            CompareFramerates();
            CompareQuality();
            CompareMicrophones();
            CheckService();
            FailedSettlementRetry();
            WalletEdgeCases();
            CompatibilityAndIntegrity();
            if (args.Contains("--long")) { RunCareerPacing(); MatureAudienceStress(); }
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
