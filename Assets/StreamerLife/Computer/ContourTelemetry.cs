using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // One small pooled UGUI mesh. All cells, fill and reload progress come from the running round;
    // it does not simulate recharge, use a second timer, or affect aim.
    internal sealed class ContourTelemetry : MaskableGraphic
    {
        private int total=-1,remaining=-1,shield=-1,charge=-1;
        internal void Sync(ContourRound state)
        {
            if(state==null)return;
            int progress=state.Reload>0?Mathf.RoundToInt((float)state.RechargeProgress*100):-1;
            if(total==state.CellCapacity&&remaining==state.Cells&&shield==state.Shield&&charge==progress)return;
            total=state.CellCapacity;remaining=state.Cells;shield=state.Shield;charge=progress;SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(total<1)return;var rect=GetPixelAdjustedRect();float w=rect.width,h=rect.height;
            if(w<=0||h<=0)return;var m=new DeskMesh(vh,rect);
            float bed=w*.61f,gap=2,unit=(bed-(total-1)*gap)/total;
            for(int i=0;i<total;i++)m.Quad(i*(unit+gap),0,unit,h*.6f,i<remaining?DeskPalette.White:DeskPalette.Rim);
            float x=bed+13,sw=w-x;
            m.Quad(x,0,sw,h*.6f,DeskPalette.Rim);
            if(shield>0)m.Quad(x,0,sw*Mathf.Clamp01(shield/100f),h*.6f,shield<=30?DeskPalette.Peach:DeskPalette.Mint);
            if(charge>=0){m.Quad(0,h*.78f,bed,h*.20f,DeskPalette.Rim);m.Quad(0,h*.78f,bed*charge/100f,h*.20f,DeskPalette.Peach);}
        }
    }
}
