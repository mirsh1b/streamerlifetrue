using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using StreamerLifeTrue;

internal static class ArenaArchitectureTests
{
    internal static void Run(string export)
    {
        for(int t=0;t<6;t++){
            var model=new ContourArchitecture(new ContourMap(t));var colors=new HashSet<int>();
            if(model.Faces.Count<300||model.Faces.Count>7000)throw new Exception("Court geometry budget: "+t);
            var counts=new int[4];
            foreach(var q in model.Faces){
                counts[(int)q.Surface]++;
                var u=q.B-q.A;var v=q.C-q.A;var w=q.D-q.A;
                double n=u.Dot(u)*v.Dot(v)-u.Dot(v)*u.Dot(v);
                double n2=v.Dot(v)*w.Dot(w)-v.Dot(w)*v.Dot(w);
                if(!double.IsFinite(n)||!double.IsFinite(n2)||n<=1e-14||n2<=1e-14||q.Color<0||q.Color>0xffffff)throw new Exception("Degenerate court face "+t);
                colors.Add(q.Color);
            }
            if(counts[0]<20 || counts[1]<6 || counts[2]<30 || counts[3]<100)throw new Exception("Missing physical material batch "+t);
            if(colors.Count<30||colors.Count>255)throw new Exception("Court palette: "+t);
            Console.WriteLine("Court "+t+": "+model.Faces.Count*2+" triangles / "+colors.Count+" inks / 4 material batches on 1 static mesh.");
            if(t==0&&export!=null)Export(model,export);
        }
    }
    private static void Export(ContourArchitecture model,string path)
    {
        // Opt-in source-geometry diagnostic: no user saves, no captured gameplay, no frame claims.
        var text=new StringBuilder();text.AppendLine(model.Sky.ToString("X6"));
        foreach(var q in model.Faces){
            text.Append(q.Color.ToString("X6"));
            foreach(var v in new[]{q.A,q.B,q.C,q.D}){
                foreach(var k in new[]{v.X,v.Y,v.Z}){text.Append(' ');text.Append(k.ToString("R",CultureInfo.InvariantCulture));}
            }
            text.AppendLine();
        }
        File.WriteAllText(path,text.ToString());
    }
}
