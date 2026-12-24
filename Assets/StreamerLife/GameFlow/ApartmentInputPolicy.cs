namespace StreamerLifeTrue
{
    public enum ApartmentMode { Walking, Seating, Computer, Standing }
    internal enum ApartmentPauseCause { None, PlayerMenu, FocusLost, LongFrameGap }

    // Built from observed state rather than a stack of conflicting cursor toggles. Used for both
    // visual/input changes AND the one LateUpdate simulation gate, so loss of focus has priority.
    internal readonly struct ApartmentInputPolicy
    {
        // A slow but ongoing render is not an operating-system suspension. Simulate
        // no more than one second per frame; excess wall time is never caught up.
        // Real focus/pause signals still override this budget immediately.
        internal const float MaxSimulatedFrameSeconds=1f,LongFrameGapSeconds=5f;
        internal static bool IsLongFrameGap(float seconds)=>float.IsNaN(seconds)||float.IsInfinity(seconds)||seconds>=LongFrameGapSeconds;
        internal static float ActiveFrameSeconds(float seconds)=>IsLongFrameGap(seconds)||seconds<=0f?0f:
            System.Math.Min(seconds,MaxSimulatedFrameSeconds);
        public readonly bool DesktopEnabled, LockPointer, AllowStreamTime, PauseAudio;
        public ApartmentInputPolicy(ApartmentMode mode, bool focused, bool menuVisible, bool atTitle,
            bool wantsGamePointer, bool desktopPaused)
        {
            bool worldActive = focused && !menuVisible;
            DesktopEnabled = worldActive && mode == ApartmentMode.Computer;
            LockPointer = worldActive && (mode != ApartmentMode.Computer || (wantsGamePointer && !desktopPaused));
            AllowStreamTime = DesktopEnabled && !desktopPaused;
            PauseAudio = !focused || (menuVisible && !atTitle) ||
                (!menuVisible && mode == ApartmentMode.Computer && desktopPaused);
        }
    }
}
