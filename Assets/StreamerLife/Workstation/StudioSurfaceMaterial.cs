using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    // Shared between the skinned streamed avatar and its hands. STAC2 remains base-colour-only;
    // newer packets keep the real authored tangent and physical surface maps, not synthetic detail.
    internal static class StudioSurfaceMaterial
    {
        static Texture2D Decode(byte[] bytes, StudioActorData.Surface part, string name, bool linear,bool readable,Action<UnityEngine.Object> own)
        {
            var texture=new Texture2D(2,2,TextureFormat.RGB24,true,linear){name=name,anisoLevel=2};
            own(texture);
            if(!ImageConversion.LoadImage(texture,bytes,!readable)||texture.width!=part.Width||texture.height!=part.Height)
                throw new InvalidDataException("Invalid local studio texture.");
            return texture;
        }
        internal static Color32 ToHdrpMask(Color32 p)=>new Color32(p.r,p.g,0,p.b);
        // Unity GetPixels32 / SetPixels32 use bottom-to-top rows; the explicitly
        // packed straight alpha plane uses the original top-to-bottom image order.
        internal static void ApplyAlphaRows(Color32[] color,byte[] alpha,int width,int height)
        {
            if(width<1||height<1||width>1024||height>1024||color==null||alpha==null||
               color.Length!=width*height||alpha.Length!=color.Length)
                throw new InvalidDataException("Invalid studio alpha dimensions.");
            for(int y=0;y<height;y++)
                for(int x=0;x<width;x++)color[y*width+x].a=alpha[(height-1-y)*width+x];
        }
        static Texture2D BaseColor(StudioActorData.Surface part,Action<UnityEngine.Object> own)
        {
            var tex=Decode(part.Jpeg,part,"Studio base colour",false,part.Alpha!=null,own);
            if(part.Alpha==null)return tex;
            var pixels=tex.GetPixels32();ApplyAlphaRows(pixels,part.Alpha,part.Width,part.Height);
            var rgba=new Texture2D(part.Width,part.Height,TextureFormat.RGBA32,true,false)
                {name="Studio colour and straight alpha",anisoLevel=2};
            own(rgba);rgba.SetPixels32(pixels);rgba.Apply(true,true);
            UnityEngine.Object.Destroy(tex);return rgba;
        }
        static void SetCoverage(StudioActorData.Surface part,Material material)
        {
            bool blend=part.AlphaMode==StudioActorData.SurfaceAlpha.Blend;
            bool mask=part.AlphaMode==StudioActorData.SurfaceAlpha.Mask;
            material.SetFloat("_SurfaceType",blend?1f:0f);
            material.SetFloat("_AlphaCutoffEnable",mask?1f:0f);
            if(mask)HDMaterial.SetAlphaCutoff(material,part.AlphaCutoff/65535f);
            material.SetFloat("_DoubleSidedEnable",part.DoubleSided?1f:0f);
            if(part.DoubleSided)
            {
                material.SetFloat("_DoubleSidedNormalMode",0f); // HDRP Flip, as glTF back-facing normals require.
                material.doubleSidedGI=true;
            }
            else material.doubleSidedGI=false;
            if(blend)
            {
                // Straight source alpha; HDRP Alpha mode applies it to scene colour
                // internally. Invisible texels must not leave specular ghosts or depth.
                material.SetFloat("_BlendMode",0f);
                material.SetFloat("_EnableBlendModePreserveSpecularLighting",0f);
                material.SetFloat("_TransparentZWrite",0f);
                material.SetFloat("_TransparentDepthPrepassEnable",0f);
                material.SetFloat("_TransparentDepthPostpassEnable",0f);
                material.SetFloat("_TransparentBackfaceEnable",0f);
            }
        }
        internal static void Apply(StudioActorData.Surface part,Material material,Mesh mesh,Action<UnityEngine.Object> own,float fallbackSmoothness)
        {
            material.SetColor("_BaseColor",Color.white);
            material.SetTexture("_BaseColorMap",BaseColor(part,own));
            material.SetFloat("_Metallic",0);material.SetFloat("_Smoothness",fallbackSmoothness);
            if(part.NormalMap!=null)
            {
                mesh.RecalculateTangents();
                material.SetTexture("_NormalMap",Decode(part.NormalMap,part,"Studio tangent normal",true,false,own));
                material.SetFloat("_NormalMapSpace",0);material.SetFloat("_NormalScale",1);
            }
            if(part.SurfaceMap!=null)
            {
                // The bounded data packet stores separate R=metal, G=occlusion and B=smoothness.
                // HDRP requires smoothness in alpha. Decode in linear space and explicitly repack.
                var source=Decode(part.SurfaceMap,part,"Studio surface source",true,true,own);
                var pixels=source.GetPixels32();
                for(int i=0;i<pixels.Length;i++)pixels[i]=ToHdrpMask(pixels[i]);
                var mask=new Texture2D(part.Width,part.Height,TextureFormat.RGBA32,true,true){name="Studio HDRP mask",anisoLevel=2};
                own(mask);mask.SetPixels32(pixels);mask.Apply(true,true);
                // Retain just the final packed map; decoded intermediate need not survive the frame.
                UnityEngine.Object.Destroy(source);
                material.SetTexture("_MaskMap",mask);
                material.SetFloat("_MetallicRemapMin",0);material.SetFloat("_MetallicRemapMax",1);
                material.SetFloat("_AORemapMin",0);material.SetFloat("_AORemapMax",1);
                material.SetFloat("_SmoothnessRemapMin",0);material.SetFloat("_SmoothnessRemapMax",1);
            }
            SetCoverage(part,material);
            HDMaterial.ValidateMaterial(material);
        }
    }
}
