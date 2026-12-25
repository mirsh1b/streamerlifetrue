using System;
using System.Collections.Generic;
using UnityEngine;

namespace StreamerLifeTrue
{
    /// <summary>One physical workstation. Authored desk-local origin is at floor level; +Z is the player's gaze.</summary>
    public sealed class WorkstationRig : MonoBehaviour
    {
        public Transform Pc { get; private set; }
        public Transform SeatEye { get; private set; }
        public Transform ScreenCenter { get; private set; }
        public Transform MicrophoneMount { get; private set; }
        public Transform DeskInteract { get; private set; }
        public Transform StandExit { get; private set; }
        public Transform Chair { get; private set; }
        public Transform DeskSurface { get; private set; }
        public Transform Monitor { get; private set; }
        // Physical 16:9 panel; this independently addressable anchor has unit scale.
        public Transform SecondaryMonitor { get; private set; }
        public Transform SecondaryScreenCenter { get; private set; }
        public const float SecondaryPanelWidth = .43928f;
        public const float SecondaryPanelHeight = .247095f;
        private const float SideDisplayScale = .76f;
        private static readonly Vector3 SideDisplayBase = new Vector3(-.529f,.7401f,.156f);
        private const float SideDisplayYaw = -28f;
        public Transform Keyboard { get; private set; }
        public Transform Mouse { get; private set; }
        public Transform OldMicrophone { get; private set; }
        public Transform NewMicrophone { get; private set; }
        // Retained source compatibility for integrations rolling forward; the removed lamp has no scene object.
        public Transform LampSwitch => null;

        // Filled by Unity JsonUtility, not by direct C# assignment.
#pragma warning disable CS0649
        [Serializable] private sealed class Plan { public Item[] objects; }
        [Serializable] private sealed class Item { public string name; public float[] p,r,s; }

#pragma warning restore CS0649
        private Transform budgetLead, studioLead;
        BoxCollider microphoneCapsuleCollider,popScreenCollider;bool broadcastHead;
        public void SetStudioMicrophone(string sku)
        {
            bool pro=sku=="mic_broadcast";if(broadcastHead==pro||mechanism==null)return;
            mechanism.SetBroadcastCapsule(pro);broadcastHead=pro;
            microphoneCapsuleCollider.center=pro?new Vector3(0,.008f,-.062f):new Vector3(0,.075f,-.005f);
            microphoneCapsuleCollider.size=pro?new Vector3(.109f,.166f,.190f):new Vector3(.15f,.23f,.16f);
            popScreenCollider.enabled=!pro;
        }
        private bool broadcastKnown,lastBroadcast;
        private DeskFinish finish;
        private StudioDevices devices;
        internal SceneConsolePanel SceneConsole=>devices?.Console;
        public Transform StudioLens => devices?.Lens;
        public Transform StudioSubject => devices?.Subject;
        internal Transform StudioFramingCenter => devices?.FramingCenter;
        public void SetStudioEquipment(string cameraSku,string pcSku,string controllerSku)
            => devices?.Apply(cameraSku,pcSku,controllerSku);
        public void SetPerformerSeated(bool seated) => devices?.SetPerformerSeated(seated);
        private DeskMatRig deskMat;
        public string EquippedDeskMatId => deskMat?.Current ?? "mat_starter";
        public void SetMousepad(string sku)
        {
            deskMat?.Set(sku);
            devices?.RefreshContact();
            mechanism?.RefreshSupport();
            RegisterSideDisplay();
        }
        // The career/shop layer supplies ownership. This rig never buys, charges or saves.
        public void SetSecondaryMonitorInstalled(bool installed)
        {
            if (installed && !SecondaryMonitor)
            {
                SecondaryMonitor=Spawn("Monitor",transform).transform;
                SecondaryMonitor.name="Боковой монитор 21″";
                SecondaryMonitor.localScale=Vector3.one*SideDisplayScale;
                SecondaryMonitor.localRotation=Quaternion.Euler(0,SideDisplayYaw,0);
                Box(SecondaryMonitor,new Vector3(0,.282f,-.021f),new Vector3(.59f,.352f,.073f));
                Box(SecondaryMonitor,new Vector3(0,.104f,0),new Vector3(.073f,.207f,.075f));
                // Sibling, not child of the scaled mesh: a canvas mounted here remains in metres.
                SecondaryScreenCenter=Anchor("SecondaryScreenCenter",Vector3.zero);
                MonitorDiffuseEmission.Mount(SecondaryScreenCenter,SecondaryPanelWidth,SecondaryPanelHeight,true);
            }
            if (!SecondaryMonitor) return;
            RegisterSideDisplay();
            SecondaryMonitor.gameObject.SetActive(installed);
            SecondaryScreenCenter.gameObject.SetActive(installed);
        }
        private void RegisterSideDisplay()
        {
            if (!SecondaryMonitor || !SecondaryScreenCenter) return;
            float lift=deskMat!=null && deskMat.Current.StartsWith("mat_desk_",StringComparison.Ordinal) ? .00305f : 0f;
            SecondaryMonitor.localPosition=SideDisplayBase+Vector3.up*lift;
            SecondaryScreenCenter.position=SecondaryMonitor.TransformPoint(new Vector3(0,.2881f,-.0465f));
            SecondaryScreenCenter.rotation=SecondaryMonitor.rotation*Quaternion.Euler(3,0,0);
        }
        private BroadcastMicMechanism mechanism;
        public int DeskFinishIndex => finish?.Current ?? 0;
        public float StreamingMicPose => mechanism?.Pose ?? 0f;
        public void SetDeskFinish(int index) => finish?.Apply(index);
        public void SetStreamingMicPose(bool active)
        {
            mechanism?.SetStreaming(active);
            if(Application.isPlaying && ApartmentAudio.Instance)
            {
                bool studio=NewMicrophone && NewMicrophone.gameObject.activeSelf;
                Vector3 where=studio && mechanism!=null?mechanism.Capsule.position:OldMicrophone.position;
                ApartmentAudio.Instance.SetEncoderActive(Pc,active,broadcastKnown && lastBroadcast!=active,studio,where);
            }
            broadcastKnown=true;lastBroadcast=active;
        }
        // Shared clock step for this component and deterministic native presentation tests.
        // GameFlow only sets targets; it must not drive a second clock.
        public void AdvancePresentation(float deltaSeconds){mechanism?.Tick(deltaSeconds);devices?.Tick(deltaSeconds);}
        private void Update() => AdvancePresentation(Time.unscaledDeltaTime);
        internal void AdvanceStudioPerformer(float dt,StudioMotionInput pose)=>devices?.Animate(dt,pose);
        private void OnDestroy() => mechanism?.Dispose();
        private const string Root = "Workstation/";
        private static Vector3 V(float[] xyz) => new Vector3(xyz[0],xyz[1],xyz[2]);

        public static WorkstationRig Create(Transform deskAnchor)
        {
            if (!deskAnchor) throw new ArgumentNullException(nameof(deskAnchor));
            var existing = deskAnchor.GetComponentInChildren<WorkstationRig>(true);
            if (existing) return existing;
            var go = new GameObject("Стол стримера");
            go.transform.SetParent(deskAnchor,false);
            var rig = go.AddComponent<WorkstationRig>();
            rig.Assemble();
            return rig;
        }

        private void Assemble()
        {
            var json = Resources.Load<TextAsset>(Root+"Placement");
            if (!json) throw new InvalidOperationException("Missing workstation placement.");
            var items = new Dictionary<string,Transform>(StringComparer.Ordinal);
            foreach (var spec in JsonUtility.FromJson<Plan>(json.text).objects)
            {
                var item = Spawn(spec.name,transform).transform;
                item.localPosition=V(spec.p); item.localRotation=Quaternion.Euler(V(spec.r)); item.localScale=V(spec.s);
                items.Add(spec.name,item);
            }
            Pc=items["Tower"]; Chair=items["Chair"]; DeskSurface=items["Desk"]; Monitor=items["Monitor"];
            Keyboard=items["Keyboard"]; Mouse=items["Mouse"];
            budgetLead=items["BudgetLead"]; studioLead=items["StudioLead"];
            OldMicrophone=items["OldMic"]; NewMicrophone=items["StudioMic"];
            Box(DeskSurface,new Vector3(0,.728f,0),new Vector3(1.40f,.025f,.70f));
            foreach(float x in new[]{-.63f,.63f}) foreach(float z in new[]{-.3f,.3f})
                Box(DeskSurface,new Vector3(x,.357f,z),new Vector3(.026f,.713f,.05f));
            Box(Pc,new Vector3(0,.234f,0),new Vector3(.214f,.468f,.442f));
            Box(Chair,new Vector3(0,.456f,0),new Vector3(.50f,.085f,.47f));
            Box(Chair,new Vector3(0,.819f,-.243f),new Vector3(.465f,.60f,.10f));
            Box(Chair,new Vector3(0,.176f,0),new Vector3(.45f,.34f,.45f));
            Box(Monitor,new Vector3(0,.282f,-.021f),new Vector3(.59f,.352f,.073f));
            Box(Monitor,new Vector3(0,.104f,0),new Vector3(.073f,.207f,.075f));
            Box(OldMicrophone,new Vector3(0,.139f,0),new Vector3(.141f,.278f,.163f));
            finish=new DeskFinish(DeskSurface);
            mechanism=new BroadcastMicMechanism(transform,OldMicrophone,NewMicrophone,budgetLead,studioLead);
            microphoneCapsuleCollider=Box(mechanism.Capsule,new Vector3(0,.075f,-.005f),new Vector3(.15f,.23f,.16f));
            popScreenCollider=Box(mechanism.Capsule,new Vector3(0,.115f,-.130f),new Vector3(.151f,.151f,.014f));
            Box(NewMicrophone,new Vector3(0,.027f,-.014f),new Vector3(.072f,.21f,.09f));
            Box(Keyboard,new Vector3(0,.021f,0),new Vector3(.36f,.042f,.138f));
            Box(Mouse,new Vector3(.082f,.024f,-.035f),new Vector3(.072f,.042f,.126f));
            SeatEye=Anchor("SeatEye",new Vector3(0,1.205f,-.765f));
            ScreenCenter=Anchor("ScreenCenter",new Vector3(0,1.0282f,.1135f));
            ScreenCenter.localRotation=Quaternion.Euler(3f,0,0);
            MonitorDiffuseEmission.Mount(ScreenCenter,MonitorViewport.WidthMeters,MonitorViewport.WidthMeters/MonitorViewport.Aspect,false);
            deskMat=new DeskMatRig(transform,items["MousePadStarter"],Keyboard,items["Headphones"],Monitor,ScreenCenter,items["StationSketch"]);
            mechanism.SetSupport(deskMat.ContactHeight);
            MicrophoneMount=Anchor("MicrophoneMount",new Vector3(.64f,.757f,.335f));
            DeskInteract=Anchor("DeskInteract",new Vector3(-.085f,.778f,-.180f));
            StandExit=Anchor("StandExit",new Vector3(-.65f,0,-1.15f));
            // Full geometry on the desk; author LODs across the room. No texture swap or generated material.
            DistanceLod(Chair,"Chair",.39f); DistanceLod(Keyboard,"Keyboard",.25f);
            DistanceLod(Mouse,"Mouse",.27f); DistanceLod(items["Headphones"],"Headphones",.135f);
            devices=new StudioDevices(this);
            SetMicrophoneInstalled(false);
        }

        private static void DistanceLod(Transform prop,string asset,float fullDetailHeight)
        {
            var lighter=Resources.Load<GameObject>("WorkstationLod/"+asset);
            if(!lighter){Debug.LogWarning("Author LOD missing for "+asset+"; full detail retained.");return;}
            var distant=UnityEngine.Object.Instantiate(lighter,prop,false);distant.name=asset+" (distance)";
            var near=prop.GetComponent<Renderer>();var far=distant.GetComponent<Renderer>();
            if(!near || !far) throw new InvalidOperationException("Invalid workstation LOD "+asset);
            var lod=prop.gameObject.AddComponent<LODGroup>();lod.fadeMode=LODFadeMode.None;
            lod.SetLODs(new[]{new LOD(fullDetailHeight,new[]{near}),new LOD(0f,new[]{far})});lod.RecalculateBounds();
        }

        private Transform Anchor(string label,Vector3 position)
        {
            var t=new GameObject(label).transform; t.SetParent(transform,false); t.localPosition=position; return t;
        }

        private static BoxCollider Box(Transform root,Vector3 center,Vector3 size)
        { var box=root.gameObject.AddComponent<BoxCollider>(); box.center=center; box.size=size; return box; }

        private static GameObject Spawn(string asset,Transform parent)
        {
            var source=Resources.Load<GameObject>(Root+asset);
            if (!source) throw new InvalidOperationException("Missing imported workstation asset: "+asset);
            var clone=UnityEngine.Object.Instantiate(source,parent,false); clone.name=asset; return clone;
        }

        public void SetMicrophoneInstalled(bool installed)
        {
            if(OldMicrophone) OldMicrophone.gameObject.SetActive(!installed);
            if(NewMicrophone) NewMicrophone.gameObject.SetActive(installed);
            if(budgetLead) budgetLead.gameObject.SetActive(!installed);
            if(studioLead) studioLead.gameObject.SetActive(installed);
        }

        public GameObject CreateDeliveryBox(Transform floorAnchor,string productId=null)
        {
            if(!floorAnchor) throw new ArgumentNullException(nameof(floorAnchor));
            var parcel=Spawn("Parcel",floorAnchor);
            parcel.transform.localPosition=Vector3.zero; parcel.transform.localRotation=Quaternion.identity;
            if(!string.IsNullOrEmpty(productId) && (productId.StartsWith("mat_small_",StringComparison.Ordinal) || productId.StartsWith("mat_desk_",StringComparison.Ordinal)))
            {
                bool full=productId.StartsWith("mat_desk_",StringComparison.Ordinal);
                parcel.transform.localScale=full?new Vector3(1.31f,.44f,.45f):new Vector3(.97f,.38f,.43f);
                var r=parcel.GetComponent<MeshRenderer>();var materials=r.sharedMaterials;
                var label=Resources.Load<Material>("Workstation/Mats/Parcel_"+(full?"desk":"small"));
                int slot=Array.FindIndex(materials,m=>m && m.name=="DeliveryLabel");
                if(!label||slot<0)throw new InvalidOperationException("Missing desk mat parcel contents label.");
                materials[slot]=label;r.sharedMaterials=materials;
            }
            var card=DeliveryCard.For(productId);
            if(card.Printed!=null){
                parcel.transform.localScale=new Vector3(card.WidthCm/37.8f,card.HeightCm/24.8f,card.DepthCm/25.5f);
                parcel.AddComponent<ParcelShippingSlip>().Stamp(parcel.GetComponent<MeshRenderer>(),card,productId);
            }
            Box(parcel.transform,new Vector3(0,.125f,0),new Vector3(.378f,.248f,.255f));
            return parcel;
        }
    }
}
