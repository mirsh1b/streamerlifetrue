using System;
using System.Collections.Generic;
using V3 = System.Numerics.Vector3;

namespace StreamerLifeTrue
{
    // Geometry policy is engine-independent; production supplies a PhysX sphere cast including
    // both endpoints. Sampling a route never queries Unity scene objects or allocates per frame.
    internal static class SeatPathSolver
    {
        internal static bool Plan(V3 start, V3 end, V3 seat, V3 right, V3 forward,
            Func<V3,V3,bool> clear, out List<V3> route, out float length)
        {
            route = null; length = 0;
            if (!clear(start,start) || !clear(end,end)) return false;
            // The straight path is the Euclidean shortest route. Ask PhysX once and skip
            // the entire graph, heap allocations and corner rounding whenever it is clear.
            if(clear(start,end)){route=new List<V3>(2){start,end};length=V3.Distance(start,end);return true;}
            V3 high = seat + V3.UnitY * Math.Max(.48f, start.Y - seat.Y);
            var nodes = new List<V3> { start, end, high };
            for(int side=-1;side<=1;side+=2)
            {
                nodes.Add(high + right * (.54f * side));
                nodes.Add(high + right * (.54f * side) - forward * .50f);
                nodes.Add(seat + right * (.46f * side) + V3.UnitY * .23f);
            }
            int n=nodes.Count;
            var costs=new float[n]; var seen=new bool[n]; var previous=new int[n];
            for(int i=0;i<n;++i){costs[i]=float.PositiveInfinity;previous[i]=-1;}
            costs[0]=0;
            for(int i=0;i<n;++i)
            {
                int next=-1;
                for(int j=0;j<n;++j)
                    if(!seen[j]&&!float.IsInfinity(costs[j])&&(next<0||costs[j]<costs[next]))next=j;
                if(next<0||next==1)break;
                seen[next]=true;
                for(int j=1;j<n;++j)
                {
                    if(seen[j]||j==next||(next==0&&j==1))continue; // direct blocked edge already tested
                    float dist=V3.Distance(nodes[next],nodes[j]);
                    if(costs[next]+dist>=costs[j]||!clear(nodes[next],nodes[j]))continue;
                    costs[j]=costs[next]+dist;previous[j]=next;
                }
            }
            if(previous[1]<0)return false;
            var corners=new List<V3>();
            for(int i=1;i>=0;i=previous[i])corners.Add(nodes[i]);
            corners.Reverse();
            route=RoundClearCorners(corners,clear);
            for(int i=1;i<route.Count;++i)length+=V3.Distance(route[i-1],route[i]);
            return true;
        }

        static List<V3> RoundClearCorners(List<V3> corners,Func<V3,V3,bool> clear)
        {
            var route=new List<V3>{corners[0]};
            for(int i=1;i+1<corners.Count;++i)
            {
                V3 pivot=corners[i],prev=route[route.Count-1],next=corners[i+1];
                float a=V3.Distance(prev,pivot),b=V3.Distance(pivot,next);
                if(a<.03f||b<.03f){route.Add(pivot);continue;}
                float trim=Math.Min(.14f,Math.Min(a,b)*.28f);
                V3 before=V3.Lerp(pivot,prev,trim/a),after=V3.Lerp(pivot,next,trim/b);
                var arc=new V3[5];arc[0]=before;bool safe=clear(prev,before);
                for(int j=1;j<5;++j)
                {
                    float t=j*.25f;
                    arc[j]=(1-t)*(1-t)*before+2*(1-t)*t*pivot+t*t*after;
                    safe &= clear(arc[j-1],arc[j]);
                }
                if(safe&&clear(after,next))route.AddRange(arc);else route.Add(pivot);
            }
            route.Add(corners[corners.Count-1]);
            return route;
        }
    }
}
