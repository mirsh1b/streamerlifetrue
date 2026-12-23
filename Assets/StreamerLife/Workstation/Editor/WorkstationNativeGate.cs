using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace StreamerLifeTrue.EditorAssets
{
    /// <summary>Runs INSIDE a licensed Unity Editor. Separate from offline byte/metadata/managed compile checks.</summary>
    public static class WorkstationNativeGate
    {
        private const string DeskRoot="Assets/StreamerLife/Workstation/";
        private const string AudioRoot="Assets/StreamerLife/Audio/Resources/StreamerAudio/";
        private static readonly string[] Near={"Desk","MousePadStarter","MousePadSmall","MousePadDesk","Mug","Chair","Keyboard","Mouse","Monitor","Tower","Headphones","OldMic","StudioMic","Harness","BudgetLead","StudioLead","Parcel","StationSketch"};
        private static readonly string[] Far={"Chair","Keyboard","Mouse","Headphones"};

        [MenuItem("Streamer Life/Validate/Imported desk and audio assets")]
        public static void Validate()
        {
            var hi=new Dictionary<string,Mesh>();
            int tris=0;foreach(string k in Near){hi[k]=CheckMesh(k,false);tris+=hi[k].triangles.Length/3;}
            int farTris=0;
            foreach(string k in Far)
            {
                Mesh lo=CheckMesh(k,true);Require(lo.triangles.Length<hi[k].triangles.Length*.78f,k+" distance budget");
                Require((lo.bounds.min-hi[k].bounds.min).magnitude<.018f && (lo.bounds.max-hi[k].bounds.max).magnitude<.018f,k+" LOD silhouette bounds");
                farTris+=lo.triangles.Length/3;
            }
            int textureCount=0;
            foreach(string path in AssetDatabase.GetAllAssetPaths())
            {
                if((!path.StartsWith(DeskRoot+"Surfaces/",StringComparison.Ordinal) && !path.StartsWith(DeskRoot+"Resources/Workstation/Mats/",StringComparison.Ordinal)) ||
                   !(path.EndsWith(".jpg",StringComparison.Ordinal)||path.EndsWith(".png",StringComparison.Ordinal))) continue;
                var ti=AssetImporter.GetAtPath(path)as TextureImporter;var t=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Require(ti!=null && t && t.width>0 && t.height>0,path);
                bool norm=path.EndsWith("_normal.jpg",StringComparison.Ordinal),mask=path.EndsWith("_mask.png",StringComparison.Ordinal);
                Require(ti.sRGBTexture==(!norm&&!mask) && ti.mipmapEnabled,path+" sRGB/mip");
                Require(!norm || ti.textureType==TextureImporterType.NormalMap,path+" normal type");
                Require(!mask || ti.alphaSource==TextureImporterAlphaSource.FromInput,path+" packed smoothness alpha");
                textureCount++;
            }
            var clips=Resources.LoadAll<AudioClip>("StreamerAudio");Require(clips.Length==47,"expected localized 47-clip cue library");
            foreach(var clip in clips)Require(clip.channels==1 && clip.samples>32 && clip.frequency>=22050,clip.name+" native audio");
            var mixer=AssetDatabase.LoadAssetAtPath<AudioMixer>(AudioRoot+"ApartmentMix.mixer");Require(mixer,"Native ApartmentMix import failed");
            foreach(var group in new[]{"Master/Room","Master/UI"})
                Require(mixer.FindMatchingGroups(group).Length==1,"Missing or duplicate mixer group "+group);
            WorkstationPresentationGate.Validate();
            Debug.Log($"STL native workstation gate OK: {hi.Count} imported near meshes ({tris} source tris), {Far.Length} distance meshes ({farTris} tris), {textureCount} typed textures, {clips.Length} mono clips and two submixes.");
        }

        private static Mesh CheckMesh(string key,bool distant)
        {
            var path=DeskRoot+"Resources/"+(distant?"WorkstationLod/":"Workstation/")+key+".stmesh";
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);Require(asset,"Missing native prefab at "+path);
            var filter=asset.GetComponent<MeshFilter>();var renderer=asset.GetComponent<MeshRenderer>();
            Require(filter && renderer && filter.sharedMesh,"Missing native renderer or geometry: "+path);
            var mesh=filter.sharedMesh;Require(mesh.vertexCount>=3 && mesh.tangents.Length==mesh.vertexCount,key+" tangents");
            Require(mesh.subMeshCount==renderer.sharedMaterials.Length,key+" submesh slots");
            foreach(var m in renderer.sharedMaterials)
                Require(m && m.shader && m.shader.name=="HDRP/Lit" && !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(m)),key+" missing persistent HDRP material");
            return mesh;
        }
        private static void Require(bool ok,string context)
        { if(!ok)throw new InvalidDataException("Streamer Life workstation native validation: "+context); }
    }
}
