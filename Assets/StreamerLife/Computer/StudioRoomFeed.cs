using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    // One frame is requested from HDRP at the simulated encoder cadence; no real device or network.
    internal sealed class StudioRoomFeed : IDisposable
    {
        Camera camera;RenderTexture image;bool ready;
        readonly StudioVideoCadence cadence=new StudioVideoCadence();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal int ProbeRequestedRate {get;private set;}
#endif
        internal Texture Frame=>ready?image:null;
        internal int RenderedFrames{get;private set;}
        internal StudioRoomFeed(Transform owner)
        {
            var o=new GameObject("Внутриигровая камера ведущего");o.transform.SetParent(owner,false);
            camera=o.AddComponent<Camera>();camera.enabled=false;
            camera.allowMSAA=false;camera.fieldOfView=StudioDevices.PortraitVerticalFov;camera.nearClipPlane=.065f;camera.farClipPlane=18;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=DeskPalette.Ink;
            var hd=o.GetComponent<HDAdditionalCameraData>()??o.AddComponent<HDAdditionalCameraData>();
            hd.clearColorMode=HDAdditionalCameraData.ClearColorMode.Color;hd.backgroundColorHDR=DeskPalette.Ink;
            hd.antialiasing=HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing;
            RenderPipelineManager.endCameraRendering+=EndFrame;
        }
        internal void Request(Transform lens,Camera room,int width,int height,int fps)
        {
            if(lens==null||!lens.gameObject.activeInHierarchy||width<=0||height<=0||fps<=0){Sleep();return;}
            if(image==null||image.width!=width||image.height!=height){
                Sleep();FreeTexture();image=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){name="Студия • камера персонажа",antiAliasing=1,filterMode=FilterMode.Bilinear,useMipMap=false,autoGenerateMips=false};
                camera.targetTexture=image;ready=false;
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ProbeRequestedRate=fps;
#endif
            if(!cadence.TrySchedule(Time.unscaledTimeAsDouble,fps))return;
            // The physical mount establishes the framing on installation. A presenter leaning
            // or turning towards a second monitor must move within that frame, not steer it.
            camera.transform.SetPositionAndRotation(lens.position,lens.rotation);
            // Layer 29 is the desk-camera portrait. It is deliberately excluded from first-person eyes.
            camera.cullingMask=((room!=null?room.cullingMask:~0)|(1<<29))&~((1<<5)|(1<<30)|(1<<31));
            camera.enabled=true;
        }
        internal void Sleep(){if(camera!=null)camera.enabled=false;cadence.Reset();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ProbeRequestedRate=0;
#endif
        }
        void EndFrame(ScriptableRenderContext context,Camera c){if(c==camera){ready=true;RenderedFrames++;camera.enabled=false;}}
        void FreeTexture(){if(camera!=null)camera.targetTexture=null;if(image!=null){image.Release();UnityEngine.Object.Destroy(image);image=null;}}
        public void Dispose(){RenderPipelineManager.endCameraRendering-=EndFrame;Sleep();FreeTexture();if(camera!=null)UnityEngine.Object.Destroy(camera.gameObject);camera=null;}
    }
}
