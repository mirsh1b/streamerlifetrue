using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;

internal static class RoomMeshChecks
{
    sealed class Zone { internal string Path;internal byte[] Bytes; }
    static Zone Load(string root,string home,string key)
    {var path=System.IO.Path.Combine(root,"Resources",home,key+".bytes");return new Zone{Path=path,Bytes=File.ReadAllBytes(path)};}
    sealed class Stats {internal long V,I,Meshes,Raw;internal double Checksum;}
    static Stats Decode(IEnumerable<Zone> zones)
    {
        var result=new Stats();
        foreach(var zone in zones)
        {
            using var raw=new MemoryStream(zone.Bytes,false);using var zip=new GZipStream(raw,CompressionMode.Decompress);using var buffer=new BufferedStream(zip,32*1024);using var reader=new BinaryReader(buffer);
            if(reader.ReadUInt32()!=0x31545041u)throw new InvalidDataException(zone.Path);
            int count=reader.ReadInt32();result.Raw+=8;
            for(int m=0;m<count;m++)
            {
                int len=reader.ReadByte();reader.ReadBytes(len);int n=reader.ReadInt32(),ix=reader.ReadInt32();result.V+=n;result.I+=ix;result.Meshes++;result.Raw+=9+len+n*32L+ix*4L;
                // Same scalar layout and allocation volume as XYZ/normals/UV/index arrays.
                //  No Unity objects here; this deliberately does not estimate native mesh upload FPS.
                var position=new float[n*3];var normal=new float[n*3];var uv=new float[n*2];var indices=new int[ix];
                for(int i=0;i<n;i++){
                    for(int k=0;k<3;k++)position[i*3+k]=reader.ReadSingle();
                    for(int k=0;k<3;k++)normal[i*3+k]=reader.ReadSingle();
                    for(int k=0;k<2;k++)uv[i*2+k]=reader.ReadSingle();
                }
                for(int i=0;i<ix;i++)indices[i]=reader.ReadInt32();
                result.Checksum+=position[0]+normal[^1]+uv[0]+indices[^1];
            }
        }
        return result;
    }
    internal static void Run(string root,string stableRoot)
    {
        string[] comfortKeys={"Shell","Entry","Kitchen","Cooking","Living","Sofa","Cabinet","Window","ShelfPlant","CeilingLight","Blackout"};
        string[] dormKeys={"Shell","Bed","Bedding","Wardrobe","WritingDesk","Storage","Entry","Blackout","Window","CeilingLight","FridgeBody","FridgeDoor"};
        string[] sharedKeys={"Bed","Bedding","FridgeBody","FridgeDoor"};
        var stable=Decode(comfortKeys.Select(key=>Load(stableRoot,"ApartmentArt",key)).ToArray());
        var comfort=comfortKeys.Select(key=>Load(root,"ApartmentArt",key)).ToArray();
        var dorm=dormKeys.Select(key=>Load(root,"StarterDorm",key)).ToArray();
        var shared=sharedKeys.Select(key=>dorm.Single(z=>System.IO.Path.GetFileNameWithoutExtension(z.Path)==key)).ToArray();
        var before=comfort.Concat(shared).Concat(dorm).ToArray();
        var after=comfort.Where(z=>System.IO.Path.GetFileNameWithoutExtension(z.Path)!="Sofa").Concat(shared)
            .Concat(dorm.Where(z=>!shared.Contains(z))).ToArray();
        var a=Decode(before);var b=Decode(after);var skipped=Decode(comfort.Where(z=>System.IO.Path.GetFileNameWithoutExtension(z.Path)=="Sofa").Concat(shared).ToArray());
        if(a.V-b.V!=skipped.V||a.I-b.I!=skipped.I||a.Meshes-b.Meshes!=skipped.Meshes||a.Raw-b.Raw!=skipped.Raw)
            throw new InvalidOperationException("runtime resource accounting");
        Console.WriteLine($"Exact 0.1.1 stable room: {stable.Meshes} art batches, {stable.V} vertices, {stable.I/3} triangles.");
        Console.WriteLine($"Same post-fix room payloads, previous load path two homes: {a.Meshes} batches, {a.V} vertices, {a.I/3} triangles; optimized hidden-sofa removal and duplicate-furniture reuse {b.Meshes}, {b.V}, {b.I/3}.");
        Console.WriteLine($"Avoid {skipped.Meshes} unused/duplicated runtime mesh builds, {skipped.Raw} raw decode bytes. Same visible scene.");
        const int runs=12;var tm=new double[2,runs];var bytes=new long[2,runs];double checksum=0;
        for(int i=0;i<runs;i++)for(int order=0;order<2;order++)
        {
            int kind=(i+order)%2;long start=Stopwatch.GetTimestamp(),mem=GC.GetAllocatedBytesForCurrentThread();
            var stat=Decode(kind==0?before:after);
            bytes[kind,i]=GC.GetAllocatedBytesForCurrentThread()-mem;tm[kind,i]=Stopwatch.GetElapsedTime(start).TotalMilliseconds;checksum+=stat.Checksum;
        }
        double MedianTime(int k)=>Enumerable.Range(0,runs).Select(i=>tm[k,i]).OrderBy(v=>v).ElementAt(runs/2);
        long MedianBytes(int k)=>Enumerable.Range(0,runs).Select(i=>bytes[k,i]).OrderBy(v=>v).ElementAt(runs/2);
        if(MedianBytes(1)>=MedianBytes(0))throw new InvalidOperationException("expected fewer duplicated decoded arrays");
        Console.WriteLine($"Apartment CPU decoder only {runs} paired runs, before {MedianTime(0):F3}ms/{MedianBytes(0)} B after {MedianTime(1):F3}ms/{MedianBytes(1)} B; checksum {checksum:F2}. Native mesh upload/frame time not measured.");
    }
}
