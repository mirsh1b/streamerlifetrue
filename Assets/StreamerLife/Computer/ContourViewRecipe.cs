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
        // Match resolution is based on actual displayed area. Quantized sizes avoid reallocating
        // every frame; keep the desk preview light and the captured direct screen genuinely crisp.
        internal static int SurfaceHeight(int width,int height,bool playing,bool direct,int videoMemoryMB)
        {
            if(!playing)return 540;
            double frame=Math.Min(Math.Max(1,height),Math.Max(1,width)*9.0/16.0);
            double share=direct?1.0:.74-.14*Math.Max(0,Math.Min(1,(height-720)/360.0));
            double need=frame*share;
            int tier=need>910?1080:need>740?900:need>555?720:540;
            if(videoMemoryMB>0&&videoMemoryMB<1024)return 540;
            if(videoMemoryMB>0&&videoMemoryMB<2048)return Math.Min(720,tier);
            return tier;
        }
        // Installed virtual PC is a ceiling, not a hardware benchmark. The physical display,
        // actual GPU memory and non-playing preview rules may reduce this further.
        internal static StudioVideoSettings SurfaceBudget(string equippedPcId,int width,int height,
            bool playing,bool direct,int videoMemoryMB,int requestedHeight=0)
        {
            var pc=EquipmentCatalog.Get(equippedPcId);
            if(pc==null||pc.Category!=EquipmentCategory.PC)pc=EquipmentCatalog.Get(EquipmentCatalog.StarterPc);
            int deviceHeight=Math.Min(pc.GameRenderHeight,pc.GameRenderWidth*9/16);
            int target=Math.Min(deviceHeight,SurfaceHeight(width,height,playing,direct,videoMemoryMB));
            // Only authored presets: old/unknown settings are Auto, never a supersampling request.
            if(requestedHeight==432||requestedHeight==540||requestedHeight==720||requestedHeight==810||requestedHeight==900)
                target=Math.Min(target,requestedHeight);
            return new StudioVideoSettings(target*16/9,target,playing?pc.GameFramesPerSecond:Math.Min(30,pc.GameFramesPerSecond));
        }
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

    // Presentation-only cadence: use elapsed real time (never the career or round clock).
    // Phase-lock to the requested rate but discard missed slots rather than emitting a burst.
    // At most one frame is scheduled per identical timestamp; static snapshots are separate.
    internal sealed class ContourRenderClock
    {
        private bool armed;
        private int rate;
        private double next,last;
        internal void Reset(){armed=false;}
        internal bool TrySchedule(double now,int framesPerSecond)
        {
            if(double.IsNaN(now)||double.IsInfinity(now)||framesPerSecond<1)return false;
            if(armed&&now==last)return false;
            if(!armed||rate!=framesPerSecond||now<last)
            {armed=true;rate=framesPerSecond;next=now;}
            const double tolerance=1e-8;
            if(now+tolerance<next)return false;
            double period=1.0/framesPerSecond;
            next+=(Math.Floor(Math.Max(0,now-next+tolerance)/period)+1)*period;
            last=now;return true;
        }
    }
}
