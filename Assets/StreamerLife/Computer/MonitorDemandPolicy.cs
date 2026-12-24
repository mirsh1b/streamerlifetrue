using System;

namespace StreamerLifeTrue
{
    internal readonly struct GlassProjectionPoint
    {
        internal readonly float X,Y,Z;
        internal GlassProjectionPoint(float x,float y,float z){X=x;Y=y;Z=z;}
        internal bool Finite=>IsFinite(X)&&IsFinite(Y)&&IsFinite(Z);
        private static bool IsFinite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
    }
    // Conservative pure half-space test. A physical video provider may rest only when
    // its entire rectangular display is outside the actual eye viewport. Uncertain
    // projection, close clips and enclosing/intersecting polygons remain visible.
    internal static class MonitorDemandPolicy
    {
        const float Padding=.06f;
        internal static bool MightBeVisible(bool direct,bool projectionKnown,float near,
            GlassProjectionPoint a,GlassProjectionPoint b,GlassProjectionPoint c,GlassProjectionPoint d)
        {
            if(direct||!projectionKnown||float.IsNaN(near)||float.IsInfinity(near)||near<=0||
                !a.Finite||!b.Finite||!c.Finite||!d.Finite)return true;
            float minX=Math.Min(Math.Min(a.X,b.X),Math.Min(c.X,d.X)),maxX=Math.Max(Math.Max(a.X,b.X),Math.Max(c.X,d.X));
            float minY=Math.Min(Math.Min(a.Y,b.Y),Math.Min(c.Y,d.Y)),maxY=Math.Max(Math.Max(a.Y,b.Y),Math.Max(c.Y,d.Y));
            if(maxX-minX<1e-6f||maxY-minY<1e-6f)return true; // zero-area/degenerate projection
            // All vertices strictly behind the eye implies the entire convex screen is behind.
            if(a.Z<0&&b.Z<0&&c.Z<0&&d.Z<0)return false;
            // Perspective division is not trustworthy for clipping decisions near the camera.
            if(a.Z<=near||b.Z<=near||c.Z<=near||d.Z<=near)return true;
            bool left=a.X<-Padding&&b.X<-Padding&&c.X<-Padding&&d.X<-Padding;
            bool right=a.X>1+Padding&&b.X>1+Padding&&c.X>1+Padding&&d.X>1+Padding;
            bool bottom=a.Y<-Padding&&b.Y<-Padding&&c.Y<-Padding&&d.Y<-Padding;
            bool top=a.Y>1+Padding&&b.Y>1+Padding&&c.Y>1+Padding&&d.Y>1+Padding;
            return !(left||right||bottom||top);
        }
    }
}
