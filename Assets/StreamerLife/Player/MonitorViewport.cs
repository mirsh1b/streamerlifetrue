using System;
using V3 = System.Numerics.Vector3;

namespace StreamerLifeTrue
{
    // Geometry common to the flat desktop and the real angled display. Fractions leave the bezel
    // and some of the desk visible; at 1280×720 a 1152×648 desktop is exactly native size.
    public static class MonitorViewport
    {
        public const float MaxWidth=.92f, MaxHeight=.90f;
        public const float Aspect=16f/9f, WidthMeters=.578f;
        public readonly struct Fit
        {
            public readonly V3 Gaze;
            public readonly float Fov;
            internal Fit(V3 gaze,float fov){Gaze=gaze;Fov=fov;}
        }
        public static Fit Calculate(V3 centreFromEye,V3 screenRight,V3 screenUp,float displayAspect)
        {
            const float radiansToDegrees=57.2957795f;
            if(centreFromEye.LengthSquared()<.01f || displayAspect<.1f)return new Fit(V3.UnitZ,46f);
            V3 halfX=screenRight*(WidthMeters*.5f),halfY=screenUp*(WidthMeters*.5f/Aspect);
            // Equal angular space above and below: looking at the arithmetic centre leaves a tilted
            // panel vertically off-centre in perspective.
            V3 aim=V3.Normalize(V3.Normalize(centreFromEye+halfY)+V3.Normalize(centreFromEye-halfY));
            var right=V3.Cross(V3.UnitY,aim);
            if(right.LengthSquared()<.001f)return new Fit(aim,46f);
            right=V3.Normalize(right);var up=V3.Normalize(V3.Cross(aim,right));
            float width=Math.Min(MaxWidth,MaxHeight*Aspect/displayAspect);
            float height=Math.Min(MaxHeight,MaxWidth*displayAspect/Aspect);
            float slope=float.PositiveInfinity;
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)
            {
                V3 point=centreFromEye+halfX*x+halfY*y;
                float z=V3.Dot(point,aim);
                if(z<=.04f)return new Fit(aim,46f);
                // Inscribe the crisp UI in the physical glass, not vice versa; leave a 1% inset.
                slope=Math.Min(slope,Math.Abs(V3.Dot(point,right))/(z*displayAspect*width));
                slope=Math.Min(slope,Math.Abs(V3.Dot(point,up))/(z*height));
            }
            float fov=2f*(float)Math.Atan(slope*.99f)*radiansToDegrees;
            return new Fit(aim,Math.Max(16f,Math.Min(66f,fov)));
        }
    }
}
