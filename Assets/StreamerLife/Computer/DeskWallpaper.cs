using UnityEngine;
using UnityEngine.UI;
namespace StreamerLifeTrue
{
    internal sealed class DeskWallpaper : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();var r=GetPixelAdjustedRect();float w=r.width,h=r.height;var m=new DeskMesh(v,r);
            m.Quad(0,0,w,h,DeskPalette.Hex(0x171719));
            // Authored abstract monochrome station artwork, rather than a copied wallpaper.
            m.Face(new Vector2(w*.54f,0),new Vector2(w*.83f,0),new Vector2(w*.42f,h),new Vector2(w*.18f,h),DeskPalette.Hex(0x222226));
            m.Face(new Vector2(w*.87f,0),new Vector2(w,0),new Vector2(w*.73f,h),new Vector2(w*.57f,h),DeskPalette.Hex(0x26262a));
            for(int i=1;i<4;i++){float y=i*h*.21f; m.Quad(w*.64f,y,w*.24f,1,DeskPalette.Hex(0x38383b));}
        }
    }
}
