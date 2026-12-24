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
        internal static void Apply(StudioActorData.Surface part,Material material,Mesh mesh,Action<UnityEngine.Object> own,float fallbackSmoothness)
        {
            material.SetColor("_BaseColor",Color.white);
            material.SetTexture("_BaseColorMap",Decode(part.Jpeg,part,"Studio base colour",false,false,own));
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
            HDMaterial.ValidateMaterial(material);
        }
    }
}
