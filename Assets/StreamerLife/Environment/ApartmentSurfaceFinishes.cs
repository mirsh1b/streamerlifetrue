using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Floor and ceiling are different render batches. A saved stain must never recolour cabinets or desk veneer.
    internal sealed class ApartmentSurfaceFinishes
    {
        [Serializable] private sealed class Entry { public string id=""; public string map=""; public string albedo=""; }
        [Serializable] private sealed class Choices { public Entry[] floor=Array.Empty<Entry>(); public Entry[] ceiling=Array.Empty<Entry>(); }
        private const string ResourceRoot="ApartmentArt/";
        private static readonly int Map=Shader.PropertyToID("_BaseColorMap");
        private static readonly int ColorId=Shader.PropertyToID("_BaseColor");
        private readonly Renderer floor, ceiling;
        private readonly MaterialPropertyBlock authoredFloor=new MaterialPropertyBlock(), authoredCeiling=new MaterialPropertyBlock();
        private readonly MaterialPropertyBlock change=new MaterialPropertyBlock();
        private readonly Texture2D[] floorMaps=new Texture2D[6];
        private readonly Color[] paints=new Color[6];
        private readonly Color[] stains=new Color[6];
        private readonly Choices choices;
        internal int FloorIndex { get; private set; }
        internal int CeilingIndex { get; private set; }
        internal float FloorDiffuseReturn=>FloorIndex==0?1f:Mathf.Clamp(stains[FloorIndex].linear.grayscale/Mathf.Max(.025f,stains[0].linear.grayscale),.08f,1.65f);
        internal float CeilingDiffuseReturn => CeilingIndex==0 ? 1f : Mathf.Clamp(paints[CeilingIndex].linear.grayscale/.824f,.08f,1.18f);
        readonly string floorRoot;
        internal ApartmentSurfaceFinishes(Transform root,bool starterDorm=false)
        {
            var asset=Resources.Load<TextAsset>(ResourceRoot+"SurfaceFinishPalette");
            if (!asset) throw new InvalidOperationException("Не найдена палитра пола и потолка.");
            choices=JsonUtility.FromJson<Choices>(asset.text);
            if (choices?.floor?.Length!=6 || choices.ceiling?.Length!=6 ||
                choices.floor[0].id!="natural" || choices.ceiling[0].id!="original")
                throw new InvalidOperationException("Некорректная палитра отделки комнаты.");
            for(int i=0;i<6;i++)
                if(!ColorUtility.TryParseHtmlString(choices.floor[i].albedo,out stains[i]))
                    throw new InvalidOperationException("Некорректный оттенок пола: "+i);
            for (int i=1;i<6;i++)
                if (string.IsNullOrEmpty(choices.floor[i].map) || !ColorUtility.TryParseHtmlString(choices.ceiling[i].albedo,out paints[i]))
                    throw new InvalidOperationException("Некорректный вариант отделки: "+i);

            floorRoot=starterDorm?"StarterDorm/":ResourceRoot;
            floor=Surface(root,"OakFloor",Map); ceiling=Surface(root,"Ceiling",ColorId);
            floor.GetPropertyBlock(authoredFloor); ceiling.GetPropertyBlock(authoredCeiling);
        }
        private static Renderer Surface(Transform root,string name,int property)
        {
            var r=root.Find("Shell/"+name)?.GetComponent<Renderer>();
            if (!r || !r.sharedMaterial || !r.sharedMaterial.HasProperty(property))
                throw new InvalidOperationException("Не найден материал: "+name);
            return r;
        }
        internal bool ApplyFloor(int index)
        {
            index=Mathf.Clamp(index,0,5);if (index==FloorIndex) return false;
            if (index==0) floor.SetPropertyBlock(authoredFloor.isEmpty?null:authoredFloor);
            else
            {
                // A whitewash cannot be represented by multiplying a brown photo by a colour.
                // These physically remapped, aligned photos preserve the grain, and reuse the exact same normal and mask.
                var texture=floorMaps[index];
                if (!texture) texture=floorMaps[index]=Resources.Load<Texture2D>(floorRoot+choices.floor[index].map);
                if (!texture) throw new InvalidOperationException("Не найдена текстура пола: "+choices.floor[index].map);
                floor.GetPropertyBlock(change);change.SetTexture(Map,texture);floor.SetPropertyBlock(change);
            }
            FloorIndex=index;return true;
        }
        internal bool ApplyCeiling(int index)
        {
            index=Mathf.Clamp(index,0,5);if (index==CeilingIndex) return false;
            if (index==0) ceiling.SetPropertyBlock(authoredCeiling.isEmpty?null:authoredCeiling);
            else
            {
                ceiling.GetPropertyBlock(change);change.SetColor(ColorId,paints[index]);ceiling.SetPropertyBlock(change);
            }
            CeilingIndex=index;return true;
        }
    }
}
