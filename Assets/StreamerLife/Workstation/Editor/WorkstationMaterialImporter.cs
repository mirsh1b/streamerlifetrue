using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue.EditorAssets
{
    // One persistent, shared HDRP material per source surface. No Shader.Find in the player.
    [ScriptedImporter(4, "stmat", 200)]
    public sealed class WorkstationMaterialImporter : ScriptedImporter
    {
        // The serialized surface is populated by Unity JsonUtility.
#pragma warning disable CS0649
        [Serializable] private class Surface
        {
            public float[] baseColor;
            public float metal, smooth;
            public string albedo, normal, mask;
            public bool twoSided, transparent;
            public float[] emissive;
        }

#pragma warning restore CS0649

        // A batch import worker has no guarantee that a shader is already present in Shader.Find's name registry.
        // This is the actual first-party HDRP renderer asset, not a graphics-device-dependent fallback shader.
        private const string LitPath="Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/Lit.shader";

        // Unity calls this before scheduling artifact creation. Only source I/O is legal here.
        private static string[] GatherDependenciesFromSourceFile(string path)
        {
            var surface=JsonUtility.FromJson<Surface>(File.ReadAllText(path));
            if(surface==null)throw new InvalidDataException("Malformed surface "+path);
            var result=new List<string>{LitPath};
            foreach(var map in new[]{surface.albedo,surface.normal,surface.mask})
                if(!string.IsNullOrEmpty(map))result.Add(Sibling(path,map));
            return result.ToArray();
        }
        private static string Sibling(string owner,string map)
        {
            if(map!=Path.GetFileName(map) || map.IndexOfAny(new[]{'/', (char)92})>=0)
                throw new InvalidDataException("Invalid workstation texture path "+map);
            return Path.GetDirectoryName(owner).Replace((char)92,'/')+"/"+map;
        }

        public override void OnImportAsset(AssetImportContext ctx)
        {
            var s = JsonUtility.FromJson<Surface>(File.ReadAllText(ctx.assetPath));
            if (s == null || s.baseColor == null || s.baseColor.Length != 4)
                throw new InvalidDataException("Malformed workstation surface " + ctx.assetPath);
            ctx.DependsOnArtifact(LitPath);
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(LitPath);
            if(!shader || shader.name!="HDRP/Lit")
                throw new InvalidDataException("Required HDRP package shader did not import: "+LitPath);
            var material = new Material(shader) {name = Path.GetFileNameWithoutExtension(ctx.assetPath)};
            // Source glTF base-color factors are already linear; do not apply another sRGB transfer.
            material.SetVector("_BaseColor",new Vector4(s.baseColor[0],s.baseColor[1],s.baseColor[2],s.transparent?Mathf.Clamp01(s.baseColor[3]):1f));
            // Transparent physical panes and separate low emission rings use the real HDRP shader.
            if(s.transparent)HDMaterial.SetSurfaceType(material,true);
            if(s.emissive!=null)
            {
                if(s.emissive.Length!=3)throw new InvalidDataException("Invalid emissive source "+ctx.assetPath);
                HDMaterial.SetUseEmissiveIntensity(material,false);
                material.SetVector("_EmissiveColor",new Vector4(s.emissive[0],s.emissive[1],s.emissive[2],1f));
            }
            material.SetFloat("_Metallic", s.metal);
            material.SetFloat("_Smoothness", s.smooth);
            if (s.twoSided) material.SetFloat("_DoubleSidedEnable", 1f);
            Map(ctx, material, "_BaseColorMap", s.albedo);
            Map(ctx, material, "_NormalMap", s.normal);
            Map(ctx, material, "_MaskMap", s.mask);
            HDMaterial.ValidateMaterial(material);
            ctx.AddObjectToAsset("surface", material);
            ctx.SetMainObject(material);
        }

        private static void Map(AssetImportContext ctx, Material material, string property, string filename)
        {
            if (string.IsNullOrEmpty(filename)) return;
            var sibling=Sibling(ctx.assetPath,filename);
            ctx.DependsOnArtifact(sibling);
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(sibling);
            if (t == null) throw new InvalidDataException("Missing workstation texture " + sibling);
            material.SetTexture(property, t);
        }
    }

    public sealed class WorkstationTextureRules : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/StreamerLife/Workstation/Surfaces/",StringComparison.Ordinal) &&
               !assetPath.StartsWith("Assets/StreamerLife/Workstation/Resources/Workstation/Mats/",StringComparison.Ordinal))return;
            var importer = (TextureImporter)assetImporter;
            bool normal = assetPath.EndsWith("_normal.jpg", StringComparison.Ordinal);
            bool mask = assetPath.EndsWith("_mask.png", StringComparison.Ordinal);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal && !mask;
            importer.alphaSource = mask ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 2048;
            importer.npotScale = TextureImporterNPOTScale.None;
        }
    }
}
