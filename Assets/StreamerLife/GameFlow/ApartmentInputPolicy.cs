namespace StreamerLifeTrue
{
    public enum ApartmentMode { Walking, Seating, Computer, Standing }

    // Built from observed state rather than a stack of conflicting cursor toggles. Used for both
    // visual/input changes AND the one LateUpdate simulation gate, so loss of focus has priority.
    internal readonly struct ApartmentInputPolicy
    {
        public readonly bool DesktopEnabled, DesktopSuspended, LockPointer, AllowStreamTime, PauseAudio;
        public ApartmentInputPolicy(ApartmentMode mode, bool focused, bool menuVisible, bool atTitle,
            bool wantsGamePointer, bool desktopPaused)
        {
            bool worldActive = focused && !menuVisible;
            DesktopEnabled = worldActive && mode == ApartmentMode.Computer;
            // Seated input and the physical monitor's simulation/rendering are different.
            // The real PC still displays an active broadcast while the person moves away.
            DesktopSuspended = !worldActive;
            LockPointer = worldActive && (mode != ApartmentMode.Computer || (wantsGamePointer && !desktopPaused));
            AllowStreamTime = worldActive && (mode != ApartmentMode.Computer || !desktopPaused);
            PauseAudio = !focused || (menuVisible && !atTitle) ||
                (!menuVisible && mode == ApartmentMode.Computer && desktopPaused);
        }
    }
}
