using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    internal static class DeskShellSkin
    {
        static Sprite rounded;
        internal static Sprite Rounded
        {
            get{
                if(rounded)return rounded;
                const int size=32;const float radius=9;
                var map=new Texture2D(size,size,TextureFormat.RGBA32,false,true){name="Оригинальная геометрия станции",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
                var pixels=new Color32[size*size];
                for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                    float dx=Mathf.Max(0,Mathf.Abs(x+.5f-size*.5f)-(size*.5f-radius));
                    float dy=Mathf.Max(0,Mathf.Abs(y+.5f-size*.5f)-(size*.5f-radius));
                    byte alpha=(byte)Mathf.RoundToInt(Mathf.Clamp01(radius+.5f-Mathf.Sqrt(dx*dx+dy*dy))*255);
                    pixels[y*size+x]=new Color32(255,255,255,alpha);
                }
                map.SetPixels32(pixels);map.Apply(false,true);
                rounded=Sprite.Create(map,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(radius,radius,radius,radius));
                rounded.name="Мягкий угол станции";rounded.hideFlags=HideFlags.DontSave;
                return rounded;
            }
        }
        internal static Image RoundedPanel(Image image)
        {image.sprite=Rounded;image.type=Image.Type.Sliced;image.fillCenter=true;return image;}
        internal static void WindowMask(RectTransform root)
        {
            var img=root.gameObject.AddComponent<Image>();RoundedPanel(img);img.color=Color.white;img.raycastTarget=false;
            var mask=root.gameObject.AddComponent<Mask>();mask.showMaskGraphic=false;
        }
        internal static Color Accent(string title)
        {
            if(title.StartsWith("СВЯЗЬ"))return DeskPalette.Hex(0xa6b9ee);
            if(title.StartsWith("ВОЛНА"))return DeskPalette.Hex(0xc8b3e8);
            if(title.StartsWith("ЛАВКА"))return DeskPalette.Hex(0xd8c3a0);
            if(title.StartsWith("КОНТУР"))return DeskPalette.Hex(0xa8cc9d);
            if(title.StartsWith("ТРАКТ"))return DeskPalette.Hex(0x9fbdce);
            if(title.StartsWith("КВАРТИРА"))return DeskPalette.Hex(0xc4b0a6);
            return DeskPalette.Hex(0xc7d4da);
        }
        internal static int Icon(string title)
        {
            if(title.StartsWith("СВЯЗЬ"))return 8;
            if(title.StartsWith("ВОЛНА"))return 7;
            if(title.StartsWith("ЛАВКА"))return 1;
            if(title.StartsWith("КОНТУР"))return 9;
            if(title.StartsWith("ТРАКТ"))return 10;
            if(title.StartsWith("КВАРТИРА"))return 3;
            return 11;
        }
    }
}
