#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Independent native geometry gate for the ORIGINAL public built-in presenter.
    // No rig/pose/camera changes, no model lookup, no captures. Invoked after the real
    // seated primary/side/free webcam frame. Private/custom actors have their own gate.
    internal static class PresenterGeometryGate
    {
        static Transform Find(StudioActor actor,string name,Action<bool,string> verify)
        {
            Transform found=null;
            foreach(var t in actor.GetComponentsInChildren<Transform>(false))
            {
                if(!string.Equals(t.name,name,StringComparison.Ordinal))continue;
                if(found){verify(false,"ambiguous anatomical marker "+name);return null;}
                found=t;
            }
            verify(found,"authored marker "+name);return found;
        }
        static bool Between(float x,float min,float max)=>!float.IsNaN(x)&&x>=min&&x<=max;
        static bool NearGeometry(StudioActor actor,Transform marker,float distance)
        {
            // Check this is a real part of the visible model, not only a floating empty marker.
            // The axis/crown marker sits just ahead/above the skin by design.
            foreach(var renderer in actor.GetComponentsInChildren<MeshRenderer>(false))
                if(renderer.enabled&&renderer.gameObject.layer==StudioActor.PortraitLayer&&
                    renderer.TryGetComponent<MeshFilter>(out var mesh)&&mesh.sharedMesh&&mesh.sharedMesh.vertexCount>0&&
                    Vector3.Distance(renderer.bounds.ClosestPoint(marker.position),marker.position)<=distance)return true;
            return false;
        }
        static BoxCollider Support(Transform furniture,bool chair)
        {
            foreach(var box in furniture.GetComponentsInChildren<BoxCollider>(false))
                if(box.enabled&&box.size.y<.13f&&box.size.x>.3f&&
                    (chair?Between(box.center.y,.35f,.56f):Between(box.center.y,.68f,.78f)))return box;
            return null;
        }
        static float DistanceToDevice(Transform device,Vector3 contact)
        {
            float distance=float.PositiveInfinity;
            foreach(var collider in device.GetComponentsInChildren<BoxCollider>(false))
                if(collider.enabled)distance=Mathf.Min(distance,Vector3.Distance(collider.ClosestPoint(contact),contact));
            return distance;
        }
        static bool ActualCushionContact(Transform hips,BoxCollider cushion)
        {
            int near=0;float top=cushion.center.y+cushion.size.y*.5f;
            foreach(var filter in hips.GetComponentsInChildren<MeshFilter>(false))
            {
                if(!filter.sharedMesh||!filter.sharedMesh.isReadable||!filter.TryGetComponent<MeshRenderer>(out var renderer)||!renderer.enabled)continue;
                var local=cushion.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                foreach(var vertex in filter.sharedMesh.vertices)
                {
                    var pos=local.MultiplyPoint3x4(vertex)-cushion.center;
                    if(Mathf.Abs(pos.x)>.17f||Mathf.Abs(pos.z)>.14f)continue;
                    float gap=pos.y+cushion.center.y-top;
                    if(gap>=-.020f&&gap<=.024f&&++near>=8)return true;
                }
            }
            return false;
        }
        static float PalmGeometryGap(Transform hand,Transform device)
        {
            float nearest=float.PositiveInfinity;
            foreach(var box in device.GetComponentsInChildren<BoxCollider>(false))
            {
                if(!box.enabled)continue;
                foreach(var filter in hand.GetComponentsInChildren<MeshFilter>(false))
                {
                    if(!filter.sharedMesh||!filter.sharedMesh.isReadable||
                        !filter.TryGetComponent<MeshRenderer>(out var renderer)||!renderer.enabled)continue;
                    var local=box.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                    Vector3 half=box.size*.5f;
                    foreach(var vertex in filter.sharedMesh.vertices)
                    {
                        Vector3 p=local.MultiplyPoint3x4(vertex)-box.center;
                        Vector3 outOfBox=new Vector3(Mathf.Max(0,Mathf.Abs(p.x)-half.x),Mathf.Max(0,Mathf.Abs(p.y)-half.y),
                            Mathf.Max(0,Mathf.Abs(p.z)-half.z));
                        nearest=Mathf.Min(nearest,outOfBox.magnitude);
                    }
                }
            }
            return nearest;
        }
        internal static void Read(WorkstationRig rig,StudioActor actor,Camera optical,string label,Action<bool,string> visual)
        {
            if(!actor||!rig||!optical){visual(false,"presenter geometry missing real rig/camera: "+label);return;}
            void Check(bool ok,string text)=>visual(ok,"neutral geometry "+label+": "+text);
            if(actor.GetComponentInChildren<SkinnedMeshRenderer>(true))
            {
                // Separate optional skinned model has its own actual gaze/material/contact checks.
                // Never examine or export a user's model. Native capture already excludes it.
                return;
            }
            var hips=Find(actor,"Hips",Check);var neck=Find(actor,"Neck",Check);
            var head=Find(actor,"Head",Check);var crown=Find(actor,"StudioCrown",Check);
            var eye=Find(actor,"Анатомическая ось взгляда",Check);
            if(!hips||!neck||!head||!crown||!eye)return;
            Check((optical.cullingMask&(1<<StudioActor.PortraitLayer))!=0&&
                actor.gameObject.layer==StudioActor.PortraitLayer,"actual program camera contains presenter's real portrait layer");
            var cushion=Support(rig.Chair,true);var desk=Support(rig.DeskSurface,false);
            Check(cushion&&desk,"actual chair seat and desk surface geometry present");
            if(!cushion||!desk)return;
            var pelvis=cushion.transform.InverseTransformPoint(hips.position)-cushion.center;
            Check(Mathf.Abs(pelvis.x)<cushion.size.x*.5f-.03f&&Mathf.Abs(pelvis.z)<cushion.size.z*.5f-.03f&&
                Between(pelvis.y-cushion.size.y*.5f,.025f,.14f),"pelvis supported by actual chair cushion (not floating): "+pelvis.ToString("F3"));
            Check(ActualCushionContact(hips,cushion),"real visible seated cloth vertices meet the chair cushion within 24 mm");
            var local=rig.transform;
            float headRise=Vector3.Dot(head.position-neck.position,local.up);
            float torsoRise=Vector3.Dot(neck.position-hips.position,local.up);
            Check(Between(headRise,.045f,.17f)&&Between(torsoRise,.39f,.70f),
                "head sits on neck above seated torso: head rise "+headRise.ToString("F3")+", torso "+torsoRise.ToString("F3"));
            Check(crown.IsChildOf(head)&&eye.IsChildOf(head)&&
                Between(Vector3.Distance(crown.position,eye.position),.065f,.19f)&&
                Between(Vector3.Distance(eye.position,head.position),.040f,.14f)&&
                Vector3.Dot(eye.position-head.position,head.forward)>.035f,
                "gaze and crown belong to real head, not camera-space floating points");
            Check(NearGeometry(actor,eye,.035f)&&NearGeometry(actor,crown,.028f)&&NearGeometry(actor,neck,.045f),
                "eye, crown and neck are adjacent to actual visible mesh geometry");
            Transform leftShoulder=Find(actor,"LeftArm",Check),rightShoulder=Find(actor,"RightArm",Check);
            if(leftShoulder&&rightShoulder)
            {
                float width=Vector3.Distance(leftShoulder.position,rightShoulder.position);
                Check(Between(width,.27f,.43f),"anatomical shoulder separation: "+width.ToString("F3"));
            }
            foreach(string side in new[]{"Left","Right"})
            {
                var shoulder=side=="Left"?leftShoulder:rightShoulder;
                var elbow=Find(actor,side+"ForeArm",Check);var wrist=Find(actor,side+"Hand",Check);
                if(!shoulder||!elbow||!wrist)continue;
                float upper=Vector3.Distance(shoulder.position,elbow.position),fore=Vector3.Distance(elbow.position,wrist.position);
                var nominalShoulder=new Vector3(.166f,.976f,-.731f);
                var nominalElbow=new Vector3(.233f,.765f,-.50f);
                var nominalWrist=side=="Left"?new Vector3(.150f,.773f,-.208f):new Vector3(.255f,.773f,-.188f);
                Check(Mathf.Abs(upper-Vector3.Distance(nominalShoulder,nominalElbow))<.020f&&
                    Mathf.Abs(fore-Vector3.Distance(nominalElbow,nominalWrist))<.020f,
                    side+" real limb segment lengths remain within 20 mm of anatomical authored rest lengths: "+upper.ToString("F3")+"/"+fore.ToString("F3"));
                var relative=desk.transform.InverseTransformPoint(wrist.position)-desk.center;
                var device=side=="Left"?rig.Keyboard:rig.Mouse;
                float contact=relative.y-desk.size.y*.5f,dist=DistanceToDevice(device,wrist.position);
                // Wrist is at the back of palm, so allow a few centimetres above the desk
                // and behind actual peripheral. It must not hover, intersect or leave contact.
                Check(Between(contact,.005f,.09f)&&dist<.11f,
                    side+" wrist is supported next to actual desk peripheral: height "+contact.ToString("F3")+", gap "+dist.ToString("F3"));
                float palmGap=PalmGeometryGap(wrist,device);
                Check(palmGap<.030f,side+" visible hand vertices meet actual peripheral within 30 mm: "+palmGap.ToString("F3"));
                Check(NearGeometry(actor,elbow,.045f)&&NearGeometry(actor,wrist,.035f),
                    side+" elbow and wrist have visible mesh beside their pivots");
            }
            foreach(string side in new[]{"Left","Right"})
            {
                var foot=Find(actor,side+"Foot",Check);
                if(foot)Check(Between(local.InverseTransformPoint(foot.position).y,-.012f,.055f)&&NearGeometry(actor,foot,.035f),
                    side+" genuine sole rests at room floor");
            }
        }
    }
}
#endif
