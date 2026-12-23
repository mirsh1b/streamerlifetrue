using V3=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;

namespace StreamerLifeTrue
{
    // Presentation hints only. Real E continues to raycast anew on every command.
    // Stationary gaze rechecks moving geometry within 90 ms; any changed pose, saved world,
    // resume or clock reset recasts immediately.
    internal sealed class InteractionHintCache
    {
        const double MaxIdleAge=.09;
        V3 position;
        Q rotation;
        double time;
        int revision;
        bool valid;
        public string Hint { get; set; }
        public bool Due(V3 current,Q facing,double now,int worldRevision)
        {
            if(valid&&current==position&&facing==rotation&&worldRevision==revision&&now>=time&&now-time<MaxIdleAge)return false;
            position=current;rotation=facing;time=now;revision=worldRevision;valid=true;
            return true;
        }
        public void Invalidate(){valid=false;Hint=null;}
    }
}
