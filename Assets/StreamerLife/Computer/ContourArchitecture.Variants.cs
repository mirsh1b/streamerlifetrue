using System;

namespace StreamerLifeTrue
{
    internal sealed partial class ContourArchitecture
    {
        private void Variant(int level)
        {
            switch(level){
                case 1: Canal();break;
                case 2: Terminal();break;
                case 3: Crossing();break;
                case 4: Snowline();break;
                case 5: NightNetwork();break;
            }
        }
        private void Canal()
        {
            // Water sits beyond the solid playing wall: it is not a fake traversable lane.
            for(int sign=-1;sign<=1;sign+=2){
                double xx=sign*(x+3.4);
                Box(xx,1.66,0,3.8,.09,2*z+5,0x538d9c);
                for(int i=0;i<5;i++){
                    double az=-z+i*z*.5;
                    Box(xx+sign*2,2.1,az,.15,.79,.19,trim);
                    Box(xx+sign*2,2.58,az,.16,.12,z*.51,band);
                    Box(xx,1.718,az+.16,2.8,.012,.043,0x8db7bb);
                }
                Bevel(xx,2.11,-z*.32,4.2,.26,1.14,.11,stone);
            }
        }
        private void Terminal()
        {
            // A scalloped station canopy high above the playable headroom; broken sky apertures
            // keep the terminal bright and expose the shape of the shadowed gantries.
            for(int i=0;i<4;i++){
                double az=-z*.84+i*z*.55;
                Beam(P(-x-1.1,4.2,az),P(0,5.51,az),.25,.25,trim);
                Beam(P(0,5.51,az),P(x+1.1,4.2,az),.25,.25,trim);
                Box(0,5.58,az,1.42,.15,.45,band);
                for(int k=-1;k<=1;k+=2)
                    Beam(P(k*(x+.48),2.65,az),P(k*(x-.85),4.63,az),.12,.12,landmark);
            }
            for(int k=-1;k<=1;k+=2)
                for(int j=0;j<3;j++)Box(k*(x*.64+j*.54),4.51-j*.035,0,.36,.10,2*z*.91,stone);
        }
        private void Crossing()
        {
            // Tall wind gates distinguish this sun-warmed transit court from the enclosed terminal.
            for(int k=-1;k<=1;k+=2){
                double ax=k*(x+1.1),az=k*(z*.45);
                Beam(P(ax,0,az),P(ax+.25,5.18,az),.20,.20,trim);
                Beam(P(ax+.25,4.8,az),P(ax-k*2.15,4.42,az+.12),.10,.10,band);
                var a=P(ax+.25,4.77,az+.03);var b=P(ax-k*1.98,4.42,az+.15);
                var c=b+P(.17,-.87,-.18);var d=a+P(0,-.96,-.08);
                Face(a,b,c,d,0xcb9972);Face(d,c,b,a,0xb88b6d);
            }
        }
        private void Snowline()
        {
            int snow=0xdce9ea;
            Box(0,2.71,-z-.06,2*x+.4,.12,.34,snow);Box(0,2.71,z+.06,2*x+.4,.12,.34,snow);
            Box(-x-.06,2.71,0,.34,.12,2*z+.4,snow);Box(x+.06,2.71,0,.34,.12,2*z+.4,snow);
            for(int i=0;i<7;i++){
                double xx=-x-8+i*(x+8)/3,zz=z+12+(i%2)*2,h=5.1+2.7*((i*3)%5)/4;
                Bevel(xx,h*.5,zz,3.6,h,4.4,.51,0x8597ae);
                Bevel(xx,h+.12,zz,3.74,.34,4.58,.46,snow);
            }
            for(int s=-1;s<=1;s+=2){Box(s*(x-1),.027,z*.45,1.3,.018,2.6,0xc3d3d9);}
        }
        private void NightNetwork()
        {
            for(int i=0;i<5;i++){
                double xx=(i-2)*(x*.54),zz=z+8+(i%2)*1.8,h=6.2+1.55*(i%3);
                Bevel(xx,h*.5,zz,1.66,h,1.78,.22,0x394a63);
                for(int j=0;j<5;j++){
                    double yy=h*.33+j*h*.13;
                    Box(xx,yy,zz-.9,1.12,.10,.045,(i+j)%3==0?0xc0ad87:0x9abdc5);
                }
                Beam(P(xx,h,zz),P(xx+.10,h+1.72,zz),.11,.12,0x71899a);
                Box(xx+.10,h+1.76,zz,.21,.17,.21,0xc1d4d7);
            }
            for(int s=-1;s<=1;s+=2)for(int j=0;j<5;j++)
                Box(s*(x-.12),1.81,-z+j*z*.46,.046,.09,.63,0xa6c8c0);
        }
    }
}
