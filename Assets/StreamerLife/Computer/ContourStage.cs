using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    // A real, isolated second camera renders ONLY the match layer to the PC, never the apartment
    // or a copy of the desktop. Authored mesh pack loaded once, reused by every lobby and round.
    internal sealed class ContourStage : IDisposable
    {
        private const int Layer=30;
        private readonly GameObject root;
        private readonly Camera camera;
        private readonly RenderTexture surface;
        private readonly ContourMeshBank bank;
        private readonly Material atlas,tubeFinish;
        private int finish=-1;
        private bool freezeAfterRender;
        private ContourRound frozenPreview;
        private readonly Dictionary<int,Material> swatches=new Dictionary<int,Material>();
        private Transform stage,tube,showcase;
        private Material sampleFinish;
        private readonly List<Transform> actors=new List<Transform>();
        private readonly List<Renderer> lamps=new List<Renderer>();
        private int tier=-1;
        private bool disposed;
        internal Camera Camera=>camera;
        internal Texture Surface=>surface;
        internal Vector3 World(ContourPoint p)=>root.transform.position+new Vector3((float)p.X,(float)p.Y,(float)p.Z);
        internal ContourStage(Transform owner)
        {
            root=new GameObject("КОНТУР • изолированная мини-арена");
            if(owner.gameObject.scene.IsValid()&&root.scene!=owner.gameObject.scene)
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,owner.gameObject.scene);
            root.transform.position=new Vector3(2176,-4096,2176);
            root.layer=Layer;
            try {
            bank=new ContourMeshBank();
            var seed=Resources.Load<Material>("Volna/ContourInk");
            if(seed==null)throw new InvalidOperationException("Не найден материал КОНТУРА.");
            atlas=new Material(seed){name="КОНТУР • палитра Kenney"};
            atlas.SetTexture("_UnlitColorMap",Resources.Load<Texture2D>("Volna/ContourPalette"));
            atlas.SetColor("_UnlitColor",Color.white);
            var cameraObject=new GameObject("Камера арены",typeof(Camera));
            cameraObject.transform.SetParent(root.transform,false);cameraObject.layer=Layer;camera=cameraObject.GetComponent<Camera>();
            camera.nearClipPlane=.045f;camera.farClipPlane=85;camera.fieldOfView=63;
            camera.cullingMask=1<<Layer;camera.useOcclusionCulling=false;camera.allowMSAA=false;camera.allowHDR=false;
            camera.clearFlags=CameraClearFlags.SolidColor;
            var hd=cameraObject.GetComponent<HDAdditionalCameraData>();if(hd==null)hd=cameraObject.AddComponent<HDAdditionalCameraData>();
            hd.clearColorMode=HDAdditionalCameraData.ClearColorMode.Color;
            hd.volumeLayerMask=0;hd.antialiasing=HDAdditionalCameraData.AntialiasingMode.None;
            surface=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32){name="Контур • экран",filterMode=FilterMode.Bilinear,antiAliasing=1,useMipMap=false,autoGenerateMips=false};
            surface.Create();camera.targetTexture=surface;camera.aspect=16f/9f;camera.enabled=false;
            tubeFinish=new Material(atlas){name="КОНТУР • экипированная расцветка"};
            tube=Model(camera.transform,"emitter",new Vector3(.20f,-.21f,.31f),new Vector3(.21f,.22f,.33f),tubeFinish);
            tube.localRotation=Quaternion.Euler(6,-6,-5);
            RenderPipelineManager.endCameraRendering+=OnRendered;
            } catch {Dispose();throw;}
        }
        private void OnRendered(ScriptableRenderContext context,Camera rendered)
        {
            if(rendered==camera&&freezeAfterRender){camera.enabled=false;freezeAfterRender=false;}
        }
        internal void SetFinish(int value)
        {
            if(finish==value)return;finish=value;
            int[] inks={0xffffff,0xaffadd,0xffbb99,0xc1acff};
            tubeFinish.SetColor("_UnlitColor",DeskPalette.Hex(inks[Mathf.Clamp(value,0,inks.Length-1)]));
        }
        internal void ShowFinish(int selected)
        {
            if(disposed)return;frozenPreview=null;freezeAfterRender=true;
            if(showcase==null){
                showcase=Node(root.transform,"Витрина расцветок").transform;
                showcase.localPosition=new Vector3(0,20,0);
                sampleFinish=new Material(atlas){name="Контур • образец краски"};
                var sample=Model(showcase,"emitter",new Vector3(0,.65f,0),new Vector3(.74f,.75f,1.34f),sampleFinish);
                sample.localRotation=Quaternion.Euler(0,30,-7);
                Block(showcase,"Постамент",new Vector3(0,.02f,0),new Vector3(2.15f,.12f,1.68f),0x445667);
                Block(showcase,"Линия",new Vector3(0,.085f,-.79f),new Vector3(1.84f,.012f,.026f),0xaecaf3);
            }
            if(stage!=null)stage.gameObject.SetActive(false);showcase.gameObject.SetActive(true);tube.gameObject.SetActive(false);
            int[] inks={0xffffff,0xaffadd,0xffbb99,0xc1acff};
            sampleFinish.SetColor("_UnlitColor",DeskPalette.Hex(inks[Mathf.Clamp(selected,0,3)]));
            var pos=showcase.position+new Vector3(1.52f,1.1f,-2.14f);
            camera.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(showcase.position+new Vector3(0,.48f,0)-pos));
            camera.fieldOfView=38;camera.GetComponent<HDAdditionalCameraData>().backgroundColorHDR=DeskPalette.Hex(0x273342);camera.enabled=true;
        }
        private Material Solid(int rgb)
        {
            if(swatches.TryGetValue(rgb,out var mat))return mat;
            mat=new Material(Resources.Load<Material>("Volna/ContourInk")){name="Контур • "+rgb.ToString("X6")};
            mat.SetColor("_UnlitColor",DeskPalette.Hex(rgb));swatches.Add(rgb,mat);return mat;
        }
        private static GameObject Node(Transform p,string name)
        {
            var obj=new GameObject(name);obj.layer=Layer;obj.transform.SetParent(p,false);return obj;
        }
        private Transform Model(Transform parent,string key,Vector3 position,Vector3 desired,Material material)
        {
            var obj=Node(parent,key);var mesh=bank.Get(key);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;var r=obj.AddComponent<MeshRenderer>();
            r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            var size=mesh.bounds.size;
            obj.transform.localScale=new Vector3(desired.x/size.x,desired.y/size.y,desired.z/size.z);
            obj.transform.localPosition=position-Vector3.Scale(mesh.bounds.center,obj.transform.localScale);
            return obj.transform;
        }
        private Transform Block(Transform parent,string name,Vector3 pos,Vector3 size,int color)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.layer=Layer;g.transform.SetParent(parent,false);
            var c=g.GetComponent<Collider>();c.enabled=false;UnityEngine.Object.Destroy(c);
            var r=g.GetComponent<Renderer>();r.sharedMaterial=Solid(color);r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            g.transform.localPosition=pos;g.transform.localScale=size;return g.transform;
        }

        internal void Map(ContourMap map)
        {
            if(map.Tier==tier)return;tier=map.Tier;
            if(stage!=null){stage.gameObject.SetActive(false);UnityEngine.Object.Destroy(stage.gameObject);}
            stage=Node(root.transform,"Станция "+ContourMap.Name(tier)).transform;actors.Clear();lamps.Clear();
            float x=(float)map.HalfX,z=(float)map.HalfZ;
            int accent=tier%3==0?0xf9aa6e:tier%3==1?0x9de0c9:0xa9a2ff;
            int sky=tier>=4?0x4c6088:0xa4c8db;
            camera.backgroundColor=DeskPalette.Hex(sky);camera.GetComponent<HDAdditionalCameraData>().backgroundColorHDR=DeskPalette.Hex(sky);
            Block(stage,"Пол",new Vector3(0,-.17f,0),new Vector3(x*2,.34f,z*2),0x526576);
            for(float i=-x+1;i<x;i+=2)Block(stage,"Шов",new Vector3(i,.003f,0),new Vector3(.025f,.012f,2*z),0x647988);
            for(float i=-z+1;i<z;i+=2)Block(stage,"Шов",new Vector3(0,.004f,i),new Vector3(2*x,.012f,.024f),0x627684);
            // Faceted perimeter, warm datum stripe, distinct silhouettes and landmarks per lobby.
            for(int i=0;i<4;i++){
                bool side=i<2;int sign=(i%2==0?1:-1);float h=2.65f;
                Vector3 p=side?new Vector3(sign*(x+.10f),h*.5f,0):new Vector3(0,h*.5f,sign*(z+.10f));
                Vector3 sz=side?new Vector3(.22f,h,2*z+.30f):new Vector3(2*x+.30f,h,.22f);
                Block(stage,"Панель",p,sz,side?0x778893:0x9aa3a1);
                Vector3 ribbon=sz;ribbon.y=.11f;ribbon.x+=.025f;ribbon.z+=.025f;p.y=2.15f;
                Block(stage,"Линия сектора",p,ribbon,accent);
            }
            foreach(var b in map.Blocks){
                Vector3 d=new Vector3((float)b.W,(float)b.H,(float)b.D);
                Vector3 at=new Vector3((float)b.X,d.y*.5f,(float)b.Z);
                Block(stage,"Укрытие",at,d,0x435769);
                Block(stage,"Кромка",at+new Vector3(0,d.y*.5f-.06f,0),new Vector3(d.x+.035f,.09f,d.z+.035f),accent);
                Model(stage,"baffle",new Vector3(at.x,.28f,at.z),new Vector3(d.x+.03f,.52f,d.z+.04f),atlas);
            }
            for(int k=0;k<8;k++){
                float angle=k*45*Mathf.Deg2Rad;
                Vector3 pos=new Vector3(Mathf.Sin(angle)*(x+4.8f),0,Mathf.Cos(angle)*(z+4.8f));
                Model(stage,"plinth",pos+Vector3.up*1.6f,new Vector3(6,3,6),atlas);
                Model(stage,"reeds",pos+Vector3.up*4.3f,new Vector3(1.7f,2.4f,1.7f),atlas);
                if(k%2==0)Model(stage,"cloud",pos*2+Vector3.up*(8+k*.24f),new Vector3(6,1.5f,3.8f),atlas);
            }
            for(int i=0;i<map.BotCount;i++){
                var a=Node(stage,"Соперник "+(i+1)).transform;
                Model(a,"opponent",new Vector3(0,1.13f,0),new Vector3(1.03f,1.19f,.86f),atlas);
                var light=Block(a,"Индикатор",new Vector3(0,1.95f,0),new Vector3(.34f,.09f,.12f),0xff8a94);
                actors.Add(a);lamps.Add(light.GetComponent<Renderer>());
            }
        }
        internal void Present(ContourRound r,bool preview,bool reduced)
        {
            if(r==null||disposed)return;
            if(preview&&ReferenceEquals(frozenPreview,r)&&surface.IsCreated())return;
            frozenPreview=preview?r:null;freezeAfterRender=preview;
            if(!surface.IsCreated())surface.Create();
            Map(r.Map);stage.gameObject.SetActive(true);
            if(showcase!=null)showcase.gameObject.SetActive(false);
            camera.fieldOfView=63;camera.GetComponent<HDAdditionalCameraData>().backgroundColorHDR=camera.backgroundColor;camera.enabled=true;
            var rot=Quaternion.Euler((float)-r.Pitch,(float)r.Yaw,0);
            camera.transform.SetPositionAndRotation(World(r.Eye),rot);
            tube.gameObject.SetActive(!preview);
            if(!preview)tube.localRotation=Quaternion.Euler(6-(reduced?0:(float)r.PulseFlash*7),-6,-5);
            for(int i=0;i<actors.Count;i++){
                var bot=r.Bots[i];var a=actors[i];a.gameObject.SetActive(bot.Active);if(!bot.Active)continue;
                a.localPosition=new Vector3((float)bot.Position.X, reduced?0:Mathf.Sin((float)r.Elapsed*2+i)*.035f,(float)bot.Position.Z);
                a.localRotation=Quaternion.Euler(0,(float)bot.Heading,0);
                lamps[i].sharedMaterial=Solid(bot.Flash>.1?0xffffff:bot.TagCharge>.5?0xffdf82:0xf88395);
            }
        }
        internal void Sleep(){if(!disposed){camera.enabled=false;frozenPreview=null;freezeAfterRender=false;}}
        public void Dispose(){
            if(disposed)return;disposed=true;RenderPipelineManager.endCameraRendering-=OnRendered;
            if(camera!=null){camera.enabled=false;camera.targetTexture=null;}if(surface!=null){surface.Release();UnityEngine.Object.Destroy(surface);}
            if(root!=null){root.SetActive(false);UnityEngine.Object.Destroy(root);}bank?.Dispose();
            if(atlas!=null)UnityEngine.Object.Destroy(atlas);if(tubeFinish!=null)UnityEngine.Object.Destroy(tubeFinish);if(sampleFinish!=null)UnityEngine.Object.Destroy(sampleFinish);
            foreach(var m in swatches.Values)UnityEngine.Object.Destroy(m);
        }
    }
}
