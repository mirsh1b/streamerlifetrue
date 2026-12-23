namespace StreamerLifeTrue
{
    public enum ApartmentMode { Walking, Seating, Computer, Standing }

    // Built from observed state rather than a stack of conflicting cursor toggles. Used for both
    // visual/input changes AND the one LateUpdate simulation gate, so loss of focus has priority.
    internal readonly struct ApartmentInputPolicy
    {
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
