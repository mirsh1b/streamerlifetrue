using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Text;

namespace StreamerLife.Launcher
{
    // Simulated transport, actual downloaded immutable 0.1.0/0.1.1 archives and published
    // 0.1.0→0.1.1 patch bytes. No PE execution, network mutation or actual Windows consent.
    internal static class FallbackReliabilityChecks
    {
        const string BaseTag="game-0.1.0",TargetTag="game-0.1.1";
        static int count;
        static void Check(bool ok,string name)
        {
            if(!ok)throw new Exception(name);
            count++;Console.WriteLine("OK "+name);
        }
        static string Hash(string path){using(var f=File.OpenRead(path))return ArchiveInstall.Hash(f);}
        static string Now(DateTime date)=>date.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ");
        static HttpResponseMessage Reply(byte[] bytes)=>new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(bytes)};
        static HttpResponseMessage FileReply(string path)=>new HttpResponseMessage(HttpStatusCode.OK){Content=new StreamContent(File.OpenRead(path))};
        static GitAsset Asset(string tag,string name,string file)=>new GitAsset{Name=name,Url=ReleaseClient.TaggedAsset(tag,name).AbsoluteUri,
            Size=new FileInfo(file).Length,Digest="sha256:"+Hash(file)};
        sealed class Server:HttpMessageHandler
        {
            public readonly Dictionary<string,string> Files=new Dictionary<string,string>();
            public readonly List<string> Requests=new List<string>();
            public readonly GitRelease Basis,Target;
            public readonly GitAsset FullAsset,Descriptor,Index,Meta,Patch;
            public readonly DateTime Time=DateTime.UtcNow;
            public bool Signal,RejectDescriptor,RejectTargetOnce,Draft,Prerelease;
            public int PatchStatus,IndexStatus,MetaStatus;
            public bool IncludeTarget=true;
            public List<GitAsset> Advertised;
            public Server(string basis,string target,string patch)
            {
                GitAsset Add(string tag,string name,string dir)
                {
                    string path=Path.Combine(dir,name);
                    var a=Asset(tag,name,path);
                    Files.Add(a.Url,path);return a;
                }
                Basis=new GitRelease{Tag=BaseTag,Published=Now(Time.AddDays(-2)),Assets=new List<GitAsset>{
                    Add(BaseTag,Wire.Manifest,basis),Add(BaseTag,Wire.Archive,basis)}};
                FullAsset=Add(TargetTag,Wire.Archive,target);Descriptor=Add(TargetTag,Wire.Manifest,target);
                Index=Add(TargetTag,Wire.FilesManifest,patch);Meta=Add(TargetTag,Wire.PatchManifest,patch);Patch=Add(TargetTag,Wire.PatchArchive,patch);
                Advertised=Complete();
                Target=new GitRelease{Tag=TargetTag,Published=Now(Time),Assets=Advertised};
            }
            public List<GitAsset> Complete()=>new List<GitAsset>{FullAsset,Descriptor,Index,Meta,Patch};
            public List<GitAsset> FullOnly()=>new List<GitAsset>{FullAsset,Descriptor};
            int Count(string name)=>Requests.Count(x=>x.EndsWith("/"+name,StringComparison.Ordinal));
            public int FullRequests=>Requests.Count(x=>x==FullAsset.Url);
            public int PatchRequests=>Count(Wire.PatchArchive);
            public int RestRequests=>Requests.Count(x=>x.StartsWith("https://api.github.com/",StringComparison.Ordinal));
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken token)
            {
                token.ThrowIfCancellationRequested();
                if(req.Headers.Authorization!=null)throw new Exception("Unexpected client token");
                string url=req.RequestUri.AbsoluteUri;
                Requests.Add(url);
                HttpResponseMessage result;
                if(req.RequestUri.Host=="raw.githubusercontent.com")
                    result=Signal?Reply(Encoding.UTF8.GetBytes("{\"schemaVersion\":1,\"repo\":\""+Wire.Repo+"\",\"gameTag\":\""+TargetTag+"\"}")):
                        new HttpResponseMessage(HttpStatusCode.NotFound);
                else if(req.RequestUri.Host=="api.github.com")
                {
                    Target.Draft=Draft;Target.Prerelease=Prerelease;Target.Assets=Advertised;
                    result=Reply(Wire.Write(IncludeTarget?new[]{Target,Basis}:new[]{Basis}));
                    result.Headers.ETag=new System.Net.Http.Headers.EntityTagHeaderValue("\"index\"");
                }
                else if(url==Descriptor.Url&&(RejectDescriptor||RejectTargetOnce))
                {
                    RejectTargetOnce=false;result=new HttpResponseMessage(HttpStatusCode.NotFound);
                }
                else
                {
                    int code=url==Patch.Url?PatchStatus:url==Index.Url?IndexStatus:url==Meta.Url?MetaStatus:0;
                    if(code>0){result=new HttpResponseMessage((HttpStatusCode)code);if(code==429)result.Headers.RetryAfter=new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromMinutes(2));}
                    else result=Files.TryGetValue(url,out var file)?FileReply(file):new HttpResponseMessage(HttpStatusCode.NotFound);
                }
                return Task.FromResult(result);
            }
        }
        static async Task Pending(Func<Task> action,string note)
        {
            try{await action();}catch(OptionalPatchPending){Check(true,note);return;}
            throw new Exception("Expected bounded defer: "+note);
        }
        static void SameInstalled(InstallStore store,string path,ReleaseManifest basis,string save,string saveHash)
        {
            var found=store.Current();
            Check(found!=null&&found.Exe==path&&found.Manifest.Sha256==basis.Sha256&&File.Exists(found.Exe),
                "old verified stable Play target retained");
            Check(Hash(save)==saveHash,"portable save bytes unchanged");
        }
        static ReleaseManifest Self(char id,string version)=>new ReleaseManifest{Schema=1,Repo=Wire.Repo,Version=version,
            Commit=new string(id,40),Sha256=new string(id,64),Size=1234,BuiltUtc="2026-12-23T12:00:00Z",
            Archive=Wire.LauncherArchive,EntryPoint=Wire.LauncherExe};
        static async Task<int> Main(string[] a)
        {
            if(a.Length!=3)throw new ArgumentException("Expected official 0.1.0 pair, official 0.1.1 pair, and verified official delta dirs");
            string root=Path.Combine(Path.GetTempPath(),"streamer-fallback-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            Server New()=>new Server(a[0],a[1],a[2]);
            try
            {
                ReleaseManifest basis=Wire.Read<ReleaseManifest>(File.ReadAllBytes(Path.Combine(a[0],Wire.Manifest)));
                ReleaseManifest target=Wire.Read<ReleaseManifest>(File.ReadAllBytes(Path.Combine(a[1],Wire.Manifest)));
                Check(basis.Version=="0.1.0"&&basis.Sha256=="559e75dd93c569440e0c5aa3c71f6735bed23c6b00b57baf239b7b5bd155b520"&&
                    target.Version=="0.1.1"&&target.Sha256=="8a2cb5714baa647fbf923b4a0d73e253891f738ac9439f0afff7925d656a570d",
                    "exact immutable public base and target identities");
                Check(Hash(Path.Combine(a[0],Wire.Archive))==basis.Sha256&&Hash(Path.Combine(a[1],Wire.Archive))==target.Sha256,"actual entire release ZIP bytes");
                var layout=new PortableGameDirectory(root);var store=new InstallStore(layout,()=>false);
                Directory.CreateDirectory(layout.Save);
                string save=Path.Combine(layout.Save,"career.json");
                File.WriteAllText(save,"isolated fixture: retained career + ledger");string saveHash=Hash(save);
                var server=New();server.Draft=true;
                using(var client=new ReleaseClient(server))
                {
                    var pair=await client.PollLatest(default);
                    Check(pair.Game.Manifest.Sha256==basis.Sha256&&server.RestRequests==1,"missing signal, REST draft target is ignored");
                    var first=await store.Update(pair.Game,client,null,null,default);
                    Check(first.Manifest.Sha256==basis.Sha256&&first.Exe==Path.Combine(layout.Live,Wire.Exe),"actual verified base installed at stable Game exe");
                    string exe=first.Exe;int prior=server.Requests.Count;
                    await store.Update(pair.Game,client,null,null,default);
                    Check(server.Requests.Count==prior,"same base triggers zero download/metadata requests");
                    SameInstalled(store,exe,basis,save,saveHash);
                }
                var oldExe=store.Current().Exe;
                server=New();server.Prerelease=true;
                using(var client=new ReleaseClient(server))
                    Check((await client.PollLatest(default)).Game.Manifest.Sha256==basis.Sha256,"prerelease never becomes stable offered game");
                server=New();server.Advertised=new List<GitAsset>{server.FullAsset};
                using(var client=new ReleaseClient(server))
                    Check((await client.PollLatest(default)).Game.Manifest.Sha256==basis.Sha256,"incomplete mandatory asset list ignored");
                server=New();server.RejectDescriptor=true;
                using(var client=new ReleaseClient(server))
                {
                    Check((await client.PollLatest(default)).Game.Manifest.Sha256==basis.Sha256,"unavailable advertised mandatory descriptor retains verified prior release");
                    server.RejectDescriptor=false;
                    Check((await client.PollLatest(default)).Game.Manifest.Sha256==target.Sha256,"same conditional list retries missing descriptor rather than locking onto old release");
                }
                server=New();server.Signal=true;server.RejectTargetOnce=true;
                server.Advertised=new List<GitAsset>{server.FullAsset,server.Descriptor,server.Meta,server.Patch};
                using(var client=new ReleaseClient(server))
                {
                    var pair=await client.PollLatest(default);
                    Check(pair.Game.Manifest.Sha256==target.Sha256&&pair.Game.Release!=null&&server.RestRequests==1,
                        "direct descriptor missing once, ordinary REST supplies exact target");
                    await Pending(()=>store.Update(pair.Game,client,null,null,default),"advertised partial delta defers");
                    Check(server.FullRequests==0,"partial metadata downloads no target full");
                    SameInstalled(store,oldExe,basis,save,saveHash);
                }
                server=New();server.Advertised=server.FullOnly();
                using(var client=new ReleaseClient(server))
                {
                    var pair=await client.PollLatest(default);
                    await Pending(()=>store.Update(pair.Game,client,null,null,default),"fresh ordinary full-only has bounded publish grace");
                    Check(server.FullRequests==0,"no full during fresh window");
                    client.PatchUtcNow=()=>server.Time.AddSeconds(46);
                    Check(await client.FindPatch(pair.Game,store.Current(),default)==null,"legitimate no-saving release becomes full-only after grace");
                    SameInstalled(store,oldExe,basis,save,saveHash);
                }
                server=New();server.Advertised=server.FullOnly();server.Advertised.Add(server.Index);server.Target.Published=Now(server.Time.AddMinutes(-5));
                using(var client=new ReleaseClient(server))
                    Check(await client.FindPatch((await client.PollLatest(default)).Game,store.Current(),default)==null,"old file-index-only is legitimate full-only, not an endless wait");
                server=New();server.Signal=true;server.IndexStatus=404;
                using(var client=new ReleaseClient(server))
                {
                    var pair=await client.PollLatest(default);
                    Check(pair.Game.SignalTag==TargetTag,"direct target descriptor is real");
                    await Pending(()=>store.Update(pair.Game,client,null,null,default),"direct existing meta but unavailable target index defers");
                    Check(server.FullRequests==0,"direct partial index cannot force full");
                    SameInstalled(store,oldExe,basis,save,saveHash);
                }
                server=New();server.MetaStatus=429;
                using(var client=new ReleaseClient(server))
                {
                    var pair=await client.PollLatest(default);
                    try{await store.Update(pair.Game,client,null,null,default);throw new Exception("429 expected");}
                    catch(ReleaseRequestFailure e){Check(e.RateLimited&&client.RetryAfterUtc>DateTime.UtcNow.AddSeconds(115),"advertised patch honors Retry-After");}
                    int before=server.Requests.Count;
                    try{await store.Update(pair.Game,client,null,null,default);throw new Exception("rate gate expected");}
                    catch(ReleaseRequestFailure e){Check(e.RateLimited&&server.Requests.Count==before,"repeated update cannot bypass rate gate");}
                    Check(server.FullRequests==0,"rate limit never switches to larger full");
                    SameInstalled(store,oldExe,basis,save,saveHash);
                }
                server=New();server.PatchStatus=404;
                using(var client=new ReleaseClient(server))
                {
                    var pair=await client.PollLatest(default);
                    await Pending(()=>store.Update(pair.Game,client,null,null,default),"matching advertised archive has transient 404");
                    Check(server.PatchRequests==1&&server.FullRequests==0,"archive propagation never downloads larger archive yet");
                    SameInstalled(store,oldExe,basis,save,saveHash);
                    server.PatchStatus=0;
                    var result=await store.Update(pair.Game,client,null,null,default);
                    Check(result.Manifest.Sha256==target.Sha256&&result.Exe==oldExe&&server.PatchRequests==2&&server.FullRequests==0,
                        "actual published delta recovered target, stable exe path and zero target full downloads");
                    GameFiles index=Wire.Read<GameFiles>(File.ReadAllBytes(Path.Combine(a[2],Wire.FilesManifest)));
                    index.Validate(target);
                    var expected=index.Files.ToDictionary(x=>x.Path,x=>x);
                    var actual=Directory.GetFiles(layout.Live,"*",SearchOption.AllDirectories)
                        .Select(x=>Path.GetRelativePath(layout.Live,x).Replace('\\','/')).Where(x=>x!=".installed.json").ToList();
                    Check(expected.Count==actual.Count&&actual.All(expected.ContainsKey),"exact target set including deleted file handling");
                    foreach(var file in index.Files)
                    {
                        string path=Path.Combine(layout.Live,file.Path);
                        Check(new FileInfo(path).Length==file.Size&&Hash(path)==file.Sha256,"target exact file "+file.Path);
                    }
                    Check(Hash(save)==saveHash,"save survives successful real delta and stable directory promotion");
                    var stale=new AvailableBuild{Manifest=basis};
                    int before=server.Requests.Count;
                    Check((await store.Update(stale,client,null,null,default)).Manifest.Sha256==target.Sha256&&server.Requests.Count==before,
                        "stale discovery can never downgrade or redownload the current install");
                }
                string mark=Path.Combine(layout.Data,"deferred-launcher.json");
                var self=new SelfUpdateDeferral(mark);var cancelled=Self('a',"1.2.1");
                Check(self.Allows(cancelled,false),"first verified candidate eligible for normal Windows consent");
                self.Record(cancelled);
                Check(!self.Allows(cancelled,false)&&self.Allows(cancelled,true),"same declined handoff only manually eligible");
                self=new SelfUpdateDeferral(mark);
                Check(!self.Allows(cancelled,false)&&self.Allows(cancelled,true)&&self.Allows(Self('b',"1.2.2"),false),
                    "deferral survives restart; genuinely newer candidate may prompt normally");
                File.WriteAllText(mark,"unowned marker");
                self=new SelfUpdateDeferral(mark);self.Record(cancelled);
                Check(File.ReadAllText(mark)=="unowned marker"&&!self.Allows(cancelled,false),"unknown marker preserved and memory deferral works");
                Console.WriteLine(count+" checks passed using immutable actual game archives and delta; no real executable or Windows consent test.");
                return 0;
            }
            finally{Directory.Delete(root,true);}
        }
    }
}
