using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace StreamerLifeTrue.EditorAssets
{
    // Source units metres, Unity left handed, near-lossless 16-bit per-part bounds & UVs.
    // Converts once at import. Builds ship native Unity Mesh, Renderer and Material assets.
    [ScriptedImporter(2, "stmesh", 300)]
    public sealed class WorkstationMeshImporter : ScriptedImporter
    {
        const string SurfaceRoot = "Assets/StreamerLife/Workstation/Surfaces/";

        // Read material keys from the real binary source before Unity schedules its first cold import.
        // Bounded streaming skip avoids constructing any Unity objects or full vertex arrays in the dependency pass.
        private static string[] GatherDependenciesFromSourceFile(string path)
        {
            using var file=File.OpenRead(path);
            using var zip=new GZipStream(file,CompressionMode.Decompress);
            using var r=new BinaryReader(zip,Encoding.UTF8,true);
            if(Encoding.ASCII.GetString(r.ReadBytes(4))!="STW1")throw new InvalidDataException("Invalid mesh header: "+path);
            var count=ReadCount(r,64);var dependencies=new HashSet<string>(StringComparer.Ordinal);var scratch=new byte[8192];
            for(int i=0;i<count;i++)
            {
                dependencies.Add(MaterialPath(r));int vertices=ReadCount(r,65535),indices=ReadCount(r,2_000_000);
                int remain=checked(40+16*vertices+2*indices);
                while(remain>0){int read=r.Read(scratch,0,Math.Min(remain,scratch.Length));if(read==0)throw new EndOfStreamException(path);remain-=read;}
            }
            var paths=new string[dependencies.Count];dependencies.CopyTo(paths);Array.Sort(paths,StringComparer.Ordinal);return paths;
        }

        private static string MaterialPath(BinaryReader r)
        {
            string key=Encoding.UTF8.GetString(r.ReadBytes(ReadCount(r,192)));
            foreach(char c in key)if(!(char.IsLetterOrDigit(c) || c=='-' || c=='_'))throw new InvalidDataException("Invalid surface name.");
            return SurfaceRoot+key+".stmat";
        }

        public override void OnImportAsset(AssetImportContext ctx)
        {
            using var input = File.OpenRead(ctx.assetPath);
            using var gzip = new GZipStream(input, CompressionMode.Decompress);
            using var r = new BinaryReader(gzip, Encoding.UTF8, true);
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "STW1") throw new InvalidDataException("Invalid mesh header.");
            int groups = ReadCount(r, 64);
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>();
            var submesh = new List<int[]>(); var materials = new List<Material>();
            for (int j = 0; j < groups; j++)
            {
                string matPath=MaterialPath(r);
                ctx.DependsOnArtifact(matPath);
                var material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (!material) throw new InvalidDataException("Missing material " + matPath);
                materials.Add(material);
                int nv = ReadCount(r, 65535), ni = ReadCount(r, 2_000_000);
                if (ni % 3 != 0) throw new InvalidDataException("Incomplete triangle.");
                var p0 = Float3(r); var dp = Float3(r); var uv0 = Float2(r); var duv = Float2(r);
                int start = verts.Count;
                for (int i = 0; i < nv; i++)
                    verts.Add(p0 + Vector3.Scale(dp, new Vector3(U01(r), U01(r), U01(r))));
                for (int i = 0; i < nv; i++)
                    norms.Add(new Vector3(r.ReadInt16(),r.ReadInt16(),r.ReadInt16()).normalized);
                for (int i = 0; i < nv; i++)
                    uvs.Add(uv0 + Vector2.Scale(duv, new Vector2(U01(r),U01(r))));
                var indices = new int[ni];
                for (int i = 0; i < ni; i++)
                {
                    int local = r.ReadUInt16();
                    if (local >= nv) throw new InvalidDataException("Index outside vertex array.");
                    indices[i] = start + local;
                }
                submesh.Add(indices);
            }
            if (gzip.ReadByte() != -1) throw new InvalidDataException("Trailing mesh data.");
            var label = Path.GetFileNameWithoutExtension(ctx.assetPath);
            var geometry = new Mesh {name = label, indexFormat = verts.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16};
            geometry.SetVertices(verts); geometry.SetNormals(norms); geometry.SetUVs(0,uvs);
            geometry.subMeshCount = submesh.Count;
            for (int s = 0; s < submesh.Count; s++) geometry.SetIndices(submesh[s],MeshTopology.Triangles,s,false);
            geometry.RecalculateBounds(); geometry.RecalculateTangents();
            var root = new GameObject(label);
            root.AddComponent<MeshFilter>().sharedMesh = geometry;
            root.AddComponent<MeshRenderer>().sharedMaterials = materials.ToArray();
            ctx.AddObjectToAsset("mesh", geometry);
            ctx.AddObjectToAsset("prefab", root); ctx.SetMainObject(root);
        }

        private static float U01(BinaryReader r) => r.ReadUInt16() / 65535f;
        private static Vector2 Float2(BinaryReader r) => new Vector2(r.ReadSingle(),r.ReadSingle());
        private static Vector3 Float3(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        private static int ReadCount(BinaryReader r,int max)
        {
            int v=r.ReadInt32(); if(v<1 || v>max) throw new InvalidDataException("Invalid section size."); return v;
        }
    }
}
