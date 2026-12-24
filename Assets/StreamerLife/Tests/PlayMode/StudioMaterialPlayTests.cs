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
        [UnityTest] public IEnumerator StudioCoverageUsesExactAlphaRowsAndHdrpCutoutOrBlend()
        {
            var owned=new List<UnityEngine.Object>();
            try
            {
                // Three intentionally different rows: prove vertical alignment without
                // reading back or creating a real person's texture.
                var pixels=new Color32[6];for(int i=0;i<6;i++)pixels[i]=new Color32(160,90,45,255);
                StudioSurfaceMaterial.ApplyAlphaRows(pixels,new byte[]{0,16,48,64,128,255},2,3);
                Assert.That(pixels[0].a,Is.EqualTo(128));Assert.That(pixels[1].a,Is.EqualTo(255));
                Assert.That(pixels[2].a,Is.EqualTo(48));Assert.That(pixels[3].a,Is.EqualTo(64));
                Assert.That(pixels[4].a,Is.Zero);Assert.That(pixels[5].a,Is.EqualTo(16));
                foreach(var pixel in pixels){Assert.That(pixel.r,Is.EqualTo(160));Assert.That(pixel.g,Is.EqualTo(90));}
                Assert.Throws<System.IO.InvalidDataException>(()=>StudioSurfaceMaterial.ApplyAlphaRows(pixels,new byte[5],2,3));
                var template=Resources.Load<Material>("Workstation/Mats/Parcel_small");
                Assert.That(template,Is.Not.Null);
                var mesh=new Mesh();owned.Add(mesh);
                mesh.vertices=new[]{Vector3.zero,Vector3.right,Vector3.up};
                mesh.normals=new[]{Vector3.forward,Vector3.forward,Vector3.forward};
                mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up};mesh.triangles=new[]{0,1,2};
                var color=JpegFixture(new Color32(110,170,190,255));
                foreach(var mode in new[]{StudioActorData.SurfaceAlpha.Opaque,StudioActorData.SurfaceAlpha.Mask,StudioActorData.SurfaceAlpha.Blend})
                {
                    bool transparent=mode==StudioActorData.SurfaceAlpha.Blend;
                    bool cutout=mode==StudioActorData.SurfaceAlpha.Mask;
                    var surface=new StudioActorData.Surface{Width=4,Height=4,Jpeg=color,AlphaMode=mode,DoubleSided=mode!=StudioActorData.SurfaceAlpha.Opaque,AlphaCutoff=16384,
                        Alpha=mode==StudioActorData.SurfaceAlpha.Opaque?null:new byte[]{0,16,48,64,128,255,76,0,24,80,90,255,255,100,20,0}};
                    var mat=new Material(template.shader);owned.Add(mat);
                    StudioSurfaceMaterial.Apply(surface,mat,mesh,owned.Add,.25f);
                    var tex=(Texture2D)mat.GetTexture("_BaseColorMap");
                    Assert.That(UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsSRGBFormat(tex.graphicsFormat),Is.True);
                    Assert.That(mat.GetFloat("_SurfaceType"),Is.EqualTo(transparent?1f:0f));
                    Assert.That(mat.GetFloat("_AlphaCutoffEnable"),Is.EqualTo(cutout?1f:0f));
                    Assert.That(mat.IsKeywordEnabled("_ALPHATEST_ON"),Is.EqualTo(cutout));
                    Assert.That(mat.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"),Is.EqualTo(transparent));
                    Assert.That(mat.IsKeywordEnabled("_DOUBLESIDED_ON"),Is.EqualTo(cutout||transparent));
                    Assert.That(mat.GetFloat("_CullMode"),Is.EqualTo(cutout||transparent?0f:2f));
                    if(cutout)Assert.That(mat.GetFloat("_AlphaCutoff"),Is.EqualTo(16384/65535f).Within(.0001));
                    if(transparent)
                    {
                        Assert.That(tex.format,Is.EqualTo(TextureFormat.RGBA32));
                        Assert.That(mat.GetFloat("_ZWrite"),Is.Zero);
                        Assert.That(mat.GetFloat("_BlendMode"),Is.Zero);
                        Assert.That(mat.GetFloat("_EnableBlendModePreserveSpecularLighting"),Is.Zero);
                    }
                    else Assert.That(mat.GetFloat("_ZWrite"),Is.EqualTo(1f));
                }
            }
            finally{foreach(var item in owned)if(item)Object.Destroy(item);}
            yield return null;
        }
    }
}
