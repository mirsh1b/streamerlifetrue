using System.Collections;
using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StreamerLifeTrue.Tests
{
    public sealed class StudioPerformerPlayTests
    {
        static Transform Bone(StudioActor a,string name)
        {
            foreach(var t in a.GetComponentsInChildren<Transform>(true))
                if(t.name.Equals(name,StringComparison.OrdinalIgnoreCase))return t;
            return null;
        }
        [UnityTest] public IEnumerator ActualSeatedEyeTurnsTowardBothInstalledMonitorsWithoutCameraTracking()
        {
            var root=new GameObject("Studio gaze fixture");
            try
            {
                var rig=WorkstationRig.Create(root.transform);
                rig.SetStudioEquipment("camera_hd","pc_starter","controller_none");
                rig.SetSecondaryMonitorInstalled(true);rig.SetPerformerSeated(true);yield return null;
                var subject=rig.StudioSubject;
                var actor=subject.GetComponentInParent<StudioActor>();
                Assert.That(actor,Is.Not.Null);Assert.That(actor.isActiveAndEnabled,Is.True);
                var eye=Bone(actor,"Анатомическая ось взгляда");Assert.That(eye,Is.Not.Null);
                Vector3 fixedPosition=subject.position;Quaternion lensRotation=rig.StudioLens.rotation;
                Vector3 primaryDirection=Vector3.zero;
                foreach(var glass in new[]{rig.ScreenCenter,rig.SecondaryScreenCenter})
                {
                    Assert.That(glass.gameObject.activeInHierarchy,Is.True);
                    var at=rig.transform.InverseTransformPoint(glass.position);
                    for(int i=0;i<150;i++)rig.AdvanceStudioPerformer(1f/60f,
                        new StudioMotionInput{HasTarget=true,TargetX=at.x,TargetY=at.y,TargetZ=at.z,Reduced=true});
                    // Natural head is bounded, but an actual monitor center is within the human
                    // gaze range. The physical ray should intersect its real rectangle.
                    var ray=new Ray(eye.position,eye.forward);var plane=new Plane(glass.forward,glass.position);
                    Assert.That(plane.Raycast(ray,out float distance),Is.True);Assert.That(distance,Is.GreaterThan(0));
                    var delta=ray.GetPoint(distance)-glass.position;
                    float width=glass==rig.ScreenCenter?MonitorViewport.WidthMeters:WorkstationRig.SecondaryPanelWidth;
                    Assert.That(Mathf.Abs(Vector3.Dot(delta,glass.right)),Is.LessThan(width*.5f));
                    Assert.That(Mathf.Abs(Vector3.Dot(delta,glass.up)),Is.LessThan(width*.5f/MonitorViewport.Aspect));
                    Assert.That(Vector3.Distance(subject.position,fixedPosition),Is.LessThan(.00001f));
                    Assert.That(Quaternion.Angle(rig.StudioLens.rotation,lensRotation),Is.LessThan(.01f));
                    if(glass==rig.ScreenCenter)primaryDirection=eye.forward;
                    else Assert.That(Vector3.Angle(primaryDirection,eye.forward),Is.GreaterThan(23));
                }
            }
            finally{UnityEngine.Object.Destroy(root);}
            yield return null;
        }
        [UnityTest] public IEnumerator InstalledCameraUsesTheFixedFrameAndActualSupportedPose()
        {
            var root=new GameObject("Local sealed studio presentation fixture");
            try
            {
                var rig=WorkstationRig.Create(root.transform);
                rig.SetStudioEquipment("camera_hd","pc_starter","controller_none");rig.SetPerformerSeated(true);yield return null;
                var frame=rig.StudioSubject;Assert.That(frame,Is.Not.Null);
                var actor=frame.GetComponentInParent<StudioActor>();Assert.That(actor,Is.Not.Null);Assert.That(actor.isActiveAndEnabled,Is.True);
                var at=frame.position;
                var hand=Bone(actor,"RightHand");var head=Bone(actor,"Head");
                bool imported=actor.GetComponentsInChildren<SkinnedMeshRenderer>().Length>0;
                float oldX=imported&&hand!=null?rig.transform.InverseTransformPoint(hand.position).x:0;
                for(int i=0;i<120;i++)rig.AdvanceStudioPerformer(1f/60f,new StudioMotionInput{Live=true,Typing=true,LookYaw=42,LookPitch=12,Edited=i==32});
                Assert.That(Vector3.Distance(frame.position,at),Is.LessThan(.00001f),"an inexpensive webcam keeps a fixed optical target");
                if(imported)
                {
                    Assert.That(hand,Is.Not.Null);Assert.That(head,Is.Not.Null);
                    Assert.That(rig.transform.InverseTransformPoint(hand.position).x,Is.LessThan(oldX-.12f),"real skinned wrist moves from mouse to keys");
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(0,head.localEulerAngles.y)),Is.GreaterThan(10));
                }
                for(int i=0;i<120;i++)rig.AdvanceStudioPerformer(1f/60f,new StudioMotionInput{Live=true,Playing=true});
                if(imported)Assert.That(rig.transform.InverseTransformPoint(hand.position).x,Is.EqualTo(oldX).Within(.006f));
                // Remove and reattach the actual virtual device without a new presenter or a hidden active pose.
                rig.SetStudioEquipment("camera_none","pc_starter","controller_none");rig.SetPerformerSeated(true);
                Assert.That(actor.isActiveAndEnabled,Is.False);rig.SetStudioEquipment("camera_hd","pc_starter","controller_none");
                Assert.That(rig.StudioSubject.GetComponentInParent<StudioActor>(),Is.SameAs(actor));
                Assert.That(actor.isActiveAndEnabled,Is.True);
            }
            finally{UnityEngine.Object.Destroy(root);}
            yield return null;
        }
    }
}
