using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Bounded loader for the small, authored CC0 mesh subset. No network or third-party importer.
    internal sealed class ContourMeshBank : IDisposable
    {
        private readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>(11);
        internal ContourMeshBank()
        {
            var pack=Resources.Load<TextAsset>("Volna/ContourMeshes");
            if(pack==null)throw new InvalidDataException("Нет файла моделей арены.");
            using(var src=new MemoryStream(pack.bytes,false))
            using(var zipped=new GZipStream(src,CompressionMode.Decompress))
            using(var r=new BinaryReader(zipped)){
                if(Encoding.ASCII.GetString(r.ReadBytes(4))!="CNTR"||r.ReadUInt16()!=1)throw new InvalidDataException("Неверная версия моделей арены.");
                int count=r.ReadUInt16();if(count!=11)throw new InvalidDataException("Неполный набор моделей арены.");
                for(int i=0;i<count;i++){
                    string key=Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
                    int n=r.ReadInt32(),ix=r.ReadInt32();
                    if(n<3||n>16000||ix<3||ix>65535||ix%3!=0)throw new InvalidDataException("Неверный размер сетки.");
                    var vertices=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var triangles=new int[ix];
                    for(int j=0;j<n;j++){vertices[j]=V3(r);normals[j]=V3(r);uv[j]=new Vector2(r.ReadSingle(),r.ReadSingle());}
                    for(int j=0;j<ix;j++){int k=r.ReadUInt16();if(k>=n)throw new InvalidDataException("Неверная грань модели.");triangles[j]=k;}
                    var mesh=new Mesh {name="Контур · "+key,vertices=vertices,normals=normals,uv=uv,triangles=triangles};
                    mesh.RecalculateBounds();meshes.Add(key,mesh);
                }
            }
        }
        private static Vector3 V3(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        internal Mesh Get(string key)=>meshes[key];
        public void Dispose(){foreach(var m in meshes.Values)UnityEngine.Object.Destroy(m);meshes.Clear();}
    }
}
