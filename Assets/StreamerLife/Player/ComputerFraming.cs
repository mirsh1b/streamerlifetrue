using UnityEngine;
using V3 = System.Numerics.Vector3;

namespace StreamerLifeTrue
{
    internal static class ComputerFraming
    {
        static V3 N(Vector3 v) => new V3(v.x,v.y,v.z);
        static MonitorViewport.Fit Fit(Transform screen,Vector3 eye,float aspect,float width=MonitorViewport.WidthMeters) =>
            MonitorViewport.Calculate(N(screen.position-eye),N(screen.right),N(screen.up),aspect,width);
        public static Vector3 LookDirection(Transform screen,Vector3 eye,float aspect,float width=MonitorViewport.WidthMeters)
        {
            var v=Fit(screen,eye,aspect,width).Gaze;
            return new Vector3(v.X,v.Y,v.Z);
        }
        public static float PhysicalVerticalFov(Transform screen,Vector3 eye,float aspect,int pixelHeight)
            => MonitorViewport.CalculatePhysical(N(screen.position-eye),N(screen.right),N(screen.up),aspect,pixelHeight).Fov;
        public static float VerticalFov(Transform screen,Vector3 eye,float aspect,float width=MonitorViewport.WidthMeters) => Fit(screen,eye,aspect,width).Fov;
    }
}
