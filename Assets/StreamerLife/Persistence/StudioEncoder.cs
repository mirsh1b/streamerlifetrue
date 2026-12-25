using System;

namespace StreamerLifeTrue
{
    // One pure projection of the selected fictional encoder, installed hardware and bitrate.
    // Presets describe local texture ceilings, not GPU benchmarks or a real network encoder.
    internal static class StudioEncoder
    {
        static readonly int[] Heights={180,360,540};
        static readonly int[] Rates={10,15,24,27,30};
        static readonly int[] Bitrates={400,1200,2500,4500};
        internal static bool LegacyRate(int fps)=>fps==10||fps==15||fps==24;
        internal static bool ExtendedRate(int fps)=>fps==27||fps==30;
        internal static bool Valid(int height,int fps,int kbps)=>
            Array.IndexOf(Heights,height)>=0&&Array.IndexOf(Rates,fps)>=0&&Array.IndexOf(Bitrates,kbps)>=0;
        static int Next(int n,int[] values)=>values[(Array.IndexOf(values,n)+1)%values.Length];
        internal static int NextHeight(int value)=>Next(value,Heights);
        internal static int NextRate(int value)=>Next(value,Rates);
        internal static int NextBitrate(int value)=>Next(value,Bitrates);
        internal static StudioVideoSettings CameraOutput(StudioVideoSettings cap,int height,int fps,int kbps)
        {
            if(!cap.Available||!Valid(height,fps,kbps))return default;
            fps=Math.Min(cap.FramesPerSecond,fps);
            int h=Math.Min(cap.Height,height),w=Math.Min(cap.Width,h*16/9);
            // Retain the existing local simulated compression budget and even pixel dimensions.
            // 512×288×30 at most, before this additional restriction.
            if(fps>0&&w>0){float budget=kbps*1000f/(fps*w*h);if(budget<.18f){float ratio=(float)Math.Sqrt(budget/.18f);w=(int)(w*ratio);h=(int)(h*ratio);}}
            return new StudioVideoSettings(w/2*2,h/2*2,fps);
        }
    }

    // Camera scheduling, not a simulation clock: a slow rendering host never manufactures
    // catch-up passes. Fractional deadlines keep 27/30 useful even at 60 actual host frames/s.
    internal sealed class StudioVideoCadence
    {
        bool armed;
        int rate;
        double next,last;
        internal void Reset(){armed=false;}
        internal bool TrySchedule(double now,int framesPerSecond)
        {
            if(double.IsNaN(now)||double.IsInfinity(now)||framesPerSecond<1)return false;
            if(armed&&now==last)return false;
            if(!armed||rate!=framesPerSecond||now<last){armed=true;rate=framesPerSecond;next=now;}
            const double tolerance=1e-8;
            if(now+tolerance<next)return false;
            double period=1.0/framesPerSecond;
            next+=(Math.Floor(Math.Max(0,now-next+tolerance)/period)+1)*period;
            last=now;return true;
        }
    }
}
