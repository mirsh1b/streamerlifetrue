using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using StreamerLifeTrue;
internal static class PerfChecks
{
    static int checks;
    static void Check(bool ok,string why){checks++;if(!ok)throw new InvalidOperationException(why);}
    static long Sum(ContourMeshArchive.Part[] parts)=>parts.Sum(x=>(long)x.Vertices.Length+x.Indices.Length);
    static bool Seen(bool direct,bool known,GlassProjectionPoint[] p)=>MonitorDemandPolicy.MightBeVisible(direct,known,.05f,p[0],p[1],p[2],p[3]);
    static void MonitorCases()
    {
        var behind=new[]{new GlassProjectionPoint(.2f,.2f,-1),new GlassProjectionPoint(.2f,.8f,-1),new GlassProjectionPoint(.8f,.8f,-1),new GlassProjectionPoint(.8f,.2f,-1)};
        Check(Seen(true,true,behind)&&Seen(false,false,behind)&&!Seen(false,true,behind),"direct and unknown stay live; entire panel behind eye is hidden");
        var enclosing=new[]{new GlassProjectionPoint(-4,-2,1),new GlassProjectionPoint(-4,3,1),new GlassProjectionPoint(4,3,1),new GlassProjectionPoint(4,-2,1)};
        Check(Seen(false,true,enclosing),"a screen can enclose the viewport without any corner inside");
        var crossing=new[]{new GlassProjectionPoint(-3,0,-.3f),new GlassProjectionPoint(-3,1,-.3f),new GlassProjectionPoint(3,1,1),new GlassProjectionPoint(3,0,1)};
        Check(Seen(false,true,crossing),"near-plane crossing is conservatively visible");
        var edge=new[]{new GlassProjectionPoint(-.05f,.2f,1),new GlassProjectionPoint(-.05f,.8f,1),new GlassProjectionPoint(-.01f,.8f,1),new GlassProjectionPoint(-.01f,.2f,1)};
        Check(Seen(false,true,edge),"small frustum padding avoids boundary thrash");
        var bad=(GlassProjectionPoint[])behind.Clone();bad[0]=new GlassProjectionPoint(float.NaN,0,-1);
        Check(Seen(false,true,bad),"invalid camera projection is never hidden");
        Check(Seen(false,true,Enumerable.Repeat(new GlassProjectionPoint(-4,-4,1),4).ToArray()),"degenerate projection never hides a video provider");
        int primaryHidden=0,sideHidden=0;float halfTan=(float)Math.Tan(64*Math.PI/360);
        for(int yaw=-180;yaw<180;yaw++)for(int which=0;which<2;which++)
        {
            // Exact game-sized displays at their real desk positions; sweep full head yaw
            // without Unity. These are source-calibrated visibility decisions, not GPU FPS.
            float w=which==0?.578f:.43928f,h=w*9/16;
            double centerX=which==0?0:-.529,centerY=which==0?1.028:1.028,centerZ=which==0?.1135:.145;
            double paneYaw=which==0?0:-28*Math.PI/180;
            var p=new GlassProjectionPoint[4];int i=0;double view=yaw*Math.PI/180;
            foreach(var dx in new[]{-w/2,w/2})foreach(var dy in new[]{-h/2,h/2})
            {
                double worldX=centerX+dx*Math.Cos(paneYaw),worldZ=centerZ-dx*Math.Sin(paneYaw)+.765,worldY=centerY+dy-1.205;
                double z=worldX*Math.Sin(view)+worldZ*Math.Cos(view),x=worldX*Math.Cos(view)-worldZ*Math.Sin(view);
                p[i++]=new GlassProjectionPoint((float)(.5+x/(2*z*halfTan*16/9)),(float)(.5+worldY/(2*z*halfTan)),(float)z);
            }
            bool shown=Seen(false,true,p);
            if(p.Any(q=>q.Z>.05f&&q.X>=0&&q.X<=1&&q.Y>=0&&q.Y<=1))Check(shown,"a real corner inside viewport is never falsely hidden");
            if(!shown){if(which==0)primaryHidden++;else sideHidden++;}
        }
        Console.WriteLine($"Conservative monitor projection: primary {primaryHidden}/360 and side {sideHidden}/360 wholly invisible yaw samples. No direct view or near-crossing is suppressed.");
        Check(primaryHidden>100&&sideHidden>100,"actual calibrated sweep suppresses truly unseen display output");
        long baseline=GC.GetAllocatedBytesForCurrentThread();int suppressed=0;
        for(int i=0;i<10000;i++)
            if(!MonitorDemandPolicy.MightBeVisible(false,true,.05f,behind[0],behind[1],behind[2],behind[3]))suppressed++;
        long used=GC.GetAllocatedBytesForCurrentThread()-baseline;
        Check(suppressed==10000&&used==0,"pure monitor decision creates no managed garbage");
        Console.WriteLine($"Pure demand gate: {suppressed} definitely invisible cases, {used} B managed allocations across 10,000 calls.");
    }
    static void Main(string[] args)
    {
        MonitorCases();
        if(args.Length>=4)RoomMeshChecks.Run(args[2],args[3]);
        var pack=File.ReadAllBytes(args[0]);var full=ContourMeshArchive.Decode(pack,true,false);
        var active=ContourMeshArchive.Decode(pack);
        Check(full.Length==11&&active.Length==2,"author archive retained; current stage consumes two");
        foreach(var p in active)
        {
            var source=full.Single(x=>x.Key==p.Key);
            Check(ContourMeshArchive.UsedByLiveStage(p.Key),"live key");
            Check(source.Indices.SequenceEqual(p.Indices),"identical author triangle indices");
            Check(source.Vertices.Length==p.Vertices.Length,"identical author vertex count");
            for(int i=0;i<p.Vertices.Length;i++)Check(BitConverter.SingleToInt32Bits(p.Vertices[i])==BitConverter.SingleToInt32Bits(source.Vertices[i]),"position/normal/uv bit equality");
        }
        bool truncated=false;try{ContourMeshArchive.Decode(pack.Take(pack.Length/2).ToArray());}catch(InvalidDataException){truncated=true;}catch(EndOfStreamException){truncated=true;}
        Check(truncated,"truncated geometry rejected");
        Console.WriteLine($"Archive: {full.Sum(p=>p.VertexCount)} vertices / {full.Sum(p=>p.Indices.Length/3)} triangles; actual live {active.Sum(p=>p.VertexCount)} / {active.Sum(p=>p.Indices.Length/3)}; bit-identical payload.");
        // Same pure decoder with all records/direct deflate reproduces the old requested
        // byte work. No Unity symbols here; do not equate this wall time with a native FPS.
        const int count=40;double[] a=new double[count],b=new double[count];long[] aa=new long[count],bb=new long[count];
        for(int i=0;i<4;i++){Sum(ContourMeshArchive.Decode(pack,true,false));Sum(ContourMeshArchive.Decode(pack));}
        long checksum=0;
        for(int i=0;i<count;i++)
        for(int side=0;side<2;side++)
        {
            bool retained=((i+side)%2)==0;long prev=GC.GetAllocatedBytesForCurrentThread();long t=Stopwatch.GetTimestamp();
            var result=ContourMeshArchive.Decode(pack,!retained,retained);
            double ms=Stopwatch.GetElapsedTime(t).TotalMilliseconds;long allocated=GC.GetAllocatedBytesForCurrentThread()-prev;
            checksum+=Sum(result);
            if(retained){b[i]=ms;bb[i]=allocated;}else{a[i]=ms;aa[i]=allocated;}
        }
        Array.Sort(a);Array.Sort(b);Array.Sort(aa);Array.Sort(bb);
        Check(bb[count/2]<aa[count/2]*.66,"active payload costs fewer managed decode bytes");
        Console.WriteLine($"CPU decoder only, {count} alternated runs: full unbuffered {a[count/2]:F3}ms / {aa[count/2]} B; live buffered {b[count/2]:F3}ms / {bb[count/2]} B; checksum {checksum}.");
        var policy=new ContourDisplayPolicy();int changesOld=0,changesNew=0,old=0,current=0;
        for(int i=0;i<600;i++)
        {
            float d=i%2==0?15.01f:14.99f;
            int legacy=d>15?1:0,pick=policy.SelectLod(d*d);
            if(legacy!=old)changesOld++;if(pick!=current)changesNew++;
            old=legacy;current=pick;Check(pick<=legacy,"closer asset is never downgraded");
        }
        Check(changesOld==600&&changesNew==0,"old threshold oscillation suppressed");
        Check(policy.SelectLod(16.1f*16.1f)==1&&policy.SelectLod(15.8f*15.8f)==1&&policy.SelectLod(14.9f*14.9f)==0,"far detail still selected, near restored immediately");
        int modelWrites=0;
        for(int i=0;i<600;i++)if(policy.NeedsSkin(i==0,0f,i*.001f))modelWrites+=24;
        Check(modelWrites==24,"only one identical seated/rest pose across 600 requests");
        Check(policy.NeedsSkin(false,.5f,.25f)&&!policy.NeedsSkin(false,.5f,.25f)&&policy.NeedsSkin(false,.5f,.27f)&&policy.NeedsSkin(true,.5f,.27f),"real moving pose and reset always update");
        // The actual authored height lookup has the exact same sole support at zero walk blend
        // for every phase, so skipping the repeated resting pose cannot change its height.
        var anim=File.ReadAllBytes(args[1]);using var mem=new MemoryStream(anim);using var rd=new BinaryReader(mem);
        Check(rd.ReadUInt32()==0x324b5752u&&rd.ReadUInt16()==24&&rd.ReadUInt16()==17,"expected exact athlete motion format");
        mem.Position+=17*(4+24*8);short h=rd.ReadInt16();for(int k=1;k<5;k++)rd.ReadInt16();
        for(int row=1;row<64;row++){
            Check(rd.ReadInt16()==h,"all phases share identical real idle ground height");for(int k=1;k<5;k++)rd.ReadInt16();
        }
        Check(mem.Position==mem.Length,"actual authored table fully checked");
        Console.WriteLine($"Presentation CPU policy: {changesOld} boundary swaps -> {changesNew}; 600 identical pose requests: 14,400 -> {modelWrites} joint rotation writes. PASS {checks} source-data checks. Native frame time not measured.");
    }
}
