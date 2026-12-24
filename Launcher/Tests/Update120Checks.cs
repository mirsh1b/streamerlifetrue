using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace StreamerLife.Launcher
{
    internal static partial class Update120Checks
    {
        static int count;
        static void Check(bool state,string note){if(!state)throw new Exception(note);count++;Console.WriteLine("OK "+note);}
        static void Reject(Action action,string note)
        {try{action();}catch(InvalidDataException){Check(true,note);return;}throw new Exception("Accepted "+note);}
        sealed class Mock:HttpMessageHandler
        {
            public Func<HttpRequestMessage,HttpResponseMessage> Respond;
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken token)
            {
                token.ThrowIfCancellationRequested();
                if(req.Headers.Authorization!=null)throw new Exception("Publisher tokens never belong in the client.");
                return Task.FromResult(Respond(req));
            }
        }
        static HttpResponseMessage Reply(byte[] data)=>new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(data)};
        static HttpResponseMessage Json(string text)=>Reply(Encoding.UTF8.GetBytes(text));
        static string Hash(byte[] bytes){using(var input=new MemoryStream(bytes,false))return ArchiveInstall.Hash(input);}
        static GitAsset Asset(string tag,string name,byte[] bytes)=>new GitAsset{Name=name,Url=ReleaseClient.TaggedAsset(tag,name).ToString(),Size=bytes.LongLength,Digest="sha256:"+Hash(bytes)};
        static ReleaseManifest Manifest(byte[] bytes,int index,bool launcher=false)=>new ReleaseManifest
        {
            Schema=1,Repo=Wire.Repo,Version=launcher?"1.2."+index:"0.1."+index,
            Commit=new string("abcdef"[index],40),BuiltUtc="2026-12-23T12:0"+index+":00Z",
            Archive=launcher?Wire.LauncherArchive:Wire.Archive,Sha256=Hash(bytes),Size=bytes.LongLength,EntryPoint=launcher?Wire.LauncherExe:Wire.Exe
        };
        static async Task<int> Main()
        {
            string root=Path.Combine(Path.GetTempPath(),"streamer-update-120-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                await PollChecks(root);
                await DeltaChecks(root);
                Console.WriteLine(count+" actual updater regression checks passed; no downloaded PE executed.");
                return 0;
            }
            finally{Directory.Delete(root,true);}
        }
    }
}
