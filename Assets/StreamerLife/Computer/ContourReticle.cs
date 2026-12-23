using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    internal sealed class ContourReticle : MaskableGraphic
    {
        private ContourStage stage;
        private ContourRound round;
        private bool focused,reduced,tagged;
        private float hitUntil,lastRedraw;
        internal void Sync(ContourStage view,ContourRound r,bool focus,bool less)
        {
            stage=view;round=r;focused=focus;reduced=less;
            if(Time.unscaledTime>=lastRedraw){SetVerticesDirty();lastRedraw=Time.unscaledTime+.033f;}
        }
        internal void Hit(bool knockout){tagged=knockout;hitUntil=Time.unscaledTime+.20f;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();if(stage==null||round==null)return;
            var rect=GetPixelAdjustedRect();float w=rect.width,h=rect.height,x=w*.5f,y=h*.5f;
            var g=new DeskMesh(v,rect);bool hit=Time.unscaledTime<hitUntil;
            Color line=hit?(tagged?DeskPalette.Peach:DeskPalette.Mint):DeskPalette.White;
            float a=focused?5:3,b=focused?7:4;
            if(!reduced){a+=(float)round.PulseFlash*3;}
            g.Quad(x-a-b-1,y-2,b+2,4,DeskPalette.Ink);g.Quad(x+a-1,y-2,b+2,4,DeskPalette.Ink);
            g.Quad(x-2,y-a-b-1,4,b+2,DeskPalette.Ink);g.Quad(x-2,y+a-1,4,b+2,DeskPalette.Ink);
            g.Quad(x-a-b,y-1,b,2,line);g.Quad(x+a,y-1,b,2,line);
            g.Quad(x-1,y-a-b,2,b,line);g.Quad(x-1,y+a,2,b,line);
            if(hit)g.Quad(x-1.6f,y-1.6f,3.2f,3.2f,line);
            if(round.HurtFlash>.05&&focused)g.Quad(0,0,w,3,DeskPalette.Salmon);
            int scanner=round.Level(ArenaUpgrade.Scanner);
            foreach(var bot in round.Bots){
                if(!bot.Active)continue;
                double d=(bot.Center-round.Eye).Length;
                bool visible=round.Map.Visible(round.Eye,bot.Center);
                if(scanner==0&&!visible||scanner>0&&(d>6+scanner*5||scanner<3&&!visible))continue;
                var p=stage.Camera.WorldToViewportPoint(stage.World(bot.Center));
                if(p.z<=0||p.x<.05f||p.x>.95f||p.y<.08f||p.y>.92f)continue;
                float px=p.x*w,py=(1-p.y)*h,rad=Mathf.Clamp((float)(h/(d*2.7)),6,40);
                if(scanner==0){
                    // Two readable integrity cells only on a visible rival; no through-wall hints.
                    float yMark=py-rad-3,sw=focused?6:4;
                    g.Quad(px-sw-2,yMark-1,sw*2+4,4,DeskPalette.Ink);
                    for(int i=0;i<Math.Min(2,Math.Max(0,bot.Integrity));i++)g.Quad(px-sw+i*(sw+1),yMark,sw,2,DeskPalette.Peach);
                    continue;
                }
                Color col=bot.TagCharge>.5?DeskPalette.Peach:DeskPalette.Mint;
                g.Quad(px-rad,py-rad,7,2,col);g.Quad(px-rad,py-rad,2,7,col);
                g.Quad(px+rad-7,py-rad,7,2,col);g.Quad(px+rad-2,py-rad,2,7,col);
                g.Quad(px-rad,py+rad-2,7,2,col);g.Quad(px+rad-7,py+rad-2,7,2,col);
            }
        }
    }

    // Legible across a room, with no second camera or constantly animated material while walking.
    internal sealed class ContourPoster : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();var rect=GetPixelAdjustedRect();float w=rect.width,h=rect.height;var g=new DeskMesh(v,rect);
            g.Quad(0,0,w,h,DeskPalette.Hex(0x293747));
            for(int i=0;i<13;i++) {float x=i*w/12;g.Face(new Vector2(w*.5f,h*.34f),new Vector2(x, h),new Vector2(x+2,h),new Vector2(w*.5f+1,h*.34f),DeskPalette.Hex(0x475971));}
            for(int i=1;i<6;i++)g.Quad(0,h*(.35f+i*i*.023f),w,2,DeskPalette.Hex(0x475971));
            for(int i=0;i<5;i++){
                float x=(i+.65f)*w/6,sz=(i%2==0?.23f:.38f)*h;
                g.Quad(x,h*.65f-sz,sz*1.6f,sz,DeskPalette.Hex(0x657785));
                g.Quad(x,h*.65f-sz,sz*1.6f,3,DeskPalette.Peach);
            }
            g.Circle(w*.52f,h*.33f,h*.09f,DeskPalette.Iris);
            g.Quad(w*.5f,h*.32f,w*.04f,2,DeskPalette.Ink);
        }
    }
}
