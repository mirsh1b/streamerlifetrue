using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StreamerLifeTrue.Tests
{
    // Build the original public fallback directly; never inspect the user's installed avatar.
    public sealed class NeutralPortraitSculptPlayTests
    {
        [UnityTest] public IEnumerator OriginalHeadHasContinuousReliefPigmentsAndAnatomicalScale()
        {
            var root=new GameObject("Original public presenter geometry fixture");
            try
            {
                var host=root.AddComponent<OriginalStudioHost>();host.Assemble();yield return null;
                var face=root.transform.Find("Hips/Spine/Neck/Head/Лицо и волосы");
                Assert.That(face,Is.Not.Null);
                MeshFilter skin=null,hair=null;
                foreach(var f in face.GetComponentsInChildren<MeshFilter>()){
                    var mat=f.GetComponent<MeshRenderer>().sharedMaterial;
                    if(mat.name=="Кожа лица • исходные пигменты")skin=f;
                    if(mat.name=="Каштановые волосы")hair=f;
                }
                Assert.That(skin,Is.Not.Null);Assert.That(hair,Is.Not.Null);
                var mesh=skin.sharedMesh;Assert.That(mesh.vertexCount,Is.GreaterThan(4500));
                Assert.That(mesh.bounds.size.x,Is.InRange(.158f,.186f));
                Assert.That(mesh.bounds.size.y,Is.InRange(.222f,.232f));
                var v=mesh.vertices;var n=mesh.normals;var uv=mesh.uv;var ix=mesh.triangles;
                Assert.That(n.Length,Is.EqualTo(v.Length));Assert.That(uv.Length,Is.EqualTo(v.Length));
                float tip=-1,forehead=-1;
                for(int i=0;i<v.Length;i++){
                    Assert.That(float.IsNaN(n[i].x)||float.IsNaN(n[i].y)||float.IsNaN(n[i].z),Is.False);
                    Assert.That(n[i].sqrMagnitude,Is.GreaterThan(.7f));
                    Assert.That(uv[i].x,Is.InRange(0f,1f));Assert.That(uv[i].y,Is.InRange(0f,1f));
                    if(Mathf.Abs(v[i].x)<.011f&&Mathf.Abs(v[i].y+.010f)<.010f)tip=Mathf.Max(tip,v[i].z);
                    if(Mathf.Abs(v[i].x)<.012f&&v[i].y>.053f&&v[i].y<.076f)forehead=Mathf.Max(forehead,v[i].z);
                }
                Assert.That(tip-forehead,Is.GreaterThan(.015f),"substantive continuous nasal relief rather than a facial image");
                for(int i=0;i<ix.Length;i+=3)
                    Assert.That(Vector3.Cross(v[ix[i+1]]-v[ix[i]],v[ix[i+2]]-v[ix[i]]).sqrMagnitude,Is.GreaterThan(1e-16f));
                var pigment=skin.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_BaseColorMap");
                Assert.That(pigment,Is.Not.Null);Assert.That(pigment.width,Is.EqualTo(256));Assert.That(pigment.height,Is.EqualTo(256));
                Assert.That(hair.sharedMesh.bounds.size.y,Is.GreaterThan(.080f));
                Assert.That(host.GazeEye.parent.Find("StudioCrown"),Is.Not.Null);
            }
            finally{Object.Destroy(root);}
            yield return null;
        }
    }
}
