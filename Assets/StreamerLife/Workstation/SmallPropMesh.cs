using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    // Small rigid surfaces in physical metres. No colliders/physics are added on a held item.
    internal sealed class SmallPropMesh : MonoBehaviour
    {
        readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        internal Material Surface(string label, Color color,float metal,float smooth)
        {
            var template=Resources.Load<Material>("Workstation/Mats/Parcel_small");
            if(!template)throw new InvalidOperationException("Missing standard HDRP workstation surface.");
            var m=new Material(template.shader){name=label};owned.Add(m);
            m.SetColor("_BaseColor",color.linear);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);HDMaterial.ValidateMaterial(m);return m;
        }
        internal GameObject MeshObject(Transform parent,string label,Vector3[] pos,int[] index,Vector2[] uv,Material material,Vector3[] normals=null)
        {
            var g=new GameObject(label);g.transform.SetParent(parent,false);
            var mesh=new Mesh{name=label};owned.Add(mesh);mesh.vertices=pos;mesh.triangles=index;if(uv!=null)mesh.uv=uv;
            if(normals!=null)mesh.normals=normals;else mesh.RecalculateNormals();mesh.RecalculateBounds();
            g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=material;return g;
        }
        internal GameObject Form(Transform parent,string name,Material mat,Vector3[] centers,float[] rx,float[] rz,int steps=24,float power=1f)
        {
            var v=new List<Vector3>();var f=new List<int>();var uv=new List<Vector2>();
            for(int j=0;j<centers.Length;j++)
                for(int i=0;i<steps;i++)
                {
                    float a=2*Mathf.PI*i/steps,x=Mathf.Cos(a),z=Mathf.Sin(a);
                    x=Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),power)*rx[j];z=Mathf.Sign(z)*Mathf.Pow(Mathf.Abs(z),power)*rz[j];
                    v.Add(centers[j]+new Vector3(x,0,z));uv.Add(new Vector2(.5f+x/(2*Mathf.Max(rx[j],.001f)),.5f+z/(2*Mathf.Max(rz[j],.001f))));
                    if(j==0)continue;int i0=(j-1)*steps+i,i1=(j-1)*steps+(i+1)%steps,i2=i0+steps,i3=i1+steps;
                    f.AddRange(new[]{i0,i2,i1,i2,i3,i1});
                }
            for(int q=0;q<2;q++)
            {
                int ring=q==0?0:centers.Length-1,center=v.Count;v.Add(centers[ring]);uv.Add(new Vector2(.5f,.5f));
                for(int i=0;i<steps;i++){int a=ring*steps+i,b=ring*steps+(i+1)%steps;f.Add(center);f.Add(q==0?a:b);f.Add(q==0?b:a);}
            }
            return MeshObject(parent,name,v.ToArray(),f.ToArray(),uv.ToArray(),mat);
        }
        internal GameObject Oval(Transform parent,string name,Material m,Vector3 at,Vector3 size,int steps=16)
        {
            float[] xs={.035f,.54f,.90f,1,.90f,.54f,.035f},ys={-1,-.84f,-.43f,0,.43f,.84f,1};
            var c=new Vector3[xs.Length];var a=new float[xs.Length];var b=new float[xs.Length];
            for(int i=0;i<c.Length;i++){c[i]=at+Vector3.up*(ys[i]*size.y);a[i]=xs[i]*size.x;b[i]=xs[i]*size.z;}
            return Form(parent,name,m,c,a,b,steps);
        }
        // Flatten repeated static subparts by material; the foil, spoon and meal each keep their own pivot.
        internal void MergeChildren(Transform parent)
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();
            var old=new List<GameObject>();
            foreach(var mesh in parent.GetComponentsInChildren<MeshFilter>(true))
            {
                if(mesh.transform==parent||!mesh.gameObject.activeSelf)continue;var renderer=mesh.GetComponent<MeshRenderer>();
                if(!renderer||!renderer.sharedMaterial||!mesh.sharedMesh)continue;
                var mat=renderer.sharedMaterial;if(!groups.TryGetValue(mat,out var list))groups.Add(mat,list=new List<CombineInstance>());
                list.Add(new CombineInstance{mesh=mesh.sharedMesh,subMeshIndex=0,transform=parent.worldToLocalMatrix*mesh.transform.localToWorldMatrix});
                old.Add(mesh.gameObject);
            }
            foreach(var pair in groups){var mesh=new Mesh{name="Собранная деталь"};owned.Add(mesh);mesh.CombineMeshes(pair.Value.ToArray(),true,true);
                var child=new GameObject(pair.Key.name);child.transform.SetParent(parent,false);child.AddComponent<MeshFilter>().sharedMesh=mesh;
                child.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;}
            foreach(var go in old){go.SetActive(false);var src=go.GetComponent<MeshFilter>().sharedMesh;
                if(owned.Remove(src))Destroy(src);Destroy(go);}
        }
        internal void Own(UnityEngine.Object o)=>owned.Add(o);
        void OnDestroy(){foreach(var x in owned)if(x)Destroy(x);owned.Clear();}
    }
}
