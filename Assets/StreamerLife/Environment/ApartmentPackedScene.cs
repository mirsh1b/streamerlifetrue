using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

namespace StreamerLifeTrue
{
    // One static render batch per material and spatial zone, with measured object-space bounds.
    // The compressed artist output is already in Unity metres. No FBX settings / glTF plugins
    // are required on a clean import. Rendering and collisions are deliberately independent.
    internal sealed class ApartmentPackedScene : MonoBehaviour
    {
        private const string PathPrefix = "ApartmentArt/";
        private readonly List<Mesh> owned = new List<Mesh>();
        private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private static readonly string[] Zones = {
            "Shell", "Entry", "Kitchen", "Cooking", "Living", "Sofa", "Cabinet",
            "Window", "ShelfPlant", "CeilingLight", "Blackout"
        };

        internal void Populate() => Populate(PathPrefix, Zones);

        internal void Populate(string resourceRoot, string[] zones, string materialRoot=null)
        {
            foreach (string zone in zones)
            {
                var asset = Resources.Load<TextAsset>(resourceRoot + zone);
                if (!asset) throw new InvalidDataException("Нет геометрии квартиры: " + zone);
                var group = new GameObject(zone);
                group.transform.SetParent(transform, false);
                using (var raw = new MemoryStream(asset.bytes, false))
                using (var zip = new GZipStream(raw, CompressionMode.Decompress))
                // Deflate once per block rather than entering the inflater for every float/index.
                using (var buffer = new BufferedStream(zip, 32 * 1024))
                using (var reader = new BinaryReader(buffer))
                {
                    if (reader.ReadUInt32() != 0x31545041u) throw new InvalidDataException("Версия меша: " + zone);
                    int count = reader.ReadInt32();
                    if (count < 1 || count > 128) throw new InvalidDataException(zone);
                    for (int i = 0; i < count; ++i) ReadBatch(reader, group.transform, materialRoot ?? resourceRoot);
                }
            }
        }

        private void ReadBatch(BinaryReader input, Transform zone, string resourceRoot)
        {
            var key = System.Text.Encoding.ASCII.GetString(input.ReadBytes(input.ReadByte()));
            if (!materials.TryGetValue(key, out Material material))
            {
                material = Resources.Load<Material>(resourceRoot + "Materials/" + key);
                if (!material && resourceRoot != PathPrefix)
                    material = Resources.Load<Material>(PathPrefix + "Materials/" + key);
                if (!material) throw new InvalidDataException("Нет материала квартиры: " + key);
                materials.Add(key, material);
            }
            int vertices = input.ReadInt32(), indices = input.ReadInt32();
            if (vertices <= 0 || vertices > 200000 || indices <= 0 || indices > 1000000 || indices % 3 != 0)
                throw new InvalidDataException("Повреждён меш квартиры: " + key);
            var positions = new Vector3[vertices];
            var normals = new Vector3[vertices];
            var uv = new Vector2[vertices];
            for (int i = 0; i < vertices; ++i)
            {
                positions[i] = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                normals[i] = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                uv[i] = new Vector2(input.ReadSingle(), input.ReadSingle());
            }
            var triangles = new int[indices];
            for (int i = 0; i < indices; ++i)
            {
                int index = input.ReadInt32();
                if (index < 0 || index >= vertices) throw new InvalidDataException("Индекс за границей меша: " + key);
                triangles[i] = index;
            }
            var mesh = new Mesh { name = zone.name + " / " + key };
            owned.Add(mesh);
            if (vertices > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = positions; mesh.normals = normals; mesh.uv = uv; mesh.triangles = triangles;
            mesh.RecalculateTangents(); mesh.RecalculateBounds(); mesh.UploadMeshData(true);
            var part = new GameObject(key, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(zone, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = key == "Linen" ? ShadowCastingMode.TwoSided : ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        private void OnDestroy()
        {
            foreach (var mesh in owned) if (mesh) Destroy(mesh);
            owned.Clear();
        }
    }
}
