using System;
using System.IO;
using System.Text;

namespace StreamerLifeTrue
{
    // Small, data-only format. No paths/references inside the data, asset bundles, scripts or GLB loaders.
    internal sealed class StudioActorData
    {
        internal const int MaxBytes=12_000_000;
        internal sealed class Joint { public string Name; public int Parent; public float[] Pos; }
        internal enum SurfaceAlpha : byte { Opaque=0,Mask=1,Blend=2 }
        internal sealed class Surface
        {
            public int VertexCount,IndexCount,Width,Height;public byte[] Vertices,Triangles,Jpeg,NormalMap,SurfaceMap;
            // STAC4 only: raw unsigned alpha rows in source-image top-down order.
            // STAC2/3 default to regular opaque, single-sided materials.
            public SurfaceAlpha AlphaMode;
            public bool DoubleSided;
            public ushort AlphaCutoff;
            public byte[] Alpha;
        }
        public Joint[] Bones;public Surface[] Parts;
        StudioHandFrame leftHand,rightHand;bool handsMeasured;
        internal StudioHandFrame HandFrame(bool right){
            if(!handsMeasured){leftHand=StudioHandFrame.Measure(this,false);rightHand=StudioHandFrame.Measure(this,true);handsMeasured=true;}
            return right?rightHand:leftHand;
        }
        static InvalidDataException Invalid()=>new InvalidDataException("Invalid studio character data.");
        static byte[] Read(BinaryReader b,int n) {var v=b.ReadBytes(n);if(v.Length!=n)throw Invalid();return v;}
        static float Coord(BinaryReader b){float f=b.ReadSingle();if(float.IsNaN(f)||float.IsInfinity(f)||Math.Abs(f)>4)throw Invalid();return f;}
        internal static StudioActorData Parse(byte[] bytes)
        {
            if(bytes==null||bytes.Length<24||bytes.Length>MaxBytes)throw Invalid();
            using var stream=new MemoryStream(bytes,false);using var b=new BinaryReader(stream);
            string header=Encoding.ASCII.GetString(Read(b,8));
            bool alpha=header=="STAC4\r\n\0";
            bool pbr=alpha||header=="STAC3\r\n\0";
            if(!pbr&&header!="STAC2\r\n\0")throw Invalid();
            int nb=b.ReadUInt16(),np=b.ReadUInt16();if(nb<6||nb>128||np<1||np>16)throw Invalid();
            var d=new StudioActorData{Bones=new Joint[nb],Parts=new Surface[np]};int count=0,indexTotal=0,roots=0;
            var names=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for(int i=0;i<nb;i++){
                int n=b.ReadByte();if(n==0||n>60)throw Invalid();
                var source=Read(b,n);foreach(byte c in source)if(c<32||c>126)throw Invalid();
                var name=Encoding.ASCII.GetString(source);int parent=b.ReadInt16();
                if(parent>=i||parent< -1||!names.Add(name))throw Invalid();if(parent<0)roots++;
                d.Bones[i]=new Joint{Name=name,Parent=parent,Pos=new[]{Coord(b),Coord(b),Coord(b)}};
            }
            if(roots!=1||!names.Contains("Hips")||!names.Contains("Head"))throw Invalid();
            for(int i=0;i<np;i++){
                var s=new Surface{VertexCount=b.ReadInt32(),IndexCount=b.ReadInt32(),Width=b.ReadUInt16(),Height=b.ReadUInt16()};int jpeg=b.ReadInt32();
                int normal=pbr?b.ReadInt32():0,surface=pbr?b.ReadInt32():0,alphaBytes=0;
                if(alpha)
                {
                    byte mode=b.ReadByte(),sides=b.ReadByte();
                    if(mode>(byte)SurfaceAlpha.Blend||sides>1)throw Invalid();
                    s.AlphaMode=(SurfaceAlpha)mode;s.DoubleSided=sides==1;
                    s.AlphaCutoff=b.ReadUInt16();alphaBytes=b.ReadInt32();
                    // An absent alpha plane is implicitly all 255; an opaque surface
                    // must not smuggle unused data. A non-empty plane is exactly one
                    // byte per actual, bounded JPEG pixel, never compressed or executable.
                    if(alphaBytes<0||(s.AlphaMode==SurfaceAlpha.Opaque&&alphaBytes!=0)||
                       (alphaBytes!=0&&(long)alphaBytes!=(long)s.Width*s.Height))throw Invalid();
                }
                if(normal<0||normal>1600000||surface<0||surface>1600000)throw Invalid();
                if(s.VertexCount<3||s.VertexCount>65535||s.IndexCount<3||s.IndexCount>330000||s.IndexCount%3!=0||s.Width<1||s.Height<1||s.Width>1024||s.Height>1024||jpeg<4||jpeg>1600000)throw Invalid();
                count+=s.VertexCount;indexTotal+=s.IndexCount;
                if(count>100000||indexTotal>330000||30L*s.VertexCount+2L*s.IndexCount+jpeg+normal+surface+alphaBytes>stream.Length-stream.Position)throw Invalid();
                s.Vertices=Read(b,30*s.VertexCount);s.Triangles=Read(b,2*s.IndexCount);s.Jpeg=Read(b,jpeg);
                if(normal>0)s.NormalMap=Read(b,normal);if(surface>0)s.SurfaceMap=Read(b,surface);
                if(alphaBytes>0)s.Alpha=Read(b,alphaBytes);
                using var v=new BinaryReader(new MemoryStream(s.Vertices,false));
                for(int j=0;j<s.VertexCount;j++){
                    Coord(v);Coord(v);Coord(v);v.BaseStream.Position+=10;
                    for(int k=0;k<4;k++)if(v.ReadByte()>=nb)throw Invalid();
                    int sum=0;for(int k=0;k<4;k++)sum+=v.ReadByte();if(sum!=255)throw Invalid();
                    // Unity expects descending influences. Some valid sources differ on a near-tie
                    // after 8-bit quantisation; swap joint/weight pairs together, never the balance.
                    int o=j*30;for(int k=1;k<4;k++)for(int a=k;a>0&&s.Vertices[o+26+a]>s.Vertices[o+25+a];a--){
                        byte w=s.Vertices[o+26+a],bone=s.Vertices[o+22+a];
                        s.Vertices[o+26+a]=s.Vertices[o+25+a];s.Vertices[o+22+a]=s.Vertices[o+21+a];
                        s.Vertices[o+25+a]=w;s.Vertices[o+21+a]=bone;}
                }
                for(int j=0;j<s.Triangles.Length;j+=2)if((s.Triangles[j]|s.Triangles[j+1]<<8)>=s.VertexCount)throw Invalid();
                if(!JpegMatches(s.Jpeg,s.Width,s.Height)||
                   (s.NormalMap!=null&&!JpegMatches(s.NormalMap,s.Width,s.Height))||
                   (s.SurfaceMap!=null&&!JpegMatches(s.SurfaceMap,s.Width,s.Height)))throw Invalid();
                d.Parts[i]=s;
            }
            if(stream.Position!=stream.Length)throw Invalid();return d;
        }
        // Verify actual resolution of a supported baseline/progressive JPEG *before* calling a native image decoder.
        static bool JpegMatches(byte[] a,int width,int height)
        {
            if(a.Length<6||a[0]!=255||a[1]!=216)return false;
            for(int p=2;p<a.Length;)
            {
                if(a[p++]!=255)return false;while(p<a.Length&&a[p]==255)p++;
                if(p+3>a.Length)return false;int marker=a[p++];if(marker==0xD9||marker==0xDA)return false;
                int n=a[p]<<8|a[p+1];if(n<2||p+n>a.Length)return false;
                if(marker==0xC0||marker==0xC2)
                    return n>=11&&a[p+2]==8&&((a[p+3]<<8|a[p+4])==height)&&((a[p+5]<<8|a[p+6])==width);
                p+=n;
            }
            return false;
        }
    }
}
