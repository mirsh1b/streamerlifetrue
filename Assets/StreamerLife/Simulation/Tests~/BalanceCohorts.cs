using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    private enum Persona { Expert, Learner, Casual, Setback, Idle }
    private sealed class CohortOutcome
    {
        public int MicSession, LegendSession, ZeroDonationSessions, Followers, PeakViewers;
        public long Gross, Unfollows;
        public double Reputation;
        public CareerTier FinalTier;
    }

    private static void RunBroadCohorts()
    {
        const int sessions = 720;
        var watch = Stopwatch.StartNew();
        var outcomes = new Dictionary<Persona, List<CohortOutcome>>();
        foreach (Persona persona in Enum.GetValues(typeof(Persona)))
        {
            int sampleCount = persona == Persona.Idle ? 12 : 24;
            var samples = new List<CohortOutcome>();
            for (int seed = 0; seed < sampleCount; seed++)
                samples.Add(RunCohortCareer(persona, seed, sessions));
            outcomes[persona] = samples;
            var mic = samples.Where(x => x.MicSession > 0).Select(x => x.MicSession * 2.5 / 60).OrderBy(x => x).ToArray();
            var legend = samples.Where(x => x.LegendSession > 0).Select(x => x.LegendSession * 2.5 / 60).OrderBy(x => x).ToArray();
            var gross = samples.Select(x => (double)x.Gross).OrderBy(x => x).ToArray();
            double virtualHours = sessions * StreamRules.SimulatedMinutesPerFullStream / 60.0;
            Console.WriteLine($"{persona}: n={sampleCount}, mic {mic.Length}/{sampleCount} " +
                $"conditional active-hour p10/50/90={P(mic,.10)}/{P(mic,.50)}/{P(mic,.90)}, " +
                $"Legend {legend.Length}/{sampleCount} conditional p10/50/90={P(legend,.10)}/{P(legend,.50)}/{P(legend,.90)}, " +
                $"gross ₽ p25/50/75={P(gross,.25)}/{P(gross,.50)}/{P(gross,.75)}, " +
                $"median simulated gross ₽/virtual-hour={Quantile(gross,.5)/virtualHours:F1}, " +
                $"zero donation streams={samples.Sum(x=>x.ZeroDonationSessions)}/{sampleCount*sessions}, " +
                $"followers avg={samples.Average(x=>x.Followers):F0}, unfollows avg={samples.Average(x=>x.Unfollows):F1}, " +
                $"final rep avg={samples.Average(x=>x.Reputation):F1}.");
        }
        Check(outcomes[Persona.Expert].Any(x => x.LegendSession > 0), "broad skilled legitimate Legend path");
        Check(outcomes[Persona.Idle].All(x => x.LegendSession == 0), "idle cannot time-farm Legend");
        Check(outcomes.Values.SelectMany(x => x).All(x => x.LegendSession == 0 || x.LegendSession >= 600),
            "no cohort reaches Legend before minimum active streaming time");
        Check(outcomes[Persona.Expert].Average(x=>x.Followers) > outcomes[Persona.Idle].Average(x=>x.Followers) &&
            outcomes[Persona.Expert].Average(x=>x.Gross) > outcomes[Persona.Idle].Average(x=>x.Gross),
            "long-term actual quality influences followers and optional support");
        Check(outcomes[Persona.Expert].Average(x=>x.Gross) > outcomes[Persona.Setback].Average(x=>x.Gross),
            "significant poor block costs real growth and income opportunity");
        ShortExitExploit();
        watch.Stop();
        Console.WriteLine($"Broad cohorts: {outcomes.Sum(x=>x.Value.Count)} isolated synthetic careers, " +
            $"{outcomes.Sum(x=>x.Value.Count)*sessions} sessions plus short-exit probe, {watch.Elapsed.TotalSeconds:F2}s pure CLR execution. " +
            "These use synthetic input patterns, not human play or observed real-world earnings.");
    }

    private static CohortOutcome RunCohortCareer(Persona persona, int caseSeed, int sessions, string firstMatId = null)
    {
        CareerProfile profile = CareerProfile.New();
        if (firstMatId != null)
        {
            Check(profile.PurchaseDeskMat(firstMatId) && profile.PickUpDelivery() && profile.InstallDelivery() && profile.IsValid(),
                "initial cosmetic spending is an actual valid mat transaction");
        }
        var outcome = new CohortOutcome();
        for (int episode = 1; episode <= sessions; episode++)
        {
            int seed = unchecked((int)persona * 329717 + caseSeed * 78757 + episode * 7919 + 17383);
            StreamResult r = CohortStream(profile, persona, episode, seed);
            Check(r.IsValid(), "cohort result invariants");
            Check(profile.IsValid(), "cohort profile invariants");
            if (r.GrossDonationsRubles == 0) outcome.ZeroDonationSessions++;
            outcome.PeakViewers = Math.Max(outcome.PeakViewers, r.PeakViewers);

            // Actual wallet and exact item price. Fixture assumes player carries/installs after paying;
            // the interactive order transition itself is independently exercised in PersistenceChecks.
            if (outcome.MicSession == 0)
            {
                long target = StreamRules.MinimumPendingForPrice(profile.Balance, StreamRules.MicrophonePrice);
                if (target > 0 && profile.PendingDonations >= target)
                {
                    if (profile.Withdraw() && profile.Purchase())
                    {
                        Check(profile.PickUpDelivery()&&profile.InstallDelivery(),"cohort real microphone install");
                        outcome.MicSession = episode;
                    }
                }
            }
            if (outcome.LegendSession == 0 && profile.Tier == CareerTier.Legend) outcome.LegendSession = episode;
        }
        outcome.Followers = profile.Subscribers;
        outcome.Gross = profile.TotalGrossDonations;
        outcome.Unfollows = profile.LifetimeUnfollows;
        outcome.Reputation = profile.Reputation;
        outcome.FinalTier = profile.Tier;
        return outcome;
    }

    private static StreamResult CohortStream(CareerProfile profile, Persona persona, int episode, int seed)
    {
        var random = new Random(unchecked(seed ^ 0x7d2827f));
        bool setback = persona == Persona.Setback && episode >= 250 && episode < 285;
        bool idle = persona == Persona.Idle || setback;
        // Input model: deliberate transparent assumptions; actual Contour verifies geometry separately.
        bool skilled = persona == Persona.Expert || persona == Persona.Setback;
        bool learning = persona == Persona.Learner;
        double experience = Math.Min(1, episode / 58.0);
        double baseAim = skilled ? 0.83 : learning ? 0.39 + 0.29 * experience : 0.46;
        double answers = skilled ? 0.93 : learning ? 0.36 + 0.47 * experience : 0.48;
        double audioNormal = skilled ? 0.97 : learning ? 0.65 + 0.30 * experience : 0.76;
        double dayVariance = (random.NextDouble() - .5) * .12;
        var stream = new StreamSession(profile.CompletedStreams + 1, seed, profile.Subscribers,
            profile.Reputation, profile.TotalStreamSeconds, profile.UpgradedMicrophone, idle ? 0.2 : profile.MicGain,
            profile.KnownViewerIds, profile.FollowerIds, profile.ArenaSnapshot());
        int killsAtRound = 0;
        int previousQuestion = -1;
        int lobby = skilled || learning ? Math.Min(stream.ArenaWins >= 15 ? 3 : 1, ArenaRules.MaxLobby(stream.ArenaWins)) : 0;
        int stepsPerRound = ArenaRules.RoundSeconds * 4;
        int steps = StreamRules.DurationSeconds * 4;

        // Quarter-second decisions; same 20Hz production clock. No scripted audience/payout outcomes.
        for (int step = 0; step < steps; step++)
        {
            stream.Advance(0.25);
            if (stream.IsComplete || idle) continue;
            if (step % 40 == 0)
                stream.SetMicGain(random.NextDouble() < audioNormal ? 0.55 : random.NextDouble() < .5 ? 0.38 : 0.82);

            if (step % (learning && episode < 12 ? 3 : 2) == 0)
            {
                double aid = skilled ? 0.022 : 0.045;
                double aim = StreamRules.Clamp(baseAim + dayVariance +
                    aid * stream.ArenaLevel(ArenaUpgrade.AimAssist) +
                    aid * 0.70 * stream.ArenaLevel(ArenaUpgrade.WidePulse), 0.12, .91);
                bool hit = random.NextDouble() < aim;
                bool tag = hit && random.NextDouble() < (skilled ? 0.35 : learning ? 0.14 + 0.15 * experience : 0.16);
                bool precise = hit && random.NextDouble() < aim * 0.30;
                stream.RecordFpsShot(hit, tag, precise);
            }

            var question = stream.ActiveQuestion;
            if (question != null && question.Id != previousQuestion)
            {
                previousQuestion = question.Id;
                if (random.NextDouble() < answers) stream.AnswerQuestion();
            }

            if ((step + 1) % stepsPerRound == 0)
            {
                int kills = stream.FpsKills - killsAtRound;
                // Synthetic rival score; actual offline bots move/fire in ContourRound.
                int target = 7 + lobby * 3 + random.Next(5);
                bool won = kills > target;
                if (stream.RecordFpsRound(won, lobby) && won)
                {
                    // Modifiers are paid from earned arena credits, never from rubles.
                    // Aim aids next round influence the fixture's hit odds, not guaranteed match outcomes.
                    if (learning || skilled)
                    {
                        foreach (ArenaUpgrade upgrade in new[] { ArenaUpgrade.AimAssist, ArenaUpgrade.WidePulse,
                            ArenaUpgrade.Scanner, ArenaUpgrade.Turbo, ArenaUpgrade.AutoPulse, ArenaUpgrade.Rebound })
                        {
                            int cost = ArenaRules.UpgradeCost(upgrade, stream.ArenaLevel(upgrade));
                            if (cost > 0 && stream.ArenaCredits >= cost)
                            {
                                stream.PurchaseArenaUpgrade(upgrade);
                                break;
                            }
                        }
                    }
                    lobby = skilled || learning ? Math.Min(3, ArenaRules.MaxLobby(stream.ArenaWins)) : 0;
                }
                killsAtRound = stream.FpsKills;
            }
        }
        StreamResult result = stream.Freeze();
        Check(profile.ApplyFinished(stream, result), "broad real profile settlement");
        return result;
    }

    private static void RunMatCohort()
    {
        const int sessions = 720;
        var normal = new List<CohortOutcome>();
        var spendFirst = new List<CohortOutcome>();
        for (int seed = 0; seed < 12; seed++)
        {
            normal.Add(RunCohortCareer(Persona.Learner, seed, sessions));
            // Most expensive decorative mat, paid from actual starter cash before microphone.
            // Learner input, seed schedule and subsequent donation rules otherwise identical.
            spendFirst.Add(RunCohortCareer(Persona.Learner, seed, sessions, "mat_desk_amber"));
        }
        var a = normal.Where(x=>x.MicSession>0).Select(x=>x.MicSession*2.5/60).OrderBy(x=>x).ToArray();
        var b = spendFirst.Where(x=>x.MicSession>0).Select(x=>x.MicSession*2.5/60).OrderBy(x=>x).ToArray();
        Console.WriteLine("Mat spending paired cohort: 12 learner seeds, 720 full streams each. " +
            "Starter/no mat purchase vs 1,599 ₽ largest premium mat bought before first stream.");
        Console.WriteLine($"Mic: no purchase {a.Length}/12 p10/50/90={P(a,.1)}/{P(a,.5)}/{P(a,.9)} active h; " +
            $"premium mat {b.Length}/12 p10/50/90={P(b,.1)}/{P(b,.5)}/{P(b,.9)} active h. " +
            $"Legend reached {normal.Count(x=>x.LegendSession>0)}/12 vs {spendFirst.Count(x=>x.LegendSession>0)}/12.");
        Check(a.Length>0 && b.Length>0 && Quantile(b,.5)>Quantile(a,.5),
            "cosmetic spending delays equipment meaningfully without blocking all legitimate progression");
        Check(spendFirst.Any(x=>x.LegendSession>0), "optional decor does not permanently softlock a competent career");
    }

    private static void ShortExitExploit()
    {
        CareerProfile p = CareerProfile.New();
        for (int i = 1; i <= 1000; i++)
        {
            var s = new StreamSession(i, 6113 + i, p.Subscribers, p.Reputation, p.TotalStreamSeconds,
                p.UpgradedMicrophone, 0.55, p.KnownViewerIds, p.FollowerIds, p.ArenaSnapshot());
            for (int frame = 0; frame < 118; frame++)
            {
                s.Advance(0.25); // 29.5s, before full donation/follow evaluation
                if (frame % 2 == 0) s.RecordFpsShot(true, true, true);
                if (s.ActiveQuestion != null) s.AnswerQuestion();
            }
            Check(!s.RecordFpsRound(true, 0), "short stream cannot fake a round win");
            StreamResult r = s.Freeze();
            Check(r.PayoutRubles == 0 && r.NewSubscribers == 0 && r.ArenaCreditsEarned == 0,
                "short-exit spam gives no income/follow/arena reward");
            Check(p.ApplyFinished(s, r), "short exit still a real settled record");
        }
        Check(p.PendingDonations == 0 && p.ArenaCredits == 0 && p.Subscribers == 0 &&
            p.Tier == CareerTier.Newcomer && p.Reputation == 0 && p.Balance == StreamRules.InitialBalance,
            "1000 short-exit attempts cannot farm progress");
        Console.WriteLine("Short-exit exploit probe: 1000 x 29.5s with synthetic perfect shot input, no ₽ / follows / arena credit; rep fell to zero.");
    }

    private static string P(double[] sorted, double p) => sorted.Length == 0 ? "—" : Quantile(sorted,p).ToString("F1",System.Globalization.CultureInfo.InvariantCulture);
    private static double Quantile(double[] sorted, double p)
    {
        if (sorted.Length == 0) return 0;
        double pos = p * (sorted.Length - 1);
        int left = (int)Math.Floor(pos), right = (int)Math.Ceiling(pos);
        return sorted[left] + (sorted[right]-sorted[left])*(pos-left);
    }
}
