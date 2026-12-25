using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Unity.Profiling;

namespace StreamerLifeTrue
{
    // A real, isolated second camera renders ONLY the match layer to the PC, never the apartment
    // or a copy of the desktop. Authored mesh pack loaded once, reused by every lobby and round.
    internal sealed class ContourStage : IDisposable
    {
        private const int Layer=30;
        private readonly GameObject root;
        private readonly Camera camera;
        private readonly HDAdditionalCameraData hd;
        private ContourArchitectureView shell;
        private bool showcaseLens;
        private readonly RenderTexture surface;
        private readonly ContourMeshBank bank;
        private readonly ContourRivalBank rivals;
        private readonly List<ContourRivalBank.Display> athletes=new List<ContourRivalBank.Display>();
        private readonly Material atlas,tubeFinish;
        private readonly ContourLighting lighting;
        private readonly ContourPulseFx fx;
        private int finish=-1;
        private bool freezeAfterRender,lightsOffAfterRender;
        private float nextObserverRender;
        private static readonly ProfilerMarker DrawMarker=new ProfilerMarker("StreamerLife.Contour.Present");
        private ContourRound frozenPreview;
        private readonly Dictionary<int,Material> swatches=new Dictionary<int,Material>();
        private Transform stage,tube,showcase;
        private Material sampleFinish;
        private readonly List<Transform> actors=new List<Transform>();
        private Transform friendActor;
        private ContourRivalBank.Display friendDisplay;
        private ContourFriendVisual friendVisual;
        private string shownFriendId;
        private readonly List<Renderer> lamps=new List<Renderer>();
        private int tier=-1;
        private bool disposed;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal int RenderedFrames {get;private set;}
        private int lastLightReport=int.MinValue;
        internal int ProbeVisibleSportBodies {get {int n=0;foreach(var a in athletes)if(a.VisibleBody)n++;return n;}}
        internal bool ProbeFriendVisible(string id)=>shownFriendId==id&&friendActor!=null&&friendActor.gameObject.activeInHierarchy&&friendDisplay!=null&&friendDisplay.VisibleGeometry&&friendVisual!=null&&friendVisual.MarkerVisible;
        internal bool ProbeFriendBandVisible(string id)=>ProbeFriendVisible(id)&&friendVisual.BandVisible;
#endif
        internal Camera Camera=>camera;
        internal Texture Surface=>surface;
        internal Vector3 World(ContourPoint p)=>root.transform.position+new Vector3((float)p.X,(float)p.Y,(float)p.Z);
        internal ContourStage(Transform owner,bool spectator=false)
        {
            root=new GameObject("КОНТУР • изолированная мини-арена");
            if(owner.gameObject.scene.IsValid()&&root.scene!=owner.gameObject.scene)
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,owner.gameObject.scene);
            // A local channel feed has its own camera/volume/geometry; it never moves the player match.
            root.transform.position=new Vector3(2176,spectator?-8192:-4096,2176);
            root.layer=Layer;
            try {
            bank=new ContourMeshBank();rivals=ContourRivalBank.Borrow();
            var seed=Resources.Load<Material>("Volna/ContourCeramic");
            if(seed==null)throw new InvalidOperationException("Не найден материал КОНТУРА.");
            atlas=new Material(seed){name="КОНТУР • палитра Kenney"};
            var playerPalette=Resources.Load<Texture2D>("Volna/ContourPalette");
            if(playerPalette==null)throw new InvalidOperationException("Не найдена цветовая палитра арены.");
            atlas.SetTexture("_DetailMap",null);atlas.DisableKeyword("_DETAIL_MAP");atlas.SetTexture("_BaseColorMap",playerPalette);atlas.SetColor("_BaseColor",Color.white);atlas.SetFloat("_Smoothness",.32f);
            lighting=new ContourLighting(root.transform,Layer);
            var cameraObject=new GameObject("Камера арены",typeof(Camera));
            cameraObject.transform.SetParent(root.transform,false);cameraObject.layer=Layer;camera=cameraObject.GetComponent<Camera>();
            camera.nearClipPlane=.045f;camera.farClipPlane=85;camera.fieldOfView=ContourViewRecipe.VerticalFov;
            camera.cullingMask=1<<Layer;camera.allowMSAA=false;camera.allowHDR=false;
            camera.clearFlags=CameraClearFlags.SolidColor;
            hd=cameraObject.GetComponent<HDAdditionalCameraData>();if(hd==null)hd=cameraObject.AddComponent<HDAdditionalCameraData>();
            hd.clearColorMode=HDAdditionalCameraData.ClearColorMode.Color;
            hd.volumeLayerMask=1<<Layer;hd.volumeAnchorOverride=cameraObject.transform;hd.antialiasing=HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing;
            surface=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32){name="Контур • экран",filterMode=FilterMode.Bilinear,antiAliasing=1,useMipMap=false,autoGenerateMips=false};
            if(!surface.Create())throw new InvalidOperationException("Не удалось создать графическую поверхность мини-игры.");
            camera.targetTexture=surface;camera.aspect=16f/9f;camera.enabled=false;
            tubeFinish=new Material(atlas){name="КОНТУР • экипированная расцветка"};
            tube=Model(camera.transform,"emitter",V(ContourViewRecipe.ToolCenter),V(ContourViewRecipe.ToolSize),tubeFinish);
            tube.localRotation=Quaternion.Euler(V(ContourViewRecipe.ToolEuler));
            fx=new ContourPulseFx(root.transform,Layer,Solid(0xa6ddcf),Solid(0xf1ad82));
            tube.GetComponentInChildren<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            RenderPipelineManager.endCameraRendering+=OnRendered;
            } catch {Dispose();throw;}
        }
        private void OnRendered(ScriptableRenderContext context,Camera rendered)
        {
            if(rendered!=camera)return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            RenderedFrames++;
            int lightingScene=showcaseLens?-2:tier;
            if(lastLightReport!=lightingScene){lastLightReport=lightingScene;lighting.ReportRendered(rendered,tier,showcaseLens);}
#endif
            if(freezeAfterRender){camera.enabled=false;if(lightsOffAfterRender)lighting?.Set(false,false);freezeAfterRender=false;}
        }
        private int requestedHeight=540;
        internal void SetSurfaceDemand(bool playing,bool direct)
        {
            if(disposed||surface==null)return;
            int height=ContourViewRecipe.SurfaceHeight(Screen.width,Screen.height,playing,direct,SystemInfo.graphicsMemorySize);
            if(requestedHeight==height)return;requestedHeight=height;
            int oldWidth=surface.width,oldHeight=surface.height;
            if(oldHeight==height)return;
            // Keep the RenderTexture object itself stable: all miniatures/full views reference it.
            // Roll back to the last good size if the larger target cannot be allocated.
            camera.targetTexture=null;
            try{
                surface.Release();surface.width=height*16/9;surface.height=height;
                if(!surface.Create())throw new InvalidOperationException("Не удалось создать новый размер.");
            }catch(Exception e){
                surface.Release();surface.width=oldWidth;surface.height=oldHeight;
                if(surface.Create())Debug.LogWarning("КОНТУР: оставлен прежний размер изображения. "+e.Message);
                else Debug.LogError("КОНТУР: графическая поверхность потеряна. "+e.Message);
            }finally{camera.targetTexture=surface;frozenPreview=null;}
        }
        internal void SetFinish(int value)
        {
            if(finish==value)return;finish=value;
            int[] inks={0xffffff,0xaffadd,0xffbb99,0xc1acff};
            tubeFinish.SetColor("_BaseColor",DeskPalette.Hex(inks[Mathf.Clamp(value,0,inks.Length-1)]));
        }
        internal void ShowFinish(int selected)
        {
            if(disposed)return;frozenPreview=null;freezeAfterRender=true;lightsOffAfterRender=true;
            if(showcase==null){
                showcase=Node(root.transform,"Витрина расцветок").transform;
                showcase.localPosition=new Vector3(0,20,0);
                sampleFinish=new Material(atlas){name="Контур • образец краски"};
                var sample=Model(showcase,"emitter",new Vector3(0,.65f,0),new Vector3(.74f,.75f,1.34f),sampleFinish);
                sample.localRotation=Quaternion.Euler(0,30,-7);
                Block(showcase,"Постамент",new Vector3(0,.02f,0),new Vector3(2.15f,.12f,1.68f),0x445667);
                Block(showcase,"Линия",new Vector3(0,.085f,-.79f),new Vector3(1.84f,.012f,.026f),0xaecaf3);
            }
            lighting.Set(true,true);if(stage!=null)stage.gameObject.SetActive(false);showcase.gameObject.SetActive(true);tube.gameObject.SetActive(false);
            int[] inks={0xffffff,0xaffadd,0xffbb99,0xc1acff};
            sampleFinish.SetColor("_BaseColor",DeskPalette.Hex(inks[Mathf.Clamp(selected,0,3)]));
            var pos=showcase.position+new Vector3(1.52f,1.1f,-2.14f);
            camera.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(showcase.position+new Vector3(0,.48f,0)-pos));
            showcaseLens=true;camera.fieldOfView=38;hd.backgroundColorHDR=DeskPalette.Hex(0x273342);camera.enabled=true;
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
            var pivot=Node(parent,key).transform;pivot.localPosition=position;
            var obj=Node(pivot,"Сетка");var mesh=bank.Get(key);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;var r=obj.AddComponent<MeshRenderer>();
            r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;
            var size=mesh.bounds.size;
            obj.transform.localScale=new Vector3(desired.x/size.x,desired.y/size.y,desired.z/size.z);
            obj.transform.localPosition=-Vector3.Scale(mesh.bounds.center,obj.transform.localScale);
            return pivot;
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
            if(stage!=null){friendVisual?.Dispose();stage.gameObject.SetActive(false);UnityEngine.Object.Destroy(stage.gameObject);}
            stage=Node(root.transform,"Станция "+ContourMap.Name(tier)).transform;actors.Clear();lamps.Clear();athletes.Clear();friendActor=null;friendDisplay=null;friendVisual=null;shownFriendId=null;
            shell?.Dispose();lighting.Tier(tier);var architecture=new ContourArchitecture(map);
            shell=new ContourArchitectureView(stage.gameObject,architecture,atlas);
            camera.backgroundColor=DeskPalette.Hex(architecture.Sky);hd.backgroundColorHDR=ArenaBackdrop(camera.backgroundColor);
            foreach(var b in map.Blocks)
                Model(stage,"baffle",new Vector3((float)b.X,.24f,(float)b.Z),new Vector3((float)b.W+.02f,.47f,(float)b.D+.02f),atlas);
            // The industrial skyline, glazing and fixtures are baked into the shell.
            // No floating cloud, isolated stone columns or decorative trophy renderers.
            for(int i=0;i<map.BotCount;i++){
                var a=Node(stage,"Соперник "+(i+1)).transform;
                athletes.Add(new ContourRivalBank.Display(rivals,a,i));
                var light=Block(a,"Индикатор",new Vector3(0,1.95f,0),new Vector3(.58f,.077f,.15f),0xff8a94);
                actors.Add(a);lamps.Add(light.GetComponent<Renderer>());
            }
        }
        private void PresentFriend(ContourRound round,bool reduced)
        {
            var f=round.Teammate;
            if(f==null){
                if(friendActor!=null){friendActor.gameObject.SetActive(false);friendDisplay.Hide();shownFriendId=null;}
                return;
            }
            if(friendActor==null){
                friendActor=Node(stage,"Союзный участник КОНТУРА").transform;
                friendDisplay=new ContourRivalBank.Display(rivals,friendActor,19);
                // Peer-authored verified cloth cuff and volumetric double mark. Bind *after*
                // Display creates the real weighted mesh and bones, never an avatar override.
                friendVisual=new ContourFriendVisual(friendActor);
            }
            if(shownFriendId!=f.FriendId){shownFriendId=f.FriendId;friendActor.gameObject.name="Союзник • "+shownFriendId;}
            if(friendActor.gameObject.activeSelf!=f.Active)friendActor.gameObject.SetActive(f.Active);
            if(!f.Active){friendDisplay.Hide();return;}
            friendActor.localPosition=V(f.Position);friendActor.localRotation=Quaternion.Euler(0,(float)f.Heading,0);
            friendDisplay.Pose(friendActor.localPosition,(float)f.Heading,round.Elapsed,(V(round.Eye)-friendActor.localPosition).sqrMagnitude);
            friendVisual.Tick(reduced?0f:(float)f.PulseFlash);
        }
        internal void Present(ContourRound r,bool preview,bool reduced,bool controlling=false)
        {
            using var scope=DrawMarker.Auto();
            if(r==null||disposed)return;
            bool rest=preview||r.Done;
            if(rest&&ReferenceEquals(frozenPreview,r)&&surface.IsCreated())return;
            if(!rest&&!controlling&&Time.unscaledTime<nextObserverRender&&surface.IsCreated())return;
            if(!rest&&!controlling)nextObserverRender=Time.unscaledTime+1f/30f;
            // Captured game keeps rendering every frame. When reading chat, the small video
            // feed updates at 30Hz while the authoritative round still advances fixed 60Hz;
            // a finished score frame is static, not a permanently rendering second 3D world.
            frozenPreview=rest?r:null;freezeAfterRender=rest||!controlling;
            lightsOffAfterRender=rest;
            if(!surface.IsCreated())surface.Create();
            Map(r.Map);if(!stage.gameObject.activeSelf)stage.gameObject.SetActive(true);
            if(showcase!=null&&showcase.gameObject.activeSelf)showcase.gameObject.SetActive(false);
            if(showcaseLens){showcaseLens=false;camera.fieldOfView=ContourViewRecipe.VerticalFov;hd.backgroundColorHDR=ArenaBackdrop(camera.backgroundColor);}if(!camera.enabled)camera.enabled=true;lighting.Set(true,false);
            var rot=Quaternion.Euler((float)-r.Pitch,(float)r.Yaw,0);
            camera.transform.SetPositionAndRotation(World(r.Eye),rot);
            if(tube.gameObject.activeSelf==preview)tube.gameObject.SetActive(!preview);
            if(!preview){tube.localRotation=Quaternion.Euler(V(ContourViewRecipe.ToolEuler)+Vector3.left*(reduced?0:(float)r.PulseFlash*5));fx.Tick(r,reduced);}
            var eye=V(r.Eye);
            for(int i=0;i<actors.Count;i++){
                var bot=r.Bots[i];var a=actors[i];if(a.gameObject.activeSelf!=bot.Active)a.gameObject.SetActive(bot.Active);if(!bot.Active){athletes[i].Hide();continue;}
                a.localPosition=new Vector3((float)bot.Position.X, 0,(float)bot.Position.Z);
                a.localRotation=Quaternion.Euler(0,(float)bot.Heading,0);
                athletes[i].Pose(a.localPosition,(float)bot.Heading,r.Elapsed,(eye-a.localPosition).sqrMagnitude);
                lamps[i].sharedMaterial=Solid(bot.Flash>.1?0xffffff:bot.TagCharge>.5?0xffdf82:0xf88395);
            }
            PresentFriend(r,reduced);
        }
        internal void Pulse(ContourRound r,ContourPulse result,bool reduced)
        {
            if(disposed||tube==null)return;
            fx.Fire(r,result,tube.TransformPoint(new Vector3(0,.008f,-.195f)),reduced);
        }
        // HDRP clears its scene-linear buffer with this value; our authored palette
        // consists of sRGB hex swatches. Keep a restrained, readable, non-emissive
        // backdrop instead of feeding them directly as very bright linear channels.
        internal static Color ArenaBackdrop(Color srgb)
        {
            var linear=srgb.linear*.72f;linear.a=1f;return linear;
        }
        private static Vector3 V(ContourPoint p)=>new Vector3((float)p.X,(float)p.Y,(float)p.Z);
        internal void Sleep(){fx?.Clear();if(!disposed){camera.enabled=false;lighting?.Set(false,false);frozenPreview=null;freezeAfterRender=false;nextObserverRender=0;}}
        public void Dispose(){
            if(disposed)return;disposed=true;RenderPipelineManager.endCameraRendering-=OnRendered;
            if(camera!=null){camera.enabled=false;camera.targetTexture=null;}if(surface!=null){surface.Release();UnityEngine.Object.Destroy(surface);}
            friendVisual?.Dispose();if(root!=null){root.SetActive(false);UnityEngine.Object.Destroy(root);}bank?.Dispose();rivals?.Release();shell?.Dispose();lighting?.Dispose();
            if(atlas!=null)UnityEngine.Object.Destroy(atlas);if(tubeFinish!=null)UnityEngine.Object.Destroy(tubeFinish);if(sampleFinish!=null)UnityEngine.Object.Destroy(sampleFinish);
            foreach(var m in swatches.Values)UnityEngine.Object.Destroy(m);
        }
    }
}
