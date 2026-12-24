using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

namespace StreamerLife.Launcher
{
    internal static partial class Update120Checks
    {
        sealed class Fixture
        {
            public ReleaseManifest Manifest;
            public string Zip,Json;
            public byte[] Bytes;
        }
        static Fixture MakeFixture(string root,int index,bool obsolete,bool changeLarge=false)
        {
            var dir=Path.Combine(root,"fixture-"+index);Directory.CreateDirectory(dir);
            var zipPath=Path.Combine(dir,Wire.Archive);
            var pe=new byte[512];pe[0]=77;pe[1]=90;pe[0x3c]=128;pe[128]=80;pe[129]=69;
            pe[132]=0x64;pe[133]=0x86;pe[152]=0x0b;pe[153]=2;
            var large=new byte[180000];new Random(changeLarge?438:437).NextBytes(large);
            using(var output=File.Create(zipPath))using(var zip=new ZipArchive(output,ZipArchiveMode.Create,false))
            {
                foreach(string name in new[]{Wire.Exe,"UnityPlayer.dll","StreamerLifeTrue_Data/globalgamemanagers"})
                    using(var file=zip.CreateEntry(name).Open())file.Write(pe,0,pe.Length);
                using(var file=zip.CreateEntry("StreamerLifeTrue_Data/shared.bin").Open())file.Write(large,0,large.Length);
                var value=new byte[]{(byte)index,71,22};
                using(var file=zip.CreateEntry("StreamerLifeTrue_Data/patch-version.txt").Open())file.Write(value,0,value.Length);
                if(index>0)using(var file=zip.CreateEntry("StreamerLifeTrue_Data/new-file.txt").Open())file.Write(value,0,1);
                if(obsolete)using(var file=zip.CreateEntry("StreamerLifeTrue_Data/removed.txt").Open())file.WriteByte(3);
            }
            byte[] bytes=File.ReadAllBytes(zipPath);var m=Manifest(bytes,index);
            string json=Path.Combine(dir,Wire.Manifest);File.WriteAllBytes(json,Wire.Write(m));return new Fixture{Manifest=m,Zip=zipPath,Json=json,Bytes=bytes};
        }
        static AvailableBuild AddBuild(Dictionary<string,byte[]> network,Fixture fixture,string tag,string deltaDir=null,bool direct=false)
        {
            var release=new GitRelease{Tag=tag,Published=fixture.Manifest.BuiltUtc,Assets=new List<GitAsset>()};
            void Add(string name,byte[] bytes)
            {
                var asset=Asset(tag,name,bytes);release.Assets.Add(asset);network[asset.Url]=bytes;
            }
            Add(Wire.Archive,fixture.Bytes);Add(Wire.Manifest,Wire.Write(fixture.Manifest));
            if(deltaDir!=null)foreach(string name in new[]{Wire.FilesManifest,Wire.PatchManifest,Wire.PatchArchive})
                if(File.Exists(Path.Combine(deltaDir,name)))Add(name,File.ReadAllBytes(Path.Combine(deltaDir,name)));
            return new AvailableBuild{Manifest=fixture.Manifest,ArchiveUri=ReleaseClient.TaggedAsset(tag,Wire.Archive),
                Release=direct?null:release,SignalTag=direct?tag:null};
        }
        static async Task DeltaChecks(string root)
        {
            Fixture one=MakeFixture(root,0,true),two=MakeFixture(root,1,false),three=MakeFixture(root,2,false),four=MakeFixture(root,3,false,true);
            string delta1=Path.Combine(root,"delta-1"),delta2=Path.Combine(root,"delta-2"),delta3=Path.Combine(root,"delta-3");
            PackageGameDelta.Pack(one.Zip,one.Json,two.Zip,two.Json,delta1);
            PackageGameDelta.Pack(two.Zip,two.Json,three.Zip,three.Json,delta2);
            PackageGameDelta.Pack(three.Zip,three.Json,four.Zip,four.Json,delta3);
            Check(File.Exists(Path.Combine(delta1,Wire.PatchArchive)),"real packager generates changed/new subset");
            Check(File.Exists(Path.Combine(delta3,Wire.FilesManifest))&&!File.Exists(Path.Combine(delta3,Wire.PatchArchive)),"no useful transfer savings means no optional patch");
            var network=new Dictionary<string,byte[]>();var requests=new List<string>();
            var b1=AddBuild(network,one,"qa-base");
            var b2=AddBuild(network,two,"qa-second",delta1,direct:true);
            var b3=AddBuild(network,three,"qa-third",delta2,direct:false);
            var mock=new Mock{Respond=req=>{
                requests.Add(req.RequestUri.AbsoluteUri);
                return network.TryGetValue(req.RequestUri.AbsoluteUri,out byte[] body)?Reply(body):new System.Net.Http.HttpResponseMessage(HttpStatusCode.NotFound);
            }};
            string install=Path.Combine(root,"install-delta");var store=new InstallStore(install);
            using(var client=new ReleaseClient(mock))
            {
                var first=await store.Update(b1,client,null,null,default);
                Check(first.Manifest.Version==one.Manifest.Version&&requests.Count(x=>x==b1.ArchiveUri.ToString())==1,"first actual install uses mandatory full archive");
                requests.Clear();
                var second=await store.Update(b2,client,null,null,default);
                Check(second.Manifest.Version==two.Manifest.Version&&requests.Any(x=>x.EndsWith(Wire.PatchArchive))&&
                    !requests.Any(x=>x.EndsWith("/"+Wire.Archive)),"actual direct-signal update downloaded only verified changed files");
                Check(Directory.Exists(first.Folder)&&File.Exists(Path.Combine(first.Folder,"StreamerLifeTrue_Data/removed.txt"))&&
                    !File.Exists(Path.Combine(second.Folder,"StreamerLifeTrue_Data/removed.txt")),
                    "removed old file omitted from new target; immutable base preserved");
                Check(File.ReadAllBytes(Path.Combine(second.Folder,"StreamerLifeTrue_Data/patch-version.txt"))[0]==1&&
                    File.Exists(Path.Combine(second.Folder,"StreamerLifeTrue_Data/new-file.txt")),"changed and new file contents actual");
                var thirdAsset=ReleaseClient.TaggedAsset("qa-third",Wire.PatchArchive).ToString();
                // Corrupt the pending download, not the immutable verified production artifact.
                byte[] original=network[thirdAsset];network[thirdAsset]=(byte[])original.Clone();network[thirdAsset][network[thirdAsset].Length-1]^=1;
                requests.Clear();var third=await store.Update(b3,client,null,null,default);
                Check(third.Manifest.Version==three.Manifest.Version&&requests.Contains(thirdAsset)&&requests.Contains(b3.ArchiveUri.ToString()),
                    "tampered patch rejected and mandatory full fallback installed");
                Check(Directory.Exists(second.Folder)&&store.Current().Manifest.Version==three.Manifest.Version,"atomic pointer and previous version retained");
            }
            var patch=Wire.Read<GamePatch>(File.ReadAllBytes(Path.Combine(delta1,Wire.PatchManifest)));
            byte[] index=File.ReadAllBytes(Path.Combine(delta1,Wire.FilesManifest));
            var available=new AvailablePatch{Manifest=patch,FilesBytes=index};
            var verifiedBase=Path.Combine(root,"verify-base");ArchiveInstall.Extract(one.Zip,verifiedBase,one.Manifest,default);
            File.WriteAllBytes(Path.Combine(verifiedBase,"StreamerLifeTrue_Data/shared.bin"),new byte[180000]);
            Reject(()=>DeltaInstall.Apply(Path.Combine(delta1,Wire.PatchArchive),verifiedBase,Path.Combine(root,"bad-base-result"),available,one.Manifest,two.Manifest,default),
                "tampered reused file fails target SHA even with correct length");
            Check(File.Exists(Path.Combine(verifiedBase,Wire.Exe))&&File.ReadAllBytes(Path.Combine(verifiedBase,"StreamerLifeTrue_Data/shared.bin"))[0]==0,
                "failed patch never rewrites corrupted prior base");
            var files=Wire.Read<GameFiles>(index);files.Files[0].Path="../outside";
            byte[] bad=Wire.Write(files);patch.TargetFilesManifestSha256=Hash(bad);available.FilesBytes=bad;
            Reject(()=>DeltaInstall.ValidateIndex(available,one.Manifest,two.Manifest),"path traversal in authenticated-looking index rejected");
            Check(!File.Exists(Path.Combine(root,"outside")),"no unexpected path written");
            var goodTree=Path.Combine(root,"tree-good");var damagedTree=Path.Combine(root,"tree-damaged");
            ArchiveInstall.Extract(two.Zip,goodTree,two.Manifest,default);ArchiveInstall.Extract(two.Zip,damagedTree,two.Manifest,default);
            Check(DeltaInstall.MatchesVerifiedTree(goodTree,damagedTree),"existing complete target byte-identical");
            File.WriteAllBytes(Path.Combine(damagedTree,"StreamerLifeTrue_Data/shared.bin"),new byte[180000]);
            Check(!DeltaInstall.MatchesVerifiedTree(goodTree,damagedTree),"modified existing target cannot silently replace new verified bytes");
        }
    }
}
