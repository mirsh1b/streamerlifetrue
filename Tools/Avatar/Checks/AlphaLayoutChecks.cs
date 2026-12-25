using System;
using System.IO;
using System.Linq;
using StreamerLifeTrue;

// Synthetic-only data packets. No local user models, actual likenesses or downloaded assets.
internal static class AlphaLayoutChecks
{
    static readonly byte[] Pattern={0,32,128,254, 255,192,64,0, 12,80,160,240, 3,14,155,253};
    static readonly byte[] Half={0,16,64,127, 128,96,32,0, 6,40,80,120, 2,7,78,126};
    static int count;
    static void Check(bool condition,string message){count++;if(!condition)throw new InvalidDataException(message);}
    static void Reject(byte[] bytes,string message)
    {
        try{StudioActorData.Parse(bytes);}catch(InvalidDataException){count++;return;}catch(EndOfStreamException){count++;return;}
        throw new InvalidOperationException("Accepted "+message);
    }
    // Minimal SOF segment is enough for a format-validator unit test. Real JPEG
    // data are exercised separately by check_alpha_roundtrip.py and Unity material tests.
    static byte[] JpegHeader()=>new byte[]{255,216,255,192,0,11,8,0,4,0,4,1,1,17,0,255,217};
    static byte[] Packet(int version,byte mode=0,byte sides=0,ushort cutoff=0,byte[] plane=null,int? size=null)
    {
        using var stream=new MemoryStream();using var w=new BinaryWriter(stream);
        w.Write(System.Text.Encoding.ASCII.GetBytes($"STAC{version}\r\n\0"));w.Write((ushort)6);w.Write((ushort)1);
        string[] names={"Hips","Head","LeftArm","RightArm","LeftFoot","RightFoot"};
        for(int i=0;i<names.Length;i++)
        {
            var name=System.Text.Encoding.ASCII.GetBytes(names[i]);w.Write((byte)name.Length);w.Write(name);w.Write((short)(i==0?-1:0));
            w.Write(0f);w.Write(i*.1f);w.Write(0f);
        }
        var jpeg=JpegHeader();w.Write(3);w.Write(3);w.Write((ushort)4);w.Write((ushort)4);w.Write(jpeg.Length);
        if(version>=3){w.Write(0);w.Write(0);}
        if(version==4){w.Write(mode);w.Write(sides);w.Write(cutoff);w.Write(size??plane?.Length??0);}
        var vertex=new byte[90];for(int i=0;i<3;i++)vertex[i*30+26]=255;
        w.Write(vertex);w.Write(new byte[]{0,0,1,0,2,0});w.Write(jpeg);
        if(plane!=null)w.Write(plane);
        return stream.ToArray();
    }
    internal static int Run()
    {
        count=0;
        foreach(int version in new[]{2,3,4})
        {
            var part=StudioActorData.Parse(Packet(version)).Parts.Single();
            Check(part.Alpha==null&&part.AlphaMode==StudioActorData.SurfaceAlpha.Opaque&&!part.DoubleSided,$"STAC{version} opaque defaults");
        }
        foreach(byte mode in new byte[]{1,2})
        {
            var part=StudioActorData.Parse(Packet(4,mode,1,16384,Pattern)).Parts.Single();
            Check((byte)part.AlphaMode==mode&&part.DoubleSided&&part.AlphaCutoff==16384,"surface coverage metadata");
            Check(part.Alpha.SequenceEqual(Pattern),"exact top-down bytes survive");
            Check(StudioActorData.Parse(Packet(4,mode)).Parts.Single().Alpha==null,"implicit all-255 plane permitted");
        }
        Check(StudioActorData.Parse(Packet(4,0,1)).Parts.Single().DoubleSided,"opaque double sided allowed");
        Reject(Packet(4,3,0,0,Pattern),"unknown alpha mode");
        Reject(Packet(4,2,2,0,Pattern),"invalid sidedness");
        Reject(Packet(4,0,0,0,Pattern),"opaque extra plane");
        Reject(Packet(4,1,0,0,Pattern,15),"wrong alpha byte count");
        Reject(Packet(4,2,0,0,null,16),"missing plane");
        Reject(Packet(4,2,0,0,Pattern,-1),"negative alpha bytes");
        Reject(Packet(4,2,0,0,Pattern,int.MaxValue),"oversized alpha");
        Reject(Packet(4,2,0,0,Pattern)[..^1],"truncated coverage");
        Reject(Packet(4,2,0,0,Pattern).Concat(new byte[]{0}).ToArray(),"trailing coverage");
        Reject(new byte[StudioActorData.MaxBytes+1],"bounded packet");
        // Real temporary files with synthetic STAC4 bytes. No caller path, user model,
        // PlayerPrefs, capture or network. Normal play chooses portable/standalone
        // path; evidence opts out before it can resolve even an invalid provided root.
        string root=Path.Combine(Path.GetTempPath(),"stl-actor-fixture-"+Guid.NewGuid().ToString("N"));
        string data=Path.Combine(root,"Game","StreamerLifeTrue_Data"),save=Path.Combine(root,"Save");
        string portable=Path.Combine(save,"Avatar","Presenter.studioactor"),ordinary=Path.Combine(root,"Game","Avatar","Presenter.studioactor");
        try
        {
            Directory.CreateDirectory(data);Directory.CreateDirectory(Path.GetDirectoryName(portable));Directory.CreateDirectory(Path.GetDirectoryName(ordinary));
            File.WriteAllBytes(portable,Packet(4,2,1,0,Pattern));File.WriteAllBytes(ordinary,Packet(4,1,0,16384,Half));
            var p=StudioAvatarPath.ForNormalPlay(new[]{"-streamerSaveRoot",save},data);
            var q=StudioAvatarPath.ForNormalPlay(Array.Empty<string>(),data);
            Check(p==portable&&q==ordinary,"normal game resolves exactly adjacent Save or local standalone avatar");
            var blend=StudioActorData.Parse(File.ReadAllBytes(p)).Parts.Single();
            var mask=StudioActorData.Parse(File.ReadAllBytes(q)).Parts.Single();
            Check(blend.AlphaMode==StudioActorData.SurfaceAlpha.Blend&&blend.Alpha.SequenceEqual(Pattern)&&blend.DoubleSided,"exact portable file parses STAC4 blended RGBA");
            Check(mask.AlphaMode==StudioActorData.SurfaceAlpha.Mask&&mask.Alpha.SequenceEqual(Half)&&!mask.DoubleSided,"standalone file independent of portable one");
            foreach(string probe in new[]{"-probeApartmentPlayer","-probeStreamerApartment","-probeStreamerDesktop","-probeBrandStorage","-probePortableCareer","-probeVirtualEntertainment","-probeStreamerEntertainment"})
                Check(StudioAvatarPath.ForNormalPlay(new[]{"-streamerSaveRoot",save,probe},data)==null,"diagnostics bypass BOTH installed likeness files "+probe);
        }
        finally{if(Directory.Exists(root))Directory.Delete(root,true);}
        return count;
    }
    internal static int RunPacked(string[] paths)
    {
        count=0;
        if(paths.Length!=5)throw new ArgumentException("Expected synthetic legacy2, legacy3, opaque4, mask4 and blend4 packets.");
        for(int i=0;i<paths.Length;i++)
        {
            var source=File.ReadAllBytes(paths[i]);var part=StudioActorData.Parse(source).Parts.Single();
            Check(source[4]==(i==0?'2':i==1?'3':'4'),"actual packer format");
            Check(part.Width==4&&part.Height==4&&part.VertexCount==3&&part.IndexCount==3,"actual synthetic packet dimensions");
            Check((part.NormalMap!=null)==(i!=0)&&(part.SurfaceMap!=null)==(i!=0),"legacy or actual PBR maps");
            Check((byte)part.AlphaMode==(i<3?0:i-2),"actual packer coverage mode");
            Check(part.DoubleSided==(i>=2),"actual packer sidedness");
            if(i<3)Check(part.Alpha==null,"opaque planes absent");
            else Check(part.Alpha.SequenceEqual(i==3?Pattern:Half),"actual GLB image alpha/linear factor, no JPEG loss");
            Check(part.AlphaCutoff==(i==3?16384:0),"glTF mask threshold");
        }
        return count;
    }
}
