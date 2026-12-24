using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.TestTools;
namespace StreamerLifeTrue.Tests
{
    public sealed class ContourLightingProfileTests
    {
        [UnityTest]
        public IEnumerator SeparateVirtualCamerasMeterTheirOwnStationAndPreserveShopExposure()
        {
            const int layer=30;
            var stage=new GameObject("Independent daylight test");
            var spectator=new GameObject("Independent darker station");
            stage.transform.position=new Vector3(1730,-4096,1730);
            spectator.transform.position=new Vector3(1730,-8192,1730);
            var arena=new ContourLighting(stage.transform,layer);
            var guest=new ContourLighting(spectator.transform,layer);
            var eye=new GameObject("Independent volume anchor");
            VolumeStack stack=null;
            try
            {
                arena.Tier(0);arena.Set(true,false);
                guest.Tier(5);guest.Set(true,false);
                yield return null;
                stack=VolumeManager.instance.CreateStack();
                eye.transform.position=stage.transform.position+new Vector3(0,1.7f,-1);
                VolumeManager.instance.Update(stack,eye.transform,1<<layer);
                Assert.That(stack.GetComponent<Exposure>().mode.value,Is.EqualTo(ExposureMode.Fixed));
                Assert.That(stack.GetComponent<Tonemapping>().mode.value,Is.EqualTo(TonemappingMode.Neutral));
                Assert.That(stack.GetComponent<Exposure>().fixedExposure.value,Is.EqualTo(8.20f).Within(.001));
                Assert.That(stack.GetComponent<Exposure>().compensation.value,Is.Zero.Within(.001));
                eye.transform.position=spectator.transform.position+new Vector3(0,1.7f,-1);
                VolumeManager.instance.Update(stack,eye.transform,1<<layer);
                Assert.That(stack.GetComponent<Exposure>().fixedExposure.value,Is.EqualTo(7.50f).Within(.001));
                arena.Set(true,true);
                eye.transform.position=stage.transform.position+new Vector3(1,20,0);
                VolumeManager.instance.Update(stack,eye.transform,1<<layer);
                Assert.That(stack.GetComponent<Exposure>().fixedExposure.value,Is.EqualTo(6.85f).Within(.001),"shop keeps its old calibrated exposure");
                arena.Tier(3);arena.Set(true,false);
                VolumeManager.instance.Update(stack,eye.transform,1<<layer);
                Assert.That(stack.GetComponent<Exposure>().fixedExposure.value,Is.EqualTo(8.30f).Within(.001));
                var a=ContourStage.ArenaBackdrop(new Color(.635f,.784f,.808f,1));
                Assert.That(a.r,Is.GreaterThan(.18f).And.LessThan(.30f));
                Assert.That(a.b,Is.GreaterThan(.38f).And.LessThan(.49f));
                Assert.That(a.a,Is.EqualTo(1f));
            }
            finally
            {
                if(stack!=null)VolumeManager.instance.DestroyStack(stack);
                arena.Dispose();guest.Dispose();Object.Destroy(stage);Object.Destroy(spectator);Object.Destroy(eye);
            }
        }
    }
}
