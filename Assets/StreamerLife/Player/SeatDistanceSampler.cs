using System;
using System.Collections.Generic;
using V3=System.Numerics.Vector3;

namespace StreamerLifeTrue
{
    // Arc-length sample of the actual collision-verified route. Lengths are fixed during one
    // chair transition, so compute square roots once instead of again on every rendered frame.
    internal sealed class SeatDistanceSampler
    {
        readonly List<V3> points;
        readonly float[] extents;
        readonly float length;
        readonly V3 start,end;
        readonly bool straight;
        public SeatDistanceSampler(List<V3> route,float distance)
        {
            if(route==null||route.Count==0)throw new ArgumentException("Empty seat path.");
            points=route;length=distance;start=route[0];end=route[route.Count-1];
            straight=route.Count<=2;
            extents=straight?Array.Empty<float>():new float[route.Count-1];
            if(!straight)for(int i=1;i<route.Count;i++)extents[i-1]=V3.Distance(route[i-1],route[i]);
        }
        public V3 End=>end;
        public V3 At(float normalized)
        {
            float t=normalized<=0f?0f:normalized>=1f?1f:normalized;
            if(straight)return V3.Lerp(start,end,t);
            float remaining=length*t;
            for(int i=0;i<extents.Length;i++)
            {
                float extent=extents[i];
                if(remaining<=extent&&extent>.00001f)return V3.Lerp(points[i],points[i+1],remaining/extent);
                remaining-=extent;
            }
            return End;
        }
    }
}
