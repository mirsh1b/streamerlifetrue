using System;

namespace StreamerLifeTrue
{
    // Bounded tactical relocation for a digital opponent. Never crosses wall colliders or uses
    // the local player's input. Decisions are based only on the fictional court's public state.
    internal static class ContourReposition
    {
        internal static bool Pick(ContourMap map,ContourPoint start,ContourPoint viewer,double phase,out ContourPoint goal)
        {
            double best=double.MaxValue;goal=start;bool found=false;
            for(int ring=1;ring<=3;ring++)for(int i=0;i<12;i++){
                double a=(i+.25* Math.Sin(phase))*Math.PI/6,range=ring*1.65;
                var p=start+new ContourPoint(Math.Cos(a)*range,0,Math.Sin(a)*range);
                if(!map.Free(p.X,p.Z,.32)||(p-viewer).Length<2.1||
                    !map.Visible(p+new ContourPoint(0,1.15,0),viewer)||!WalkableSegment(map,start,p))continue;
                double score=range+.15*Math.Abs((p-viewer).Length-6.4);
                if(score<best){best=score;goal=p;found=true;}
            }
            return found;
        }
        internal static bool WalkableSegment(ContourMap map,ContourPoint a,ContourPoint b)
        {
            var d=b-a;int steps=Math.Max(1,(int)Math.Ceiling(d.Length/.22));
            for(int i=1;i<=steps;i++){var p=a+d*(i/(double)steps);if(!map.Free(p.X,p.Z,.30))return false;}
            return true;
        }
    }
}
