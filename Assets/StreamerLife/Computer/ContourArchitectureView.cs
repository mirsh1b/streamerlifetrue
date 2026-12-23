using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace StreamerLifeTrue
{
    // One draw for the non-moving station, rather than a GameObject and material per panel.
    // Palette UVs are centered into point-sampled texels. The same geometry is exported by CPU tests.
    internal sealed class ContourArchitectureView : IDisposable
    {
        private Mesh mesh;
        private Texture2D palette;
        private Material material;
        internal ContourArchitectureView(GameObject target,ContourArchitecture data,Material seed)
        {
            try{
                var inks=new Dictionary<int,int>();var colors=new List<Color32>();int n=data.Faces.Count;
                foreach(var f in data.Faces)if(!inks.ContainsKey(f.Color)){
                    inks.Add(f.Color,colors.Count);colors.Add(new Color32((byte)(f.Color>>16),(byte)(f.Color>>8),(byte)f.Color,255));
                }
                int width=Mathf.NextPowerOfTwo(Mathf.Max(1,colors.Count));while(colors.Count<width)colors.Add(colors[colors.Count-1]);
                palette=new Texture2D(width,1,TextureFormat.RGBA32,false,false){name="Контур • архитектурная палитра",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                palette.SetPixels32(colors.ToArray());palette.Apply(false,true);
                var vertices=new Vector3[n*4];var uv=new Vector2[n*4];var indices=new int[n*6];
                for(int i=0;i<n;i++){
                    var f=data.Faces[i];int k=i*4,t=i*6;
                    vertices[k]=P(f.A);vertices[k+1]=P(f.B);vertices[k+2]=P(f.C);vertices[k+3]=P(f.D);
                    Vector2 ink=new Vector2((inks[f.Color]+.5f)/width,.5f);uv[k]=uv[k+1]=uv[k+2]=uv[k+3]=ink;
                    indices[t]=k;indices[t+1]=k+1;indices[t+2]=k+2;indices[t+3]=k;indices[t+4]=k+2;indices[t+5]=k+3;
                }
                mesh=new Mesh{name="КОНТУР • облицовка двора"};
                mesh.indexFormat=vertices.Length<=ushort.MaxValue?IndexFormat.UInt16:IndexFormat.UInt32;
                mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=indices;
                mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);
                material=new Material(seed){name="КОНТУР • цвет облицовки"};material.SetTexture("_UnlitColorMap",palette);material.SetColor("_UnlitColor",Color.white);
                target.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=target.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            }catch{Dispose();throw;}
        }
        private static Vector3 P(ContourPoint p)=>new Vector3((float)p.X,(float)p.Y,(float)p.Z);
        public void Dispose()
        {
            if(mesh!=null)UnityEngine.Object.Destroy(mesh);
            if(material!=null)UnityEngine.Object.Destroy(material);
            if(palette!=null)UnityEngine.Object.Destroy(palette);
            mesh=null;material=null;palette=null;
        }
    }
}
