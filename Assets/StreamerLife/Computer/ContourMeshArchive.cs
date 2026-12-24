using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace StreamerLifeTrue
{
    // Pure decoder of the checked, embedded fictional arena art. Keep the author archive
    // intact; skip only records which the current renderer provably never instantiates.
    internal static class ContourMeshArchive
    {
        internal sealed class Part
        {
            internal string Key;
            internal float[] Vertices;  // XYZ, normal XYZ, UV for each authored vertex
            internal int[] Indices;
            internal int VertexCount=>Vertices.Length/8;
        }
        internal static bool UsedByLiveStage(string name)=>name=="emitter"||name=="baffle";
        internal static Part[] Decode(byte[] bytes,bool keepRetired=false,bool buffered=true)
        {
            if(bytes==null||bytes.Length==0)throw new InvalidDataException("Missing court pack.");
            using var raw=new MemoryStream(bytes,false);
            using var zip=new GZipStream(raw,CompressionMode.Decompress);
            using Stream stream=buffered?new BufferedStream(zip,32*1024):zip;
            using var reader=new BinaryReader(stream,Encoding.ASCII,true);
            if(reader.ReadUInt32()!=0x52544e43u||reader.ReadUInt16()!=1)throw new InvalidDataException("Invalid court art.");
            int count=reader.ReadUInt16();if(count!=11)throw new InvalidDataException("Incomplete court art.");
            var names=new HashSet<string>(StringComparer.Ordinal);
            var kept=new Part[keepRetired?count:2];int written=0;
            byte[] skip=keepRetired?null:new byte[4096];
            for(int i=0;i<count;i++)
            {
                int keylen=reader.ReadByte();
                if(keylen<1||keylen>48)throw new InvalidDataException("Invalid court mesh key.");
                var key=Encoding.ASCII.GetString(reader.ReadBytes(keylen));
                if(key.Length!=keylen||!names.Add(key))throw new InvalidDataException("Duplicate court art key.");
                int n=reader.ReadInt32(),ix=reader.ReadInt32();
                if(n<3||n>16000||ix<3||ix>65535||ix%3!=0)throw new InvalidDataException("Invalid court mesh size.");
                bool retain=keepRetired||UsedByLiveStage(key);
                var vertices=retain?new float[n*8]:null;
                if(retain)
                    for(int j=0;j<vertices.Length;j++)vertices[j]=reader.ReadSingle();
                else
                {
                    // Do not allocate an array for meshes retired by the visual redesign.
                    int remaining=n*32;
                    while(remaining>0){int read=reader.Read(skip,0,Math.Min(remaining,skip.Length));if(read<=0)throw new EndOfStreamException();remaining-=read;}
                }
                var indices=retain?new int[ix]:null;
                // All archived triangle references remain validated, even in retired models.
                for(int j=0;j<ix;j++){int v=reader.ReadUInt16();if(v>=n)throw new InvalidDataException("Invalid court triangle.");if(retain)indices[j]=v;}
                if(retain){if(written>=kept.Length)throw new InvalidDataException("Unexpected retained mesh.");kept[written++]=new Part{Key=key,Vertices=vertices,Indices=indices};}
            }
            if(written!=kept.Length||stream.ReadByte()!=-1)throw new InvalidDataException("Incomplete or trailing court art.");
            return kept;
        }
    }
}
