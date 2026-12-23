using System;

namespace StreamerLifeTrue
{
    // One first-person calibration shared by the presenter and numerical projection regression.
    internal static class ContourViewRecipe
    {
        internal const float VerticalFov=63f;
        internal static readonly ContourPoint ToolCenter=new ContourPoint(.20,-.12,.52);
        internal static readonly ContourPoint ToolSize=new ContourPoint(.19,.19,.41);
        internal static readonly ContourPoint ToolEuler=new ContourPoint(2,161,4);
        internal static ContourPoint ToCamera(ContourPoint normalizedMesh)
        {
            double k=Math.PI/180;
            double x=normalizedMesh.X*ToolSize.X,y=normalizedMesh.Y*ToolSize.Y,z=normalizedMesh.Z*ToolSize.Z;
            double cz=Math.Cos(ToolEuler.Z*k),sz=Math.Sin(ToolEuler.Z*k),cx=Math.Cos(ToolEuler.X*k),sx=Math.Sin(ToolEuler.X*k);
            double cy=Math.Cos(ToolEuler.Y*k),sy=Math.Sin(ToolEuler.Y*k);
            double a=cz*x-sz*y,b=sz*x+cz*y,c=cx*b-sx*z,d=sx*b+cx*z;
            return ToolCenter+new ContourPoint(cy*a+sy*d,c,-sy*a+cy*d);
        }
        internal static ContourPoint DisplayPoint(ContourPoint local)
        {
            double k=.5/Math.Tan(VerticalFov*Math.PI/360);
            return new ContourPoint(.5+local.X/local.Z*k*9/16,.5+local.Y/local.Z*k,local.Z);
        }
    }
}
