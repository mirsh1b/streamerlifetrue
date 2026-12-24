using StreamerLifeTrue;
using System.Numerics;
int checks=0;void Check(bool v,string message){checks++;if(!v)throw new Exception(message);}
void Reject(byte[] bytes,string name){try{StudioActorData.Parse(bytes);throw new Exception(name+" accepted");}catch(InvalidDataException){checks++;}catch(EndOfStreamException){checks++;}}
foreach(string file in args)
{
    var bytes=File.ReadAllBytes(file);var data=StudioActorData.Parse(bytes);int triangles=0,vertices=0;
    var c=new Dictionary<string,Vector3>(StringComparer.OrdinalIgnoreCase);for(int i=0;i<data.Bones.Length;i++){
        var b=data.Bones[i];Check(b.Parent<i,"topological order");c.Add(b.Name,new Vector3(b.Pos[0],b.Pos[1],b.Pos[2]));
    }
    Check(c["Head"].Y>c["Hips"].Y+.30f,"head above chair");Check(c["LeftHand"].X<c["RightHand"].X,"sides not exchanged");
    foreach(var side in new[]{"Left","Right"}){float arm=Vector3.Distance(c[side+"Arm"],c[side+"ForeArm"])+Vector3.Distance(c[side+"ForeArm"],c[side+"Hand"]);Check(arm>.43f&&arm<.85f,"human arm reach");}
    foreach(var p in data.Parts){Check(p.Vertices.Length==30*p.VertexCount,"vertex packet");Check(p.Triangles.Length==2*p.IndexCount,"index packet");triangles+=p.IndexCount/3;vertices+=p.VertexCount;}
    foreach(bool right in new[]{false,true}){int extracted=0;foreach(var s in data.Parts){var ix=StudioHandSelection.Indices(data,s,right,out int wrist,out int elbow);Check(wrist>=0&&elbow>=0,"wrist found");extracted+=ix.Length/3;}Check(extracted>=100&&extracted<triangles/2,"Actual hand triangles only");Console.WriteLine((right?"R":"L")+" forearm: "+extracted+" triangles.");}
    bool pbr=bytes[4]=='3';
    if(pbr)
    {
        int surfaceHead=12;
        for(int i=0;i<data.Bones.Length;i++)surfaceHead+=1+bytes[surfaceHead]+14;
        bool any=false;foreach(var part in data.Parts){
            any|=part.NormalMap!=null||part.SurfaceMap!=null;
            Check(part.NormalMap==null||part.NormalMap.Length>4,"bounded optional normal");
            Check(part.SurfaceMap==null||part.SurfaceMap.Length>4,"bounded optional physical map");
        }
        Check(any,"real PBR packet has at least one map");
        var invalid=(byte[])bytes.Clone();BitConverter.GetBytes(int.MaxValue).CopyTo(invalid,surfaceHead+16);Reject(invalid,"oversized normal");
        invalid=(byte[])bytes.Clone();BitConverter.GetBytes(-1).CopyTo(invalid,surfaceHead+20);Reject(invalid,"negative surface length");
        int start=surfaceHead+24+data.Parts[0].Vertices.Length+data.Parts[0].Triangles.Length+data.Parts[0].Jpeg.Length;
        if(data.Parts[0].NormalMap!=null){invalid=(byte[])bytes.Clone();invalid[start]=0;Reject(invalid,"non-JPEG normal");}
        if(data.Parts[0].SurfaceMap!=null){invalid=(byte[])bytes.Clone();invalid[start+(data.Parts[0].NormalMap?.Length??0)]=0;Reject(invalid,"non-JPEG surface");}
        Console.WriteLine("Retained maps: "+data.Parts.Count(p=>p.NormalMap!=null)+" normal, "+data.Parts.Count(p=>p.SurfaceMap!=null)+" physical.");
    }
    var truncated=bytes[..^1];Reject(truncated,"truncation");var wrong=(byte[])bytes.Clone();wrong[0]^=1;Reject(wrong,"wrong signature");
    var count=(byte[])bytes.Clone();count[8]=255;count[9]=255;Reject(count,"unbounded skeleton");Reject(new byte[StudioActorData.MaxBytes+1],"max file");
    var extra=new byte[bytes.Length+1];Array.Copy(bytes,extra,bytes.Length);Reject(extra,"trailing data");
    Console.WriteLine($"{Path.GetFileName(file)}: {data.Bones.Length} joints, {data.Parts.Length} skinned surfaces, {vertices} vertices, {triangles} triangles.");
}
if(args.Length==0){Console.Error.WriteLine("Pass one or more privately selected .studioactor paths or the neutral sample.");return 2;}
Console.WriteLine($"PASS: {checks} data/rig checks. No native rendering claimed.");return 0;
