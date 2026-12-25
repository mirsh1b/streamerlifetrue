using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Player and spectator cameras use identical immutable mesh records. Share the two
    // still-instantiated models, not eleven meshes per camera (the other nine remain
    // in the licensed author archive for reproducibility). No visible triangles change.
    internal sealed class ContourMeshBank : IDisposable
    {
        sealed class Shared
        {
            internal readonly Dictionary<string,Mesh> Meshes=new Dictionary<string,Mesh>(2,StringComparer.Ordinal);
            internal int Users;
            internal void DestroyMeshes()
            {foreach(var mesh in Meshes.Values)if(mesh)UnityEngine.Object.Destroy(mesh);Meshes.Clear();}
        }
        static Shared cached;
        Shared held;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal static int ProbeOwners=>cached?.Users??0;
        internal int ProbeMeshCount=>held?.Meshes.Count??0;
#endif
        internal ContourMeshBank()
        {
            if(cached==null)
            {
                var next=new Shared();
                try
                {
                    var pack=Resources.Load<TextAsset>("Volna/ContourMeshes");
                    if(!pack)throw new InvalidDataException("Нет файла моделей арены.");
                    foreach(var section in ContourMeshArchive.Decode(pack.bytes))AddMesh(next,section);
                    cached=next;
                }
                catch{next.DestroyMeshes();throw;}
            }
            held=cached;held.Users++;
        }
        static void AddMesh(Shared bank,ContourMeshArchive.Part p)
        {
            int n=p.VertexCount;var xyz=new Vector3[n];var norm=new Vector3[n];var uv=new Vector2[n];
            var a=p.Vertices;
            for(int i=0,j=0;i<n;i++,j+=8)
            {
                xyz[i]=new Vector3(a[j],a[j+1],a[j+2]);
                norm[i]=new Vector3(a[j+3],a[j+4],a[j+5]);
                uv[i]=new Vector2(a[j+6],a[j+7]);
            }
            var mesh=new Mesh{name="Контур · "+p.Key};
            bank.Meshes.Add(p.Key,mesh);
            mesh.vertices=xyz;mesh.normals=norm;mesh.uv=uv;mesh.triangles=p.Indices;
            mesh.RecalculateBounds();mesh.UploadMeshData(true);
        }
        internal Mesh Get(string key)=>held.Meshes[key];
        public void Dispose()
        {
            if(held==null)return;var old=held;held=null;
            if(--old.Users!=0)return;
            if(ReferenceEquals(cached,old))cached=null;
            old.DestroyMeshes();
        }
    }
}
