#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    // Opt-in DEVELOPMENT PLAYER only. No Editor substitute, alternative renderer, personal save, or network.
    internal sealed class ApartmentPlayerEvidence : MonoBehaviour
    {
        private const string Flag="-probeStreamerApartment";
        private const string DesktopFlag="-probeStreamerDesktop";
        private const string DestinationFlag="-streamerCaptureDir";
        private static bool Has(string[] args,string flag) => Array.Exists(args,s=>string.Equals(s,flag,StringComparison.OrdinalIgnoreCase));
        // Never reuse a directory or delete any user files. Reject missing/relative paths.
        private static string NewDirectory(string[] args)
        {
            int idx=Array.FindIndex(args,s=>string.Equals(s,DestinationFlag,StringComparison.OrdinalIgnoreCase));
            string path;
            if(idx<0)path=Path.Combine(Path.GetTempPath(),"StreamerLife-evidence",Guid.NewGuid().ToString("N"));
            else
            {
                if(idx+1>=args.Length || string.IsNullOrWhiteSpace(args[idx+1]) || !Path.IsPathRooted(args[idx+1]) || args[idx+1].StartsWith("-"))
                    throw new ArgumentException("Expected a fresh absolute path after "+DestinationFlag+".");
                path=Path.GetFullPath(args[idx+1]);
            }
            if(Directory.Exists(path) || File.Exists(path))throw new IOException("Refusing to overwrite an existing capture or profile.");
            Directory.CreateDirectory(path);return path;
        }
        [Serializable] private sealed class Receipt
        {
            public string kind="Actual Unity Development Player GameCamera/backbuffer; not DCC";
            public string status, reason, utc, unity, company, product, playerVersion, identifier, platform, graphicsApi, device, pipeline;
            public int width,height;
            public bool softwareRendererReported;
            public List<string> frames=new List<string>();
        }
        private ApartmentBootstrap boot;private string folder;
        private Receipt receipt;private Camera realCamera;private float started;private int lastFrame=-1;
        private bool done;
        // Call before TryInitialize in ApartmentBootstrap.Awake. False means stop before reading even one real preference.
        internal static bool BeforeWorld(ApartmentBootstrap instance)
        {
            string[] args=Environment.GetCommandLineArgs();bool apartment=Has(args,Flag),desktop=Has(args,DesktopFlag);
            if(!apartment && !desktop)return true;
            if(apartment && desktop){Debug.LogError("STL_APARTMENT_PROBE_FAIL Use one probe per isolated process."); Application.Quit(1);return false;}
            try
            {
                // Desktop has its own output policy. Its career sandbox must never conflict with a caller-provided snapshot directory.
                string isolatedRoot=NewDirectory(desktop?Array.Empty<string>():args);
                instance.IsolatedSaveDirectory=Path.Combine(isolatedRoot,"disposable-career");
                Directory.CreateDirectory(instance.IsolatedSaveDirectory);Application.runInBackground=true;
                if(desktop) return true;
                var evidence=instance.gameObject.AddComponent<ApartmentPlayerEvidence>();
                evidence.boot=instance;evidence.started=Time.realtimeSinceStartup;evidence.folder=isolatedRoot;
                string device=SystemInfo.graphicsDeviceName??"", lower=device.ToLowerInvariant();
                evidence.receipt=new Receipt {
                    utc=DateTime.UtcNow.ToString("O"), unity=Application.unityVersion, company=Application.companyName,product=Application.productName,identifier=Application.identifier,
                    playerVersion=Application.version,platform=Application.platform.ToString(),
                    graphicsApi=SystemInfo.graphicsDeviceType.ToString(),device=device,
                    pipeline=GraphicsSettings.currentRenderPipeline==null?"none":GraphicsSettings.currentRenderPipeline.GetType().FullName,
                    softwareRendererReported=lower.Contains("llvmpipe")||lower.Contains("lavapipe")||lower.Contains("swiftshader")||lower.Contains("warp")||lower.Contains("basic render")||lower.Contains("software rasterizer")
                };
                if (SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null || !SystemInfo.supportsComputeShaders ||
                    SystemInfo.graphicsShaderLevel<45)
                {
                    evidence.Finish("skipped","No usable HDRP graphics device. No picture was generated.",2);return false;
                }
                if(!(GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset))
                {
                    evidence.Finish("failed","A capable graphics device is present but this build does not use HDRP.",1);return false;
                }
                RenderPipelineManager.endCameraRendering+=evidence.RecordCamera;
                evidence.StartCoroutine(evidence.Record());return true;
            }
            catch(Exception e)
            {
                Debug.LogError((desktop?"STL_DESKTOP_PROBE_FAIL ":"STL_APARTMENT_PROBE_FAIL ")+"Setup failed: "+e.Message);Application.Quit(1);return false;
            }
        }
        private void RecordCamera(ScriptableRenderContext _,Camera camera)
        {
            if(camera==realCamera && camera!=null && camera.cameraType==CameraType.Game && camera.targetTexture==null)
                lastFrame=Time.frameCount;
        }
        private IEnumerator Record()
        {
            // The real composition root initializes synchronously after setting its isolated save directory.
            yield return null;
            if(boot.GameFlow==null || !string.IsNullOrEmpty(boot.StartupError))
            { Finish("failed",boot.StartupError??"The actual game did not initialize.",1);yield break; }
            realCamera=boot.GameFlow.Player.Eyes;
            if(!realCamera || !realCamera.CompareTag("MainCamera") || realCamera.targetTexture!=null ||
                !realCamera.TryGetComponent<HDAdditionalCameraData>(out _) || Camera.main!=realCamera || boot.GameFlow.Career.HasSave)
            { Finish("failed","The real isolated, onscreen HDRP player camera was not found or sandbox is not fresh.",1);yield break; }
            yield return Capture("01-start-menu");
            if(done) yield break;
            try { boot.GameFlow.StartCareer(false); }
            catch(Exception e){Finish("failed","Could not start disposable career: "+e.Message,1);yield break;}
            if(!boot.GameFlow.Career.HasSave || boot.GameFlow.Mode!=ApartmentMode.Walking)
            {Finish("failed","The real entrance state did not start.",1);yield break;}
            yield return Capture("02-career-entrance");
            if(!done)Finish("captured","Two actual rendered frames. Numeric checks do not replace human visual review.",0);
        }
        private IEnumerator Capture(string label)
        {
            // TAA/exposure and world-space canvas settle; check that exact camera really rendered, not just Camera.main presence.
            int threshold=Time.frameCount+8;
            while(!done && (Time.frameCount<threshold || lastFrame<threshold-1))yield return null;
            if(done)yield break;
            yield return new WaitForEndOfFrame();
            if(done)yield break;
            if(lastFrame<Time.frameCount-1 || Camera.main!=realCamera || !realCamera.isActiveAndEnabled)
            {Finish("failed","The target camera did not render the requested frame.",1);yield break;}
            if(label=="02-career-entrance" && (boot.GameFlow.IsPaused || boot.GameFlow.Mode!=ApartmentMode.Walking))
            {Finish("failed","Game is paused or not at the entrance. Partial menu PNG is explicitly listed.",1);yield break;}
            Texture2D texture=null;
            try
            {
                // Capture actual postprocessed backbuffer incl visible UI. No texture artist copy or fallback camera.
                texture=ScreenCapture.CaptureScreenshotAsTexture(1);
                if(!texture || texture.width<320 || texture.height<180)throw new IOException("Missing or unusably small backbuffer.");
                int dark=0,pink=0,all=0;float low=1,high=0;
                for(int y=1;y<=18;y++)for(int x=1;x<=32;x++)
                {
                    var c=texture.GetPixel(x*texture.width/33,y*texture.height/19);
                    float l=.2126f*c.r+.7152f*c.g+.0722f*c.b;low=Mathf.Min(low,l);high=Mathf.Max(high,l);
                    if(l<.012f)dark++;if(c.r>.78f&&c.g<.12f&&c.b>.78f)pink++;all++;
                }
                if(high-low<.035f || dark>all*.985f || pink>all*.35f)throw new IOException("Backbuffer blank, mostly black, or dominated by missing-shader magenta.");
                byte[] png=ImageConversion.EncodeToPNG(texture);
                if(png==null||png.Length<512)throw new IOException("PNG could not be encoded.");
                string name=label+".png";
                using(var file=new FileStream(Path.Combine(folder,name),FileMode.CreateNew,FileAccess.Write,FileShare.Read))
                    file.Write(png,0,png.Length);
                receipt.width=texture.width;receipt.height=texture.height;receipt.frames.Add(name);
            }
            catch(Exception e){Finish("failed",label+": "+e.Message,1);}
            finally {if(texture)Destroy(texture);}
        }
        private void Update()
        {
            if(!done && receipt!=null && Time.realtimeSinceStartup-started>240f)
                Finish("failed","Timed out waiting for actual game camera or end-of-frame; no synthetic image substituted.",1);
        }
        private void OnDestroy(){RenderPipelineManager.endCameraRendering-=RecordCamera;}
        private void Finish(string status,string reason,int code)
        {
            if(done)return;done=true;RenderPipelineManager.endCameraRendering-=RecordCamera;
            receipt.status=status;receipt.reason=reason;
            try
            {
                using(var fs=new FileStream(Path.Combine(folder,"capture.json"),FileMode.CreateNew,FileAccess.Write,FileShare.Read))
                using(var writer=new StreamWriter(fs,System.Text.Encoding.UTF8))writer.Write(JsonUtility.ToJson(receipt,true));
            }
            catch(Exception e){Debug.LogError("[GameView evidence] Could not write receipt: "+e.Message);code=1;}
            string result=code==0?"PASS":code==2?"SKIP":"FAIL";
            Debug.Log("STL_APARTMENT_PROBE_"+result+" | "+reason+" | "+folder);
            Application.Quit(code);
        }
    }
}
#endif
