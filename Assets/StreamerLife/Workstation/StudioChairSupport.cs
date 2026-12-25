using System.Collections.Generic;
using UnityEngine;
namespace StreamerLifeTrue
{
    // CPU-skin a bounded selection of the lap only while fitting the new presenter.
    // No camera, Physics queries, readbacks, bone allocations or mesh baking per frame.
    internal sealed class StudioChairSupport
    {
        struct Point{internal Vector3 Rest;internal BoneWeight Skin;}
        readonly List<Point> surface=new List<Point>();readonly List<float> heights=new List<float>();
        readonly float bindHipY;Matrix4x4[] frames;
        internal StudioChairSupport(float y)=>bindHipY=y;
        internal void Add(Vector3 p,BoneWeight w)
        {
            if(Mathf.Abs(p.x)<.32f&&Mathf.Abs(p.z)<.34f&&p.y>bindHipY-.54f&&p.y<bindHipY+.20f)
                surface.Add(new Point{Rest=p,Skin=w});
        }
        internal bool TrySurface(Transform actor,Transform[] bones,Matrix4x4[] bind,out float height)
        {
            // The measured centre of the actual chair cushion is 0.492–0.493m above the floor.
            // Target 0.490m of contact, allowing light fabric/cushion compression.
            height=.49f;if(frames==null)frames=new Matrix4x4[bones.Length];
            var local=actor.worldToLocalMatrix;for(int i=0;i<bones.Length;i++)frames[i]=local*bones[i].localToWorldMatrix*bind[i];
            heights.Clear();foreach(var q in surface){var w=q.Skin;Vector3 p=frames[w.boneIndex0].MultiplyPoint3x4(q.Rest)*w.weight0;
                if(w.weight1>0)p+=frames[w.boneIndex1].MultiplyPoint3x4(q.Rest)*w.weight1;
                if(w.weight2>0)p+=frames[w.boneIndex2].MultiplyPoint3x4(q.Rest)*w.weight2;
                if(w.weight3>0)p+=frames[w.boneIndex3].MultiplyPoint3x4(q.Rest)*w.weight3;
                if(Mathf.Abs(p.x)<.18f&&p.z>=-.88f&&p.z<=-.66f&&p.y>.23f&&p.y<.74f)heights.Add(p.y);}
            if(heights.Count<10)return false;heights.Sort();height=heights[heights.Count/100];return true;
        }
    }
}
