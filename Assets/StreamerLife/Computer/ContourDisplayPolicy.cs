namespace StreamerLifeTrue
{
    // Tiny deterministic render policy measured independently of Unity. Hysteresis never
    // uses a cheaper mesh at a distance which formerly used the detailed mesh; it may
    // keep the detailed mesh slightly *longer*, preventing costly boundary oscillation.
    internal struct ContourDisplayPolicy
    {
        int lod;
        bool poseKnown;
        float appliedBlend,appliedTravel;
        internal int SelectLod(float cameraDistanceSquared)
        {
            if(lod==0&&cameraDistanceSquared>16f*16f)lod=1;
            else if(lod==1&&cameraDistanceSquared<=15f*15f)lod=0;
            return lod;
        }
        internal bool NeedsSkin(bool reset,float blend,float travel)
        {
            // At exactly zero blend every walk phase resolves to the same resting pose.
            // No approximation: when the actual blended pose changes, update all bones.
            bool changed=reset||!poseKnown||blend!=appliedBlend||(blend!=0&&travel!=appliedTravel);
            if(changed){poseKnown=true;appliedBlend=blend;appliedTravel=travel;}
            return changed;
        }
    }
}
