using System;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace StreamerLife.PortableQualification
{
    public static class PublishedUpgrade121
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static object Prepare(Type type, object store, Type manifestType, string json, string zip, string versionRoot)
        {
            object manifest;
            using (var memory = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                manifest = new DataContractJsonSerializer(manifestType).ReadObject(memory);
            string version = (string)manifestType.GetField("Version").GetValue(manifest);
            string digest = (string)manifestType.GetField("Sha256").GetValue(manifest);
            string dir = Path.Combine(versionRoot, version + "-" + digest.Substring(0,16));
            type.GetMethod("Unpack", Any).Invoke(null, new object[]{zip,dir,manifest,CancellationToken.None});
            object copy = type.GetMethod("Verified", Any).Invoke(store, new object[]{manifest});
            if (copy == null) throw new InvalidDataException("The actual released updater rejected the candidate.");
            return copy;
        }
        public static string Exercise(string oldExe, string storeRoot, string oldJson, string oldZip, string newJson, string newZip)
        {
            var old = Assembly.Load(File.ReadAllBytes(oldExe));
            if (old.GetName().Version.ToString(3) != "1.2.0") throw new InvalidDataException("Not launcher 1.2.0");
            Type up=old.GetType("StreamerLife.Launcher.LauncherUpdates",true);
            Type contract=old.GetType("StreamerLife.Launcher.ReleaseManifest",true);
            Type bridge=old.GetType("StreamerLife.Launcher.UpdateHandoff",true);
            var ctor=up.GetConstructor(Any,null,new[]{typeof(string)},null);
            if(ctor==null) throw new MissingMethodException("1.2.0 lacks LauncherUpdates(System.String)");
            // CLR-typed arguments: no PowerShell PSObject wrappers enter reflection or a target binder.
            object store=ctor.Invoke(new object[]{storeRoot});
            string versions = Directory.CreateDirectory(Path.Combine(storeRoot,"versions")).FullName;
            object prior=Prepare(up,store,contract,oldJson,oldZip,versions);
            object next=Prepare(up,store,contract,newJson,newZip,versions);
            up.GetMethod("Activate",Any).Invoke(store,new[]{prior});
            using(var mutex=new Mutex(false,@"Local\StreamerLifeTrue.Launcher.v1"))
            {
                if(!mutex.WaitOne(0))throw new InvalidOperationException("An unrelated launcher is running.");
                try
                {
                    var task=(Task<bool>)bridge.GetMethod("Try",Any).Invoke(null,new object[]{store,next,CancellationToken.None});
                    if(!task.Wait(20000)||!task.Result)throw new InvalidOperationException("The actual 1.2.0 sender did not receive the candidate's ready event.");
                }
                finally{mutex.ReleaseMutex();}
            }
            return (string)prior.GetType().GetField("Exe").GetValue(prior);
        }
    }
}
