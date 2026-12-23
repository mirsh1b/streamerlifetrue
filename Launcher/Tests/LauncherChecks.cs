using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace StreamerLife.Launcher
{
    // Tests use inert fixtures created in one temporary directory. They never start a process or read user saves.
    internal static class LauncherChecks
    {
        static int count;
        static void Check(bool state,string text){if(!state)throw new Exception(text);Console.WriteLine("OK "+text);count++;}
        static void Bad(Action a,string label){try{a();}catch(InvalidDataException){Check(true,label);return;}throw new Exception(label);}
        sealed class Mock:HttpMessageHandler
        {
            public Func<Uri,HttpResponseMessage> Respond;
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct)
            {ct.ThrowIfCancellationRequested();return Task.FromResult(Respond(req.RequestUri));}
        }
        static HttpResponseMessage Reply(byte[] data)=>new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(data)};
        static HttpResponseMessage Redirect(string link){var r=new HttpResponseMessage(HttpStatusCode.Redirect);r.Headers.Location=new Uri(link);return r;}
        static Uri U(string token,string name)=>new Uri("https://github.com/"+Wire.Repo+"/releases/download/"+token+"/"+name);
        static byte[] Fixture(byte salt)
        {
            var bytes=new byte[512];bytes[0]=77;bytes[1]=90;bytes[0x3c]=128;bytes[128]=80;bytes[129]=69;
            bytes[132]=0x64;bytes[133]=0x86;bytes[152]=0x0b;bytes[153]=2;bytes[511]=salt;
            using(var file=new MemoryStream())
            {
                using(var zip=new ZipArchive(file,ZipArchiveMode.Create,true))
                    foreach(var name in new[]{Wire.Exe,"UnityPlayer.dll","StreamerLifeTrue_Data/globalgamemanagers"})
                        using(var output=zip.CreateEntry(name).Open())output.Write(bytes,0,bytes.Length);
                return file.ToArray();
            }
        }
        static ReleaseManifest Manifest(byte[] body,char revision)
        {
            string sha;using(var m=new MemoryStream(body))sha=ArchiveInstall.Hash(m);
            return new ReleaseManifest{Schema=1,Repo=Wire.Repo,Version="0.1."+revision,Commit=new string(revision,40),
                BuiltUtc="2026-12-23T12:00:00Z",Archive=Wire.Archive,Sha256=sha,Size=body.Length,EntryPoint=Wire.Exe};
        }
        static GitRelease Published(ReleaseManifest data,string tag)=>new GitRelease{Tag=tag,Published=data.BuiltUtc,Draft=false,Prerelease=false,
            Assets=new List<GitAsset>{
            new GitAsset{Name=Wire.Manifest,Url=U(tag,Wire.Manifest).ToString(),Size=Wire.Write(data).Length},
            new GitAsset{Name=Wire.Archive,Url=U(tag,Wire.Archive).ToString(),Size=data.Size,Digest="sha256:"+data.Sha256}}};
        static async Task<int> Main()
        {
            string scratch=Path.Combine(Path.GetTempPath(),"streamerlifetrue-tests-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(scratch);
            try
            {
                byte[] z1=Fixture(1),z2=Fixture(2);var man=Manifest(z1,'a');var rel=Published(man,"v1");
                byte[] official=z1;
                Func<Uri,HttpResponseMessage> good=u=>{
                    if(u.Host=="api.github.com")return Reply(Wire.Write(new[]{rel}));
                    if(u.AbsolutePath.EndsWith(Wire.Manifest))return Reply(Wire.Write(man));
                    if(u.Host=="github.com")return Redirect("https://release-assets.githubusercontent.com/github-production-release-asset/42/x?expires=1");
                    return Reply(official);};
                var mock=new Mock{Respond=good};
                var store=new InstallStore(scratch);
                using(var client=new ReleaseClient(mock))
                {
                    mock.Respond=u=>Reply(Encoding.UTF8.GetBytes("[]"));
                    Check(await client.Latest(default)==null,"no game releases is distinct from network error");
                    mock.Respond=u=>Reply(Wire.Write(new[]{new GitRelease{Tag="launcher-1",Assets=new List<GitAsset>()}}));
                    Check(await client.Latest(default)==null,"launcher-only release is not a game");
                    mock.Respond=good;var available=await client.Latest(default);
                    Check(available.Manifest.Commit==man.Commit,"pinned release manifest and digest accepted");
                    var one=await store.Update(available,client,null,null,default);
                    Check(one.Manifest.Commit==man.Commit && store.Current().Folder==one.Folder,"verified zip installed into isolated version");
                    Check(!Directory.EnumerateDirectories(scratch,".stage-*").Any(),"staging removed after success");
                    Check(!File.Exists(Path.Combine(scratch,"profile.json")),"updates do not create or overwrite career saves");
                    mock.Respond=u=>throw new HttpRequestException("offline");
                    try{await client.Latest(default);}catch(HttpRequestException){}
                    Check(store.Current().Exe==one.Exe,"offline old build remains playable");

                    mock.Respond=good;
                    man=Manifest(z2,'b');rel=Published(man,"v2");official=(byte[])z2.Clone();official[official.Length-1]^=1;
                    available=await client.Latest(default);
                    try{await store.Update(available,client,null,null,default);throw new Exception("checksum accepted");}catch(InvalidDataException){}
                    Check(store.Current().Folder==one.Folder,"bad SHA leaves installed version selected");
                    Check(!Directory.EnumerateDirectories(scratch,".stage-*").Any(),"failed download staging cleaned");
                    official=z2;var two=await store.Update(available,client,null,null,default);
                    Check(two.Folder!=one.Folder && File.Exists(one.Exe),"successful update retains previous version");
                    File.WriteAllText(Path.Combine(scratch,"current.json"),"malformed");
                    Check(store.Current().Folder==one.Folder,"torn pointer falls back to previous verified build");
                    mock.Respond=u=>u.Host=="api.github.com"?Reply(Wire.Write(new[]{rel})):Redirect("https://example.invalid/build");
                    try{await client.Latest(default);throw new Exception("untrusted redirect accepted");}catch(InvalidDataException){}
                    Check(true,"off-repository redirects rejected before follow");
                    rel.Assets[0].Url="https://github.com/elsewhere/no/releases/download/v2/"+Wire.Manifest;
                    mock.Respond=good;try{await client.Latest(default);throw new Exception("untrusted source accepted");}catch(InvalidDataException){}
                    Check(true,"asset must name exact repository");
                }
                foreach(string relative in new[]{"../outside","a/../outside","/root","C:/root","dir\\file","NUL.dll","safe/x:stream","COM2.txt","file. ","a//b"})
                    Bad(()=>ArchiveInstall.Relative(relative),"reject invalid Windows ZIP name: "+relative);
                Check(ArchiveInstall.Relative("StreamerLifeTrue_Data/Managed/System.dll")=="StreamerLifeTrue_Data/Managed/System.dll","normal managed game asset path");
                man.EntryPoint="../foreign.exe";Bad(()=>man.Validate(),"unapproved entry point rejected");
                Console.WriteLine(count+" checks passed; no Unity, Windows UI or executable launch simulated.");return 0;
            }
            finally{Directory.Delete(scratch,true);}
        }
    }
}
