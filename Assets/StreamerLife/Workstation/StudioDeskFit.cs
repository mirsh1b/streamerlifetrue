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
        // Three independent anatomical links, rather than a rigid tilt about the belt.
        // The small posterior pelvic tilt settles the body; lumbar/thoracic curvature
        // puts the shoulders over the desk without pitching the whole skull forward.
        internal const float PelvisTilt=-5f;
        internal string[] SpineChain=Array.Empty<string>();
        internal float[] SpineAngles=Array.Empty<float>();
        internal bool HasLeftDigits,HasRightDigits;
        static System.Numerics.Vector3 V(float[] a)=>new System.Numerics.Vector3(a[0],a[1],a[2]);
        static System.Numerics.Quaternion Rotation(float x,float y,float z)
        {
            const float rad=(float)(Math.PI/180);
            return System.Numerics.Quaternion.CreateFromYawPitchRoll(y*rad,x*rad,z*rad);
        }
        internal static StudioDeskFit Solve(StudioActorData data,float hipY=SeatY)
        {
            var fit=new StudioDeskFit();
            for(int s=0;s<2;s++){
                var palm=data.HandFrame(s==1);if(palm==null)continue;
                bool hasDigits=Array.Exists(data.Bones,b=>b.Name.Equals((s==0?"Left":"Right")+"HandIndex2",StringComparison.OrdinalIgnoreCase));
                if(s==0)fit.HasLeftDigits=hasDigits;else fit.HasRightDigits=hasDigits;
                var target=s==0?fit.Left:fit.Right;
                // Use the closer actual rows of keys and the rear part of the mouse body.
                // The model-specific wrist is measured, not placed at a screen-space point.
                target[1]=palm.WristY+(s==0?(hasDigits?.002f:-.006f):(hasDigits?.017f:0));
                target[2]=(s==0?-.165f:-.120f)-.80f*palm.Length;
            }
            var rows=data.Bones;var names=new System.Collections.Generic.Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
            for(int i=0;i<rows.Length;i++)names.Add(rows[i].Name,i);
            if(!names.TryGetValue("Hips",out int hip)||!names.TryGetValue("Head",out int head))return fit;
            var chain=new System.Collections.Generic.List<int>();
            int parent=hip;
            while(chain.Count<4){
                int next=Array.FindIndex(rows,j=>j.Parent==parent&&j.Name.StartsWith("Spine",StringComparison.OrdinalIgnoreCase));
                if(next<0)break;chain.Add(next);parent=next;
            }
            if(chain.Count==0)return fit;
            fit.Spine=rows[chain[0]].Name;fit.SpineChain=chain.ConvertAll(i=>rows[i].Name).ToArray();
            foreach(var prefix in new[]{"Left","Right"})foreach(var q in new[]{"Arm","ForeArm","Hand"})
                if(!names.ContainsKey(prefix+q))return fit;
            var rest=new System.Numerics.Vector3[rows.Length];var p=new System.Numerics.Vector3[rows.Length];
            var rot=new System.Numerics.Quaternion[rows.Length];var local=new System.Numerics.Quaternion[rows.Length];
            for(int i=0;i<rows.Length;i++)rest[i]=V(rows[i].Pos);
            int left=names["LeftArm"],right=names["RightArm"];
            float LeftLength=System.Numerics.Vector3.Distance(rest[left],rest[names["LeftForeArm"]])+System.Numerics.Vector3.Distance(rest[names["LeftForeArm"]],rest[names["LeftHand"]]);
            float RightLength=System.Numerics.Vector3.Distance(rest[right],rest[names["RightForeArm"]])+System.Numerics.Vector3.Distance(rest[names["RightForeArm"]],rest[names["RightHand"]]);
            var shares=new float[chain.Count];float sum=0;
            for(int j=0;j<shares.Length;j++){shares[j]=1+.17f*j;sum+=shares[j];}
            for(int j=0;j<shares.Length;j++)shares[j]/=sum;
            double best=double.PositiveInfinity;float slideBest=0,pitchBest=0;
            var angles=new float[chain.Count];
            // Evaluate real rest-joint FK. The pelvis remains on the measured cushion;
            // choose the most relaxed eye/torso geometry among poses whose arms can reach.
            for(int i=0;i<=16;i++) for(int step=0;step<=33;step++)
            {
                float slide=-.008f+i*.007f,pitch=step;
                for(int j=0;j<local.Length;j++)local[j]=System.Numerics.Quaternion.Identity;
                local[hip]=Rotation(PelvisTilt,0,0);
                for(int j=0;j<chain.Count;j++)local[chain[j]]=Rotation((pitch-PelvisTilt)*shares[j],0,0);
                if(names.TryGetValue("Neck",out int neck))local[neck]=Rotation(-.70f*pitch,0,0);
                // A real clavicle joint may relax down/forward; never tint skin or stretch the limb.
                if(names.TryGetValue("LeftShoulder",out int ls))local[ls]=Rotation(0,5,5);
                if(names.TryGetValue("RightShoulder",out int rs))local[rs]=Rotation(0,-5,-5);
                for(int j=0;j<rows.Length;j++){
                    int par=rows[j].Parent;
                    if(par<0){p[j]=j==hip?new System.Numerics.Vector3(0,hipY,SeatZ+slide):rest[j];rot[j]=local[j];}
                    else{
                        p[j]=p[par]+System.Numerics.Vector3.Transform(rest[j]-rest[par],rot[par]);
                        rot[j]=rot[par]*local[j];
                    }
                }
                var eye=p[head]+System.Numerics.Vector3.Transform(new System.Numerics.Vector3(0,.095f,.055f),rot[head]);
                double l=System.Numerics.Vector3.Distance(p[left],V(fit.Left))/Math.Max(.001f,LeftLength);
                double r=System.Numerics.Vector3.Distance(p[right],V(fit.Right))/Math.Max(.001f,RightLength);
                double reach=Math.Max(l,r),excess=Math.Max(0,reach-.954);
                double score=excess*160 + Math.Abs(eye.Z+.635)*13 + Math.Abs(eye.Y-1.27)*2.0
                    + pitch*.022 + Math.Abs(slide-.035)*1.2 + Math.Max(0,slide-.066)*16;
                if(score>=best)continue;best=score;slideBest=slide;pitchBest=pitch;fit.LeftReach=l;fit.RightReach=r;
            }
            fit.Slide=slideBest;fit.Pitch=pitchBest;
            for(int j=0;j<angles.Length;j++)angles[j]=(pitchBest-PelvisTilt)*shares[j];
            fit.SpineAngles=angles;return fit;
        }
    }
}
