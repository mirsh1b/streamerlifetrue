#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    public sealed partial class StreamerDesktopProbe
    {
        private Camera captureCam;
        private RenderTexture glassCapture;
        private float beforeFov;
        private void BeginGlassCapture(Camera view,int height)
        {
            if(captureCam!=null || desktop.ProbeCanvas.renderMode!=RenderMode.WorldSpace)
                throw new System.InvalidOperationException("Expected one physical desktop.");
            captureCam=view;beforeFov=view.fieldOfView;
            glassCapture=new RenderTexture(height*16/9,height,24,RenderTextureFormat.ARGB32);
            glassCapture.name="Настоящий тестовый экран "+height;glassCapture.antiAliasing=1;glassCapture.Create();
            Check("physical glass target "+height+" created",glassCapture.IsCreated());
            view.targetTexture=glassCapture;view.aspect=16f/9f;
            // RectTransform is 0.578 × 0.325125m at z=-.002 relative to the test anchor.
            // Use the *actual* display edges, not a rescaled image of the dashboard.
            var corners=new Vector3[4];((RectTransform)desktop.ProbeCanvas.transform).GetWorldCorners(corners);
            Vector3 low=view.transform.InverseTransformPoint(corners[0]),high=view.transform.InverseTransformPoint(corners[1]);
            view.fieldOfView=2f*Mathf.Atan(Mathf.Max(Mathf.Abs(low.y/low.z),Mathf.Abs(high.y/high.z))*1.001f)*Mathf.Rad2Deg;
            var hdr=view.GetComponent<HDAdditionalCameraData>()??view.gameObject.AddComponent<HDAdditionalCameraData>();
            hdr.clearColorMode=HDAdditionalCameraData.ClearColorMode.Color;hdr.backgroundColorHDR=Color.black;
            hdr.volumeLayerMask=0;hdr.antialiasing=HDAdditionalCameraData.AntialiasingMode.None;hdr.dithering=false;
            view.enabled=true;Canvas.ForceUpdateCanvases();
        }
        private void SaveGlassCapture(int height,string label="studio-glass")
        {
            var before=RenderTexture.active;Texture2D pic=null;
            try{
                RenderTexture.active=glassCapture;
                pic=new Texture2D(glassCapture.width,glassCapture.height,TextureFormat.RGB24,false);
                pic.ReadPixels(new Rect(0,0,pic.width,pic.height),0,0,false);pic.Apply(false,false);
                File.WriteAllBytes(Path.Combine(directory,label+"-"+pic.width+"x"+height+".png"),pic.EncodeToPNG());
                var colors=pic.GetPixels32();int light=0,dark=0,pink=0,n=0;
                for(int y=2;y<pic.height;y+=4)for(int x=2;x<pic.width;x+=4){
                    var c=colors[y*pic.width+x];if(c.r>145&&c.g>145&&c.b>140)light++;if(c.r<90&&c.g<90&&c.b<90)dark++;
                    if(c.r>230&&c.g<30&&c.b>230)pink++;n++;
                }
                report.AppendLine("Physical display "+pic.width+"x"+height+": light="+light+", dark="+dark+", pink="+pink+" / "+n);
                Check("real "+label+" lives on physical glass at "+height+"p",light>n*.001f&&dark>n*(label=="studio-glass"?.30f:.04f)&&pink<n*.01f);
            }finally{RenderTexture.active=before;if(pic!=null)Destroy(pic);}
        }
        private void EndGlassCapture()
        {
            if(captureCam!=null){captureCam.enabled=false;captureCam.targetTexture=null;captureCam.ResetAspect();captureCam.fieldOfView=beforeFov;captureCam=null;}
            if(glassCapture!=null){glassCapture.Release();Destroy(glassCapture);glassCapture=null;}
        }
    }
}
#endif
