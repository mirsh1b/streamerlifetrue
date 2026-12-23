using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace StreamerLife.Launcher
{
    internal sealed partial class ReleaseClient
    {
        static void VerifyAsset(GitAsset asset,byte[] body)
        {
            if(asset==null||body==null||body.LongLength!=asset.Size)throw Wire.Bad("Размер описания патча не совпал.");
            if(!string.IsNullOrEmpty(asset.Digest))
                using(var stream=new MemoryStream(body,false))
                    if(!string.Equals(asset.Digest,"sha256:"+ArchiveInstall.Hash(stream),StringComparison.OrdinalIgnoreCase))
                        throw Wire.Bad("GitHub контрольная сумма описания патча не совпала.");
        }
        public async Task<AvailablePatch> FindPatch(AvailableBuild build,Installed basis,CancellationToken token)
        {
            if(basis==null||basis.Manifest.Sha256==build.Manifest.Sha256)return null;
            if(build.Release?.Assets==null)
                return build.SignalTag!=null?await FindDirectPatch(build,basis,token).ConfigureAwait(false):null;
            var release=build.Release;
            var files=release.Assets.FirstOrDefault(a=>a!=null&&a.Name==Wire.FilesManifest);
            var meta=release.Assets.FirstOrDefault(a=>a!=null&&a.Name==Wire.PatchManifest);
            var archive=release.Assets.FirstOrDefault(a=>a!=null&&a.Name==Wire.PatchArchive);
            if(files==null||meta==null||archive==null||files.Size<=0||files.Size>GameFiles.LimitBytes||
                meta.Size<=0||meta.Size>32768||archive.Size<=0||archive.Size>=build.Manifest.Size)return null;
            // Do not fetch a patch whose descriptor/files overhead erases the download saving.
            if(archive.Size+files.Size+meta.Size>=build.Manifest.Size)return null;
            var bytes=await Small(Wire.AssetUri(release.Tag,Wire.PatchManifest,meta.Url),true,32768,token).ConfigureAwait(false);
            VerifyAsset(meta,bytes);
            var patch=Wire.Read<GamePatch>(bytes);if(patch==null)throw Wire.Bad("Описание патча пустое.");
            if(patch.BaseArchiveSha256!=basis.Manifest.Sha256||patch.BaseCommit!=basis.Manifest.Commit||patch.BaseVersion!=basis.Manifest.Version)return null;
            patch.Validate(basis.Manifest,build.Manifest);
            if(patch.Size!=archive.Size||(!string.IsNullOrEmpty(archive.Digest)&&
                !string.Equals(archive.Digest,"sha256:"+patch.Sha256,StringComparison.OrdinalIgnoreCase)))
                throw Wire.Bad("GitHub сведения о патче не совпали.");
            bytes=await Small(Wire.AssetUri(release.Tag,Wire.FilesManifest,files.Url),true,GameFiles.LimitBytes,token).ConfigureAwait(false);
            VerifyAsset(files,bytes);
            var result=new AvailablePatch{Manifest=patch,FilesBytes=bytes,ArchiveUri=Wire.AssetUri(release.Tag,Wire.PatchArchive,archive.Url)};
            DeltaInstall.ValidateIndex(result,basis.Manifest,build.Manifest);
            return result;
        }
        async Task<AvailablePatch> FindDirectPatch(AvailableBuild build,Installed basis,CancellationToken token)
        {
            try
            {
                var tag=build.SignalTag;
                byte[] description=await Small(TaggedAsset(tag,Wire.PatchManifest),true,32768,token).ConfigureAwait(false);
                var patch=Wire.Read<GamePatch>(description);
                if(patch==null||patch.BaseArchiveSha256!=basis.Manifest.Sha256||patch.BaseVersion!=basis.Manifest.Version||
                    patch.BaseCommit!=basis.Manifest.Commit)return null;
                patch.Validate(basis.Manifest,build.Manifest);
                byte[] files=await Small(TaggedAsset(tag,Wire.FilesManifest),true,GameFiles.LimitBytes,token).ConfigureAwait(false);
                if(patch.Size+files.Length+description.Length>=build.Manifest.Size)return null;
                var result=new AvailablePatch{Manifest=patch,FilesBytes=files,ArchiveUri=TaggedAsset(tag,Wire.PatchArchive)};
                DeltaInstall.ValidateIndex(result,basis.Manifest,build.Manifest);return result;
            }
            catch(ReleaseRequestFailure e) when(e.Code==404){return null;}
        }
        public Task DownloadPatch(AvailablePatch patch,string path,IProgress<int> progress,CancellationToken token)
            =>DownloadFile(patch.ArchiveUri,patch.Manifest.Size,path,progress,token);
    }
}
