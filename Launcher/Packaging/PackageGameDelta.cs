using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;

namespace StreamerLife.Launcher
{
    // Packaging only. Two fully verified official-format archived builds, never a fake executable.
    // Output is optional release assets; mandatory full pair is never modified or omitted.
    internal static class PackageGameDelta
    {
        static int Main(string[] args)
        {
            if(args.Length!=5){Console.Error.WriteLine("PackageGameDelta <base ZIP> <base JSON> <target ZIP> <target JSON> <NEW output dir>");return 2;}
            try{Pack(args[0],args[1],args[2],args[3],args[4]);return 0;}
            catch(Exception e) when(e is IOException||e is InvalidDataException||e is UnauthorizedAccessException||
                e is ArgumentException||e is System.Runtime.Serialization.SerializationException)
            {Console.Error.WriteLine(e.Message);return 1;}
        }
        static ReleaseManifest Read(string file)
        {
            var info=new FileInfo(file);
            if(!info.Exists||info.Length>32768||info.LinkTarget!=null)throw Wire.Bad("Expected actual release manifest.");
            var m=Wire.Read<ReleaseManifest>(File.ReadAllBytes(file));m.Validate();return m;
        }
        static GameFile Entry(string directory,string path)
        {
            string rel=path.Substring(directory.TrimEnd(Path.DirectorySeparatorChar).Length+1).Replace(Path.DirectorySeparatorChar,'/');
            if(ArchiveInstall.Relative(rel)!=rel)throw Wire.Bad("Invalid file path.");
            using(var src=File.OpenRead(path))return new GameFile{Path=rel,Size=src.Length,Sha256=ArchiveInstall.Hash(src)};
        }
        static GameFiles Index(string root,ReleaseManifest release)
        {
            var files=Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories).Select(p=>Entry(root,p))
                .OrderBy(f=>f.Path,StringComparer.Ordinal).ToList();
            var index=new GameFiles{Schema=1,Repo=Wire.Repo,Version=release.Version,Commit=release.Commit,ArchiveSha256=release.Sha256,Files=files};
            index.Validate(release);return index;
        }
        internal static void Pack(string basisZip,string basisJson,string targetZip,string targetJson,string destination)
        {
            destination=Path.GetFullPath(destination);
            if(Directory.Exists(destination)||File.Exists(destination))throw Wire.Bad("Expected NEW output directory.");
            var basis=Read(basisJson);var target=Read(targetJson);
            if(basis.Sha256==target.Sha256)throw Wire.Bad("Expected two different verified release archives.");
            string work=Path.Combine(Path.GetTempPath(),"streamer-delta-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            string staging=Path.Combine(Path.GetDirectoryName(destination),".pack-delta-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(staging);
            try
            {
                string previous=Path.Combine(work,"base"),current=Path.Combine(work,"target");
                ArchiveInstall.Extract(basisZip,previous,basis,default);
                ArchiveInstall.Extract(targetZip,current,target,default);
                var oldIndex=Index(previous,basis).Files.ToDictionary(f=>f.Path,StringComparer.Ordinal);
                GameFiles files=Index(current,target);
                var changed=files.Files.Where(f=>!oldIndex.TryGetValue(f.Path,out var old)||old.Size!=f.Size||old.Sha256!=f.Sha256).ToList();
                byte[] index=Wire.Write(files);
                if(index.Length>GameFiles.LimitBytes)throw Wire.Bad("Target file manifest exceeds supported limit.");
                File.WriteAllBytes(Path.Combine(staging,Wire.FilesManifest),index);
                string delta=Path.Combine(staging,Wire.PatchArchive);
                using(var output=new FileStream(delta,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var zip=new ZipArchive(output,ZipArchiveMode.Create,false,Encoding.UTF8))
                {
                    var stamp=DateTimeOffset.Parse(target.BuiltUtc,CultureInfo.InvariantCulture).ToUniversalTime();
                    if(stamp.Year<1980)stamp=new DateTimeOffset(1980,1,1,0,0,0,TimeSpan.Zero);
                    foreach(var f in changed)
                    {
                        var e=zip.CreateEntry(f.Path,CompressionLevel.Optimal);e.LastWriteTime=stamp;
                        using(var src=File.OpenRead(Path.Combine(current,f.Path)))using(var dst=e.Open())src.CopyTo(dst);
                    }
                }
                var patch=new GamePatch
                {
                    Schema=1,Repo=Wire.Repo,TargetVersion=target.Version,TargetCommit=target.Commit,TargetArchiveSha256=target.Sha256,
                    TargetFilesManifest=Wire.FilesManifest,BaseVersion=basis.Version,BaseCommit=basis.Commit,BaseArchiveSha256=basis.Sha256,
                    Archive=Wire.PatchArchive
                };
                using(var input=File.OpenRead(delta)){patch.Size=input.Length;patch.Sha256=ArchiveInstall.Hash(input);}
                using(var input=new MemoryStream(index,false))patch.TargetFilesManifestSha256=ArchiveInstall.Hash(input);
                byte[] description=Wire.Write(patch);
                if(patch.Size+index.Length+description.Length>=target.Size)
                {
                    File.Delete(delta);Console.WriteLine("No bandwidth saving: publish full pair and optional file index only.");
                }
                else
                {
                    patch.Validate(basis,target);File.WriteAllBytes(Path.Combine(staging,Wire.PatchManifest),description);
                    // Independent execution of the shipping patch applier against real old/new
                    // builds. A malformed patch never reaches the output directory.
                    string rebuilt=Path.Combine(work,"rebuilt");
                    DeltaInstall.Apply(delta,previous,rebuilt,new AvailablePatch{Manifest=patch,FilesBytes=index},basis,target,default);
                    var final=Index(rebuilt,target);if(!Wire.Write(final).SequenceEqual(index))throw Wire.Bad("Rebuilt game differs from target file list.");
                    Console.WriteLine("Verified delta "+basis.Version+" -> "+target.Version+": changed/new "+changed.Count+"/"+files.Files.Count+
                        "; patch "+patch.Size+" B + manifests "+(index.Length+description.Length)+" B vs full "+target.Size+" B.");
                }
                Directory.Move(staging,destination);
            }
            finally
            {
                if(Directory.Exists(staging))Directory.Delete(staging,true);
                if(Directory.Exists(work))Directory.Delete(work,true);
            }
        }
    }
}
