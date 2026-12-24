using System;
namespace StreamerLifeTrue
{
    // Solve once from bone lengths in real metres. Never stretch limbs to reach a prop.
    internal sealed class StudioDeskFit
    {
        internal const float SeatY=.585f, SeatZ=-.742f;
        internal readonly float[] Left={-.16f,.775f,-.208f},Right={.298f,.783f,-.210f};
        internal string Spine;internal float Slide,Pitch;internal double LeftReach,RightReach;
        static double Dist(float[] a,float[] b)
        {double x=a[0]-b[0],y=a[1]-b[1],z=a[2]-b[2];return Math.Sqrt(x*x+y*y+z*z);}
        internal static float GroundAnkleY(StudioActorData data,bool right)
        {
            var bones=data.Bones;string foot=(right?"Right":"Left")+"Foot";int ix=Array.FindIndex(bones,b=>b.Name.Equals(foot,StringComparison.OrdinalIgnoreCase));
            if(ix<0)return .115f;var child=new bool[bones.Length];for(int i=0;i<bones.Length;i++)child[i]=i==ix||(bones[i].Parent>=0&&child[bones[i].Parent]);
            float bottom=float.PositiveInfinity;
            foreach(var s in data.Parts){var b=s.Vertices;for(int i=0;i<b.Length;i+=30){int w=0;
                for(int j=0;j<4;j++)if(child[b[i+22+j]])w+=b[i+26+j];if(w>=155)bottom=Math.Min(bottom,BitConverter.ToSingle(b,i+4));}}
            if(float.IsPositiveInfinity(bottom))return .115f;return Math.Max(.035f,Math.Min(.265f,.004f+bones[ix].Pos[1]-bottom));
        }
        internal static StudioDeskFit Solve(StudioActorData data,float hipY=SeatY)
        {
            var r=new StudioDeskFit();
            for(int s=0;s<2;s++){var hand=data.HandFrame(s==1);if(hand==null)continue;
                var target=s==0?r.Left:r.Right;target[1]=hand.WristY;target[2]=hand.WristZ;}
            var named=new System.Collections.Generic.Dictionary<string,StudioActorData.Joint>(StringComparer.OrdinalIgnoreCase);
            int hip=-1;for(int i=0;i<data.Bones.Length;i++){var j=data.Bones[i];named.Add(j.Name,j);if(j.Name.Equals("Hips",StringComparison.OrdinalIgnoreCase))hip=i;}
            if(hip<0)return r;
            foreach(var j in data.Bones)if(j.Parent==hip&&j.Name.StartsWith("Spine",StringComparison.OrdinalIgnoreCase)){r.Spine=j.Name;break;}
            if(r.Spine==null)return r;
            float[] hips=data.Bones[hip].Pos, spine=named[r.Spine].Pos;
            foreach(string side in new[]{"Left","Right"})foreach(string joint in new[]{"Arm","ForeArm","Hand"})if(!named.ContainsKey(side+joint))return r;
            // Small forward adjustments remain supported by the 47 cm chair seat.
            // Gentlest recline-to-upright correction wins; 92% reach leaves room for elbow flexion.
            for(int i=0;i<=40;i++){
                float t=i/40f;r.Slide=.105f*t;r.Pitch=34f*t;
                double radians=r.Pitch*Math.PI/180,cs=Math.Cos(radians),sn=Math.Sin(radians);
                double Reach(string side,float[] target){
                    float[] a=named[side+"Arm"].Pos,e=named[side+"ForeArm"].Pos,h=named[side+"Hand"].Pos;
                    double sy=a[1]-spine[1],sz=a[2]-spine[2];
                    double x=a[0]-hips[0]-target[0],y=hipY+spine[1]-hips[1]+cs*sy-sn*sz-target[1];
                    double z=SeatZ+r.Slide+spine[2]-hips[2]+sn*sy+cs*sz-target[2];
                    return Math.Sqrt(x*x+y*y+z*z)/Math.Max(.001,Dist(a,e)+Dist(e,h));
                }
                r.LeftReach=Reach("Left",r.Left);r.RightReach=Reach("Right",r.Right);
                if(Math.Max(r.LeftReach,r.RightReach)<=.92)break;
            }
            return r;
        }
    }
}
