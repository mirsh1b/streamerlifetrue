using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StreamerLifeTrue.Tests
{
    public sealed class ApartmentCurtainPlayModeTests
    {
        private GameObject parent;
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (parent) Object.Destroy(parent);
            yield return null;
        }
        [UnityTest] public IEnumerator DyesChangeOnlyOpaqueCurtainNotTheTowelOrMesh()
        {
            parent=new GameObject("Isolated curtain dye QA");
            var room=ApartmentFactory.Build(parent.transform);
            var cloth=room.Root.Find("Blackout/Linen").GetComponent<Renderer>();
            var towel=room.Root.Find("Kitchen/Linen").GetComponent<Renderer>();
            var mesh=cloth.GetComponent<MeshFilter>().sharedMesh;
            var linen=cloth.sharedMaterial;
            var original=linen.GetTexture("_BaseColorMap");
            var dye=Resources.Load<Texture2D>("ApartmentArt/LinenDye_Color");
            Assert.That(dye,Is.Not.Null);Assert.That(original,Is.Not.EqualTo(dye));
            Assert.That(towel.sharedMaterial,Is.EqualTo(linen),"Test requires genuinely shared towel/curtain material.");
            var colors=new[]{"","#F5F0E4","#A8B0AC","#485A6C","#5E6165","#393B3D"};
            var actual=new MaterialPropertyBlock();var expected=new MaterialPropertyBlock();
            for(int i=1;i<=5;i++)
            {
                room.SetCurtainFinish(i);
                Assert.That(room.CurtainFinishIndex,Is.EqualTo(i));
                cloth.GetPropertyBlock(actual);
                Assert.That(actual.GetTexture("_BaseColorMap"),Is.EqualTo(dye));
                Assert.That(ColorUtility.TryParseHtmlString(colors[i],out Color col),Is.True);
                expected.SetColor("_BaseColor",col);
                Assert.That((expected.GetVector("_BaseColor")-actual.GetVector("_BaseColor")).sqrMagnitude,Is.LessThan(1e-8f));
                Assert.That(col.a,Is.EqualTo(1f));Assert.That(linen.GetFloat("_SurfaceType"),Is.EqualTo(0f));
                Assert.That(actual.GetTexture("_NormalMap"),Is.Null);Assert.That(actual.GetTexture("_MaskMap"),Is.Null);
                Assert.That(cloth.GetComponent<MeshFilter>().sharedMesh,Is.EqualTo(mesh));
                Assert.That(cloth.sharedMaterial,Is.EqualTo(linen));Assert.That(linen.GetTexture("_BaseColorMap"),Is.EqualTo(original));
                towel.GetPropertyBlock(actual);Assert.That(actual.isEmpty,Is.True);
                Assert.That(room.WallPaintIndex+room.FloorFinishIndex+room.CeilingPaintIndex,Is.Zero);
            }
            room.SetCurtainFinish(0);cloth.GetPropertyBlock(actual);
            Assert.That(room.CurtainFinishIndex,Is.Zero);Assert.That(actual.isEmpty,Is.True);
            yield return null;
        }
    }
}
