using System;

namespace StreamerLifeTrue
{
    // Geometry belongs to a fictional, abstract arena installed inside the apartment PC.
    // No OS hooks, network, external process or input injection is involved.
    internal readonly struct ContourPoint
    {
        internal readonly double X,Y,Z;
        internal ContourPoint(double x,double y,double z){X=x;Y=y;Z=z;}
        public static ContourPoint operator +(ContourPoint a,ContourPoint b)=>new ContourPoint(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
        public static ContourPoint operator -(ContourPoint a,ContourPoint b)=>new ContourPoint(a.X-b.X,a.Y-b.Y,a.Z-b.Z);
        public static ContourPoint operator *(ContourPoint a,double t)=>new ContourPoint(a.X*t,a.Y*t,a.Z*t);
        internal double Dot(ContourPoint b)=>X*b.X+Y*b.Y+Z*b.Z;
        internal double Length=>Math.Sqrt(Dot(this));
    }
    internal readonly struct ContourBlock
    {
        internal readonly double X,Z,W,D,H;
        internal ContourBlock(double x,double z,double w,double d,double h){X=x;Z=z;W=w;D=d;H=h;}
        internal bool Blocks(double x,double z,double radius)=>Math.Abs(x-X)<W*.5+radius&&Math.Abs(z-Z)<D*.5+radius;
        internal bool Crosses(ContourPoint from,ContourPoint to)
        {
            double near=0,far=1;
            return Clip(from.X,to.X-from.X,X-W*.5,X+W*.5,ref near,ref far)
                && Clip(from.Z,to.Z-from.Z,Z-D*.5,Z+D*.5,ref near,ref far)
                && Clip(from.Y,to.Y-from.Y,0,H,ref near,ref far)&&far>0&&near<1;
        }
        private static bool Clip(double start,double dir,double min,double max,ref double near,ref double far)
        {
            if(Math.Abs(dir)<.000001)return start>=min&&start<=max;
            double a=(min-start)/dir,b=(max-start)/dir;
            near=Math.Max(near,Math.Min(a,b));far=Math.Min(far,Math.Max(a,b));return near<=far;
        }
    }

    internal sealed class ContourMap
    {
        internal readonly double HalfX,HalfZ;
        internal readonly ContourBlock[] Blocks;
        internal readonly int Tier,BotCount;
        internal ContourMap(int tier)
        {
            Tier=Math.Min(5,Math.Max(0,tier));HalfX=8.5+Tier*.85;HalfZ=8.3+Tier*.8;
            BotCount=new[]{1,2,3,4,6,8}[Tier];
            // Two alternate sightlines across a marked centre lane; high walls, low rails, open perimeter.
            if(Tier==0)Blocks=new[]{
                new ContourBlock(-3.3,1.0,2.4,1.1,1.9),new ContourBlock(3.2,-1.7,2.0,1.05,1.65),
                new ContourBlock(.0,2.8,2.2,.7,.80)};
            else Blocks=new[]{
                new ContourBlock(-3.8,1.4,2.7,1.2,2.2),new ContourBlock(3.1,-2.5,2.5,1.2,1.9),
                new ContourBlock(.3,3.8,2.0,.9,.82),new ContourBlock(-5.3,-4.0,1.0,2.0,1.35),
                new ContourBlock(5.5,3.8,1.2,2.2,1.65),new ContourBlock(.0,-.7,1.0,1.0,.92)};
        }
        internal bool Free(double x,double z,double radius)
        {
            if(Math.Abs(x)>HalfX-radius||Math.Abs(z)>HalfZ-radius)return false;
            foreach(var b in Blocks)if(b.Blocks(x,z,radius))return false;
            return true;
        }
        internal ContourPoint Slide(ContourPoint p,double dx,double dz,double radius)
        {
            double x=Free(p.X+dx,p.Z,radius)?p.X+dx:p.X;
            double z=Free(x,p.Z+dz,radius)?p.Z+dz:p.Z;
            return new ContourPoint(x,p.Y,z);
        }
        internal bool Visible(ContourPoint a,ContourPoint b)
        {
            foreach(var block in Blocks)if(block.Crosses(a,b))return false;
            return true;
        }
        internal ContourPoint Spawn(int i,int respawns)
        {
            double sx=(i%2==0?1:-1)*Math.Min(HalfX-1,1.1+(i%4)*1.6);
            double z=HalfZ-2.0-(i/4)*1.4;
            if(respawns%2==1)sx=-sx;
            if(Free(sx,z,.42))return new ContourPoint(sx,0,z);
            return new ContourPoint(0,0,HalfZ-1);
        }
        internal static string Name(int tier)
        {
            switch(tier){case 0:return "Порог";case 1:return "Канал";case 2:return "Терминал";
                case 3:return "Перекрёсток";case 4:return "Верхняя станция";default:return "Полная сеть";}
        }
    }
}
