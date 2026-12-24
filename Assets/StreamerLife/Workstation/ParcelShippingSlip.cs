using System;
using UnityEngine;
namespace StreamerLifeTrue
{
    // Replace the authored microphone-only slip. The postmark and care marks are generated
    // from small original strokes; no OS font, brand, real tracking link or personal address.
    internal sealed class ParcelShippingSlip : MonoBehaviour
    {
        Texture2D paper;Material ink;
        internal void Stamp(MeshRenderer renderer,DeliveryCard card,string sku)
        {
            var materials=renderer.sharedMaterials;
            int slot=Array.FindIndex(materials,m=>m&&m.name=="DeliveryLabel");
            if(slot<0)throw new InvalidOperationException("Нет поверхности почтовой наклейки.");
            // Account for the original card's 7° skew when preserving the lettering proportions.
            float sx=transform.localScale.x,sz=transform.localScale.z;
            float aspect=1.705f*(sx*sx*.985f+sz*sz*.015f)/(sx*sz);
            const int w=256;int h=Mathf.Clamp(Mathf.RoundToInt(w/aspect),48,512);
            Color32 white=new Color32(222,218,201,255),dark=new Color32(49,53,50,255),grey=new Color32(138,139,124,255);
            var pixels=new Color32[w*h];for(int i=0;i<pixels.Length;i++)pixels[i]=white;
            void Rect(int x,int y,int dx,int dy,Color32 color){for(int j=Mathf.Max(0,y);j<Mathf.Min(h,y+dy);j++)
                for(int i=Mathf.Max(0,x);i<Mathf.Min(w,x+dx);i++)pixels[j*w+i]=color;}
            Rect(5,5,w-10,2,dark);Rect(5,h-7,w-10,2,dark);Rect(5,5,2,h-10,dark);Rect(w-7,5,2,h-10,dark);
            int barY=h/5,barH=Mathf.Max(2,h/8);uint code=17;foreach(char c in sku)code=unchecked(code*31+c);
            for(int x=14,i=0;x<135;i++){int d=1+(int)((code>>(i%27))&3);Rect(x,barY,d,barH,dark);x+=d+2;}
            int s=Mathf.Clamp((h*3/7)/5,1,10),startX=14;
            foreach(char c in card.Printed){string rows=Letters(c);for(int y=0;y<5;y++)for(int x=0;x<3;x++)
                if(rows[y*3+x]=='1')Rect(startX+x*s,h*45/100+(4-y)*s,s,s,dark);startX+=4*s;}
            // Pair of care arrows. The receipt itself uses the full Russian name from the actual catalogue.
            int a=Mathf.Clamp(h/20,2,7);foreach(int x in new[]{196,216}){Rect(x,barY,a,a*3,dark);
                for(int row=0;row<a;row++)Rect(x-a+row,barY+a*3+row,3*a-2*row,1,dark);}
            Rect(14,h*38/100,w-28,1,grey);
            paper=new Texture2D(w,h,TextureFormat.RGBA32,true,false){name="Маркировка "+card.Printed,anisoLevel=2,wrapMode=TextureWrapMode.Clamp};
            paper.SetPixels32(pixels);paper.Apply(true,true);
            ink=new Material(materials[slot]){name="Накладная "+card.Printed};ink.SetTexture("_BaseColorMap",paper);
            materials[slot]=ink;renderer.sharedMaterials=materials;
        }
        static string Letters(char c)=>c switch {
            'P'=>"110101110100100",'C'=>"111100100100111",'A'=>"010101111101101",'M'=>"101111111101101",
            'T'=>"111010010010010",'R'=>"110101110101101",'L'=>"100100100100111",'O'=>"111101101101111",
            'N'=>"101111111111101",'I'=>"111010010010111",_=>"000000000000000"};
        void OnDestroy(){if(ink)Destroy(ink);if(paper)Destroy(paper);}
    }
}
