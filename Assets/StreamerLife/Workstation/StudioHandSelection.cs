using System;
using System.Collections.Generic;

namespace StreamerLifeTrue
{
    // Selects actual weighted source triangles, never through unrelated body geometry.
    internal static class StudioHandSelection
    {
        internal static int[] Indices(StudioActorData data,StudioActorData.Surface surface,bool right,out int wrist,out int elbow)
        {
            string prefix=right?"Right":"Left";var bones=data.Bones;
            wrist=Array.FindIndex(bones,x=>string.Equals(x.Name,prefix+"Hand",StringComparison.OrdinalIgnoreCase));
            elbow=Array.FindIndex(bones,x=>string.Equals(x.Name,prefix+"ForeArm",StringComparison.OrdinalIgnoreCase));
            if(wrist<0||elbow<0)return Array.Empty<int>();
            var hand=new bool[bones.Length];for(int i=0;i<hand.Length;i++)hand[i]=i==wrist||(bones[i].Parent>=0 && hand[bones[i].Parent]);
            var w=bones[wrist].Pos;var e=bones[elbow].Pos;float dx=w[0]-e[0],dy=w[1]-e[1],dz=w[2]-e[2],len=(float)Math.Sqrt(dx*dx+dy*dy+dz*dz);
            if(len<.01f)return Array.Empty<int>();dx/=len;dy/=len;dz/=len;
            var inside=new bool[surface.VertexCount];byte[] b=surface.Vertices;
            for(int i=0;i<inside.Length;i++){
                int n=i*30,total=0;for(int k=0;k<4;k++)if(hand[b[n+22+k]]||b[n+22+k]==elbow)total+=b[n+26+k];
                float x=BitConverter.ToSingle(b,n)-w[0],y=BitConverter.ToSingle(b,n+4)-w[1],z=BitConverter.ToSingle(b,n+8)-w[2];
                inside[i]=total>=175 && dx*x+dy*y+dz*z>=-.14f && x*x+y*y+z*z<=.060f;
            }
            var ix=surface.Triangles;var outIx=new List<int>();
            for(int n=0;n<ix.Length;n+=6){int a=ix[n]|ix[n+1]<<8,b1=ix[n+2]|ix[n+3]<<8,c=ix[n+4]|ix[n+5]<<8;
                if(inside[a]&&inside[b1]&&inside[c]){outIx.Add(a);outIx.Add(b1);outIx.Add(c);}}
            return outIx.ToArray();
        }
    }
}
