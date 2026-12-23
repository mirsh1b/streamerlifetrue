using Unity.Profiling;

namespace StreamerLifeTrue
{
    // Stable marker names for actual Windows/Unity Player ProfilerRecorder and offline profiler.
    // Marker.Auto() is a struct scope; no logging/allocation in steady-state runtime.
    internal static class ApartmentPerf
    {
        public static readonly ProfilerMarker Update=new ProfilerMarker("STL.Flow.Update");
        public static readonly ProfilerMarker LateUpdate=new ProfilerMarker("STL.Flow.LateUpdate");
        public static readonly ProfilerMarker Walk=new ProfilerMarker("STL.Player.Walk");
        public static readonly ProfilerMarker Interaction=new ProfilerMarker("STL.Player.InteractionRay");
        public static readonly ProfilerMarker SeatPlan=new ProfilerMarker("STL.Player.SeatPlan");
        public static readonly ProfilerMarker SeatTravel=new ProfilerMarker("STL.Player.SeatTravel");
        public static readonly ProfilerMarker Projection=new ProfilerMarker("STL.Room.Presentation");
        public static readonly ProfilerMarker Parcel=new ProfilerMarker("STL.Room.ParcelSweep");
        public static readonly ProfilerMarker Career=new ProfilerMarker("STL.Career.Tick");
        public static readonly ProfilerMarker Hud=new ProfilerMarker("STL.HUD.Project");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal static long ActualRays,ActualProjectionApplies;
#endif
    }
}
