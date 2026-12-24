using System;

namespace StreamerLifeTrue
{
    public enum CareerTier { Newcomer, Regular, Recognized, Established, Legend }

    public readonly struct CareerTierRequirement
    {
        internal CareerTierRequirement(CareerTier tier, long seconds, int subscribers, double reputation, int viewerCap)
        {
            Tier = tier; MinStreamSeconds = seconds; MinSubscribers = subscribers;
            MinReputation = reputation; ViewerCap = viewerCap;
        }
        public CareerTier Tier { get; }
        public long MinStreamSeconds { get; }
        public int MinSubscribers { get; }
        public double MinReputation { get; }
        public int ViewerCap { get; }
    }

    // Long-term pacing targets, not a promise of scripted promotions.
    // 25 hours active streaming + setup, equipment and breaks is the ~30-hour design horizon.
    public static class AudienceProgression
    {
        private static readonly CareerTierRequirement[] Milestones =
        {
            new CareerTierRequirement(CareerTier.Newcomer, 0, 0, 0, 24),
            new CareerTierRequirement(CareerTier.Regular, 3600, 18, 30, 80),
            new CareerTierRequirement(CareerTier.Recognized, 21600, 160, 48, 240),
            new CareerTierRequirement(CareerTier.Established, 54000, 650, 60, 700),
            new CareerTierRequirement(CareerTier.Legend, 90000, 1800, 74, 2500)
        };

        public static CareerTier Tier(long streamSeconds, int subscribers, double reputation)
        {
            // Evaluate current requirements rather than retaining a once-awarded title:
            // reputation or follower loss can demote a channel.
            for (int i = Milestones.Length - 1; i > 0; i--)
            {
                CareerTierRequirement requirement = Milestones[i];
                if (streamSeconds >= requirement.MinStreamSeconds && subscribers >= requirement.MinSubscribers &&
                    reputation >= requirement.MinReputation)
                    return requirement.Tier;
            }
            return CareerTier.Newcomer;
        }

        public static CareerTierRequirement? NextRequirement(CareerTier current)
        {
            int index = (int)current;
            return index < 0 || index >= Milestones.Length - 1 ? (CareerTierRequirement?)null : Milestones[index + 1];
        }

        public static int ViewerCap(CareerTier tier)
        {
            int index = (int)tier;
            return index >= 0 && index < Milestones.Length ? Milestones[index].ViewerCap : Milestones[0].ViewerCap;
        }

        // Reach potential comes from accumulated viewers and streaming experience, not a cosmetic title.
        // Reputation loss still lowers actual discovery/retention but does not instantaneously erase a mature audience.
        public static int ViewerCapForCareer(long streamSeconds, int subscribers)
        {
            return ViewerCap(Tier(streamSeconds, subscribers, 100));
        }

        internal static double OrganicTarget(int subscribers, double reputation, int cap)
        {
            // A subscription is not an active viewer. Only a modest fraction returns.
            double reputationFactor = 0.45 + reputation / 100.0;
            return StreamRules.Clamp((1.7 + subscribers * 0.065) * reputationFactor, 0.7, cap * 0.8);
        }

        public static double AfterStream(double previous, StreamResult result)
        {
            double elapsed = Math.Min(1,result.ElapsedSeconds / StreamRules.DurationSeconds);
            if (result.ElapsedSeconds < StreamRules.MinimumFollowerSeconds)
                return StreamRules.Clamp(previous - 0.35, 0, 100);

            int attempts = result.CorrectSorts + result.Misses;
            double technique = result.FpsShots > 0
                ? StreamRules.Clamp(result.FpsAccuracy * 0.65 + (result.FpsRounds > 0 ? result.FpsWins / (double)result.FpsRounds : 0) * 0.25 +
                    Math.Min(1, result.FpsKills / 25.0) * 0.10, 0, 1)
                : attempts == 0 ? 0 : (double)result.CorrectSorts / attempts;
            // A real non-FPS format is judged by its own observed tasks, not penalized
            // for the absence of a fictional arena score. Virtual entertainment luck is
            // never skill; only the fact of providing content can contribute neutrally.
            string format = result.Recap?.FormatId;
            if(result.IsFreeBroadcast&&result.FpsShots==0&&result.Answers>0)
            {
                // Conversation is content in its own right. Judge actual answers and misses,
                // rather than treating an engaged talk show as a game with zero accuracy.
                double response=result.Answers/(double)Math.Max(1,result.Answers+result.MissedQuestions);
                technique=.22+.70*response*(1-Math.Exp(-result.Answers/3.0));
            }
            else if(BroadcastRules.IsPracticeFormat(format))
            {
                int tasks=result.FormatAnswered+result.FormatMissed;
                technique=tasks==0?0:result.FormatCorrect/(double)tasks;
            }
            else if(format=="virtual_entertainment")
            {
                technique=.12;
                foreach(var e in result.Recap.Events)
                    if(e.Kind==BroadcastEventKind.EntertainmentPlayed){technique=.45;break;}
            }
            int answered=result.Answers+result.FormatQuestionAnswers;
            int missed=result.MissedQuestions+(format=="channel_questions"?result.FormatMissed:0);
            double interaction=answered+missed==0 ? .3 : answered/(double)(answered+missed);
            double quality = StreamRules.Clamp(0.42 * technique + 0.37 * result.NormalSoundFraction + 0.21 * interaction +
                (result.FormatVarietyApplied ? .025 : 0),0,1);
            // Ratings move in both directions. Strong reputation is harder to maintain.
            double expected = 0.50 + previous / 400.0;
            double delta = (quality - expected) * 4.0 * elapsed;
            return StreamRules.Clamp(previous + delta, 0, 100);
        }
    }
}
