using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace StreamerLifeTrue.Tests
{
    public sealed class StudioHardwarePlayTests
    {
        [UnityTest] public IEnumerator RealThreeKeyConsoleTargetsOnlyTheFirstVisibleInstalledKey()
        {
            var root=new GameObject("Пульт • изолированный угол");root.transform.position=new Vector3(850,0,400);
            try
            {
                var rig=WorkstationRig.Create(root.transform);Assert.That(rig.SceneConsole,Is.Null);
                var store=EquipmentPreviewMaker.Create("controller_compact",root.transform);
                Assert.That(store.GetComponentsInChildren<Collider>(true).Length,Is.Zero,"store model cannot switch scenes");
                rig.SetStudioEquipment("camera_none","pc_starter","controller_compact");
                var panel=rig.SceneConsole;Assert.That(panel,Is.Not.Null);
                var keyTip=rig.transform.Find("Авторский пульт трёх сцен");
                var mark=keyTip.Find("Активная сцена");Assert.That(mark,Is.Not.Null);
                Physics.SyncTransforms();
                for(int i=0;i<3;i++)
                {
                    var face=keyTip.Find("Клавиша • "+SceneConsolePanel.Name(i));Assert.That(face,Is.Not.Null);
                    var eye=rig.SeatEye.position;var ray=new Ray(eye,(face.position-eye).normalized);
                    Assert.That(panel.Aim(ray),Is.EqualTo(i),"real chair sight line to "+i);
                    panel.SetScene(SceneConsolePanel.Scene(i));Assert.That(mark.localPosition.x,Is.EqualTo((i-1)*.029f).Within(.0001f));
                    var cap=keyTip.Find("KeyCap"+i);panel.Press(i);Assert.That(cap.localPosition.y,Is.LessThan(0));
                    panel.Tick(.25f);Assert.That(cap.localPosition.y,Is.EqualTo(0).Within(.00001f));
                    var blocker=new GameObject("Закрывающая кнопки коробка");blocker.transform.SetParent(root.transform,false);
                    blocker.transform.position=(eye+face.position)*.5f;blocker.AddComponent<BoxCollider>().size=Vector3.one*.08f;
                    Physics.SyncTransforms();Assert.That(panel.Aim(ray),Is.EqualTo(-1),"no through-object hit");
                    blocker.SetActive(false);Object.Destroy(blocker);
                    Assert.That(panel.Aim(new Ray(eye-ray.direction*2,ray.direction)),Is.EqualTo(-1),"never activate from across a room");
                }
                rig.SetStudioEquipment("camera_none","pc_starter","controller_none");Assert.That(panel.Mounted,Is.False);
                Assert.That(rig.SceneConsole,Is.Null,"unequip invalidates the old affordance before deferred destroy");
            }
            finally{Object.Destroy(root);}
            yield return null;
        }

        [UnityTest] public IEnumerator FittedCameraHasAVisibleWorldLensAndNoFakeOwnership()
        {
            var root=new GameObject("Hardware test only");try{
                var rig=WorkstationRig.Create(root.transform);
                Assert.That(rig.StudioLens,Is.Null);Assert.That(rig.SecondaryScreenCenter,Is.Null);
                foreach(string id in new[]{"camera_hd","camera_4k","camera_cinema"}){
                    rig.SetStudioEquipment(id,"pc_starter","controller_none");rig.SetPerformerSeated(true);yield return null;
                    Assert.That(rig.StudioLens,Is.Not.Null);Assert.That(rig.StudioSubject.gameObject.activeInHierarchy,Is.True);
                    Assert.That(rig.StudioLens.GetComponentInParent<WorkstationRig>(),Is.EqualTo(rig));
                    Assert.That(Vector3.Distance(rig.StudioLens.position,rig.StudioSubject.position),Is.InRange(.45f,1.55f));
                    Assert.That(rig.StudioSubject.gameObject.layer,Is.EqualTo(StudioActor.PortraitLayer));
                    var previous=rig.StudioLens;rig.SetStudioEquipment(id,"pc_starter","controller_none");
                    Assert.That(rig.StudioLens,Is.SameAs(previous),"Repeated synchronization should not recreate an owned device.");
                }
                var seatedSubject=rig.StudioSubject;var actor=seatedSubject.GetComponentInParent<StudioActor>();
                rig.SetStudioEquipment("camera_none","pc_starter","controller_none");rig.SetPerformerSeated(true);
                Assert.That(seatedSubject.gameObject.activeInHierarchy,Is.False,"detached camera must not keep an unseen portrait alive");
                Assert.That(actor.isActiveAndEnabled,Is.False);
                rig.SetStudioEquipment("camera_hd","pc_starter","controller_none");
                Assert.That(rig.StudioSubject,Is.SameAs(seatedSubject),"reattach reuses the installed presenter without reimporting");
                Assert.That(actor.isActiveAndEnabled,Is.True,"already seated when the camera returns");
                rig.SetPerformerSeated(false);Assert.That(actor.isActiveAndEnabled,Is.False,"standing never leaves a host in the chair");
                rig.SetStudioEquipment("camera_none","pc_starter","controller_none");
                Assert.That(rig.StudioLens,Is.Null);rig.SetSecondaryMonitorInstalled(true);
                Assert.That(rig.SecondaryScreenCenter.gameObject.activeInHierarchy,Is.True);
                rig.SetSecondaryMonitorInstalled(false);Assert.That(rig.SecondaryScreenCenter.gameObject.activeInHierarchy,Is.False);
                foreach(string id in new[]{"pc_starter","pc_creator","pc_performance","pc_studio_ultra","pc_flagship","camera_hd","camera_4k","camera_cinema","controller_compact",EquipmentCatalog.LegacyMic,"monitor_second_21"}){
                    var m=EquipmentPreviewMaker.Create(id,root.transform);Assert.That(m,Is.Not.Null,id);Assert.That(m.GetComponentsInChildren<Renderer>().Length,Is.GreaterThan(0),id);
                    Assert.That(m.GetComponentsInChildren<Camera>().Length,Is.Zero,"The product is geometry, never a real-world stream");Object.Destroy(m);
                }
                Assert.That(EquipmentPreviewMaker.Create("nonexistent",root.transform),Is.Null);
            }finally{Object.Destroy(root);}
            yield return null;
        }
        [UnityTest] public IEnumerator ShippedGoodsCarryTheirOwnSlipAndBounds()
        {
            var root=new GameObject("Real SKU carton fixture");try{
                var rig=WorkstationRig.Create(root.transform);
                foreach(var sku in new[]{"camera_hd","camera_cinema","pc_flagship","controller_compact","monitor_second_21","mic_broadcast"}){
                    var parcel=rig.CreateDeliveryBox(root.transform,sku);var spec=DeliveryCard.For(sku);
                    var c=parcel.GetComponent<BoxCollider>();var size=Vector3.Scale(c.size,parcel.transform.localScale);
                    Assert.That(size.x,Is.EqualTo(spec.WidthCm*.01f).Within(.00001f));Assert.That(size.y,Is.EqualTo(spec.HeightCm*.01f).Within(.00001f));Assert.That(size.z,Is.EqualTo(spec.DepthCm*.01f).Within(.00001f));
                    var mats=parcel.GetComponent<Renderer>().sharedMaterials;
                    var m=System.Array.Find(mats,v=>v.name=="Накладная "+spec.Printed);
                    Assert.That(m,Is.Not.Null,sku);Assert.That(m.GetTexture("_BaseColorMap").name,Is.EqualTo("Маркировка "+spec.Printed));Object.Destroy(parcel);
                }
            }finally{Object.Destroy(root);}
            yield return null;
        }
        [UnityTest] public IEnumerator ProfessionalMicReplacesOnlyTheClampedCapsule()
        {
            var root=new GameObject("Actual broadcast microphone fixture");try{
                var rig=WorkstationRig.Create(root.transform);rig.SetMicrophoneInstalled(true);
                var renderer=rig.NewMicrophone.GetComponentInChildren<SkinnedMeshRenderer>(true);
                var standard=renderer.sharedMesh;var arm=renderer.bones[3];rig.SetStudioMicrophone("mic_broadcast");
                Assert.That(renderer.sharedMesh,Is.Not.SameAs(standard));Assert.That(renderer.sharedMesh.triangles.Length,Is.LessThan(standard.triangles.Length));Assert.That(renderer.sharedMesh.triangles.Length,Is.GreaterThan(0));
                var cap=arm.Find("Динамический микрофон Broadcast");Assert.That(cap&&cap.gameObject.activeInHierarchy,Is.True);var parked=cap.position;
                rig.SetStreamingMicPose(true);for(int i=0;i<90;i++)rig.AdvancePresentation(1f/60f);
                Assert.That(Vector3.Distance(parked,cap.position),Is.GreaterThan(.07f));
                var preview=EquipmentPreviewMaker.Create("mic_broadcast",root.transform);
                Assert.That(preview.GetComponent<MeshFilter>().sharedMesh.triangles.Length,Is.EqualTo(renderer.sharedMesh.triangles.Length));
                rig.SetStudioMicrophone(EquipmentCatalog.LegacyMic);Assert.That(renderer.sharedMesh,Is.SameAs(standard));Assert.That(cap.gameObject.activeSelf,Is.False);
            }finally{Object.Destroy(root);}
            yield return null;
        }
        [UnityTest] public IEnumerator FoodHasIndependentSpoonFoilAndHands()
        {
            var root=new GameObject("Food visual fixture");try{
                var visual=FoodPortionVisual.Create(root.transform,"food_curd_180").GetComponent<FoodPortionVisual>();
                Assert.That(visual.Spoon,Is.Not.Null);var parked=visual.Lid.localRotation;
                visual.SetOpen(1f);Assert.That(Quaternion.Angle(parked,visual.Lid.localRotation),Is.GreaterThan(110));
                var wrist=FirstPersonHandVisual.Create(root.transform,true);
                visual.Spoon.SetParent(wrist.transform,false);Assert.That(visual.Spoon.parent,Is.EqualTo(wrist.transform));visual.SetBite(1);
                Assert.That(wrist.GetComponentsInChildren<Renderer>().Length,Is.GreaterThan(0));
            }finally{Object.Destroy(root);}
            yield return null;
        }
    }
}
