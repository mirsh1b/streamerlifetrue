using System;
using System.IO;
using System.Runtime.Serialization;

namespace StreamerLife.Launcher
{
    // Windows consent remains with ShellExecute. If it is cancelled, or the verified
    // new binary cannot complete its handoff, do not reopen the same prompt every timer
    // tick (or restart). A deliberate retry or a genuinely different release may try again.
    internal sealed class SelfUpdateDeferral
    {
        readonly string path;
        internal ReleaseManifest Deferred{get;private set;}
        public SelfUpdateDeferral(string path)
        {
            this.path=path;
            try
            {
                PortableGameDirectory.NoLinks(path);
                if(File.Exists(path)&&new FileInfo(path).Length<=32768)
                {var read=Wire.Read<ReleaseManifest>(File.ReadAllBytes(path));read.Validate(true);Deferred=read;}
            }
            catch(Exception e) when(IsExpected(e)){Deferred=null;}
        }
        static bool IsExpected(Exception e)=>e is IOException||e is UnauthorizedAccessException||e is InvalidDataException||
            e is SerializationException||e is FormatException||e is ArgumentException||e is NullReferenceException||e is NotSupportedException;
        internal bool Allows(ReleaseManifest candidate,bool explicitRetry)=>candidate!=null&&
            (explicitRetry||Deferred==null||Deferred.Sha256!=candidate.Sha256);
        internal void Record(ReleaseManifest candidate)
        {
            candidate.Validate(true);Deferred=candidate;string temp=null;
            try
            {
                PortableGameDirectory.NoLinks(path);
                var folder=Path.GetDirectoryName(path);if(!Directory.Exists(folder))return;
                if(File.Exists(path))
                {
                    // The launcher owns only its valid deferral record, never another unknown file.
                    if(new FileInfo(path).Length>32768)return;
                    var previous=Wire.Read<ReleaseManifest>(File.ReadAllBytes(path));previous.Validate(true);
                    if(previous.Sha256==candidate.Sha256)return;
                }
                temp=Path.Combine(folder,".self-deferral-"+Guid.NewGuid().ToString("N"));
                using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {byte[] bytes=Wire.Write(candidate);output.Write(bytes,0,bytes.Length);output.Flush(true);}
                if(File.Exists(path))File.Replace(temp,path,null,true);else File.Move(temp,path);
            }
            catch(Exception e) when(IsExpected(e)){} // memory gate still protects this session
            finally{try{if(temp!=null&&File.Exists(temp))File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
    }
}
