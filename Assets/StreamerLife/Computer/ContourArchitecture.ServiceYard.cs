using System;

namespace StreamerLifeTrue
{
    internal sealed partial class ContourArchitecture
    {
        // An original municipal service annex. All bulky geometry is beyond the existing
        // physical boundary: sightlines, playable cover and navigation stay authoritative.
        private void ServiceYard(int sector)
        {
            double annexZ = -z - 4.65;
            double ex = x * .40;
            double length = Math.Min(8.6, x * 1.28);
            finish = Finish.Plaster;
            Box(ex, 2.48, annexZ, length, 4.96, 3.84, stone);
            finish = Finish.Metal;
            Box(ex, 5.02, annexZ, length+.22, .15, 4.08, trim);
            double front = annexZ + 1.94;
            // Ribbon glazing is recessed between visible steel mullions. Reflectance is
            // deliberately diffuse on this opaque backdrop; it never exposes a false room.
            int bays = 6;
            for (int i=0; i<bays; i++)
            {
                double pitch=(length-.56)/bays, cx=ex-length*.5+.28+(i+.5)*pitch;
                finish=Finish.Ink;
                Box(cx,4.02,front,pitch-.045,1.01,.055,Shade(tile,.57+(i%3)*.035));
                finish=Finish.Metal;
                Box(cx-pitch*.5,4.02,front+.037,.047,1.12,.071,landmark);
                Box(cx,3.70,front+.04,pitch,.034,.071,trim);
            }
            Box(ex,4.57,front+.035,length-.43,.088,.14,light);
            Box(ex,3.46,front+.065,length-.43,.083,.19,landmark);
            // Galvanised roof exhaust cowl, flanges, seam and angled protective slats.
            for(int i=0; i<2; i++)
            {
                double cx=ex+(i==0?-.25:.29)*length;
                Box(cx,5.16,annexZ,.94,.13,1.08,landmark);
                Box(cx,5.54,annexZ,.79,.63,.89,trim);
                Box(cx,5.91,annexZ,.98,.12,1.08,landmark);
                for(int j=0;j<4;j++)Box(cx,5.32+j*.115,annexZ+.453,.65,.048,.045,light);
            }
            // Two maintenance grilles lie below ankle height, inside the existing slab.
            // Separate frame, dark apertures and close bars avoid a noisy repeated floor decal.
            for(int side=-1;side<=1;side+=2)
            {
                double cx=side*(x-.77),cz=side*(z*.51);
                finish=Finish.Metal;
                Box(cx,.021,cz,.43,.018,1.17,landmark);
                finish=Finish.Ink;
                Box(cx,.033,cz,.356,.008,1.083,Shade(ink,.74));
                finish=Finish.Metal;
                for(int j=0;j<12;j++)Box(cx,.041,cz-.508+j*.092,.36,.011,.029,light);
            }
            UtilityBridge(sector);
            finish=Finish.Ink;
        }

        // One connected service gantry instead of disconnected toy skyline props. Two
        // gantry legs, base plates and a tapered lateral truss stand on the exterior side.
        // The court remains physically and visually open above every playable position.
        private void UtilityBridge(int sector)
        {
            int side=(sector%2==0)?1:-1;
            double bx=side*(x+2.2),h=4.60+sector*.08,span=z*.72;
            for(int i=-1;i<=1;i+=2)
            {
                double zz=i*span;
                finish=Finish.Concrete;
                Bevel(bx,.22,zz,.64,.44,.74,.08,stone);
                finish=Finish.Metal;
                Box(bx,.49,zz,.51,.1,.60,trim);
                Box(bx,(h+.53)/2,zz,.16,h-.53,.22,landmark);
                for(int n=-1;n<=1;n+=2)Box(bx+n*.095,(h+.53)/2,zz,.047,h-.53,.29,light);
                Beam(P(bx,h-.78,zz),P(bx,h-.12,zz-i*.70),.09,.09,trim);
            }
            double bx2=bx+side*.45;
            for(int rail=0;rail<2;rail++)
            {
                double xx=rail==0?bx:bx2;
                Box(xx,h,0,.075,.10,2*span+.16,trim);
                Box(xx,h+.48,0,.075,.10,2*span+.16,light);
                for(int k=0;k<8;k++)
                {
                    double a=-span+span*k/4,b=-span+span*(k+1)/4;
                    Beam(P(xx,h+(k%2)*.48,a),P(xx,h+((k+1)%2)*.48,b),.055,.065,landmark);
                    if(rail==0)Box((bx+bx2)/2,h+.5,a,.53,.05,.06,trim);
                }
            }
            // A pair of weatherproof linear luminaires with end caps, diffusers, two
            // hangers and a feeder conduit. No extra dynamic lights, shadow maps or draws.
            for(int j=-1;j<=1;j+=2)
            {
                double cz=j*span*.51,xx=(bx+bx2)/2;
                finish=Finish.Metal;
                for(int end=-1;end<=1;end+=2)
                {
                    Box(xx,h-.13,cz+end*.47,.046,.27,.049,trim);
                    Box(xx,h-.28,cz+end*.64,.24,.14,.065,ink);
                }
                Bevel(xx,h-.27,cz,.22,.14,1.28,.035,landmark);
                finish=Finish.Ink;
                Box(xx,h-.35,cz,.18,.032,1.21,0xe9e7d8);
            }
        }
    }
}
