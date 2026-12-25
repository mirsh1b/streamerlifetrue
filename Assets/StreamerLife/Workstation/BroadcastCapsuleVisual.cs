using System;
using System.Collections.Generic;
using UnityEngine;
namespace StreamerLifeTrue
{
    // An original, unbranded dynamic voice capsule. All sizes are metres; the arm's
    // mounting pin and rear cable socket stay at the real source hardware coordinates.
    internal static class BroadcastCapsuleVisual
    {
#pragma warning disable CS0649
        [Serializable] sealed class Reference {public WorkstationSkin.Run[] runs;public Vector3[] pivots;}
#pragma warning restore CS0649
        internal static Mesh ArmOnly(Mesh original,WorkstationSkin.Run[] layout)
        {
            if(!original||layout==null)throw new InvalidOperationException("Нет геометрии стойки.");
            int at=0;var capsule=new bool[original.vertexCount];
            foreach(var run in layout){
                if(run.count<=0||run.count>capsule.Length-at||run.joint<0||run.joint>3)throw new InvalidOperationException("Неверная разметка стойки.");
                if(run.joint==3)for(int j=at;j<at+run.count;j++)capsule[j]=true;
                at+=run.count;}
            if(at!=capsule.Length)throw new InvalidOperationException("Геометрия стойки изменилась.");
            var mesh=UnityEngine.Object.Instantiate(original);mesh.name="Стойка без капсюля МК-02";
            int kept=0,removed=0;for(int i=0;i<mesh.subMeshCount;i++){
                var index=original.GetTriangles(i);var visible=new List<int>(index.Length);
                for(int j=0;j<index.Length;j+=3){
                    if(capsule[index[j]]&&capsule[index[j+1]]&&capsule[index[j+2]]){removed+=3;continue;}
                    visible.Add(index[j]);visible.Add(index[j+1]);visible.Add(index[j+2]);}
                kept+=visible.Count;mesh.SetTriangles(visible,i,false);}
            if(kept==0||removed==0){UnityEngine.Object.Destroy(mesh);throw new InvalidOperationException("Не найдена раздельная стойка микрофона.");}
            return mesh;
        }
        internal static void FitPreview(Transform stand)
        {
            var source=Resources.Load<TextAsset>("Workstation/MicrophoneMechanism");
            if(!source)throw new InvalidOperationException("Нет регистрации стойки.");
            var spec=JsonUtility.FromJson<Reference>(source.text);
            var filter=stand.GetComponent<MeshFilter>();var arm=ArmOnly(filter.sharedMesh,spec.runs);
            var capsule=Create(stand);capsule.localPosition=spec.pivots[2];
            // Own the filtered preview mesh, never the shared asset in Resources.
            capsule.GetComponent<SmallPropMesh>().Own(arm);filter.sharedMesh=arm;
        }
        internal static Transform Create(Transform parent)
        {
            var t=new GameObject("Динамический микрофон Broadcast").transform;t.SetParent(parent,false);
            var b=t.gameObject.AddComponent<SmallPropMesh>();
            var black=b.Surface("Литой графит",new Color(.185f,.190f,.197f),.58f,.41f);
            var foam=b.Surface("Акустический поролон",new Color(.128f,.131f,.136f),0,.12f);
            var nickel=b.Surface("Матовый никель",new Color(.50f,.53f,.53f),.81f,.53f);
            var rubber=b.Surface("Уплотнитель",new Color(.094f,.10f,.105f),.02f,.21f);
            var axis=new GameObject("Ось капсюля").transform;axis.SetParent(t,false);
            axis.localPosition=new Vector3(0,-.045f,0);axis.localRotation=Quaternion.FromToRotation(Vector3.up,new Vector3(0,.62f,-.79f).normalized);
            void Lathe(string name,Material m,float[] y,float[] r,int seg=32){
                var c=new Vector3[y.Length];for(int i=0;i<c.Length;i++)c[i]=Vector3.up*y[i];b.Form(axis,name,m,c,r,r,seg);}
            Lathe("Задняя втулка",rubber,new[]{-.019f,-.017f,.001f,.003f},new[]{.017f,.019f,.019f,.016f});
            Lathe("Металлический корпус",black,new[]{-.002f,.003f,.021f,.065f,.081f,.087f},new[]{.022f,.026f,.027f,.029f,.030f,.028f});
            Lathe("Фиксатор ветрозащиты",nickel,new[]{.077f,.079f,.082f,.083f},new[]{.029f,.031f,.031f,.029f});
            Lathe("Закруглённая ветрозащита",foam,new[]{.082f,.087f,.096f,.140f,.154f,.162f,.166f},
                new[]{.027f,.033f,.037f,.037f,.033f,.024f,.004f},44);
            // Seams on the boot and a braided strain relief lead to the existing animated cable.
            for(int i=0;i<3;i++)Lathe("Кольцо разъёма",rubber,new[]{-.012f+i*.0035f,-.0104f+i*.0035f},new[]{.020f,.020f},22);
            OriginalStudioCamera.Rod(b,t,rubber,"Кабельная муфта",new Vector3(0,-.053f,.010f),new Vector3(0,-.063f,0),.007f);
            foreach(int s in new[]{-1,1}){
                var pin=new Vector3(s*.031f,-.003f,-.051f);var rail=new Vector3(s*.042f,-.002f,-.050f);
                OriginalStudioCamera.Rod(b,t,black,"Вилка",new Vector3(s*.012f,0,0),new Vector3(s*.042f,-.008f,-.009f),.0052f);
                OriginalStudioCamera.Rod(b,t,black,"Вилка",new Vector3(s*.042f,-.008f,-.009f),rail,.0052f);
                OriginalStudioCamera.Rod(b,t,nickel,"Поворотная ось",pin,rail+Vector3.right*s*.002f,.008f);
                OriginalStudioCamera.Rod(b,t,black,"Ручка фиксатора",rail,rail+Vector3.right*s*.009f,.011f);
            }
            b.MergeChildren(t);return t;
        }
    }
}
