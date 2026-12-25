#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Independent actual renamed Windows Player fixture. Never run with a user's career
    // or write arbitrary paths. Test-only synthetic legacy slot is created by the real
    // domain service and the runtime then opens it without an injected save directory.
    internal sealed class BrandStorageProbe:MonoBehaviour
    {
        const string Flag="-probeBrandStorage",OutputFlag="-brandStorageFixture";
        static string oldRoot,newRoot,evidenceRoot,expectedOldId,expectedNewId;
        static Receipt historical;
        static bool attached;
        internal static bool SyntheticDiagnosticsEnabled{get;private set;}
        ApartmentBootstrap boot;string phase;
        [Serializable] sealed class Receipt { public string id,hash;public long revision,balance,pending;public int schema,paint; }
        static void Need(bool condition,string note){if(!condition)throw new InvalidOperationException(note);}
        static string HashFile(string file){using(var s=File.OpenRead(file))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","");}
        static void NewFile(string path,string value){PortableCareerPaths.RejectLink(path);using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){var b=System.Text.Encoding.UTF8.GetBytes(value);output.Write(b,0,b.Length);output.Flush(true);}}
        static Receipt LoadReceipt(){string path=Path.Combine(evidenceRoot,"brand-legacy.json");PortableCareerPaths.RejectLink(path);Need(File.Exists(path)&&new FileInfo(path).Length<1024,"Missing exact first process receipt.");return JsonUtility.FromJson<Receipt>(File.ReadAllText(path));}
        static void CheckIdentity()
        {
            WindowsNativeIdentity.Verify(Environment.GetEnvironmentVariable("STL_EXPECTED_BRAND_VERSION"));
        }
        internal static bool BeforeWorld(out string phase)
        {
            phase=null;var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,Flag);if(at<0)return true;
            try
            {
                Need(Array.LastIndexOf(args,Flag)==at&&at+1<args.Length,"Expected one brand fixture phase.");phase=args[at+1];
                Need(phase=="legacy"||phase=="current","Unknown brand fixture phase.");
                foreach(var exclusive in new[]{"-streamerSaveRoot","-probePortableCareer","-probeApartmentPlayer","-probeStreamerDesktop","-probeStreamerApartment","-probeVirtualEntertainment","-probeStreamerEntertainment"})
                    Need(Array.IndexOf(args,exclusive)<0,"Do not combine brand and isolated/portable tests.");
                Need(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true"&&Environment.GetEnvironmentVariable("RUNNER_OS")=="Windows","Disposable Windows runner required.");
                CheckIdentity();
                int dest=Array.IndexOf(args,OutputFlag);Need(dest>=0&&dest+1<args.Length&&Array.LastIndexOf(args,OutputFlag)==dest,"Exact fixture root required.");
                evidenceRoot=Path.GetFullPath(args[dest+1]);string runner=Path.GetFullPath(Environment.GetEnvironmentVariable("RUNNER_TEMP"));
                string prefix="stl-brand-fixture-",name=Path.GetFileName(evidenceRoot);
                Need(string.Equals(Path.GetDirectoryName(evidenceRoot),runner,StringComparison.OrdinalIgnoreCase)&&name.StartsWith(prefix,StringComparison.Ordinal)&&
                    Guid.TryParseExact(name.Substring(prefix.Length),"N",out _),"Wrong disposable brand fixture root.");
                string token=Path.Combine(evidenceRoot,"brand-fixture.txt");PortableCareerPaths.RejectLink(token);
                Need(File.Exists(token)&&new FileInfo(token).Length<=32&&File.ReadAllText(token)=="STL_BRAND_NATIVE_V1\n","Wrong fixture marker.");
                string persistent=Path.GetFullPath(Application.persistentDataPath),company=Path.GetDirectoryName(persistent),low=Path.GetDirectoryName(company);
                Need(Path.GetFileName(persistent)=="Streamer Life"&&Path.GetFileName(company)=="Streamer Life"&&Path.GetFileName(low)=="LocalLow",
                    "Actual renamed Windows LocalLow namespace differs.");
                newRoot=Path.Combine(persistent,"career");oldRoot=Path.Combine(low,"Streamer Life True","Streamer Life True","career");
                PortableCareerPaths.RejectLink(low);PortableCareerPaths.RejectLink(company);PortableCareerPaths.RejectLink(persistent);
                PortableCareerPaths.RejectLink(Path.GetDirectoryName(Path.GetDirectoryName(oldRoot)));PortableCareerPaths.RejectLink(Path.GetDirectoryName(oldRoot));
                PortableCareerPaths.RejectLink(newRoot);PortableCareerPaths.RejectLink(oldRoot);
                Need(!Directory.Exists(newRoot)&&!File.Exists(newRoot),"A new ordinary slot already exists; do not modify it.");
                if(phase=="legacy")
                {
                    Need(!Directory.Exists(oldRoot)&&!File.Exists(oldRoot),"Old slot already exists; this is not a clean fixture.");
                    string verified=Path.Combine(evidenceRoot,"historical012");
                    PortableCareerPaths.RejectLink(verified);
                    string expected=Path.Combine(verified,"historical-brand.json");
                    PortableCareerPaths.RejectLink(expected);
                    Need(File.Exists(expected)&&new FileInfo(expected).Length<=1024,"Exact old-release receipt required.");
                    historical=JsonUtility.FromJson<Receipt>(File.ReadAllText(expected));
                    Need(historical!=null&&historical.schema==5&&Guid.TryParseExact(historical.id,"N",out _)&&historical.revision>0,
                        "Expected genuine schema-5 source fixture.");
                    string primary=Path.Combine(verified,"career.json"),backup=Path.Combine(verified,"career.json.bak");
                    PortableCareerPaths.RejectLink(primary);PortableCareerPaths.RejectLink(backup);
                    Need(File.Exists(primary)&&File.Exists(backup)&&HashFile(primary)==historical.hash,"Old-release fixture bytes differ.");
                    Directory.CreateDirectory(oldRoot);
                    File.Copy(primary,Path.Combine(oldRoot,"career.json"),false);
                    File.Copy(backup,Path.Combine(oldRoot,"career.json.bak"),false);
                    expectedOldId=historical.id;
                    // The separate Windows fixture provides three known old REG_BINARY
                    // audio values and exact typed UI prefs. No old sidecar is seeded here.
                    Need(!File.Exists(Path.Combine(oldRoot,"settings.json")),"Expected absent old sidecar.");
                }
                else
                {
                    var receipt=LoadReceipt();Need(receipt!=null&&!string.IsNullOrEmpty(receipt.id)&&HashFile(Path.Combine(oldRoot,"career.json"))==receipt.hash,
                        "Previous actual process receipt/slot changed.");
                    expectedOldId=receipt.id;
                    var current=new CareerService(new CareerStore(newRoot));
                    Need(current.StartNewCareer(false),"Create actual different synthetic current slot.");
                    expectedNewId=current.Profile.CareerId;Need(expectedNewId!=expectedOldId,"Distinct slot identities required.");
                    Need(new PortablePresentation{Look=1.15f,Scale=1.1f,Master=.79f,Room=.58f,Ui=.68f,Frames=1}.Write(newRoot),"Exact new sidecar fixture failed.");
                }
                SyntheticDiagnosticsEnabled=true; // only AFTER all fresh runner + synthetic path/receipt guards.
                Application.runInBackground=true;return true;
            }catch(Exception e){Fail(e.Message);return false;}
        }
        internal static void Fail(string why){Debug.LogError("STL_BRAND_STORAGE_FAIL: "+why);Application.Quit(1);}
        internal static void Attach(ApartmentBootstrap owner,string phase)
        {
            if(attached||owner.IsolatedSaveDirectory!=null){Fail("Actual nonportable GameFlow required.");return;}
            attached=true;var host=new GameObject("STL renamed ordinary storage probe");var probe=host.AddComponent<BrandStorageProbe>();
            probe.boot=owner;probe.phase=phase;probe.StartCoroutine(probe.Run());
        }
        static void TraceDisk(string phase,PortablePresentation data)
        {
            if(!SyntheticDiagnosticsEnabled)return;
            Debug.Log(data==null?"STL_BRAND_DISK "+phase+" absent-or-invalid":
                FormattableString.Invariant($"STL_BRAND_DISK {phase} look={data.Look:R} scale={data.Scale:R} master={data.Master:R} room={data.Room:R} ui={data.Ui:R} calm={data.Calm}"));
        }
        IEnumerator Run()
        {
            yield return null;
            try
            {
                CheckIdentity();Need(boot!=null&&boot.GameFlow!=null&&string.IsNullOrEmpty(boot.StartupError),"Actual branded GameFlow startup failed.");
                var flow=boot.GameFlow;var career=flow.Career;Need(career.HasSave,"The actual service failed to select a real ordinary career.");
                if(phase=="legacy")
                {
                    Need(career.Profile.CareerId==expectedOldId&&career.Profile.Version==CareerProfile.CurrentVersion&&
                        career.Profile.EncoderHeight==540&&career.Profile.EncoderFps==24&&career.Profile.EncoderKbps==4500&&
                        career.Profile.Revision==historical.revision&&career.Profile.Balance==historical.balance&&
                        career.Profile.PendingDonations==historical.pending&&career.Profile.WallPaintIndex==historical.paint,
                        "Exact old release ID, wallet, revision, paint and encoder did not survive location/schema migration.");
                    var prefs=PortablePresentation.Load(oldRoot);TraceDisk("legacy",prefs);
                    Need(flow.BrandProbePreferences(1.35f,1.2f,.42f,.34f,.53f,true),"Legacy known Windows values not loaded into actual settings and mixer.");
                    Need(prefs!=null&&Mathf.Abs(prefs.Master-.42f)<.0001f,"Legacy settings not written into the game-owned old sidecar.");
                    Need(career.SetTestHome(CareerProfile.ComfortHomeId),"Actual service must be writable at preserved old location.");
                    var reopened=new CareerStore(oldRoot).Load();
                    Need(reopened.Status==CareerLoadStatus.Loaded&&reopened.Profile.CareerId==expectedOldId&&
                        reopened.Profile.Version==CareerProfile.CurrentVersion&&reopened.Profile.Balance==historical.balance&&
                        reopened.Profile.CurrentHomeId==CareerProfile.ComfortHomeId&&reopened.Profile.Revision==historical.revision+1,
                        "Migrated old slot was not stored and reopened at same path/identity.");
                    Need(!Directory.Exists(newRoot),"Legacy fallback created an unrelated new career folder.");
                    var p=career.Profile;
                    NewFile(Path.Combine(evidenceRoot,"brand-legacy.json"),JsonUtility.ToJson(new Receipt{id=p.CareerId,revision=p.Revision,balance=p.Balance,pending=p.PendingDonations,schema=p.Version,paint=p.WallPaintIndex,hash=HashFile(Path.Combine(oldRoot,"career.json"))}));
                }
                else
                {
                    Need(career.Profile.CareerId==expectedNewId&&career.Profile.CareerId!=expectedOldId,"Current independent slot did not win.");
                    TraceDisk("current",PortablePresentation.Load(newRoot));
                    Need(flow.BrandProbePreferences(1.15f,1.1f,.79f,.58f,.68f,false),"Current sidecar did not win over the former settings.");
                    Receipt old=LoadReceipt();Need(HashFile(Path.Combine(oldRoot,"career.json"))==old.hash,"Old career altered by current slot.");
                }
                NewFile(Path.Combine(evidenceRoot,"brand-"+phase+".txt"),"STL_BRAND_STORAGE_PASS "+phase+"; actual company/product "+Application.productName+"; version "+Application.version);
                Debug.Log("STL_BRAND_STORAGE_PASS "+phase);Application.Quit(0);
            }catch(Exception e){Fail(e.Message);}
        }
    }
    public sealed partial class ApartmentGameFlow
    {
        internal bool BrandProbePreferences(float look,float scale,float master,float room,float ui,bool calm)
        {
            bool Near(float a,float b)=>Mathf.Abs(a-b)<.0001f;
            if(BrandStorageProbe.SyntheticDiagnosticsEnabled)
            {
                Debug.Log(FormattableString.Invariant($"STL_BRAND_EXPECTED look={look:R} scale={scale:R} master={master:R} room={room:R} ui={ui:R} calm={calm}"));
                if(prefs!=null)Debug.Log(FormattableString.Invariant($"STL_BRAND_PREFS look={prefs.Sensitivity:R} scale={prefs.TextScale:R} master={prefs.Master:R} room={prefs.Room:R} ui={prefs.Interface:R} calm={prefs.ReducedMotion} portable={prefs.IsPortable} sidecar={prefs.UsesFileSettings}"));
                if(roomAudio!=null)Debug.Log(FormattableString.Invariant($"STL_BRAND_AUDIO master={roomAudio.MasterVolume:R} room={roomAudio.RoomVolume:R} ui={roomAudio.UiVolume:R}")+" "+roomAudio.SyntheticBrandMixerReport());
            }
            return prefs!=null&&!prefs.IsPortable&&prefs.UsesFileSettings&&roomAudio!=null&&prefs.ReducedMotion==calm&&
                Near(prefs.Sensitivity,look)&&Near(prefs.TextScale,scale)&&Near(prefs.Master,master)&&Near(prefs.Room,room)&&Near(prefs.Interface,ui)&&
                Near(roomAudio.MasterVolume,master)&&Near(roomAudio.RoomVolume,room)&&Near(roomAudio.UiVolume,ui);
        }
    }
}
#endif
