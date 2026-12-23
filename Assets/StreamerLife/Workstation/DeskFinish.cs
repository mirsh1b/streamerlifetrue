using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // One instance-local slab slot and one property block. Never clone or mutate a shared HDRP material.
    internal sealed class DeskFinish
    {
#pragma warning disable CS0649
        [Serializable] private sealed class Palette { public Style[] styles; }
        [Serializable] private sealed class Style { public float[] linearMultiplier; public float smoothMin, smoothMax; }
#pragma warning restore CS0649
        private readonly Style[] styles;
        private readonly Renderer renderer;
        private readonly int slot;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int SmoothMin = Shader.PropertyToID("_SmoothnessRemapMin");
        private static readonly int SmoothMax = Shader.PropertyToID("_SmoothnessRemapMax");
        public int Current { get; private set; } = -1;

        public DeskFinish(Transform desk)
        {
            renderer=desk.GetComponent<MeshRenderer>();
            var mats=renderer.sharedMaterials;
            slot=Array.FindIndex(mats,m=>m && m.name=="AshDesktop");
            var data=Resources.Load<TextAsset>("Workstation/DeskFinishes");
            if(slot<0 || !data)throw new InvalidOperationException("Missing physical desktop finish assets.");
            styles=JsonUtility.FromJson<Palette>(data.text).styles;
            if(styles==null || styles.Length!=6)throw new InvalidOperationException("Expected six desktop finishes.");
            Apply(0);
        }

        public void Apply(int index)
        {
            index=(index>=0 && index<styles.Length)?index:0;
            if(index==Current)return;
            var style=styles[index];var tint=style.linearMultiplier;
            renderer.GetPropertyBlock(block,slot);
            // SetVector sends the measured linear-light multiplier unchanged to HDRP in all player builds.
            block.SetVector(ColorId,new Vector4(tint[0],tint[1],tint[2],1));
            block.SetFloat(SmoothMin,style.smoothMin);block.SetFloat(SmoothMax,style.smoothMax);
            renderer.SetPropertyBlock(block,slot);
            Current=index;
        }
    }
}
