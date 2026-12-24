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
        private sealed class Part
        {
            internal string Name;
            internal Mesh Mesh;
        }
        private sealed class SharedZone
        {
            internal string Path;
            internal int Instances;
            internal readonly List<Part> Parts=new List<Part>();
        }
        // Runtime geometry is immutable after UploadMeshData. Furniture in separate rooms
        // uses identical payloads but may use a different material palette and independent
        // object transforms. Hold one actual Unity mesh per authored part, not one per room.
        private static readonly Dictionary<string,SharedZone> cache=new Dictionary<string,SharedZone>(StringComparer.Ordinal);
        private readonly List<SharedZone> leases=new List<SharedZone>();
        private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private static readonly string[] Zones = {
            "Shell", "Entry", "Kitchen", "Cooking", "Living", "Cabinet",
            "Window", "ShelfPlant", "CeilingLight", "Blackout"
        };

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal static int ProbeLeaseCount(string path)=>cache.TryGetValue(path,out var data)?data.Instances:0;
#endif
        internal void Populate() => Populate(PathPrefix, Zones);

        internal void Populate(string resourceRoot, string[] zones, string materialRoot=null)
        {
            foreach (string zone in zones)
            {
                var geometry=Acquire(resourceRoot+zone,zone);
                leases.Add(geometry);
                var group = new GameObject(zone);
                group.transform.SetParent(transform, false);
                foreach(var part in geometry.Parts)AddRenderer(part,group.transform,materialRoot??resourceRoot);
            }
        }

        private static SharedZone Acquire(string path,string label)
        {
            if(cache.TryGetValue(path,out var existing)){existing.Instances++;return existing;}
            var asset=Resources.Load<TextAsset>(path);
            if(!asset)throw new InvalidDataException("Нет геометрии квартиры: "+path);
            var data=new SharedZone{Path=path,Instances=1};
            try {
                using var raw=new MemoryStream(asset.bytes,false);
                using var zip=new GZipStream(raw,CompressionMode.Decompress);
                using var buffer=new BufferedStream(zip,32*1024);
                using var reader=new BinaryReader(buffer);
                if(reader.ReadUInt32()!=0x31545041u)throw new InvalidDataException("Версия меша: "+path);
                int count=reader.ReadInt32();
                if(count<1||count>128)throw new InvalidDataException(path);
                for(int i=0;i<count;++i)ReadBatch(reader,data,label);
                cache.Add(path,data);return data;
            }catch{DestroyMeshes(data);throw;}
        }

        private static void ReadBatch(BinaryReader input, SharedZone owned,string zone)
        {
            var key = System.Text.Encoding.ASCII.GetString(input.ReadBytes(input.ReadByte()));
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
            var mesh = new Mesh { name = zone + " / " + key };
            owned.Parts.Add(new Part{Name=key,Mesh=mesh});
            if (vertices > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = positions; mesh.normals = normals; mesh.uv = uv; mesh.triangles = triangles;
            mesh.RecalculateTangents(); mesh.RecalculateBounds(); mesh.UploadMeshData(true);
        }

        private void AddRenderer(Part data,Transform zone,string resourceRoot)
        {
            string key=data.Name,materialKey=resourceRoot+key;
            if(!materials.TryGetValue(materialKey,out Material material))
            {
                material=Resources.Load<Material>(resourceRoot+"Materials/"+key);
                if(!material&&resourceRoot!=PathPrefix)material=Resources.Load<Material>(PathPrefix+"Materials/"+key);
                if(!material)throw new InvalidDataException("Нет материала квартиры: "+key);
                materials.Add(materialKey,material);
            }
            var part=new GameObject(key,typeof(MeshFilter),typeof(MeshRenderer));
            part.transform.SetParent(zone,false);
            part.GetComponent<MeshFilter>().sharedMesh=data.Mesh;
            var renderer=part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=key=="Linen"?ShadowCastingMode.TwoSided:ShadowCastingMode.On;
            renderer.receiveShadows=true;
        }
        private static void DestroyMeshes(SharedZone data)
        {
            foreach(var part in data.Parts)if(part.Mesh)Destroy(part.Mesh);
            data.Parts.Clear();
        }
        private void OnDestroy()
        {
            foreach(var data in leases)
            {
                if(--data.Instances!=0)continue;
                if(cache.TryGetValue(data.Path,out var found)&&ReferenceEquals(data,found))cache.Remove(data.Path);
                DestroyMeshes(data);
            }
            leases.Clear();
        }
    }
}
