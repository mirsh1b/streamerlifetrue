using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Binds the author's original imported mesh geometry. The import asset and its bindposes are never modified.
    internal static class WorkstationSkin
    {
#pragma warning disable CS0649
        [Serializable] internal sealed class Run { public int joint, count; }
        [Serializable] internal sealed class Guide { public Vector3 p; public int joint; }
#pragma warning restore CS0649
        public static Mesh Rigid(Transform part,Transform[] bones,Run[] runs)
        {
            var mesh=part.GetComponent<MeshFilter>().sharedMesh;
            var w=new BoneWeight[mesh.vertexCount];int v=0;
            foreach(var run in runs)
            {
                if(run.count<=0 || run.joint<0 || run.joint>=bones.Length || run.count>w.Length-v)
                    throw new InvalidOperationException("Bad source microphone rigid registration.");
                var fixedWeight=new BoneWeight {boneIndex0=run.joint,weight0=1f};
                for(int end=v+run.count;v<end;v++)w[v]=fixedWeight;
            }
            if(v!=w.Length)throw new InvalidOperationException("Source microphone geometry changed; rebuild joint registration.");
            return Bind(part,bones,w);
        }

        public static Mesh Flexible(Transform part,Transform[] bones,Guide[] guide)
        {
            var mesh=part.GetComponent<MeshFilter>().sharedMesh;
            var vertices=mesh.vertices;var weights=new BoneWeight[vertices.Length];
            // Registration is performed once. Cable rings/USB housings retain their existing source UVs and PBR.
            for(int i=0;i<vertices.Length;i++)
            {
                float best=float.PositiveInfinity,t=0;int seg=0;
                for(int j=0;j+1<guide.Length;j++)
                {
                    Vector3 a=guide[j].p,ab=guide[j+1].p-a;
                    float u=Mathf.Clamp01(Vector3.Dot(vertices[i]-a,ab)/Mathf.Max(1e-10f,ab.sqrMagnitude));
                    float d=(vertices[i]-(a+ab*u)).sqrMagnitude;
                    if(d<best){best=d;t=u;seg=j;}
                }
                int left=guide[seg].joint,right=guide[seg+1].joint;
                if(left==right)weights[i]=new BoneWeight{boneIndex0=left,weight0=1f};
                else
                {
                    float f=t*t*(3-2*t);
                    // Unity expects influences in descending order.
                    weights[i]=f>=.5f?new BoneWeight{boneIndex0=right,weight0=f,boneIndex1=left,weight1=1-f}:
                        new BoneWeight{boneIndex0=left,weight0=1-f,boneIndex1=right,weight1=f};
                }
            }
            return Bind(part,bones,weights);
        }

        private static Mesh Bind(Transform o,Transform[] bones,BoneWeight[] weights)
        {
            var original=o.GetComponent<MeshRenderer>();
            var mesh=UnityEngine.Object.Instantiate(o.GetComponent<MeshFilter>().sharedMesh);
            mesh.name=original.gameObject.name+" (posed copy)";
            var bp=new Matrix4x4[bones.Length];for(int i=0;i<bones.Length;i++)bp[i]=bones[i].worldToLocalMatrix*o.localToWorldMatrix;
            mesh.bindposes=bp;mesh.boneWeights=weights;
            // Do not add a different Renderer alongside a MeshRenderer on the same transform:
            // a separate identity child also keeps physics / interaction ancestors stable.
            var display=new GameObject("Шарнирная геометрия");display.transform.SetParent(o,false);
            var skin=display.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=mesh;skin.bones=bones;
            skin.rootBone=o;skin.sharedMaterials=original.sharedMaterials;
            skin.quality=SkinQuality.Bone2;skin.shadowCastingMode=original.shadowCastingMode;skin.receiveShadows=original.receiveShadows;
            var b=mesh.bounds;b.Expand(new Vector3(1.05f,.59f,1.05f));skin.localBounds=b;
            original.enabled=false;
            return mesh;
        }
    }
}
