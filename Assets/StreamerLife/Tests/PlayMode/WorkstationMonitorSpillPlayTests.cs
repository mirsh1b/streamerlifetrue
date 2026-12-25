using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StreamerLifeTrue.Tests
{
    public sealed class WorkstationMonitorSpillPlayTests
    {
        [UnityTest] public IEnumerator LightTravelsWithRealGlassAndHasNoDuplicateAfterHardwareChanges()
        {
            var root=new GameObject("Physical display-light fixture");
            try
            {
                var rig=WorkstationRig.Create(root.transform);
                var primary=rig.ScreenCenter.GetComponentInChildren<Light>(true);
                Assert.That(MonitorDiffuseEmission.FollowsGlass(primary,rig.ScreenCenter,
                    MonitorViewport.WidthMeters,MonitorViewport.WidthMeters/MonitorViewport.Aspect,false),Is.True);
                Assert.That(primary.isActiveAndEnabled,Is.True);
                Assert.That(rig.ScreenCenter.GetComponentsInChildren<Light>(true).Length,Is.EqualTo(1));
                Assert.That(rig.SecondaryScreenCenter,Is.Null);
                rig.SetSecondaryMonitorInstalled(true);
                var side=rig.SecondaryScreenCenter.GetComponentInChildren<Light>(true);
                Assert.That(MonitorDiffuseEmission.FollowsGlass(side,rig.SecondaryScreenCenter,
                    WorkstationRig.SecondaryPanelWidth,WorkstationRig.SecondaryPanelHeight,true),Is.True);
                Assert.That(side.isActiveAndEnabled,Is.True);
                var old=primary.transform.position;
                rig.SetMousepad("mat_desk_wave");
                Assert.That(primary.transform.position.y,Is.GreaterThan(old.y+.002f));
                root.transform.SetPositionAndRotation(new Vector3(20,0,-9),Quaternion.Euler(0,90,0));
                Assert.That(MonitorDiffuseEmission.FollowsGlass(primary,rig.ScreenCenter,
                    MonitorViewport.WidthMeters,MonitorViewport.WidthMeters/MonitorViewport.Aspect,false),Is.True);
                Assert.That(MonitorDiffuseEmission.FollowsGlass(side,rig.SecondaryScreenCenter,
                    WorkstationRig.SecondaryPanelWidth,WorkstationRig.SecondaryPanelHeight,true),Is.True);
                rig.SetSecondaryMonitorInstalled(false);
                Assert.That(side.gameObject.activeInHierarchy,Is.False);
                Assert.That(primary.isActiveAndEnabled,Is.True);
                rig.SetSecondaryMonitorInstalled(true);
                Assert.That(side.isActiveAndEnabled,Is.True);
                Assert.That(rig.SecondaryScreenCenter.GetComponentsInChildren<Light>(true).Length,Is.EqualTo(1));
            }
            finally{Object.Destroy(root);}
            yield return null;
        }
    }
}
