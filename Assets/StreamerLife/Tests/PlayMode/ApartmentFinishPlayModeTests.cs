using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StreamerLifeTrue.Tests
{
    // Geometry/material property test in a real running Unity scene, without starting a career or accessing any save.
    public sealed class ApartmentFinishPlayModeTests
    {
        private GameObject parent;
        private static readonly int BaseColor=Shader.PropertyToID("_BaseColor"), BaseMap=Shader.PropertyToID("_BaseColorMap");
        private static readonly int Normal=Shader.PropertyToID("_NormalMap"), Mask=Shader.PropertyToID("_MaskMap");
        private static readonly string[] FloorMaps={"","FloorWashed_Color","FloorHoney_Color","FloorSmoked_Color","FloorWalnut_Color","FloorCharcoal_Color"};
        private static readonly string[] WallColors={"","#FFFCF5","#B7B9B7","#96B8A0","#788897","#47494C"};
        private static readonly string[] CeilingColors={"","#F6F6F1","#E9DAB9","#C4C9CA","#A6BAC7","#515456"};
        private MaterialPropertyBlock read, expected;

        [UnityTearDown]
        public IEnumerator RemoveOnlyThisRoom()
        {
            if (parent) Object.Destroy(parent);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ThreeIndependentFinishSelectorsPreserveMaterialsAndRestoreOriginal()
        {
            read=new MaterialPropertyBlock();expected=new MaterialPropertyBlock();
            parent=new GameObject("Isolated finish verification");
            ApartmentLayout room=ApartmentFactory.Build(parent.transform);
            Renderer Pick(string path)
            {
                var t=room.Root.Find(path);
                Assert.That(t,Is.Not.Null,path);
                return t.GetComponent<Renderer>();
            }
            Renderer side=Pick("Shell/Plaster"),accent=Pick("Shell/Accent"),floor=Pick("Shell/OakFloor"),ceiling=Pick("Shell/Ceiling");
            var untouched=new[]{Pick("Shell/Trim"),Pick("Sleeping nook/Bed/Linen"),Pick("Blackout/Linen"),Pick("Kitchen/Cabinet")};
            var all=room.Root.GetComponentsInChildren<Renderer>(true);
            var originalMaterials=System.Array.ConvertAll(all,r=>r.sharedMaterial);
            Texture floorNormal=floor.sharedMaterial.GetTexture(Normal),floorMask=floor.sharedMaterial.GetTexture(Mask);
            Assert.That(floorNormal,Is.Not.Null);Assert.That(floorMask,Is.Not.Null);
            var maps=new Texture2D[6];
            for(int i=1;i<6;i++) {maps[i]=Resources.Load<Texture2D>("ApartmentArt/"+FloorMaps[i]);Assert.That(maps[i],Is.Not.Null,FloorMaps[i]);}
            for(int w=0;w<6;w++) for(int f=0;f<6;f++) for(int c=0;c<6;c++)
            {
                room.SetWallPaint(w);room.SetFloorFinish(f);room.SetCeilingPaint(c);
                Assert.That(room.WallPaintIndex,Is.EqualTo(w));Assert.That(room.FloorFinishIndex,Is.EqualTo(f));Assert.That(room.CeilingPaintIndex,Is.EqualTo(c));
                AssertTint(side,w,WallColors);AssertTint(accent,w,WallColors);AssertTint(ceiling,c,CeilingColors);
                floor.GetPropertyBlock(read);
                if(f==0) Assert.That(read.isEmpty,Is.True);
                else Assert.That(read.GetTexture(BaseMap),Is.EqualTo(maps[f]));
                Assert.That(read.GetTexture(Normal),Is.Null);Assert.That(read.GetTexture(Mask),Is.Null);
            }
            room.SetWallPaint(0);room.SetFloorFinish(0);room.SetCeilingPaint(0);
            foreach(var r in new[]{side,accent,floor,ceiling}) {r.GetPropertyBlock(read);Assert.That(read.isEmpty,Is.True,r.name);}
            foreach(var r in untouched) {r.GetPropertyBlock(read);Assert.That(read.isEmpty,Is.True,"Unexpected change on "+r.name);}
            Assert.That(floor.sharedMaterial.GetTexture(Normal),Is.EqualTo(floorNormal));Assert.That(floor.sharedMaterial.GetTexture(Mask),Is.EqualTo(floorMask));
            for(int i=0;i<all.Length;i++)Assert.That(all[i].sharedMaterial,Is.EqualTo(originalMaterials[i]),"Instanced/overwritten: "+all[i].name);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EachRoomUsesItsOwnRegisteredFloorPhotos()
        {
            parent=new GameObject("Independent dwelling finishes");
            ApartmentLayout comfort=ApartmentFactory.Build(parent.transform);
            ApartmentLayout dorm=ApartmentFactory.BuildDorm(parent.transform);
            Assert.That(comfort.Root.Find("Sofa"),Is.Null,"retired sofa must not decode and allocate meshes");
            var a=comfort.Root.Find("Shell/OakFloor").GetComponent<Renderer>();
            var b=dorm.Root.Find("Shell/OakFloor").GetComponent<Renderer>();
            var ac=a.sharedMaterial.GetTexture(BaseMap);var bc=b.sharedMaterial.GetTexture(BaseMap);
            var bn=b.sharedMaterial.GetTexture(Normal);var bm=b.sharedMaterial.GetTexture(Mask);
            Assert.That(ac,Is.Not.EqualTo(bc));Assert.That(bn,Is.Not.EqualTo(a.sharedMaterial.GetTexture(Normal)));
            read=new MaterialPropertyBlock();
            for(int f=1;f<6;f++)
            {
                comfort.SetFloorFinish(f);dorm.SetFloorFinish(f);
                var aa=Resources.Load<Texture2D>("ApartmentArt/"+FloorMaps[f]);
                var bb=Resources.Load<Texture2D>("StarterDorm/"+FloorMaps[f]);
                Assert.That(aa,Is.Not.Null);Assert.That(bb,Is.Not.Null);
                Assert.That(aa,Is.Not.EqualTo(bb));
                a.GetPropertyBlock(read);Assert.That(read.GetTexture(BaseMap),Is.EqualTo(aa));
                b.GetPropertyBlock(read);Assert.That(read.GetTexture(BaseMap),Is.EqualTo(bb));
                Assert.That(read.GetTexture(Normal),Is.Null);Assert.That(read.GetTexture(Mask),Is.Null);
                Assert.That(b.sharedMaterial.GetTexture(Normal),Is.EqualTo(bn));Assert.That(b.sharedMaterial.GetTexture(Mask),Is.EqualTo(bm));
            }
            comfort.SetFloorFinish(0);dorm.SetFloorFinish(0);
            a.GetPropertyBlock(read);Assert.That(read.isEmpty,Is.True);b.GetPropertyBlock(read);Assert.That(read.isEmpty,Is.True);
            Assert.That(a.sharedMaterial.GetTexture(BaseMap),Is.EqualTo(ac));Assert.That(b.sharedMaterial.GetTexture(BaseMap),Is.EqualTo(bc));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TwoHomesShareImmutableFurnitureWithoutSharingTheirMaterialsOrLifetime()
        {
            parent=new GameObject("Two actual room mesh leases");
            string[] paths={"StarterDorm/Bed","StarterDorm/Bedding","StarterDorm/FridgeBody","StarterDorm/FridgeDoor"};
            int[] before=System.Array.ConvertAll(paths,ApartmentPackedScene.ProbeLeaseCount);
            ApartmentLayout comfort=ApartmentFactory.Build(parent.transform);
            ApartmentLayout dorm=ApartmentFactory.BuildDorm(parent.transform);
            for(int i=0;i<paths.Length;i++)Assert.That(ApartmentPackedScene.ProbeLeaseCount(paths[i]),Is.EqualTo(before[i]+2));
            MeshFilter A(string path)=>comfort.Root.Find(path).GetComponent<MeshFilter>();
            MeshFilter B(string path)=>dorm.Root.Find(path).GetComponent<MeshFilter>();
            var shared=new[]{
                A("Sleeping nook/Bed/Linen").sharedMesh,
                A("Sleeping nook/Bedding/Rug").sharedMesh,
                A("Kitchen refrigerator/FridgeBody/Enamel").sharedMesh,
                A("Kitchen refrigerator/FridgeDoor/Enamel").sharedMesh };
            Assert.That(B("Bed/Linen").sharedMesh==shared[0],Is.True);
            Assert.That(B("Bedding/Rug").sharedMesh==shared[1],Is.True);
            Assert.That(B("FridgeBody/Enamel").sharedMesh==shared[2],Is.True);
            Assert.That(B("FridgeDoor/Enamel").sharedMesh==shared[3],Is.True);
            Assert.That(A("Sleeping nook/Bed/Linen").GetComponent<Renderer>().sharedMaterial,
                Is.Not.SameAs(B("Bed/Linen").GetComponent<Renderer>().sharedMaterial));
            Object.Destroy(comfort.Root.gameObject);yield return null;yield return null;
            foreach(var mesh in shared)Assert.That(mesh!=null,Is.True,"destroying a room disposed another room's mesh");
            for(int i=0;i<paths.Length;i++)Assert.That(ApartmentPackedScene.ProbeLeaseCount(paths[i]),Is.EqualTo(before[i]+1));
            Assert.That(B("Bed/Linen").sharedMesh==shared[0],Is.True);
            Object.Destroy(dorm.Root.gameObject);yield return null;yield return null;
            for(int i=0;i<paths.Length;i++){
                Assert.That(ApartmentPackedScene.ProbeLeaseCount(paths[i]),Is.EqualTo(before[i]),"each fixture restores the pre-test cache");
                Assert.That(shared[i]==null,Is.EqualTo(before[i]==0),"last lease did not release its runtime mesh");
            }
        }

        private void AssertTint(Renderer target,int index,string[] values)
        {
            target.GetPropertyBlock(read);
            if(index==0){Assert.That(read.isEmpty,Is.True,target.name);return;}
            Assert.That(ColorUtility.TryParseHtmlString(values[index],out Color srgb),Is.True);
            expected.Clear(); expected.SetColor(BaseColor,srgb);
            // Comparing the same API's numeric values works in both gamma and linear projects.
            Assert.That((read.GetVector(BaseColor)-expected.GetVector(BaseColor)).sqrMagnitude,Is.LessThan(1e-8f),target.name);
            Assert.That(read.GetTexture(Normal),Is.Null);Assert.That(read.GetTexture(Mask),Is.Null);
        }
    }
}
