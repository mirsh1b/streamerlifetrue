#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using Unity.Profiling;
using UnityEngine;

namespace StreamerLifeTrue
{
    internal sealed partial class ApartmentPlayerProbe
    {
        sealed class PerfMetric:IDisposable
        {
            public readonly string Name;
            readonly ProfilerRecorder recorder;
            readonly long[] samples;
            int count;
            public readonly bool Bytes;
            public PerfMetric(string name,ProfilerCategory category,int frames,bool bytes=false)
            {
                Name=name;Bytes=bytes;samples=new long[frames];
                try{recorder=ProfilerRecorder.StartNew(category,name,1);}
                catch(ArgumentException){}
            }
            public void Observe()
            {if(recorder.Valid&&recorder.Count>0&&count<samples.Length)samples[count++]=recorder.LastValue;}
            public string Describe()
            {
                if(count==0)return Name+": unavailable/no native samples";
                Array.Sort(samples,0,count);
                double sum=0;for(int i=0;i<count;i++)sum+=samples[i];
                double factor=Bytes?1:1e-6;string unit=Bytes?"B":"ms";
                return Name+": n="+count+" mean="+(sum/count*factor).ToString("F4")+unit+
                    " p95="+(samples[Math.Min(count-1,(int)Math.Ceiling(count*.95)-1)]*factor).ToString("F4")+unit;
            }
            public void Dispose(){if(recorder.Valid)recorder.Dispose();}
        }

        // Real Unity markers from the actual composed apartment/desktop. These values are
        // specific to the machine/render backend; WARP is a compatibility check, not GPU FPS.
        IEnumerator PerformanceWindow(string phase,int frames=72,bool stationaryWalking=false)
        {
            var metrics=new[]{
                new PerfMetric("STL.Flow.Update",ProfilerCategory.Scripts,frames),
                new PerfMetric("STL.Flow.LateUpdate",ProfilerCategory.Scripts,frames),
                new PerfMetric("STL.Player.Walk",ProfilerCategory.Scripts,frames),
                new PerfMetric("STL.Player.InteractionRay",ProfilerCategory.Scripts,frames),
                new PerfMetric("STL.Room.Presentation",ProfilerCategory.Scripts,frames),
                new PerfMetric("STL.Room.ParcelSweep",ProfilerCategory.Scripts,frames),
                new PerfMetric("STL.HUD.Project",ProfilerCategory.Scripts,frames),
                new PerfMetric("STL.Career.Tick",ProfilerCategory.Scripts,frames),
                new PerfMetric("GC Allocated In Frame",ProfilerCategory.Memory,frames,true)
            };
            var duration=new float[frames];
            long raysBefore=ApartmentPerf.ActualRays,projectionBefore=ApartmentPerf.ActualProjectionApplies;
            double start=Time.unscaledTimeAsDouble;
            var eye=Flow.Player.Eyes.transform;var initialPosition=eye.position;var initialRotation=eye.rotation;bool stable=true;
            try
            {
                for(int frame=0;frame<frames;frame++)
                {
                    yield return null;
                    foreach(var metric in metrics)metric.Observe();
                    duration[frame]=Time.unscaledDeltaTime*1000f;
                    var p=eye.position;var r=eye.rotation;
                    // Identical predicate to the cache: even a tiny genuine movement should
                    // recast immediately, not be counted as stationary by the performance test.
                    stable&=p.x==initialPosition.x&&p.y==initialPosition.y&&p.z==initialPosition.z&&
                        r.x==initialRotation.x&&r.y==initialRotation.y&&r.z==initialRotation.z&&r.w==initialRotation.w;
                }
                double elapsed=Time.unscaledTimeAsDouble-start;
                long rays=ApartmentPerf.ActualRays-raysBefore,projections=ApartmentPerf.ActualProjectionApplies-projectionBefore;
                Array.Sort(duration);
                report.AppendLine("PERF "+phase+" "+Screen.width+"x"+Screen.height+" frames="+frames+
                    " wall="+elapsed.ToString("F2")+"s frame median="+duration[frames/2].ToString("F2")+"ms p95="+
                    duration[Math.Min(frames-1,(int)Math.Ceiling(frames*.95)-1)].ToString("F2")+"ms rays="+rays+" scene applies="+projections);
                foreach(var metric in metrics)report.AppendLine("  "+metric.Describe());
                if(stationaryWalking&&stable)
                    Check(rays<=Math.Min(frames,Math.Ceiling(elapsed/.09)+3),"actual stationary hint ray budget, camera unchanged");
                else if(stationaryWalking)report.AppendLine("SKIP stationary ray budget: actual camera moved.");
                if(phase.EndsWith("-idle",StringComparison.Ordinal)&&stable)
                    Check(projections<=1,"unchanged real room does not reapply appearance every frame");
            }
            finally{foreach(var metric in metrics)metric.Dispose();}
        }
    }
}
#endif
