using System;
namespace StreamerLife.Launcher
{
    // One foreground operation at a time; game runs independently of the visible launcher.
    internal sealed class PollPlan
    {
        public const int CadenceSeconds=15;
        int failures;
        public TimeSpan Delay(bool success,DateTime now,DateTime rateLimit)
        {
            failures=success?0:Math.Min(5,failures+1);
            double seconds=success?CadenceSeconds:Math.Min(900,15*(1<<Math.Max(0,failures-1)));
            return TimeSpan.FromSeconds(Math.Max(seconds,(rateLimit-now).TotalSeconds+1));
        }
        public static bool IsNewGame(ReleaseManifest installed,ReleaseManifest offered)
        {
            if(installed==null)return true;
            if(installed.Sha256==offered.Sha256)return false;
            if(Version.TryParse(installed.Version,out var oldVersion)&&Version.TryParse(offered.Version,out var newVersion))
            {int comparison=newVersion.CompareTo(oldVersion);if(comparison!=0)return comparison>0;}
            return DateTimeOffset.Parse(offered.BuiltUtc,System.Globalization.CultureInfo.InvariantCulture)>
                DateTimeOffset.Parse(installed.BuiltUtc,System.Globalization.CultureInfo.InvariantCulture);
        }
        public static bool MayInstall(bool gameRunning,bool cancellationRequested)=>!gameRunning&&!cancellationRequested;
    }
}
