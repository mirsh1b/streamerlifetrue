using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StreamerLifeTrue.Tests
{
    // Geometry and light-intent checks, not a substitute for actually observing HDRP irradiance or movement.
    public sealed class ApartmentLightAndClearanceTests
    {
        private GameObject parent;
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if(parent)Object.Destroy(parent);
            yield return null;
        }

        [UnityTest] public IEnumerator RoomHasOnlyInteriorSourcesAndAWalkableApproach()
        {
            parent=new GameObject("Isolated room lighting/clearance QA");
            // Outside the active game's geometry; displacement is still small enough for centimetre tolerances.
            parent.transform.position=new Vector3(123,0,-103);
            var room=ApartmentFactory.Build(parent.transform);
            var lights=room.Lighting.GetComponentsInChildren<Light>(true);
            Light living=null,kitchen=null,strip=null,screen=null;
            foreach(var light in lights)
            {
                Assert.That(light.type,Is.Not.EqualTo(LightType.Directional),"No outdoor sun in permanent blackout.");
                Assert.That(light.type,Is.Not.EqualTo(LightType.Spot),"Removed desk spotlight must not return.");
                if(light.name=="Living room opal pendant")living=light;
                if(light.name=="Kitchen opal pendant")kitchen=light;
                if(light.name=="Undercabinet working light")strip=light;
                if(light.name=="Monitor spill • powered screen")screen=light;
            }
            Assert.That(living,Is.Not.Null);Assert.That(kitchen,Is.Not.Null);Assert.That(strip,Is.Not.Null);Assert.That(screen,Is.Not.Null);
            Assert.That(living.type,Is.EqualTo(LightType.Point));Assert.That(kitchen.type,Is.EqualTo(LightType.Point));
            Assert.That(parent.transform.InverseTransformPoint(living.transform.position).y,Is.GreaterThan(2f));
            Assert.That(parent.transform.InverseTransformPoint(kitchen.transform.position).y,Is.GreaterThan(2f));
            room.Lighting.SetEvening(false,true);
            float day=living.intensity,dayKitchen=kitchen.intensity,dayStrip=strip.intensity,dayKelvin=living.colorTemperature,display=screen.intensity;
            room.Lighting.SetEvening(true,true);
            Assert.That(living.intensity,Is.GreaterThan(0f).And.LessThan(day));Assert.That(kitchen.intensity,Is.GreaterThan(0f).And.LessThan(dayKitchen));
            Assert.That(strip.intensity,Is.GreaterThan(0f).And.LessThan(dayStrip));
            Assert.That(living.colorTemperature,Is.LessThan(dayKelvin));Assert.That(screen.intensity,Is.EqualTo(display));
            room.Lighting.SetEvening(false,true);Assert.That(living.intensity,Is.EqualTo(day));

            Physics.SyncTransforms();
            var route=new[]{room.Spawn.localPosition,new Vector3(-.72f,0,-1.49f),new Vector3(-.46f,0,-.60f),
                new Vector3(-.22f,0,.03f),room.Stand.localPosition};
            for(int i=1;i<route.Length;i++)
                for(int s=0;s<=8;s++)
                {
                    Vector3 feet=parent.transform.TransformPoint(Vector3.Lerp(route[i-1],route[i],s/8f));
                    Assert.That(Physics.Raycast(feet+Vector3.up*.25f,Vector3.down,out var support,.29f,~0,QueryTriggerInteraction.Ignore),Is.True);
                    Assert.That(support.collider.transform.IsChildOf(room.Root),Is.True,"The floor must be real local room geometry.");
                    Assert.That(support.normal.y,Is.GreaterThan(.996f));
                    Assert.That(Physics.CheckCapsule(feet+Vector3.up*.28f,feet+Vector3.up*1.50f,.255f,~0,
                        QueryTriggerInteraction.Ignore),Is.False,"A real collider blocks the room-only route at "+feet);
                }
            // This isolated test deliberately doesn't claim the separate workstation's chair transfer works.
            yield return null;
        }
        [UnityTest] public IEnumerator DormFlushDiffuserShinesDownAndItsReturnFollowsActualFloorFinish()
        {
            parent=new GameObject("Isolated dorm lighting after native fixture hotspot");
            var room=ApartmentFactory.BuildDorm(parent.transform);
            Light lamp=null,returned=null;int spots=0;
            foreach(var light in room.Lighting.GetComponentsInChildren<Light>(true))
            {
                Assert.That(light.type,Is.Not.EqualTo(LightType.Directional));
                if(light.type==LightType.Spot){spots++;lamp=light;}
                if(light.name=="Dorm diffuse floor return")returned=light;
            }
            Assert.That(spots,Is.EqualTo(1));Assert.That(lamp,Is.Not.Null);Assert.That(returned,Is.Not.Null);
            Assert.That(lamp.transform.localPosition.y,Is.EqualTo(2.385f).Within(.002f));
            Assert.That(lamp.transform.forward.y,Is.LessThan(-.99f));Assert.That(lamp.spotAngle,Is.GreaterThan(160f));
            Assert.That(returned.transform.forward.y,Is.GreaterThan(.99f));Assert.That(returned.type,Is.EqualTo(LightType.Rectangle));
            Assert.That(returned.shadows,Is.EqualTo(LightShadows.None),"bounded return does not allocate a second shadow map");
            room.Lighting.SetEvening(false,true);float natural=returned.intensity;
            room.SetFloorFinish(5);Assert.That(returned.intensity,Is.GreaterThan(0f).And.LessThan(natural));
            room.SetFloorFinish(1);Assert.That(returned.intensity,Is.GreaterThan(natural));
            room.SetFloorFinish(0);Assert.That(returned.intensity,Is.EqualTo(natural).Within(.001f));
            room.Lighting.SetEvening(true,true);Assert.That(returned.intensity,Is.GreaterThan(0f).And.LessThan(natural));
            yield return null;
        }
    }
}
