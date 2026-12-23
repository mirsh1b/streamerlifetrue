using System;
namespace StreamerLife.Launcher
{
    // One foreground operation at a time; game runs independently of the visible launcher.
    internal sealed class PollPlan
    {
        int failures;
        public TimeSpan Delay(bool success,DateTime now,DateTime rateLimit)
        {
            failures=success?0:Math.Min(5,failures+1);
            double seconds=success?60:Math.Min(900,30*(1<<Math.Max(0,failures-1)));
            return TimeSpan.FromSeconds(Math.Max(seconds,Math.Min(3600,(rateLimit-now).TotalSeconds+1)));
        }
        public static bool MayInstall(bool gameRunning,bool cancellationRequested)=>!gameRunning&&!cancellationRequested;
    }
}
