using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
namespace StreamerLifeTrue
{
    // Rest-pose anatomy, independent of the forearm angle in source T/A/relaxed poses.
    // Estimate the long axis from fingertips and the palm plane from its broader middle section.
    internal sealed class StudioHandFrame
    {
        internal V Axis,Back;internal float Length,WristY,WristZ;
        static V Position(float[] a)=>new V(a[0],a[1],a[2]);
        static V Unit(V a)=>a.LengthSquared()<1e-10f?V.Zero:V.Normalize(a);
        internal static StudioHandFrame Measure(StudioActorData d,bool right)
        {
            string s=right?"Right":"Left";
            int wi=Array.FindIndex(d.Bones,b=>b.Name.Equals(s+"Hand",StringComparison.OrdinalIgnoreCase));
            int ei=Array.FindIndex(d.Bones,b=>b.Name.Equals(s+"ForeArm",StringComparison.OrdinalIgnoreCase));if(wi<0||ei<0)return null;
            V origin=Position(d.Bones[wi].Pos),fore=Unit(origin-Position(d.Bones[ei].Pos));
            var inHand=new bool[d.Bones.Length];for(int i=0;i<inHand.Length;i++)inHand[i]=i==wi||(d.Bones[i].Parent>=0&&inHand[d.Bones[i].Parent]);
            var skin=new List<V>();float max=0;
            foreach(var p in d.Parts){var b=p.Vertices;
                for(int i=0;i<b.Length;i+=30){int total=0;for(int k=0;k<4;k++)if(inHand[b[i+22+k]])total+=b[i+26+k];
                    if(total<175)continue;
                    V off=new V(BitConverter.ToSingle(b,i),BitConverter.ToSingle(b,i+4),BitConverter.ToSingle(b,i+8))-origin;
                    float length=off.Length();if(length<.025f||length>.225f||V.Dot(off,fore)<=0)continue;
                    skin.Add(off);max=Math.Max(max,length);
                }
            }
            if(skin.Count<8)return null;
            V distal=V.Zero;foreach(var d0 in skin)if(d0.Length()>.73f*max)distal+=d0;
            V forward=Unit(distal);if(forward==V.Zero)return null;
            float extent=0;V centroid=V.Zero;var transverse=new List<V>();
            foreach(var off in skin){float z=V.Dot(off,forward);extent=Math.Max(extent,z);
                if(z>.035f&&z<.14f){V q=off-z*forward;transverse.Add(q);centroid+=q;}}
            if(transverse.Count<6||extent<.07f)return null;centroid/=transverse.Count;
            float xx=0,xy=0,xz=0,yy=0,yz=0,zz=0;foreach(var off in transverse){V v=off-centroid;
                xx+=v.X*v.X;xy+=v.X*v.Y;xz+=v.X*v.Z;yy+=v.Y*v.Y;yz+=v.Y*v.Z;zz+=v.Z*v.Z;}
            // Start on the largest covariance diagonal to avoid a zero/orthogonal starting vector.
            V width=xx>yy?(xx>zz?V.UnitX:V.UnitZ):(yy>zz?V.UnitY:V.UnitZ);
            for(int it=0;it<8;it++)width=Unit(new V(xx*width.X+xy*width.Y+xz*width.Z,xy*width.X+yy*width.Y+yz*width.Z,xz*width.X+yz*width.Y+zz*width.Z));
            V back=Unit(V.Cross(forward,width));if(back==V.Zero)return null;
            V guide=Math.Abs(forward.Y)>.55f?new V(right?1:-1,0,.15f):V.UnitY;if(V.Dot(back,guide)<0)back=-back;
            var underside=new List<float>();foreach(var off in skin){float z=V.Dot(off,forward);
                if(z>.57f*extent&&z<.96f*extent)underside.Add(V.Dot(off,back)-.07f*z);}
            if(underside.Count==0)return null;underside.Sort();
            // Real authored keyboard keytops ~.781 m and mouse crown ~.784 m (= checkout placement).
            var frame=new StudioHandFrame{Axis=forward,Back=back,Length=extent};
            frame.WristY=(right?.784f:.781f)-underside[underside.Count/20];
            frame.WristZ=(right?-.086f:-.105f)-.87f*extent;return frame;
        }
    }
}
