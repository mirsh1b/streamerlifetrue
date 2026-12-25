using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // One resolution-independent, deliberately small 24-unit system icon set. No glyph fallback or remote sprites.
    internal sealed class DeskSymbol : MaskableGraphic
    {
        internal int Kind;
        internal Color? Tint;
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();var rect=GetPixelAdjustedRect();float sx=rect.width/24f,sy=rect.height/24f;var mesh=new DeskMesh(v,rect);
            Color ink=Tint??DeskPalette.White;Color muted=DeskPalette.Soft;
            void Edge(float x1,float y1,float x2,float y2,float weight=1.6f){
                var a=new Vector2(x1*sx,y1*sy);var b=new Vector2(x2*sx,y2*sy);var n=new Vector2(-(b-a).y,(b-a).x).normalized*(weight*Mathf.Min(sx,sy)*.5f);
                mesh.Face(a-n,b-n,b+n,a+n,ink);
            }
            void Outline(float x,float y,float w,float h){Edge(x,y,x+w,y);Edge(x+w,y,x+w,y+h);Edge(x+w,y+h,x,y+h);Edge(x,y+h,x,y);}
            switch(Kind){
                case 0: Outline(3,5,18,13);Edge(8,21,16,21);Edge(12,18,12,21);Edge(7,12,10,12);Edge(10,12,12,9);Edge(12,9,14,14);Edge(14,14,17,11);break;
                case 1: Outline(4,8,16,12);Edge(8,8,8,5);Edge(8,5,16,5);Edge(16,5,16,8);Edge(4,12,20,12);break;
                case 2: Outline(5,3,14,18);Edge(8,8,16,8);Edge(8,12,16,12);Edge(8,16,13,16);break;
                case 3: Edge(3,9,12,4);Edge(12,4,21,9);Edge(21,9,12,14);Edge(12,14,3,9);Edge(3,13,12,18);Edge(12,18,21,13);Edge(3,17,12,22);Edge(12,22,21,17);break;
                case 4: Outline(2.6f,4.4f,18.8f,15.2f);Edge(3,9,21,9);Edge(6,7,7,7);Edge(9,7,10,7);Edge(10,15,12,13);Edge(12,13,15,13);break;
                case 5: foreach(var tick in new[]{3,7,11,15,19}){float length=14-Mathf.Abs(11-tick);mesh.Quad(tick*sx,(12-length/2)*sy,2.4f*sx,length*sy,ink);}break;
                case 7:
                    mesh.Circle(12*sx,12*sy,2.1f*Mathf.Min(sx,sy),ink);
                    Edge(8,8,6,12);Edge(6,12,8,16);Edge(16,8,18,12);Edge(18,12,16,16);
                    Edge(5,5,2.5f,12);Edge(2.5f,12,5,19);Edge(19,5,21.5f,12);Edge(21.5f,12,19,19);break;
                case 8: Outline(2,4,16,12);Edge(7,16,5,20);Edge(5,20,12,16);Edge(18,8,22,8);Edge(22,8,22,20);Edge(22,20,13,20);Edge(6,10,13,10);break;
                case 9: Edge(12,2,22,12);Edge(22,12,12,22);Edge(12,22,2,12);Edge(2,12,12,2);Edge(8,12,16,12);Edge(12,8,12,16);break;
                case 10: for(int k=0;k<20;k++){float a=k*Mathf.PI/10,b=(k+1)*Mathf.PI/10;Edge(12+9*Mathf.Cos(a),12+9*Mathf.Sin(a),12+9*Mathf.Cos(b),12+9*Mathf.Sin(b),1.3f);}Edge(3,12,21,12);Edge(12,3,9,8);Edge(9,8,9,16);Edge(9,16,12,21);Edge(12,3,15,8);Edge(15,8,15,16);Edge(15,16,12,21);break;
                case 11: Outline(3,6,13,12);Edge(16,10,21,6);Edge(21,6,21,18);Edge(21,18,16,14);break;
                case 12: for(int k=0;k<6;k++){float a=k*Mathf.PI/3;Edge(12+4*Mathf.Cos(a),12+4*Mathf.Sin(a),12+10*Mathf.Cos(a),12+10*Mathf.Sin(a),2.1f);}mesh.Circle(12*sx,12*sy,3*Mathf.Min(sx,sy),ink);break;
                case 13: Edge(5,16,19,16);Edge(6,16,8,7);Edge(8,7,12,4);Edge(12,4,16,7);Edge(16,7,18,16);Edge(10,20,14,20);break;
                case 14: Edge(5,15,19,15,2);break;
                case 15: Outline(5,5,14,14);break;
                case 16: Edge(6,6,18,18,1.8f);Edge(18,6,6,18,1.8f);break;
                default: Edge(3,9,3,4);Edge(3,4,9,4);Edge(15,4,21,4);Edge(21,4,21,10);Edge(21,15,21,20);Edge(21,20,15,20);Edge(9,20,3,20);Edge(3,20,3,15);mesh.Quad(8*sx,10*sy,8*sx,4*sy,muted);break;
            }
        }
    }
}
