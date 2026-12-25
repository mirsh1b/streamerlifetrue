using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using StreamerLife.Launcher;

// This executable is a managed test driver compiled with UNMODIFIED official
// launcher-1.2.1 source. It is not the shipped Windows PE; does not start a game,
// change OS security, or read any actual user data.
sealed class PublicTransferTrace : DelegatingHandler
{
    readonly string target;
    internal int Patches, Full, PatchMetadata, FileTables;
    internal PublicTransferTrace(string tag):base(new HttpClientHandler {
        AllowAutoRedirect=false,UseCookies=false,AutomaticDecompression=DecompressionMethods.None }) {target=tag;}
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
    {
        var uri=request.RequestUri;
        if(uri.Host=="github.com")
        {
            string prefix="/"+Wire.Repo+"/releases/download/"+target+"/";
            string p=uri.AbsolutePath;
            if(p.EndsWith("/"+Wire.PatchArchive,StringComparison.Ordinal)||p.EndsWith("/"+Wire.Archive,StringComparison.Ordinal))
            {
                if(!p.StartsWith(prefix,StringComparison.Ordinal))throw new InvalidDataException("An unrelated large archive was requested.");
                if(p==prefix+Wire.PatchArchive)Patches++;
                else if(p==prefix+Wire.Archive)Full++;
                else throw new InvalidDataException("An unexpected archive path was requested.");
            }
            if(p==prefix+Wire.PatchManifest)PatchMetadata++;
            if(p==prefix+Wire.FilesManifest)FileTables++;
        }
        return base.SendAsync(request,token);
    }
}
sealed class InlineProgress<T> : IProgress<T>
{
    readonly Action<T> callback;
    internal InlineProgress(Action<T> callback){this.callback=callback;}
    public void Report(T value)=>callback(value);
}
internal sealed class PublicPortableDelta
{
    const string LauncherSource="dce87a9d100c50820cfc130308472b77dbc4d3d8";
    const string LauncherHash="c45dd47f9460457b67ed6a58ac55255f6dd5149ae4589ea34024a4766327eb22";
    record Contract(string Version,string Commit,string Hash,long Size);
    record FileDigest(long Size,string Hash);
    static readonly Contract Base011=new("0.1.1","f3db2c20cc42ac15b8c990efaa67cc01deee68c7","8a2cb5714baa647fbf923b4a0d73e253891f738ac9439f0afff7925d656a570d",88368764);
    static readonly Contract Base012=new("0.1.2","8cf311a6fb1285890b7c2878e0400a05059bf88d","791fea5f500064d597a82d00b06296ca87ca9336d331ba82e805cb83ac0161cb",100985178);
    static readonly Contract Base013=new("0.1.3","12a1a1578ba5de275255fbd7fe28c560110abc57","542897aa8fa9af518f3b6d89c346b41a4e4f81682cc02bc2de99f12eeb98b10a",103510771);
    static void Need(bool yes,string what) { if(!yes)throw new InvalidDataException(what); }
    static string Digest(Stream stream)=>Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    static string DigestFile(string path) { using var f=File.OpenRead(path);return Digest(f); }
    static bool Exact(ReleaseManifest m,Contract c)=>m!=null&&m.Version==c.Version&&m.Commit==c.Commit&&m.Sha256==c.Hash&&m.Size==c.Size;
    static void SameFileSets(Dictionary<string,FileDigest> expected, Dictionary<string,FileDigest> actual,string what)
    {
        Need(expected.Count==actual.Count,what+" file count");
        foreach(var pair in expected)Need(actual.TryGetValue(pair.Key,out var got)&&got==pair.Value,what+" file changed: "+pair.Key);
    }
    static Dictionary<string,FileDigest> FullZip(string path,Contract c)
    {
        Need(new FileInfo(path).Length==c.Size&&DigestFile(path)==c.Hash,"Independent local full archive SHA/size differs for "+c.Version);
        var table=new Dictionary<string,FileDigest>(StringComparer.Ordinal);
        var folded=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var zip=ZipFile.OpenRead(path);
        foreach(var e in zip.Entries)
        {
            if(e.FullName.EndsWith("/",StringComparison.Ordinal)) continue;
            string name=e.FullName;
            Need(ArchiveInstall.Relative(name)==name&&folded.Add(name)&&!name.Equals(".installed.json",StringComparison.OrdinalIgnoreCase),"Invalid independent local archive inventory");
            using var stream=e.Open();
            table.Add(name,new FileDigest(e.Length,Digest(stream)));
        }
        Need(table.Count>0,"Empty full archive inventory");return table;
    }
    static Dictionary<string,FileDigest> FilesOnDisk(string root,bool installed)
    {
        var table=new Dictionary<string,FileDigest>(StringComparer.Ordinal);
        var folded=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        PortableGameDirectory.NoLinks(root);
        foreach(var dir in Directory.EnumerateDirectories(root,"*",SearchOption.AllDirectories))PortableGameDirectory.NoLinks(dir);
        foreach(var f in Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories))
        {
            PortableGameDirectory.NoLinks(f);
            string key=Path.GetRelativePath(root,f).Replace(Path.DirectorySeparatorChar,'/');
            if(installed&&key.Equals(".installed.json",StringComparison.Ordinal))continue;
            Need(folded.Add(key),"Duplicate disk inventory path");
            table.Add(key,new FileDigest(new FileInfo(f).Length,DigestFile(f)));
        }
        return table;
    }
    static async Task<ReleaseManifest> PublishedManifest(HttpClient http,Contract c,bool portable,CancellationToken token)
    {
        byte[] body=await http.GetByteArrayAsync(ReleaseClient.TaggedAsset("game-"+c.Version,Wire.Manifest),token);
        Need(body.Length<=32768,"Manifest length");
        var m=Wire.Read<ReleaseManifest>(body);m.Validate();
        using var json=JsonDocument.Parse(body);
        Need(json.RootElement.TryGetProperty("buildKind",out var k)&&k.GetString()=="release","Actual ordinary published game required");
        bool marker=json.RootElement.TryGetProperty("portableSave",out var p)&&p.ValueKind==JsonValueKind.True;
        Need(Exact(m,c)&&marker==portable,"Public manifest does not bind exact ordinary target & marker: "+c.Version);
        return m;
    }
    static Dictionary<string,FileDigest> IndexTable(GameFiles index)
        =>index.Files.ToDictionary(x=>x.Path,x=>new FileDigest(x.Size,x.Sha256),StringComparer.Ordinal);
    static string ArgsFor(PortableGameDirectory layout,bool supported)
        =>(supported?"-streamerSaveRoot \""+layout.Save+"\" ":"")+"-logFile \""+Path.Combine(layout.Logs,"Player.log")+"\"";
    static void SeedSentinels(PortableGameDirectory layout)
    {
        Directory.CreateDirectory(layout.Save);Directory.CreateDirectory(Path.Combine(layout.Save,"Avatar"));Directory.CreateDirectory(layout.Logs);
        foreach(var name in new[]{"career.json","career.json.bak","settings.json"})
            File.WriteAllBytes(Path.Combine(layout.Save,name),Encoding.UTF8.GetBytes("{\"isolatedTestOnly\":\""+name+"\"}"));
        File.WriteAllBytes(Path.Combine(layout.Save,"Avatar","synthetic-sentinel.txt"),Encoding.UTF8.GetBytes("No private model. Synthetic test marker."));
        File.WriteAllBytes(Path.Combine(layout.Logs,"Player.log"),Encoding.UTF8.GetBytes("Synthetic preserved log. Never actual user log."));
    }
    static readonly string[] V6Files={"career.json","career.json.bak","career.lock","settings.json","settings.json.bak","Avatar/synthetic-existing-avatar-sentinel.txt"};
    static string ExistingFile(string root,string name)=>Path.Combine(root,name.Replace('/',Path.DirectorySeparatorChar));
    static string SeedExistingV6(PortableGameDirectory layout,string fixture)
    {
        Need(!string.IsNullOrWhiteSpace(fixture),"Generated official .3 v6 fixture required for .3→.4");
        fixture=Path.GetFullPath(fixture);PortableGameDirectory.NoLinks(fixture);
        string receipt=Path.Combine(fixture,"existing-013.json"),source=Path.Combine(fixture,"Save");
        Need(File.Exists(receipt)&&new FileInfo(receipt).Length<=2048,"Synthetic existing-v6 receipt required.");
        using var j=JsonDocument.Parse(File.ReadAllBytes(receipt));var r=j.RootElement;
        string id=r.GetProperty("id").GetString();
        Need(r.GetProperty("schemaVersion").GetInt32()==1&&r.GetProperty("schema").GetInt32()==6&&
            r.GetProperty("source").GetString()==Base013.Commit&&r.GetProperty("revision").GetInt64()>0&&
            Guid.TryParseExact(id,"N",out _),"Exact generated official .3 v6 fixture identity required");
        var hashes=FilesOnDisk(source,false);
        Need(hashes.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(V6Files),"Only exact six generated files, never real profile/avatar.");
        foreach(var field in new[]{("career.json","primarySha256"),("career.json.bak","backupSha256"),
                  ("settings.json","settingsSha256"),("settings.json.bak","settingsBackupSha256")})
            Need(hashes[field.Item1].Hash==r.GetProperty(field.Item2).GetString(),"Generated v6/hash differs");
        Need(hashes["career.lock"].Size==0&&File.ReadAllText(ExistingFile(source,V6Files[5]))==
             "STL synthetic .3 existing Avatar folder sentinel; no model or private data.\n","Expected inert v6 synthetic fixture only.");
        Need(!Directory.Exists(layout.Save)&&!File.Exists(layout.Save),"No prior adjacent Save allowed in this disposable driver.");
        foreach(string name in V6Files){
            string dest=ExistingFile(layout.Save,name);Directory.CreateDirectory(Path.GetDirectoryName(dest));
            File.Copy(ExistingFile(source,name),dest,false);
        }
        SameFileSets(hashes,FilesOnDisk(layout.Save,false),"seeded official .3 existing v6 Save");
        Need(File.ReadAllText(Path.Combine(layout.Save,"career.json")).Contains(id),"Existing v6 CareerId not intact");
        Directory.CreateDirectory(layout.Logs);File.WriteAllText(Path.Combine(layout.Logs,"Player.log"),"Synthetic preserved .3 log. Never real user log.");
        // A separate owned conflict fixture is sufficient for the launcher's
        // HasLegacySave predicate. The native fourth case separately uses a
        // genuine v5 old profile; this managed test must not read actual LocalLow.
        string legacy=Path.Combine(layout.Root,"SyntheticOldLegacy");Directory.CreateDirectory(legacy);
        File.WriteAllText(Path.Combine(legacy,"career.json"),"Inert synthetic previous slot for offer predicate; not a user save.");
        File.WriteAllText(Path.Combine(legacy,"career.json.bak"),"Inert synthetic previous backup.");
        Need(PortableStartup.HasLegacySave(layout.Save)&&PortableStartup.HasLegacySave(legacy)&&
             !PortableStartup.ShouldOfferLegacySave(legacy,layout),"Existing adjacent .3 Save must suppress first-time import offer.");
        return legacy;
    }
    static int ExistingFixtureSelfTest(string path)
    {
        string root=Directory.CreateTempSubdirectory("stl-v6-managed-selftest-").FullName;
        try{
            var layout=new PortableGameDirectory(root);PortableStartup.Prepare(layout);
            string legacy=SeedExistingV6(layout,path);var before=FilesOnDisk(layout.Save,false);var old=FilesOnDisk(legacy,false);
            Need(!PortableStartup.ShouldOfferLegacySave(legacy,layout),"Unexpected legacy offer");
            SameFileSets(before,FilesOnDisk(layout.Save,false),"existing synthetic v6 selftest");
            SameFileSets(old,FilesOnDisk(legacy,false),"synthetic old conflict selftest");
            Console.WriteLine("PASS offline exact released launcher source existing-v6 fixture predicate/bytes; NO public network, no game/PE.");
            return 0;
        }finally{Directory.Delete(root,true);}
    }

    static async Task<int> Main(string[] args)
    {
        if(args.Length==2&&args[0]=="--existing-fixture-selftest")return ExistingFixtureSelfTest(args[1]);
        Need(args.Length==9||args.Length==11,
            "Usage: BASE_ZIP BASE_VERSION TARGET_ZIP TARGET_VERSION TARGET_COMMIT TARGET_SHA TARGET_SIZE patch|full true|false [PATCH_SIZE PATCH_SHA]");
        Contract basis=args[1]=="0.1.1"?Base011:args[1]=="0.1.2"?Base012:args[1]=="0.1.3"?Base013:throw new InvalidDataException("Only known official 0.1.1, 0.1.2 or 0.1.3 base.");
        Contract target=new(args[3],args[4],args[5],long.Parse(args[6],CultureInfo.InvariantCulture));
        Need((basis.Version=="0.1.1"&&target.Version=="0.1.2")||(basis.Version=="0.1.2"&&target.Version=="0.1.3")||(basis.Version=="0.1.3"&&target.Version=="0.1.4"),"Only requested concrete predecessor/target");
        Need(Wire.Hex(target.Commit,40)&&Wire.Hex(target.Hash,64)&&target.Size>0,"Exact public candidate coordinates required");
        bool patchExpected=args[7]=="patch";Need(patchExpected||args[7]=="full","Exact expected transfer mode");
        bool portable=bool.Parse(args[8]);bool basePortable=basis.Version=="0.1.3";
        Need((target.Version=="0.1.2"&&!portable)||((target.Version=="0.1.3"||target.Version=="0.1.4")&&portable),"Target release portable expectation");
        Need(patchExpected== (args.Length==11),"Patch descriptor exact digest/size required when patch preferred");
        long patchSize=patchExpected?long.Parse(args[9],CultureInfo.InvariantCulture):0;
        string patchHash=patchExpected?args[10]:null;
        Need(!patchExpected||(patchSize>0&&patchSize<target.Size&&Wire.Hex(patchHash,64)),"Patch sizes/digest invalid");
        using var cancel=new CancellationTokenSource(TimeSpan.FromMinutes(8));var token=cancel.Token;
        using var publicHttp=new HttpClient();publicHttp.DefaultRequestHeaders.UserAgent.ParseAdd("StreamerLife-Launcher/1.2.1-exact-source-proof");
        Console.WriteLine("Managed exact released Launcher "+LauncherSource+"; synthetic adjacent profile; no Windows UI/PE process or NTFS evidence.");
        var baseIndex=FullZip(args[0],basis);var targetIndex=FullZip(args[2],target);
        var b=await PublishedManifest(publicHttp,basis,basePortable,token);
        var targetPublished=await PublishedManifest(publicHttp,target,portable,token);
        var trace=new PublicTransferTrace("game-"+target.Version);using var client=new ReleaseClient(trace);
        var available=await client.PollLatest(token);
        Need(available.Game!=null&&available.Game.SignalTag=="game-"+target.Version&&Exact(available.Game.Manifest,target),"Actual public release signal does not select exact target.");
        Need(available.Launcher!=null&&available.Launcher.SignalTag=="launcher-1.2.1"&&Exact(available.Launcher.Manifest,new Contract("1.2.1",LauncherSource,LauncherHash,211012)),"Released launcher signal or source differs.");
        Need(available.Game.Manifest.BuiltUtc==targetPublished.BuiltUtc&&client.SignalRequests==1&&client.RestRequests==0,"Unexpected public discovery path or published manifest changed.");
        string root=Directory.CreateTempSubdirectory("stl-exact-121-public-delta-").FullName;
        try
        {
            var layout=new PortableGameDirectory(root);PortableStartup.Prepare(layout);
            var store=new InstallStore(layout,()=>false);
            string work=layout.NewWorkDirectory(),stage=Path.Combine(work,"game");
            ArchiveInstall.Extract(args[0],stage,b,token);
            var old=store.Commit(stage,b);
            Directory.Delete(work);
            Need(Exact(old.Manifest,basis)&&old.Folder==layout.Live&&store.OwnsGamePath(old.Exe)&&PortableStartup.SupportsPortableSaves(old)==basePortable,"Authentic base not installed at adjacent Game");
            SameFileSets(baseIndex,FilesOnDisk(old.Folder,true),"old adjacent base");
            Need(!Directory.EnumerateDirectories(layout.Data,"rollback-*").Any(),"Unexpected preexisting rollback");
            string conflict=null;
            if(basePortable)conflict=SeedExistingV6(layout,Environment.GetEnvironmentVariable("STL_SYNTHETIC_EXISTING_FIXTURE"));
            else SeedSentinels(layout);
            var save=FilesOnDisk(layout.Save,false);var logs=FilesOnDisk(layout.Logs,false);
            var legacy=basePortable?FilesOnDisk(conflict,false):null;
            // Diagnostic preflight fetches only descriptors, never the full/patch archive.
            // Update below calls the ORIGINAL released InstallStore.Update automatically.
            var chosen=await client.FindPatch(available.Game,old,token);
            if(patchExpected)
            {
                Need(chosen!=null&&chosen.Manifest.Size==patchSize&&chosen.Manifest.Sha256==patchHash,"Published beneficial patch descriptor differs.");
                var parsed=DeltaInstall.ValidateIndex(chosen,b,available.Game.Manifest);
                SameFileSets(targetIndex,IndexTable(parsed),"published target file index vs exact ordinary full ZIP");
            }
            else Need(chosen==null,"Expected affirmative full-only target instead of a beneficial patch");
            Need(trace.Patches==0&&trace.Full==0,"Descriptor proof fetched a payload unexpectedly.");
            int changed=targetIndex.Count(pair=>!baseIndex.TryGetValue(pair.Key,out var f)||f!=pair.Value);
            int beforeAssets=client.AssetRequests;
            var installed=await store.Update(available.Game,client,null,new InlineProgress<string>(phase=>Console.WriteLine("Update phase: "+phase)),token);
            Need(Exact(installed.Manifest,target)&&installed.Folder==layout.Live&&store.OwnsGamePath(installed.Exe),"Update did not choose exact adjacent Game.");
            SameFileSets(targetIndex,FilesOnDisk(layout.Live,true),"updated Game");
            var rollbacks=Directory.EnumerateDirectories(layout.Data,"rollback-*").ToArray();
            Need(rollbacks.Length==1,"Expected exactly one retained previous portable generation.");
            var rollback=PortableGameDirectory.ReadInstalled(rollbacks[0]);
            Need(rollback!=null&&Exact(rollback.Manifest,basis),"Retained rollback marker differs");
            SameFileSets(baseIndex,FilesOnDisk(rollback.Folder,true),"retained old Game rollback");
            SameFileSets(save,FilesOnDisk(layout.Save,false),"preserved synthetic Save");
            SameFileSets(logs,FilesOnDisk(layout.Logs,false),"preserved synthetic Logs");
            Need(!Directory.EnumerateDirectories(layout.Data,"work-*").Any()&&!File.Exists(Path.Combine(layout.Data,"switch.json")),"Incomplete transaction");
            var reopened=new InstallStore(new PortableGameDirectory(root),()=>false).Current();
            Need(reopened!=null&&Exact(reopened.Manifest,target)&&reopened.Folder==layout.Live,"Clean portable store reload chose wrong version.");
            bool marker=PortableStartup.SupportsPortableSaves(reopened);
            Need(marker==portable&&PortableStartup.GameArguments(layout,marker)==ArgsFor(layout,portable),"Exact released portable marker/launch arguments differ.");
            SameFileSets(save,FilesOnDisk(layout.Save,false),"Save after argument construction");
            SameFileSets(logs,FilesOnDisk(layout.Logs,false),"Logs after argument construction");
            if(basePortable){
                Need(!PortableStartup.ShouldOfferLegacySave(conflict,layout),"Updating marked .3 to .4 re-offered first-time legacy migration");
                SameFileSets(legacy,FilesOnDisk(conflict,false),"synthetic previous-profile conflict preserved");
                SameFileSets(save,FilesOnDisk(layout.Save,false),"existing official .3 v6 profile still byte-identical after update and offer check");
            }
            Console.WriteLine(JsonSerializer.Serialize(new {
                proof="managed exact released launcher source; genuine anonymous published signal and assets; no PE/Windows GUI",
                launcherSource=LauncherSource, baseVersion=basis.Version,baseArchiveSha256=basis.Hash,
                targetVersion=target.Version,targetArchiveSha256=target.Hash, logicalPatchArchiveRequests=trace.Patches,
                logicalFullArchiveRequests=trace.Full, descriptorPreflightAndUpdatePatchMetadataRequests=trace.PatchMetadata,
                descriptorPreflightAndUpdateFileTableRequests=trace.FileTables, actualUpdateAssetRequests=client.AssetRequests-beforeAssets,
                signalRequests=client.SignalRequests,restRequests=client.RestRequests,
                independentlyRehashedTargetFiles=targetIndex.Count,independentlyRehashedRollbackFiles=baseIndex.Count,
                changedOrAddedTargetFiles=changed,removedOldFiles=baseIndex.Keys.Count(x=>!targetIndex.ContainsKey(x)),
                preservedSyntheticSaveFiles=save.Count,preservedSyntheticLogFiles=logs.Count,
                stableAdjacentGameExe=true,retainedPreviousRollback=true,cleanStoreReload=true,portableMarkerDetected=marker,
                existingOfficialV6Profile=basePortable,existingLegacyOfferSuppressed=basePortable,preservedExistingConflictFiles=legacy?.Count??0 }));
            Need(trace.Patches==(patchExpected?1:0)&&trace.Full==(patchExpected?0:1),"Actual released launcher transfer choice differed from expected; previous proofs not a patch-only pass.");
            Console.WriteLine("PASS exact released 1.2.1 managed portable public update; no real profile or game execution.");
            return 0;
        }
        finally
        {
            // Only this test's own newly generated directory. No actual launcher, user files or saves are touched.
            Directory.Delete(root,true);
        }
    }
}