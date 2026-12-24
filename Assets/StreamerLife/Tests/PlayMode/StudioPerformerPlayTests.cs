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
