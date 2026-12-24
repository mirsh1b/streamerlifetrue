using UnityEngine;

namespace StreamerLifeTrue
{
    // Original interim 3D presenter, not a reproduction of any person. Follows the physical chair and desk.
    // The verified 24/52-joint data-driven path takes precedence whenever a proper model is installed.
    internal sealed class OriginalStudioHost : MonoBehaviour
    {
        Transform head,lids,eyes;float elapsed;
        public Transform Subject {get;private set;}
        internal Transform GazeEye {get;private set;}
        static Transform Point(Transform parent,string label,Vector3 p)
        {
            var t=new GameObject(label).transform;t.SetParent(parent,false);t.localPosition=p;return t;
        }
        static Color C(float r,float g,float b)=>new Color(r,g,b);
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        internal void Assemble()
        {
            var b=gameObject.AddComponent<SmallPropMesh>();
            var skin=b.Surface("Кожа",C(.70f,.51f,.41f),0,.29f);
            var skinShade=b.Surface("Тени лица",C(.49f,.31f,.245f),0,.22f);
            var lip=b.Surface("Губы",C(.52f,.31f,.285f),0,.31f);
            var navy=b.Surface("Графитовая толстовка",C(.135f,.154f,.172f),0,.16f);
            var rib=b.Surface("Трикотаж воротника",C(.17f,.188f,.195f),0,.21f);
            var pants=b.Surface("Серая джинса",C(.195f,.205f,.22f),0,.20f);
            var sole=b.Surface("Подошва",C(.145f,.15f,.15f),0,.17f);
            var hair=b.Surface("Тёмно-каштановые волосы",C(.165f,.115f,.093f),0,.24f);
            var hairLight=b.Surface("Свет на волосах",C(.19f,.139f,.113f),0,.22f);
            var sclera=b.Surface("Белок",C(.82f,.80f,.735f),0,.5f);
            var iris=b.Surface("Радужка",C(.19f,.23f,.206f),0,.55f);
            var pupil=b.Surface("Зрачок",C(.070f,.080f,.083f),0,.58f);
            var upper=Point(transform,"Плечи и торс",Vector3.zero);
            b.Form(upper,"Корпус толстовки",navy,new[]{V(0,.53f,-.748f),V(0,.59f,-.746f),V(0,.76f,-.747f),V(0,.915f,-.738f),V(0,.997f,-.733f),V(0,1.038f,-.727f),V(0,1.055f,-.725f)},
                new[]{.147f,.149f,.155f,.184f,.209f,.150f,.081f},new[]{.11f,.119f,.116f,.114f,.097f,.089f,.061f},36,.82f);
            b.Form(upper,"Ворот",rib,new[]{V(0,1.035f,-.728f),V(0,1.059f,-.726f),V(0,1.065f,-.725f)},new[]{.085f,.070f,.066f},new[]{.067f,.058f,.055f},28);
            b.Form(upper,"Шея",skin,new[]{V(0,1.04f,-.726f),V(0,1.085f,-.722f),V(0,1.129f,-.714f)},new[]{.055f,.047f,.045f},new[]{.051f,.045f,.043f},28);
            foreach(int side in new[]{-1,1})
            {
                // Authored local targets match the chair, keyboard and mouse, not a standing T-pose.
                var shoulder=V(side*.166f,.976f,-.731f);var elbow=V(side*.233f,.765f,-.50f);
                var hand=side<0?V(-.150f,.773f,-.20f):V(.255f,.773f,-.182f);
                Limb(b,upper,navy,shoulder,elbow,.067f,.052f);Limb(b,upper,navy,elbow,hand,.052f,.038f);
                var wrist=Vector3.Lerp(elbow,hand,.92f);Limb(b,upper,rib,wrist,hand,.041f,.036f);
                b.Oval(upper,"Кисть",skin,hand+V(0,0,.029f),V(.041f,.020f,.055f),16);
                for(int i=0;i<4;i++)b.Oval(upper,"Фаланга",skin,hand+V((i-1.5f)*.017f,-.003f,.068f),V(.008f,.009f,.033f-i*.002f),10);
                var thigh=V(side*.103f,.554f,-.736f);var knee=V(side*.112f,.51f,-.332f);var ankle=V(side*.119f,.093f,-.360f);
                Limb(b,upper,pants,thigh,knee,.093f,.069f);Limb(b,upper,pants,knee,ankle,.069f,.045f);
                b.Oval(upper,"Кеды",sole,ankle+V(0,-.030f,.055f),V(.05f,.053f,.125f),18);
            }
            b.MergeChildren(upper);
            head=Point(transform,"Голова",V(0,1.175f,-.714f));
            var face=Point(head,"Лицо и волосы",Vector3.zero);
            // Nine anatomical sections: chin, jaw corners, cheek, temple, brow, crown.
            var cy=new[]{V(0,-.091f,.035f),V(0,-.081f,.022f),V(0,-.060f,.012f),V(0,-.030f,.006f),V(0,.003f,0),V(0,.034f,-.002f),V(0,.071f,-.007f),V(0,.101f,-.008f),V(0,.121f,-.008f)};
            b.Form(face,"Форма лица",skin,cy,new[]{.027f,.046f,.066f,.076f,.084f,.084f,.078f,.063f,.024f},new[]{.041f,.055f,.065f,.074f,.080f,.079f,.078f,.059f,.025f},48,.86f);
            // Subtle nose bridge, alae and lips rather than decals locked to the lens.
            b.Form(face,"Нос",skin,new[]{V(0,-.015f,.082f),V(0,-.006f,.085f),V(0,.006f,.079f),V(0,.034f,.072f)},new[]{.012f,.014f,.010f,.007f},new[]{.008f,.015f,.011f,.007f},22);
            b.Oval(face,"Верхняя губа",lip,V(0,-.039f,.078f),V(.022f,.0039f,.006f),20);
            b.Oval(face,"Нижняя губа",lip,V(0,-.047f,.077f),V(.021f,.0048f,.006f),20);
            b.Form(face,"Короткая стрижка",hair,new[]{V(0,.050f,-.016f),V(0,.067f,-.012f),V(-.003f,.097f,-.010f),V(-.006f,.120f,-.007f),V(-.006f,.129f,-.005f)},
                new[]{.084f,.085f,.074f,.055f,.012f},new[]{.074f,.084f,.076f,.055f,.013f},48,.9f);
            for(int i=-4;i<=4;i++){float x=i*.015f;var a=V(x,.086f+(.008f*Mathf.Cos(i)),.063f-Mathf.Abs(x)*.20f);var z=V(x-.007f,.104f+(.007f*Mathf.Cos(i)),.052f-Mathf.Abs(x)*.17f);OriginalStudioCamera.Rod(b,face,hairLight,"Прядь",a,z,.004f);}
            eyes=Point(head,"Глаза",Vector3.zero);lids=Point(head,"Веки",V(0,.022f,0));
            foreach(int side in new[]{-1,1}){
                b.Oval(face,"Ухо",skin,V(side*.084f,-.002f,-.006f),V(.010f,.025f,.015f),16);
                b.Oval(face,"Ушная раковина",skinShade,V(side*.092f,-.001f,-.004f),V(.002f,.012f,.008f),12);
                var brow=b.Oval(face,"Бровь",hair,V(side*.034f,.037f,.073f),V(.021f,.004f,.006f),16);
                brow.transform.RotateAround(head.TransformPoint(V(side*.034f,.037f,.073f)),head.forward,side*-5f);
                b.Oval(eyes,"Глаз",sclera,V(side*.033f,.021f,.074f),V(.016f,.0074f,.006f),18);
                b.Oval(eyes,"Ирис",iris,V(side*.033f,.021f,.079f),V(.0068f,.0068f,.0022f),16);
                b.Oval(eyes,"Зрачок",pupil,V(side*.033f,.021f,.081f),V(.0031f,.0031f,.0009f),12);
                b.Oval(lids,"Верхнее веко",skin,V(side*.033f,.011f,.078f),V(.0162f,.0051f,.0046f),18);
            }
            b.MergeChildren(face);b.MergeChildren(eyes);b.MergeChildren(lids);
            GazeEye=Point(head,"Анатомическая ось взгляда",V(0,.022f,.074f));
            Subject=Point(transform,"Нейтральная рамка камеры",head.localPosition+V(0,-.078f,.074f));
            foreach(var tr in GetComponentsInChildren<Transform>(true))tr.gameObject.layer=StudioActor.PortraitLayer;
        }
        static void Limb(SmallPropMesh b,Transform parent,Material mat,Vector3 a,Vector3 z,float ra,float rz)
        {
            var delta=z-a;float l=delta.magnitude;
            var part=b.Form(parent,"Деталь одежды",mat,new[]{Vector3.zero,Vector3.up*l*.15f,Vector3.up*l*.8f,Vector3.up*l},
                new[]{ra*.90f,ra,rz*1.1f,rz},new[]{ra*.89f,ra*.97f,rz*1.02f,rz*.98f},18);
            part.transform.localPosition=a;part.transform.localRotation=Quaternion.FromToRotation(Vector3.up,delta/l);
        }
        internal void ApplyPose(float dt,StudioMotionFrame pose,bool reduced)
        {
            elapsed+=Mathf.Clamp(dt,0,.1f);
            head.localRotation=Quaternion.Euler(pose.HeadPitch,pose.GazeYaw,pose.HeadRoll);
            var p=eyes.localPosition;p.x=reduced?0:.0018f*Mathf.Sin(elapsed*.91f);eyes.localPosition=p;
            float blink=reduced?0:Mathf.Clamp01(1-Mathf.Abs(Mathf.Repeat(elapsed+1.3f,4.46f)-.11f)/.095f);
            lids.localPosition=V(0,.022f-blink*.0125f,0);
        }
        public void Animate(float dt,bool live)
        {
            elapsed+=Mathf.Clamp(dt,0,.1f);
            head.localRotation=Quaternion.Euler(2.6f+Mathf.Sin(elapsed*.71f)*.8f,Mathf.Sin(elapsed*.47f)*(live?7f:2.8f),.8f*Mathf.Sin(elapsed*.29f));
            var p=eyes.localPosition;p.x=.0018f*Mathf.Sin(elapsed*.91f);eyes.localPosition=p;
            float blink=Mathf.Clamp01(1-Mathf.Abs(Mathf.Repeat(elapsed+1.3f,4.46f)-.11f)/.095f);
            lids.localPosition=V(0,.022f-blink*.0125f,0);
        }
    }
}
