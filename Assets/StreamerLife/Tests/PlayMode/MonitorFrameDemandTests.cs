using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StreamerLifeTrue.Tests
{
    public sealed class MonitorFrameDemandTests
    {
        [UnityTest]
        public IEnumerator ActualPhysicalGlassDoesNotRequestInvisibleVideoButDirectViewAlwaysDoes()
        {
            var root=new GameObject("Isolated viewport demand QA");
            try
            {
                var eye=new GameObject("Actual eye",typeof(Camera));eye.transform.SetParent(root.transform,false);
                var cam=eye.GetComponent<Camera>();cam.cullingMask=0;cam.depth=-10000;cam.nearClipPlane=.05f;cam.fieldOfView=64;cam.aspect=16f/9;
                var panel=new GameObject("Actual width-height screen").transform;panel.SetParent(root.transform,false);
                panel.localPosition=new Vector3(0,0,.88f);
                Assert.That(MonitorFrameDemand.PotentiallyVisible(cam,panel,.578f,.325125f,false),Is.True);
                eye.transform.localRotation=Quaternion.Euler(0,180,0);
                Assert.That(MonitorFrameDemand.PotentiallyVisible(cam,panel,.578f,.325125f,false),Is.False,"whole panel behind real eye");
                Assert.That(MonitorFrameDemand.PotentiallyVisible(cam,panel,.578f,.325125f,true),Is.True,"F2 is not physical frustum-gated");
                eye.transform.localRotation=Quaternion.identity;
                panel.localPosition=new Vector3(0,0,.038f);panel.localRotation=Quaternion.Euler(0,55,0);
                Assert.That(MonitorFrameDemand.PotentiallyVisible(cam,panel,.578f,.325125f,false),Is.True,"near/crossing projection stays live");
                cam.enabled=false;
                Assert.That(MonitorFrameDemand.PotentiallyVisible(cam,panel,.578f,.325125f,false),Is.True,"unknown camera is conservative");
                Assert.That(MonitorFrameDemand.PotentiallyVisible(null,null,.578f,.325125f,false),Is.True);
                yield return null;
            }
            finally{Object.Destroy(root);}
        }
    }
}
