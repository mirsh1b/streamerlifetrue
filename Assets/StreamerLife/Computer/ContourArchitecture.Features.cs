using System;

namespace StreamerLifeTrue
{
    internal sealed partial class ContourArchitecture
    {
        // Original relay yard: rolled top silhouettes, angled ribs and a signal dish.
        // Decorative geometry sits outside play bounds or within a few cm of existing cover.
        private void Relay(int tier)
        {
            double bx=-x*.55,bz=z+5.5;
            Box(bx,1.56,bz,1.14,3.12,.91,landmark);
            Beam(P(bx,2.1,bz),P(bx,4.35,bz-.34),.35,.31,trim);
            var origin=P(bx,4.52,bz-.33);
            Func<double,double,ContourPoint> point=(radius,angle)=>{
                double cs=Math.Cos(angle)*radius,sn=Math.Sin(angle)*radius,curve=.13*radius*radius;
                return P(origin.X+cs,origin.Y+sn*.81+curve*.586,origin.Z+sn*.586-curve*.81);
            };
            for(int bandNo=0;bandNo<4;bandNo++)for(int k=0;k<24;k++){
                double r1=.10+bandNo*.44,r2=r1+.44,a=k*Math.PI/12,b=(k+1)*Math.PI/12;
                int col=bandNo==3?light:Shade(stone,.84+bandNo*.035+(k%4==0?.045:0));
                var p0=point(r1,a);var p1=point(r1,b);var p2=point(r2,b);var p3=point(r2,a);
                Face(p0,p1,p2,p3,col);Face(p3,p2,p1,p0,landmark);
            }
            var node=origin+P(0,.60,-.81);
            for(int k=0;k<3;k++)Beam(point(1.70,k*(2*Math.PI/3)+.21),node,.042,.042,trim);
            Box(node.X,node.Y,node.Z,.24,.14,.21,band);
            // Sheltered stand above the outside sideline, not an apparently playable exit.
            for(int side=-1;side<=1;side+=2){
                double px=side*(x+1.55);
                for(int k=0;k<3;k++){
                    double az=-z*.42+k*z*.40;
                    Beam(P(px,0,az),P(px+side*.50,3.65,az+.22),.24,.24,landmark);
                    Beam(P(px+side*.50,3.56,az+.22),P(px-side*.64,3.13,az+.22),.19,.18,trim);
                }
                Bevel(px+side*.05,3.54,.02,1.70,.22,z*1.14,.074,landmark);
                Box(px-side*.79,3.45,.02,.08,.08,z*1.11,band);
            }
        }
        private void Bevel(double cx,double cy,double cz,double w,double h,double d,double edge,int col)
        {
            double c=Math.Min(edge,Math.Min(w,d)*.19),x0=cx-w*.5,x1=cx+w*.5,z0=cz-d*.5,z1=cz+d*.5;
            var a=new[]{P(x0+c,cy-h*.5,z0),P(x1-c,cy-h*.5,z0),P(x1,cy-h*.5,z0+c),P(x1,cy-h*.5,z1-c),
                P(x1-c,cy-h*.5,z1),P(x0+c,cy-h*.5,z1),P(x0,cy-h*.5,z1-c),P(x0,cy-h*.5,z0+c)};
            var b=new ContourPoint[8];var cap=new ContourPoint[8];double bevelY=Math.Min(h*.16,c);
            for(int i=0;i<8;i++){
                b[i]=a[i]+P(0,h-bevelY,0);
                cap[i]=P(cx+(a[i].X-cx)*(1-bevelY/w),cy+h*.5,cz+(a[i].Z-cz)*(1-bevelY/d));
            }
            for(int i=0;i<8;i++){
                int j=(i+1)%8;double shade=.84+.1*Math.Cos(i*.785-.5);
                Face(a[i],b[i],b[j],a[j],Shade(col,shade));
                Face(b[i],cap[i],cap[j],b[j],Shade(col,Math.Min(1.13,shade+.12)));
            }
            for(int j=1;j<=5;j+=2){
                Face(cap[0],cap[j+2],cap[j+1],cap[j],Shade(col,1.05));
                Face(a[0],a[j],a[j+1],a[j+2],Shade(col,.69));
            }
        }
        private static ContourPoint Cross(ContourPoint a,ContourPoint b)=>P(a.Y*b.Z-a.Z*b.Y,a.Z*b.X-a.X*b.Z,a.X*b.Y-a.Y*b.X);
        private void Beam(ContourPoint start,ContourPoint end,double width,double height,int color)
        {
            var f=end-start;if(f.Length<.001)return;f=f*(1/f.Length);
            var r=Cross(Math.Abs(f.Y)<.95?P(0,1,0):P(0,0,1),f);r=r*(width*.5/r.Length);
            var u=Cross(f,r);u=u*(height*.5/u.Length);
            var a=new[]{start-r-u,start+r-u,start+r+u,start-r+u};
            var b=new[]{end-r-u,end+r-u,end+r+u,end-r+u};
            Face(a[3],a[2],a[1],a[0],color);Face(b[0],b[1],b[2],b[3],color);
            for(int i=0;i<4;i++){int j=(i+1)%4;Face(a[i],a[j],b[j],b[i],Shade(color,i==0?.72:i==2?1.06:.86));}
        }
    }
}
