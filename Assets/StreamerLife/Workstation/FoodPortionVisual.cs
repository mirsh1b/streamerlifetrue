using System;
using UnityEngine;
namespace StreamerLifeTrue
{
    // Visual only. The needs/inventory service is the sole authority for costs, food and recovery.
    public sealed class FoodPortionVisual : MonoBehaviour
    {
        public Transform Spoon {get;private set;}
        public Transform Lid {get;private set;}
        Transform curd;bool valid;
        public static GameObject Create(Transform parent,string foodId)
        {
            if(!parent)throw new ArgumentNullException(nameof(parent));var o=new GameObject("Порция из холодильника");
            o.transform.SetParent(parent,false);o.AddComponent<FoodPortionVisual>().Build(foodId);return o;
        }
        void Build(string foodId)
        {
            var b=gameObject.AddComponent<SmallPropMesh>();var paper=b.Surface("Матовая упаковка",new Color(.88f,.89f,.85f),0,.28f);
            var cream=b.Surface("Свежий творог",new Color(.98f,.95f,.84f),0,.32f);
            var foil=b.Surface("Бумажно-фольговая крышка",new Color(.88f,.90f,.88f),.35f,.42f);
            var ink=b.Surface("Полиграфия · тёмный шалфей",new Color(.13f,.24f,.21f),0,.25f);
            var steel=b.Surface("Сталь столовой ложки",new Color(.72f,.75f,.76f),1,.78f);
            float[] yy={-.021f,-.019f,.011f,.015f,.017f,.018f},rx={.043f,.046f,.050f,.052f,.053f,.051f},rz={.031f,.034f,.039f,.039f,.040f,.039f};
            var cent=new Vector3[yy.Length];for(int i=0;i<yy.Length;i++)cent[i]=Vector3.up*yy[i];
            b.Form(transform,"Лоток 180 г",paper,cent,rx,rz,32,.38f);
            // Contents cover the tray's inner floor; the narrow lip remains visible when opened.
            curd=new GameObject("Содержимое").transform;curd.SetParent(transform,false);curd.localPosition=Vector3.up*.0185f;
            b.Oval(curd,"Слой творога",cream,Vector3.zero,new Vector3(.046f,.0045f,.033f),28);
            for(int i=0;i<26;i++){
                float r=.78f*Mathf.Sqrt((i+.5f)/26f),a=i*2.39996f,x=r*Mathf.Cos(a),z=r*Mathf.Sin(a);
                float sx=.004f+.002f*Mathf.Sin(i*4f);
                b.Oval(curd,"Зерно",cream,new Vector3(x*.048f,.004f*(1-r),z*.035f),new Vector3(sx,.0028f,sx*.93f),7);
            }
            b.MergeChildren(curd);
            Lid=new GameObject("Фольга на сгибе").transform;Lid.SetParent(transform,false);Lid.localPosition=new Vector3(0,.025f,.041f);
            var lid=b.Form(Lid,"Защитная крышка",foil,new[]{new Vector3(0,0,-.041f),new Vector3(0,.0006f,-.041f)},new[]{.052f,.052f},new[]{.041f,.041f},32,.38f);
            b.Oval(Lid,"Язычок",foil,new Vector3(.040f,.0006f,-.083f),new Vector3(.008f,.001f,.009f),10);
            // Original minimal packaging graphic: a sage band and a cream panel, no retail brand.
            b.Form(lid.transform,"Полоса на крышке",ink,new[]{new Vector3(0,.00072f,-.058f),new Vector3(0,.0009f,-.058f)},new[]{.045f,.045f},new[]{.005f,.005f},16,.38f);
            Spoon=new GameObject("Spoon").transform;Spoon.SetParent(transform,false);Spoon.localPosition=new Vector3(.030f,.035f,-.054f);Spoon.localRotation=Quaternion.Euler(0,-15f,0);
            b.Oval(Spoon,"Ручка ложки",steel,new Vector3(0,0,.022f),new Vector3(.005f,.0013f,.052f),12);
            b.Oval(Spoon,"Шейка",steel,new Vector3(0,.001f,.079f),new Vector3(.0026f,.0013f,.020f),10);
            // Actual open, dished bowl; do not substitute a solid ellipsoid.
            const int steps=24;var v=new Vector3[steps*3+2];var idx=new int[steps*18];int n=0;
            for(int i=0;i<steps;i++){float a=i*Mathf.PI*2/steps,x=.014f*Mathf.Cos(a),z=.021f*Mathf.Sin(a);
                v[i]=new Vector3(x,.0038f,.112f+z);v[steps+i]=new Vector3(x*.99f,.0031f,.112f+z*.99f);v[2*steps+i]=new Vector3(x*.52f,.0001f,.112f+z*.52f);}
            int c=steps*3;v[c]=new Vector3(0,-.0018f,.112f);v[c+1]=new Vector3(0,-.0026f,.112f);
            for(int i=0;i<steps;i++){int j=(i+1)%steps;foreach(int k in new[]{c,2*steps+j,2*steps+i,2*steps+i,2*steps+j,i,i,2*steps+j,j, i,j,steps+i, steps+i,j,steps+j, c+1,steps+i,steps+j})idx[n++]=k;}
            var bowl=b.MeshObject(Spoon,"Чашечка ложки",v,idx,null,steel);bowl.name="Чашечка ложки";
            b.MergeChildren(Spoon);
            valid=foodId=="food_curd_180";if(!valid)gameObject.name="Продукт в нейтральной упаковке";
            SetOpen(0);SetBite(0);
        }
        // 0 = sealed, 1 = folded open. Inputs are controlled by the real pickup/eating timeline.
        public void SetOpen(float f){if(Lid)Lid.localRotation=Quaternion.AngleAxis(Mathf.Clamp01(f)*125f,Vector3.right);}
        public void SetBite(float eaten){if(!curd)return;float f=1-Mathf.Clamp01(eaten);curd.gameObject.SetActive(f>.015f);curd.localScale=new Vector3(Mathf.Lerp(.35f,1,f),f,Mathf.Lerp(.4f,1,f));}
    }
}
