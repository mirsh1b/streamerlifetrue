// Tiny Unity API replacement solely to invoke the original runtime registry reader on CoreCLR.
// It cannot stand in for actual Unity proof, and never produces a qualification receipt.
using System;
using System.Globalization;
namespace UnityEngine {
    internal enum RuntimePlatform { WindowsPlayer }
    internal static class Application {
        internal static RuntimePlatform platform => RuntimePlatform.WindowsPlayer;
        internal static string companyName => "Streamer Life";
        internal static string productName => "Streamer Life";
    }
    internal static class PlayerPrefs { internal static bool HasKey(string key) => false; }
}
namespace StreamerLifeTrue {
    internal sealed class ApartmentPreferences {
        public float Sensitivity=1.8f,TextScale=1f,Master=.84f,Room=.76f,Interface=.77f;
        public bool ReducedMotion,HighContrast;
        public int ScreenMode,Resolution,FrameLimit=1;
    }
    internal static class RegistryShim {
        static void Main() {
            var p=new ApartmentPreferences();
            LegacyWindowsPresentation.ReadMissing(p);
            Console.WriteLine(FormattableString.Invariant(
              $"CoreCLR original-source shim (not Unity): look={p.Sensitivity:R}, scale={p.TextScale:R}, master={p.Master:R}, room={p.Room:R}, ui={p.Interface:R}, calm={p.ReducedMotion}"));
        }
    }
}
