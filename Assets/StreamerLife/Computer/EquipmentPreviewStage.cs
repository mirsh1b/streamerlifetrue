using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    // One static preview of the ACTUAL model/materials used by the physical workstation.
    // No extra camera/audio listener while walking or after closing the catalogue.
    internal sealed class EquipmentPreviewStage : IDisposable
    {
        const int Layer=31;
        private GameObject root,model;
        private Camera view;
        private RenderTexture surface;
        private VolumeProfile profile;
        private Light key,fill;
        internal Texture Surface=>surface;
        internal static EquipmentPreviewStage TryCreate(Transform owner,string sku,bool channel=false)
        {
            var stage=new EquipmentPreviewStage();
            try{
                if(!stage.Build(owner,sku,channel)){stage.Dispose();return null;}
                return stage;
            }catch{stage.Dispose();throw;}
        }
        private bool Build(Transform owner,string sku,bool channel)
        {
            root=new GameObject("Витрина реальной техники");root.transform.position=new Vector3(2816,channel?-10240:-4096,2816);
            if(owner.gameObject.scene.IsValid()&&root.scene!=owner.gameObject.scene)
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,owner.gameObject.scene);
            root.layer=Layer;model=EquipmentPreviewMaker.Create(sku,root.transform);if(model==null)return false;
            foreach(var node in model.GetComponentsInChildren<Transform>(true))node.gameObject.layer=Layer;
            var renderers=model.GetComponentsInChildren<Renderer>(true);if(renderers.Length==0)return false;
            Bounds bounds=renderers[0].bounds;foreach(var r in renderers){bounds.Encapsulate(r.bounds);r.receiveShadows=true;}
            float radius=Mathf.Max(.035f,bounds.extents.magnitude);
            if(float.IsInfinity(radius)||float.IsNaN(radius)||radius>10)return false;
            Vector3 center=bounds.center;
            var cameraObject=new GameObject("Камера витрины",typeof(Camera));cameraObject.layer=Layer;
            cameraObject.transform.SetParent(root.transform,false);view=cameraObject.GetComponent<Camera>();view.enabled=false;
            view.fieldOfView=36;view.nearClipPlane=Mathf.Max(.003f,radius*.035f);view.farClipPlane=radius*20+2;
            view.transform.position=center+new Vector3(.82f,.42f,-1.37f).normalized*radius/Mathf.Sin(view.fieldOfView*Mathf.Deg2Rad*.5f)*1.13f;
            view.transform.rotation=Quaternion.LookRotation(center-view.transform.position,Vector3.up);view.cullingMask=1<<Layer;
            view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=DeskPalette.Hex(0x282828);view.allowMSAA=false;
            var hd=cameraObject.GetComponent<HDAdditionalCameraData>()??cameraObject.AddComponent<HDAdditionalCameraData>();
            hd.clearColorMode=HDAdditionalCameraData.ClearColorMode.Color;hd.backgroundColorHDR=view.backgroundColor;hd.volumeLayerMask=1<<Layer;
            hd.antialiasing=HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing;
            var zone=new GameObject("Свет витрины");zone.layer=Layer;zone.transform.SetParent(root.transform,false);zone.transform.position=center;
            var boundsCollider=zone.AddComponent<BoxCollider>();boundsCollider.isTrigger=true;boundsCollider.size=Vector3.one*(radius*20+4);
            var volume=zone.AddComponent<Volume>();volume.isGlobal=false;volume.priority=35;volume.weight=1;
            profile=ScriptableObject.CreateInstance<VolumeProfile>();volume.sharedProfile=profile;
            var exposure=profile.Add<Exposure>(false);exposure.mode.Override(ExposureMode.Fixed);exposure.fixedExposure.Override(5.5f);
            var tone=profile.Add<Tonemapping>(false);tone.mode.Override(TonemappingMode.Neutral);
            key=Spot(center+new Vector3(-2,3,-2)*radius,center,radius,2200,new Color(1,.95f,.89f));
            fill=Spot(center+new Vector3(2,.8f,-1)*radius,center,radius,650,new Color(.83f,.91f,1));
            surface=new RenderTexture(480,270,24,RenderTextureFormat.ARGB32){name="Техника • настоящий предпросмотр",filterMode=FilterMode.Bilinear,antiAliasing=1};
            if(!surface.Create())return false;
            view.targetTexture=surface;view.aspect=16f/9f;RenderPipelineManager.endCameraRendering+=OnRendered;view.enabled=true;
            return true;
        }
        private Light Spot(Vector3 origin,Vector3 target,float radius,float lux,Color color)
        {
            var o=new GameObject("Свет образца");o.layer=Layer;o.transform.SetParent(root.transform,false);o.transform.position=origin;o.transform.LookAt(target);
            var light=o.AddComponent<Light>();light.type=LightType.Spot;light.spotAngle=105;light.range=radius*12+1;
            light.lightUnit=LightUnit.Candela;light.intensity=lux*Mathf.Max(.005f,(origin-target).sqrMagnitude);light.color=color;
            var hd=o.GetComponent<HDAdditionalLightData>()??o.AddComponent<HDAdditionalLightData>();hd.EnableShadows(false);return light;
        }
        private void OnRendered(ScriptableRenderContext context,Camera rendered)
        {if(rendered==view){view.enabled=false;if(key!=null)key.enabled=false;if(fill!=null)fill.enabled=false;}}
        public void Dispose()
        {
            RenderPipelineManager.endCameraRendering-=OnRendered;
            if(view!=null){view.enabled=false;view.targetTexture=null;}
            if(surface!=null){surface.Release();UnityEngine.Object.Destroy(surface);}
            if(root!=null){root.SetActive(false);UnityEngine.Object.Destroy(root);}
            if(profile!=null){foreach(var effect in profile.components)if(effect!=null)UnityEngine.Object.Destroy(effect);UnityEngine.Object.Destroy(profile);}
            surface=null;root=null;profile=null;
        }
    }
}
