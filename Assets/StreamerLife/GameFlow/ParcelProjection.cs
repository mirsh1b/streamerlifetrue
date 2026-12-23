using System;

namespace StreamerLifeTrue
{
    internal enum ParcelPlace { Hidden, Door, Hands }
    internal enum ParcelChange { None, Remove, Create, Move }

    // The career is the only order owner. This cache discriminates a replacement SKU from a
    // relocation of the same parcel, preventing stale labels/colliders and duplicate bodies.
    internal static class ParcelProjection
    {
        public static ParcelChange Decide(bool hasObject,string visibleSku,ParcelPlace visiblePlace,
            string nextSku,ParcelPlace nextPlace)
        {
            if(nextPlace==ParcelPlace.Hidden||string.IsNullOrEmpty(nextSku))
                return hasObject?ParcelChange.Remove:ParcelChange.None;
            if(!hasObject||!string.Equals(visibleSku,nextSku,StringComparison.Ordinal))
                return ParcelChange.Create;
            return visiblePlace==nextPlace?ParcelChange.None:ParcelChange.Move;
        }
    }
}
