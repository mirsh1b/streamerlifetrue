using UnityEngine;
namespace StreamerLifeTrue
{
    // Real original interim device geometry. It is deliberately not advertised as the optional imported model.
    internal static class OriginalStudioCamera
    {
        internal static Transform Create(Transform parent,string sku,out Vector3 opticalCenter)
        {
            bool cinema=sku=="camera_cinema",high=sku=="camera_4k";
            var go=new GameObject(cinema?"Авторская камера на стойке":high?"Авторская широкоугольная веб-камера":"Авторская USB-веб-камера");
            var t=go.transform;t.SetParent(parent,false);
            var b=go.AddComponent<SmallPropMesh>();
            var shell=b.Surface("Матовый графит",new Color(.18f,.19f,.195f),.20f,.28f);
            var metal=b.Surface("Анодированный металл",new Color(.28f,.295f,.31f),.77f,.52f);
            var rubber=b.Surface("Литой чёрный эластомер",new Color(.105f,.111f,.12f),0,.18f);
            var glass=b.Surface("Оптическое стекло",new Color(.055f,.13f,.17f),.35f,.94f);
            var led=b.Surface("Индикация питания",new Color(.56f,.73f,.70f),.1f,.60f);
            float y=cinema?.484f:.035f;float w=cinema?.062f:high?.054f:.045f,h=cinema?.034f:.018f,d=cinema?.020f:.014f;
            if(cinema)
            {
                b.Form(t,"Опора",rubber,new[]{Vector3.zero,Vector3.up*.006f,Vector3.up*.009f},new[]{.033f,.033f,.029f},new[]{.029f,.029f,.024f},24,.50f);
                Rod(b,t,metal,"Стойка",new Vector3(0,.009f,0),new Vector3(0,y-h,0),.0064f);
                Rod(b,t,rubber,"Фиксатор",new Vector3(0,.25f,0),new Vector3(0,.267f,0),.009f);
            }
            else
            {
                b.Form(t,"Опора клипсы",rubber,new[]{new Vector3(0,-.009f,.009f),new Vector3(0,.002f,.009f)},new[]{.020f,.020f},new[]{.021f,.021f},20,.4f);
                Rod(b,t,metal,"Шарнир",new Vector3(0,.001f,.006f),new Vector3(0,y-h,.001f),.006f);
                Rod(b,t,rubber,"Задняя лапка клипсы",new Vector3(0,.002f,.022f),new Vector3(0,-.030f,.038f),.006f);
            }
            b.Form(t,"Корпус",shell,new[]{new Vector3(0,y-h,0),new Vector3(0,y-h+.004f,0),new Vector3(0,y+h-.003f,0),new Vector3(0,y+h,0)},
                 new[]{w-.004f,w,w,w-.004f},new[]{d-.003f,d,d,d-.002f},32,.48f);
            float lx=cinema?.007f:0, radius=cinema?.023f:high?.0145f:.0115f, depth=cinema?.032f:.005f;
            var rear=new Vector3(lx,y,-d+.002f);var rim=rear+Vector3.back*depth;
            Rod(b,t,metal,"Оправа объектива",rear,rim,radius);
            Rod(b,t,rubber,"Кольцо бленды",rim,rim+Vector3.back*.0019f,radius*.89f);
            opticalCenter=rim+Vector3.back*.0022f;
            Rod(b,t,glass,"Передняя линза",opticalCenter+Vector3.forward*.001f,opticalCenter,radius*.70f);
            b.Oval(t,"Диод питания",led,new Vector3(-w*.67f,y+.004f,-d),new Vector3(.0017f,.0017f,.0008f),10);
            if(high||cinema){for(int i=0;i<4;i++)Rod(b,t,rubber,"Щель охлаждения",new Vector3(w*.45f,y-.007f+i*.003f,-d-.0003f),new Vector3(w*.80f,y-.007f+i*.003f,-d-.0003f),.00065f);}
            Vector3 start=cinema?new Vector3(w,y,0):new Vector3(w*.55f,y,d);
            Vector3 via=cinema?new Vector3(w+.012f,y-.035f,.012f):new Vector3(w+.006f,.008f,d+.016f);
            Rod(b,t,rubber,"Кабель",start,via,.0017f);
            Rod(b,t,rubber,"Кабель к креплению",via,cinema?new Vector3(.008f,.013f,.012f):new Vector3(.028f,-.069f,.045f),.0017f);
            b.MergeChildren(t);return t;
        }
        internal static void Rod(SmallPropMesh b,Transform parent,Material m,string name,Vector3 a,Vector3 z,float r)
        {
            var d=z-a;if(d.sqrMagnitude<1e-10f)return;
            var g=b.Form(parent,name,m,new[]{Vector3.zero,Vector3.up*d.magnitude},new[]{r,r},new[]{r,r},16);
            g.transform.localPosition=a;g.transform.localRotation=Quaternion.FromToRotation(Vector3.up,d.normalized);
        }
    }
}
