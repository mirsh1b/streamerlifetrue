namespace StreamerLifeTrue
{
    internal static class DeskSignalProjection
    {
        // The active recording's setting is authoritative until it settles. A local idle drag
        // preview precedes its coalesced save; never redraw a live control from the old profile.
        internal static double Gain(CareerService service,double? pending) =>
            pending??service.ActiveSession?.MicGain??service.Profile.MicGain;
    }
}
