using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StreamerLifeTrue.Tests
{
    public sealed class StudioMaterialPlayTests
    {
        static byte[] JpegFixture(Color32 pixel)
        {
            var t=new Texture2D(4,4,TextureFormat.RGB24,false,true);
            var pixels=new Color32[16];for(int i=0;i<pixels.Length;i++)pixels[i]=pixel;
            t.SetPixels32(pixels);t.Apply();var bytes=t.EncodeToJPG(95);Object.Destroy(t);return bytes;
        }
        [UnityTest] public IEnumerator StudioMaterialUsesLinearPhysicalMapsAndStillAcceptsLegacyColour()
        {
            var owned=new List<UnityEngine.Object>();
            try
            {
                var template=Resources.Load<Material>("Workstation/Mats/Parcel_small");
                Assert.That(template,Is.Not.Null);
                var mesh=new Mesh();owned.Add(mesh);
                mesh.vertices=new[]{Vector3.zero,Vector3.right,Vector3.up};
                mesh.normals=new[]{Vector3.forward,Vector3.forward,Vector3.forward};
                mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up};mesh.triangles=new[]{0,1,2};
                var color=JpegFixture(new Color32(192,111,80,255));
                var legacy=new StudioActorData.Surface{Width=4,Height=4,Jpeg=color};
                var mat=new Material(template.shader);owned.Add(mat);
                StudioSurfaceMaterial.Apply(legacy,mat,mesh,owned.Add,.25f);
                Assert.That(mat.GetTexture("_BaseColorMap"),Is.Not.Null);
                Assert.That(mat.GetFloat("_Smoothness"),Is.EqualTo(.25f));
                var rich=new StudioActorData.Surface{Width=4,Height=4,Jpeg=color,
                    NormalMap=JpegFixture(new Color32(137,120,255,255)),
                    SurfaceMap=JpegFixture(new Color32(12,224,70,255))};
                var actorMat=new Material(template.shader);owned.Add(actorMat);
                StudioSurfaceMaterial.Apply(rich,actorMat,mesh,owned.Add,.25f);
                var normal=(Texture2D)actorMat.GetTexture("_NormalMap");var mask=(Texture2D)actorMat.GetTexture("_MaskMap");
                Assert.That(normal,Is.Not.Null);Assert.That(mask,Is.Not.Null);
                Assert.That(UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsSRGBFormat(normal.graphicsFormat),Is.False);
                Assert.That(UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsSRGBFormat(mask.graphicsFormat),Is.False);
                Assert.That(UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsSRGBFormat(((Texture2D)actorMat.GetTexture("_BaseColorMap")).graphicsFormat),Is.True);
                Assert.That(mesh.tangents.Length,Is.EqualTo(3));Assert.That(actorMat.GetFloat("_NormalScale"),Is.EqualTo(1f));
                var packed=StudioSurfaceMaterial.ToHdrpMask(new Color32(12,224,70,255));
                Assert.That(packed.r,Is.EqualTo(12));Assert.That(packed.g,Is.EqualTo(224));Assert.That(packed.b,Is.EqualTo(0));Assert.That(packed.a,Is.EqualTo(70));
            }
            finally{foreach(var item in owned)if(item)Object.Destroy(item);}
            yield return null;
        }
    }
}
