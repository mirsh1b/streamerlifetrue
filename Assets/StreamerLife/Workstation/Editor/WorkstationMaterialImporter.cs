using System;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue.EditorAssets
{
    // One persistent, shared HDRP material per source surface. No Shader.Find in the player.
    [ScriptedImporter(1, "stmat")]
    public sealed class WorkstationMaterialImporter : ScriptedImporter
    {
        // The serialized surface is populated by Unity JsonUtility.
#pragma warning disable CS0649
        [Serializable] private class Surface
        {
            public float[] baseColor;
            public float metal, smooth;
            public string albedo, normal, mask;
            public bool twoSided;
        }

#pragma warning restore CS0649

        public override void OnImportAsset(AssetImportContext ctx)
        {
            var s = JsonUtility.FromJson<Surface>(File.ReadAllText(ctx.assetPath));
            if (s == null || s.baseColor == null || s.baseColor.Length != 4)
                throw new InvalidDataException("Malformed workstation surface " + ctx.assetPath);
            var shader = Shader.Find("HDRP/Lit");
            if (!shader) throw new InvalidOperationException("The workstation requires the installed HDRP/Lit shader.");
            var material = new Material(shader) {name = Path.GetFileNameWithoutExtension(ctx.assetPath)};
            material.SetColor("_BaseColor", new Color(s.baseColor[0], s.baseColor[1], s.baseColor[2], 1f));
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
            var sibling = Path.GetDirectoryName(ctx.assetPath).Replace('\\','/') + "/" + filename;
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
            if (!assetPath.StartsWith("Assets/StreamerLife/Workstation/Surfaces/", StringComparison.Ordinal)) return;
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
