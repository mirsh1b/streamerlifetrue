using System;

namespace StreamerLifeTrue
{
    public enum CareerTier { Newcomer, Regular, Recognized, Established, Legend }

    // Long-term pacing targets, not a promise of scripted promotions.
    // 25 hours active streaming + setup, equipment and breaks is the ~30-hour design horizon.
    public static class AudienceProgression
    {
        public static CareerTier Tier(long streamSeconds, int subscribers, double reputation)
        {
            if (streamSeconds >= 90000 && subscribers >= 1800 && reputation >= 74) return CareerTier.Legend;
            if (streamSeconds >= 54000 && subscribers >= 650 && reputation >= 60) return CareerTier.Established;
            if (streamSeconds >= 21600 && subscribers >= 160 && reputation >= 48) return CareerTier.Recognized;
            if (streamSeconds >= 3600 && subscribers >= 18 && reputation >= 30) return CareerTier.Regular;
            return CareerTier.Newcomer;
        }

        public static int ViewerCap(CareerTier tier)
        {
            switch (tier)
            {
                case CareerTier.Legend: return 2500;
                case CareerTier.Established: return 700;
                case CareerTier.Recognized: return 240;
                case CareerTier.Regular: return 80;
                default: return 24;
            }
        }

        internal static double OrganicTarget(int subscribers, double reputation, int cap)
        {
            // A subscription is not an active viewer. Only a modest fraction returns.
            double reputationFactor = 0.45 + reputation / 100.0;
            return StreamRules.Clamp((1.7 + subscribers * 0.065) * reputationFactor, 0.7, cap * 0.8);
        }

        public static double AfterStream(double previous, StreamResult result)
        {
            double elapsed = result.ElapsedSeconds / StreamRules.DurationSeconds;
            if (result.ElapsedSeconds < StreamRules.MinimumFollowerSeconds)
                return StreamRules.Clamp(previous - 0.35, 0, 100);

            int attempts = result.CorrectSorts + result.Misses;
            double technique = result.FpsShots > 0
                ? StreamRules.Clamp(result.FpsAccuracy * 0.65 + (result.FpsRounds > 0 ? result.FpsWins / (double)result.FpsRounds : 0) * 0.25 +
                    Math.Min(1, result.FpsKills / 25.0) * 0.10, 0, 1)
                : attempts == 0 ? 0 : (double)result.CorrectSorts / attempts;
            double interaction = result.Answers + result.MissedQuestions == 0 ? 0.3 :
                result.Answers / (double)(result.Answers + result.MissedQuestions);
            double quality = 0.42 * technique + 0.37 * result.NormalSoundFraction + 0.21 * interaction;
            // Ratings move in both directions. Strong reputation is harder to maintain.
            double expected = 0.50 + previous / 400.0;
            double delta = (quality - expected) * 4.0 * elapsed;
            return StreamRules.Clamp(previous + delta, 0, 100);
        }
    }
}
