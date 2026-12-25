using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
namespace StreamerLifeTrue
{
    internal static class OriginalDesktopHardware
    {
        static void Plate(SmallPropMesh b,Transform t,Material m,string name,Vector3 p,Vector3 size)
        {
            float y=size.y*.5f, bevel=Mathf.Min(.003f,y*.4f,size.x*.10f,size.z*.10f);
            var c=new[]{p+Vector3.down*y,p+Vector3.down*(y-bevel),p+Vector3.up*(y-bevel),p+Vector3.up*y};
            b.Form(t,name,m,c,new[]{size.x*.5f-bevel,size.x*.5f,size.x*.5f,size.x*.5f-bevel},
                new[]{size.z*.5f-bevel,size.z*.5f,size.z*.5f,size.z*.5f-bevel},24,.26f);
        }
        internal static Transform Controller(Transform parent)
        {
            var t=new GameObject("Авторский пульт трёх сцен").transform;t.SetParent(parent,false);var b=t.gameObject.AddComponent<SmallPropMesh>();
            var shell=b.Surface("Корпус",new Color(.18f,.19f,.20f),.25f,.32f);
            var caps=b.Surface("Колпачки",new Color(.105f,.111f,.118f),.03f,.25f);
            var print=b.Surface("Пиктограммы",new Color(.84f,.85f,.83f),.05f,.38f);
            var frame=new GameObject("Основание пульта").transform;frame.SetParent(t,false);
            Plate(b,frame,shell,"Корпус",new Vector3(0,.009f,0),new Vector3(.099f,.018f,.06f));
            OriginalStudioCamera.Rod(b,frame,caps,"Кабель USB",new Vector3(0,.008f,.027f),new Vector3(-.010f,.002f,.094f),.0018f);
            b.MergeChildren(frame);
            for(int i=0;i<3;i++)
            {
                var cap=new GameObject("KeyCap"+i).transform;cap.SetParent(t,false);cap.localPosition=new Vector3((i-1)*.029f,0,0);
                Plate(b,cap,caps,"Клавиша",Vector3.up*.021f,new Vector3(.022f,.007f,.021f));
                if(i==0)b.MeshObject(cap,"Игра",new[]{new Vector3(-.003f,.025f,-.004f),new Vector3(-.003f,.025f,.004f),new Vector3(.004f,.025f,0)},new[]{0,1,2},null,print);
                else if(i==1)
                {
                    Plate(b,cap,print,"Рамка",Vector3.up*.025f,new Vector3(.011f,.0003f,.008f));
                    Plate(b,cap,caps,"Экран",Vector3.up*.0254f,new Vector3(.0085f,.0003f,.0055f));
                    Plate(b,cap,print,"Вкладка",new Vector3(.0021f,.0258f,-.0013f),new Vector3(.0033f,.0003f,.0022f));
                }
                else
                {
                    b.Oval(cap,"Голова",print,new Vector3(0,.025f,.0025f),new Vector3(.0022f,.00024f,.0022f),12);
                    b.Oval(cap,"Плечи",print,new Vector3(0,.025f,-.0024f),new Vector3(.005f,.00024f,.0020f),12);
                }
                b.MergeChildren(cap);
            }
            return t;
        }
        internal static Transform Tower(string sku,Transform parent,out Transform[] rotors)
        {
            bool ultra=sku=="pc_studio_ultra",high=sku=="pc_performance"||ultra,flag=sku=="pc_flagship";
            var root=new GameObject("Авторская сборка • "+sku).transform;root.SetParent(parent,false);
            var fixedParts=new GameObject("Каркас").transform;fixedParts.SetParent(root,false);
            var b=root.gameObject.AddComponent<SmallPropMesh>();
            var frame=b.Surface("Графит корпуса",new Color(.20f,.22f,.24f),.63f,.46f);
            var dark=b.Surface("Тёмный пластик",new Color(.105f,.111f,.125f),.01f,.24f);
            var plate=b.Surface("Окрашенный металл",flag?new Color(.61f,.64f,.65f):ultra?new Color(.43f,.51f,.55f):new Color(.28f,.3f,.32f),.60f,.46f);
            var board=b.Surface("Маска текстолита",new Color(.10f,.15f,.143f),.12f,.28f);
            var alloy=b.Surface("Теплоотвод",new Color(.43f,.46f,.48f),.78f,.57f);
            float width=flag?.245f:ultra?.236f:high?.222f:.202f,h=flag?.479f:ultra?.475f:high?.469f:.446f,depth=flag?.458f:ultra?.450f:high?.441f:.413f;
            var t=fixedParts;float x=width*.5f,z=depth*.5f;
            Plate(b,t,frame,"Шасси",new Vector3(0,.036f,0),new Vector3(width,.049f,depth));
            Plate(b,t,frame,"Верх",new Vector3(0,h-.010f,0),new Vector3(width,.020f,depth));
            Plate(b,t,frame,"Задняя стенка",new Vector3(0,h*.51f,z-.005f),new Vector3(width,.92f*h,.010f));
            Plate(b,t,frame,"Правая стенка",new Vector3(x-.005f,h*.51f,0),new Vector3(.010f,.92f*h,depth));
            Plate(b,t,frame,"Передняя решётка",new Vector3(0,h*.51f,-z),new Vector3(width,.91f*h,.008f));
            int bands=flag?36:ultra?32:high?29:22;
            for(int i=0;i<bands;i++){float yy=.061f+(h-.099f)*i/(bands-1);
                Plate(b,t,dark,"Прорезь",new Vector3(0,yy,-z-.0051f),new Vector3(width*.70f,.0042f,.0018f));}
            for(int xi=-1;xi<=1;xi+=2)for(int zi=-1;zi<=1;zi+=2)
                Plate(b,t,dark,"Ножка",new Vector3(xi*(x-.029f),.009f,zi*(z-.034f)),new Vector3(.034f,.018f,.034f));
            Plate(b,t,board,"Плата",new Vector3(x-.022f,h*.53f,.02f),new Vector3(.005f,h*.68f,depth*.62f));
            Plate(b,t,plate,"Кулер",new Vector3(x-.055f,h*.68f,.012f),new Vector3(.070f,.086f,.086f));
            for(int i=0;i<7;i++)Plate(b,t,alloy,"Ламели",new Vector3(x-.093f,h*.60f+.010f*i,.012f),new Vector3(.004f,.004f,.080f));
            Plate(b,t,dark,"Видеокарта",new Vector3(0,h*.38f,.014f),new Vector3(width*.67f,.041f,depth*(flag?.73f:.62f)));
            Plate(b,t,plate,"Задняя пластина видеокарты",new Vector3(0,h*.38f+.023f,.014f),new Vector3(width*.68f,.004f,depth*(flag?.73f:.62f)));
            for(int i=0;i<(flag?4:2);i++)Plate(b,t,alloy,"Модуль памяти",new Vector3(x-.027f,h*.68f,-.048f-.011f*i),new Vector3(.029f,.095f,.006f));
            if(high||flag){
                var glass=b.Surface("Стеклянная боковина",new Color(.48f,.52f,.57f),.05f,.84f);HDMaterial.SetSurfaceType(glass,true);
                glass.SetColor("_BaseColor",new Color(.30f,.37f,.43f,.16f));HDMaterial.ValidateMaterial(glass);
                Plate(b,t,glass,"Закалённое стекло",new Vector3(-x+.002f,h*.52f,0),new Vector3(.003f,.86f*h,depth*.94f));
                foreach(float zz in new[]{-.93f*z,.93f*z})OriginalStudioCamera.Rod(b,t,frame,"Рамка стекла",new Vector3(-x,.038f,zz),new Vector3(-x,h-.018f,zz),.004f);
            }else{
                Plate(b,t,plate,"Боковая панель",new Vector3(-x+.002f,h*.53f,0),new Vector3(.005f,.88f*h,depth*.965f));
                for(int i=0;i<9;i++)Plate(b,t,dark,"Боковой воздухозаборник",new Vector3(-x-.0015f,.15f+i*.009f,.055f),new Vector3(.0018f,.003f,.12f));
            }
            if(ultra){
                // Distinct workstation trim and dual radiator modules on the visible side of the case.
                var trim=b.Surface("Сатинированный алюминий",new Color(.45f,.53f,.57f),.80f,.55f);
                foreach(float zz in new[]{-.077f,.070f}){
                    Plate(b,t,trim,"Радиатор",new Vector3(-x+.016f,h-.039f,zz),new Vector3(.019f,.047f,.105f));
                    for(int i=0;i<11;i++)Plate(b,t,dark,"Ламель радиатора",new Vector3(-x+.0055f,h-.039f,zz-.041f+i*.0082f),new Vector3(.002f,.034f,.0023f));
                }
                foreach(float xx in new[]{-x+.013f,x-.013f})Plate(b,t,trim,"Рама панели",new Vector3(xx,h*.50f,-z-.0052f),new Vector3(.005f,.72f*h,.003f));
            }
            b.MergeChildren(fixedParts);
            var list=new List<Transform>();int count=flag?3:high?2:1;
            for(int i=0;i<count;i++){
                var rotor=new GameObject("Крыльчатка").transform;rotor.SetParent(root,false);rotor.localPosition=new Vector3(0,h-.045f,z-.071f-i*.107f);
                b.Oval(rotor,"Ступица",dark,Vector3.zero,new Vector3(.012f,.006f,.012f));
                for(int j=0;j<7;j++){var g=b.Oval(rotor,"Лопасть",plate,new Vector3(.020f,0,.003f),new Vector3(.023f,.002f,.010f),9);
                    g.transform.RotateAround(rotor.position,rotor.up,j*(360f/7));}
                b.MergeChildren(rotor);list.Add(rotor);
            }
            rotors=list.ToArray();return root;
        }
    }
}
