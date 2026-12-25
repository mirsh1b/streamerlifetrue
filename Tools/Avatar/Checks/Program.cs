using StreamerLifeTrue;
using System.Numerics;
int checks=0;void Check(bool v,string message){checks++;if(!v)throw new Exception(message);}
void Reject(byte[] bytes,string name){try{StudioActorData.Parse(bytes);throw new Exception(name+" accepted");}catch(InvalidDataException){checks++;}catch(EndOfStreamException){checks++;}}
checks+=AlphaLayoutChecks.Run();
if(args.Length>=1&&args[0]=="--alpha-only")
{
    if(args.Length>1)checks+=AlphaLayoutChecks.RunPacked(args[1..]);
    Console.WriteLine($"PASS: {checks} synthetic-only STAC4/legacy coverage checks.");
    return 0;
}
checks+=PerformerMotionChecks.Run();
if(args.Length==1&&args[0]=="--motion-only"){Console.WriteLine($"PASS: {checks} shared motion checks.");return 0;}
bool neutralMaterial=args.Length>0&&args[0]=="--neutral-source-material";
if(neutralMaterial){if(args.Length!=2)throw new ArgumentException("Expected one locally prepared neutral file.");args=args[1..];}
foreach(string file in args)
{
    var bytes=File.ReadAllBytes(file);var data=StudioActorData.Parse(bytes);int triangles=0,vertices=0;
    if(neutralMaterial)
    {
        Check(bytes[4]==(byte)'4'&&data.Parts.Length==1,"pinned public mesh uses one bounded STAC4 surface");
        var part=data.Parts[0];Check(part.DoubleSided,"retain original neutral shirt fabric back-faces");
        Check(part.AlphaMode==StudioActorData.SurfaceAlpha.Opaque&&part.Alpha==null,"opaque authoring, no invented alpha plane");
        Check(part.NormalMap!=null&&part.SurfaceMap!=null,"do not drop original normal or physical maps");
    }
    var c=new Dictionary<string,Vector3>(StringComparer.OrdinalIgnoreCase);for(int i=0;i<data.Bones.Length;i++){
        var b=data.Bones[i];Check(b.Parent<i,"topological order");c.Add(b.Name,new Vector3(b.Pos[0],b.Pos[1],b.Pos[2]));
    }
    int completeFingers=0;
    foreach(string side in new[]{"Left","Right"})
        foreach(string finger in new[]{"Index","Middle","Ring","Pinky","Thumb"})
            if(c.ContainsKey(side+"Hand"+finger+"1")&&c.ContainsKey(side+"Hand"+finger+"2")&&c.ContainsKey(side+"Hand"+finger+"3"))completeFingers++;
    Console.WriteLine($"Actual complete finger chains: {completeFingers}; face bones present: "+data.Bones.Any(b=>b.Name.IndexOf("Jaw",StringComparison.OrdinalIgnoreCase)>=0||b.Name.IndexOf("Eye",StringComparison.OrdinalIgnoreCase)>=0));
    Check(c["Head"].Y>c["Hips"].Y+.30f,"head above chair");Check(c["LeftHand"].X<c["RightHand"].X,"sides not exchanged");
    foreach(var side in new[]{"Left","Right"}){float arm=Vector3.Distance(c[side+"Arm"],c[side+"ForeArm"])+Vector3.Distance(c[side+"ForeArm"],c[side+"Hand"]);Check(arm>.43f&&arm<.85f,"human arm reach");}
    foreach(bool right in new[]{false,true}){var hand=data.HandFrame(right);Check(hand!=null,"actual weighted hand geometry");
        float ankle=StudioDeskFit.GroundAnkleY(data,right);Check(ankle>.06&&ankle<.195,"real shoe sole determines ankle height");
        foreach(float pelvis in new[]{.62f,.695f}){var fitAtHeight=StudioDeskFit.Solve(data,pelvis);Check(fitAtHeight.LeftReach<1&&fitAtHeight.RightReach<1,"feet/chair corrections do not pull wrists out of reach");}
        Check(Math.Abs(hand.Axis.Length()-1)<.001&&Math.Abs(hand.Back.Length()-1)<.001&&Math.Abs(Vector3.Dot(hand.Axis,hand.Back))<.001,"palm coordinate frame");
        Check(hand.Length>.12&&hand.Length<.225&&hand.WristY>.775&&hand.WristY<.835,"supported keyboard/mouse contact");
        Check(hand.WristZ<-.195&&hand.WristZ>-.34,"wrist offset accounts for real finger length");
        Console.WriteLine($"Contact: hand {hand.Length:F3}m; wrist y {hand.WristY:F3} z {hand.WristZ:F3}.");}
    var fit=StudioDeskFit.Solve(data);Check(fit.Spine!=null,"torso root, independent of the bone naming convention");
    Check(fit.Slide>=0&&fit.Slide<=.105f&&fit.Pitch>=0&&fit.Pitch<=34f,"hips stay on chair");
    Check(fit.LeftReach>.65&&fit.LeftReach<=.96&&fit.RightReach>.65&&fit.RightReach<=.96,"keyboard and mouse reachable without locked elbows or stretching");
    Console.WriteLine($"Chair: {fit.Pitch:F1} deg forward, pelvis {fit.Slide:F3} m forward, arm reaches {fit.LeftReach:P0}/{fit.RightReach:P0}.");
    foreach(var p in data.Parts){Check(p.Vertices.Length==30*p.VertexCount,"vertex packet");Check(p.Triangles.Length==2*p.IndexCount,"index packet");bool sorted=true;for(int j=0;j<p.Vertices.Length;j+=30)for(int k=1;k<4;k++)sorted&=p.Vertices[j+26+k]<=p.Vertices[j+25+k];Check(sorted,"all four skinned joint/weight pairs descend");triangles+=p.IndexCount/3;vertices+=p.VertexCount;}
    foreach(bool right in new[]{false,true}){int extracted=0;foreach(var s in data.Parts){var ix=StudioHandSelection.Indices(data,s,right,out int wrist,out int elbow);Check(wrist>=0&&elbow>=0,"wrist found");extracted+=ix.Length/3;}Check(extracted>=100&&extracted<triangles/2,"Actual hand triangles only");Console.WriteLine((right?"R":"L")+" forearm: "+extracted+" triangles.");}
    bool alpha=bytes[4]=='4';bool pbr=alpha||bytes[4]=='3';
    if(pbr)
    {
        int surfaceHead=12;
        for(int i=0;i<data.Bones.Length;i++)surfaceHead+=1+bytes[surfaceHead]+14;
        bool any=false;foreach(var part in data.Parts){
            any|=part.NormalMap!=null||part.SurfaceMap!=null;
            Check(part.NormalMap==null||part.NormalMap.Length>4,"bounded optional normal");
            Check(part.SurfaceMap==null||part.SurfaceMap.Length>4,"bounded optional physical map");
        }
        Check(any||alpha,"STAC3 real PBR packet has at least one map; STAC4 coverage may have no PBR texture");
        var invalid=(byte[])bytes.Clone();BitConverter.GetBytes(int.MaxValue).CopyTo(invalid,surfaceHead+16);Reject(invalid,"oversized normal");
        invalid=(byte[])bytes.Clone();BitConverter.GetBytes(-1).CopyTo(invalid,surfaceHead+20);Reject(invalid,"negative surface length");
        int start=surfaceHead+(alpha?32:24)+data.Parts[0].Vertices.Length+data.Parts[0].Triangles.Length+data.Parts[0].Jpeg.Length;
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
