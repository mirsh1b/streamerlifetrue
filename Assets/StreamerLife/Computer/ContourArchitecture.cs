using System;
using System.Collections.Generic;

namespace StreamerLifeTrue
{
    // One deterministic, low-cost colored mesh for the architecture of each signal court.
    // No collision lives here: all solid playing volumes are constructed from ContourMap.Blocks.
    internal sealed partial class ContourArchitecture
    {
        internal enum Finish { Ink, Concrete, Plaster, Metal }
        private Finish finish;
        internal int FloorTint => tile;
        internal int WallTint => stone;
        internal readonly struct Quad
        {
            internal readonly ContourPoint A,B,C,D;
            internal readonly int Color;
            internal readonly Finish Surface;
            internal Quad(ContourPoint a,ContourPoint b,ContourPoint c,ContourPoint d,int color,Finish surface)
            { A=a;B=b;C=c;D=d;Color=color;Surface=surface; }
        }
        internal readonly List<Quad> Faces=new List<Quad>(1400);
        internal readonly int Sky;
        private readonly int tile,stone,trim,ink,light,band,landmark;
        private readonly double x,z;
        internal ContourArchitecture(ContourMap map)
        {
            int t=map.Tier;x=map.HalfX;z=map.HalfZ;
            // Cool, low contrast midground. Warm opponents and their feedback remain distinct.
            int[] skies={0xa2c8ce,0x93bdcf,0xb6c1d9,0xc3b9a2,0x7584b0,0x59668a};
            int[] tiles={0x597c83,0x427386,0x627588,0x838071,0x505c78,0x414d69};
            int[] stones={0xbfc4b4,0x9ab5bd,0xabb7cb,0xc5bca4,0x9aa5c0,0x8495b1};
            int[] bands={0xd8af74,0x82c9bd,0xb5b0d7,0xd1ae92,0xb5a6d4,0x8dbdcd};
            Sky=skies[t];tile=tiles[t];stone=stones[t];band=bands[t];
            ink=Shade(tile,.49);trim=Shade(tile,.72);light=Shade(stone,1.10);landmark=Shade(stone,.71);
            Shell();Ground();Boundaries(t);Covers(map);Roofline(t);Board(t);Relay(t);Variant(t);ServiceYard(t);
        }
        private void Shell()
        {
            finish=Finish.Concrete;
            Box(0,-.17,0,2*x,.34,2*z,tile);
            finish=Finish.Ink;
            // Bolt-down replacement panels around the outer lane; flat decal thickness only.
            for(int i=-1;i<=1;i+=2){
                Box(i*(x-.77),.006,0,1.48,.013,2*z,Shade(tile,.91));
                Box(0,.007,i*(z-.77),2*x,.014,1.48,Shade(tile,.91));
                Box(i*(x-1.54),.017,0,.043,.012,2*z,Shade(landmark,1.1));
                Box(0,.018,i*(z-1.54),2*x,.012,.043,Shade(landmark,1.1));
            }
        }
        private void Ground()
        {
            for(double i=-x+2.2;i<x;i+=2.2)Box(i,.009,0,.014,.006,2*z,Shade(tile,.86));
            for(double i=-z+2.2;i<z;i+=2.2)Box(0,.009,i,2*x,.006,.014,Shade(tile,.86));
            // Court mark arcs intentionally broken into quarters; they are not targeting guides.
            for(int k=0;k<4;k++)Ring(0,0,2.1,2.16,k*Math.PI/2+.11,(k+1)*Math.PI/2-.11,.023,12,Shade(stone,.86));
            for(int side=-1;side<=1;side+=2)
                for(int i=0;i<5;i++)Box(side*(x-1),.023,-z+2+i*.19,.40,.009,.06,Shade(stone,.89));
        }
        private void Boundaries(int t)
        {
            for(int side=0;side<4;side++){
                bool alongX=side>=2;double span=alongX?x:z;int sign=side%2==0?1:-1;
                // All posts and displays are flush to, or outside of, the simulation boundary.
                finish=Finish.Plaster;
                WallBox(alongX,sign,0,1.325,.12,span*2+.32,2.65,.24,stone);
                finish=Finish.Ink;
                WallBox(alongX,sign,0,.18,.005,span*2,.36,.065,trim);
                WallBox(alongX,sign,0,2.59,.065,span*2+.4,.14,.29,light);
                int n=(int)Math.Ceiling(span/1.65f);double step=span*2/n;
                for(int i=0;i<n;i++){
                    double a=-span+(i+.5)*step;
                    finish=Finish.Plaster;
                    WallBox(alongX,sign,a,1.02,-.018,step-.12,1.07,.05,(i+side)%3==0?Shade(stone,.90):Shade(stone,.94));
                    finish=Finish.Ink;
                    WallBox(alongX,sign,a,1.83,-.021,step-.10,.062,.06,band);
                    WallBox(alongX,sign,a+step*.5,1.4,.02,.095,2.42,.19,landmark);
                    if((i+side)%2==0)WallBox(alongX,sign,a,.66,-.054,step*.49,.04,.034,landmark);
                }
            }
        }
        private void WallBox(bool alongX,int sign,double a,double y,double outBy,double length,double height,double depth,int color)
        {
            if(alongX)Box(a,y,sign*(z+outBy),length,height,depth,color);
            else Box(sign*(x+outBy),y,a,depth,height,length,color);
        }
        private void Covers(ContourMap map)
        {
            foreach(var b in map.Blocks){
                finish=Finish.Metal;
                Bevel(b.X,b.H/2,b.Z,b.W,b.H,b.D,.15,trim);
                finish=Finish.Ink;
                Bevel(b.X,b.H-.077,b.Z,b.W+.032,.11,b.D+.032,.13,band);
                Bevel(b.X,b.H-.014,b.Z,b.W-.04,.044,b.D-.04,.10,light);
                // Face-mounted equipment plates: no silhouette or hitbox change.
                for(int sign=-1;sign<=1;sign+=2){
                    double depth=b.Z+sign*(b.D/2+.009);
                    Box(b.X,b.H*.53,depth,b.W*.77,b.H*.39,.018,Shade(tile,.88));
                    for(int dir=-1;dir<=1;dir+=2){
                        double endX=b.X+dir*b.W*.43;
                        Beam(P(endX-dir*.03,b.H*.18,depth+sign*.012),P(endX-dir*b.W*.15,b.H*.78,depth+sign*.012),.062,.042,landmark);
                        Box(endX,b.H*.20,depth+sign*.009,.078,.12,.021,band);
                    }
                    for(int i=0;i<3;i++)Box(b.X+b.W*.25,b.H*(.45+i*.08),depth+sign*.012,b.W*.14,.021,.014,ink);
                }
            }
        }
        private void Roofline(int t)
        {
            for(int i=0;i<8;i++){
                double th=(i*45+17)*Math.PI/180,u=Math.Sin(th),v=Math.Cos(th),scale=Math.Max(Math.Abs(u),Math.Abs(v));
                Box(u/scale*(x+2.6),1.09,v/scale*(z+2.6),1.77,2.18,1.77,landmark);
            }
            for(int i=0;i<8;i++){
                double a=(i+.35)*Math.PI/4,bx=Math.Sin(a)*(x+10),bz=Math.Cos(a)*(z+10);
                double height=3.0+((i*5+t*3)%7)*.43;
                int color=Shade(landmark,1.0+.04*(i%2));
                finish=Finish.Plaster;
                Box(bx,height/2,bz,4.2,height,3.8,color);
                finish=Finish.Ink;
                Box(bx,height-.05,bz,4.5,.20,4.1,light);
                Box(bx,height+.20,bz,2.7,.41,2.4,color);
                for(int j=0;j<3;j++)
                    Box(bx-1.13+j*1.13,height-.79,bz-1.915,.81,.45,.031,Shade(tile,.65));
            }
        }
        private void Board(int t)
        {
            // A single recognizable sign above the rear parapet breaks the flat horizon.
            double bz=z+2.15;
            for(int s=-1;s<=1;s+=2){
                Box(s*2.56,2.13,bz,.18,4.26,.24,trim);
                Box(s*2.52,4.2,bz,.34,.22,.33,band);
            }
            Box(0,3.79,bz,5.45,.93,.29,ink);
            Box(0,4.29,bz,5.58,.13,.43,light);
            for(int i=0;i<8;i++){
                double h=.20+((i*7+t*3)%8)*.055;
                Box(-2.11+i*.32,3.76,bz-.158,.105,h,.025,i<5?band:landmark);
            }
            // Sector id 01–06 in chunky seven-segment lettering, readable on the monitor.
            Digit(.95,3.77,bz-.16,0,light);Digit(1.63,3.77,bz-.16,t+1,light);
        }
        private void Digit(double dx,double dy,double dz,int value,int color)
        {
            int[] masks={0x3f,0x06,0x5b,0x4f,0x66,0x6d,0x7d};int mask=masks[value];
            double[] xx={0,.18,.18,0,-.18,-.18,0},yy={.28,.14,-.14,-.28,-.14,.14,0};
            for(int k=0;k<7;k++)if((mask&(1<<k))!=0){bool hf=k==0||k==3||k==6;Box(dx+xx[k],dy+yy[k],dz,hf?.32:.043,hf?.044:.235,.024,color);}
        }
        private void Ring(double cx,double cz,double inner,double outer,double begin,double end,double height,int segments,int col)
        {
            for(int i=0;i<segments;i++){
                double a=begin+(end-begin)*i/segments,b=begin+(end-begin)*(i+1)/segments;
                Face(P(cx+inner*Math.Sin(a),height,cz+inner*Math.Cos(a)),P(cx+outer*Math.Sin(a),height,cz+outer*Math.Cos(a)),
                     P(cx+outer*Math.Sin(b),height,cz+outer*Math.Cos(b)),P(cx+inner*Math.Sin(b),height,cz+inner*Math.Cos(b)),col);
            }
        }
        internal static int Shade(int color,double k)
        {
            int r=(int)Math.Min(255,((color>>16)&255)*k),g=(int)Math.Min(255,((color>>8)&255)*k),b=(int)Math.Min(255,(color&255)*k);
            return r<<16|g<<8|b;
        }
        private static ContourPoint P(double x,double y,double z)=>new ContourPoint(x,y,z);
        private void Face(ContourPoint a,ContourPoint b,ContourPoint c,ContourPoint d,int col)=>Faces.Add(new Quad(a,b,c,d,col,finish));
        private void Box(double cx,double cy,double cz,double w,double h,double d,int col)
        {
            double l=cx-w*.5,r=cx+w*.5,b=cy-h*.5,t=cy+h*.5,n=cz-d*.5,f=cz+d*.5;
            Face(P(l,t,n),P(l,t,f),P(r,t,f),P(r,t,n),Shade(col,1.06));
            Face(P(l,b,n),P(r,b,n),P(r,b,f),P(l,b,f),Shade(col,.67));
            Face(P(l,t,n),P(r,t,n),P(r,b,n),P(l,b,n),Shade(col,.97));
            Face(P(r,t,f),P(l,t,f),P(l,b,f),P(r,b,f),Shade(col,.83));
            Face(P(l,t,f),P(l,t,n),P(l,b,n),P(l,b,f),Shade(col,.76));
            Face(P(r,t,n),P(r,t,f),P(r,b,f),P(r,b,n),Shade(col,.89));
        }
    }
}
