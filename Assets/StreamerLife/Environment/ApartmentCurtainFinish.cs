using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Tint only the actual Blackout batch. Kitchen/Linen is a dish towel using the same *shared material*.
    internal sealed class ApartmentCurtainFinish
    {
        [Serializable] private sealed class Dye { public string id=""; public string tint=""; }
        [Serializable] private sealed class Catalog { public string map=""; public Dye[] choices=Array.Empty<Dye>(); }
        private readonly Renderer curtain;
        private readonly MaterialPropertyBlock authored=new MaterialPropertyBlock(), change=new MaterialPropertyBlock();
        private readonly Color[] tints=new Color[6];
        private readonly string resource;
        private Texture2D weave;
        private static readonly int ColorId=Shader.PropertyToID("_BaseColor"), MapId=Shader.PropertyToID("_BaseColorMap");
        internal int Index { get; private set; }

        internal ApartmentCurtainFinish(Transform root)
        {
            curtain=root.Find("Blackout/Linen")?.GetComponent<Renderer>();
            var asset=Resources.Load<TextAsset>("ApartmentArt/CurtainPalette");
            if (!curtain || !asset) throw new InvalidOperationException("Не найдена ткань штор или её палитра.");
            var cat=JsonUtility.FromJson<Catalog>(asset.text);
            if (cat?.choices?.Length!=6 || cat.choices[0].id!="original" || string.IsNullOrEmpty(cat.map))
                throw new InvalidOperationException("Некорректная палитра штор.");
            for (int i=1;i<6;i++) if (!ColorUtility.TryParseHtmlString(cat.choices[i].tint,out tints[i]))
                throw new InvalidOperationException("Неизвестный краситель штор: "+i);
            resource="ApartmentArt/"+cat.map;
            curtain.GetPropertyBlock(authored);
        }

        internal bool Apply(int value)
        {
            int next=Mathf.Clamp(value,0,5);
            if (next==Index) return false;
            if (next==0) curtain.SetPropertyBlock(authored.isEmpty?null:authored);
            else
            {
                if (!weave) weave=Resources.Load<Texture2D>(resource);
                if (!weave) throw new InvalidOperationException("Не найдена текстура волокон штор.");
                curtain.GetPropertyBlock(change);
                change.SetTexture(MapId,weave);change.SetColor(ColorId,tints[next]);curtain.SetPropertyBlock(change);
            }
            Index=next;return true;
        }
    }
}
