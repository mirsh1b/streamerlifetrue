using UnityEngine;

namespace StreamerLifeTrue
{
    // Both interiors expose the same real sleeping and storage targets. The bedside marker
    // is an approach pose, not an invisible blocker in the aisle; its children occupy the bed.
    internal static class HomeFurniture
    {
        static Transform Node(Transform p,string name,Vector3 pos)
        {
            var t=new GameObject(name).transform;t.SetParent(p,false);t.localPosition=pos;return t;
        }
        internal static void BedSolid(Transform side,Transform geometry,string id,Vector3 center,Vector3 size)
        {
            var shape=Node(geometry,id,center);
            shape.SetParent(side,true);shape.gameObject.AddComponent<BoxCollider>().size=size;
        }
        static void Box(Transform t,string id,Vector3 center,Vector3 size) =>
            Node(t,id,center).gameObject.AddComponent<BoxCollider>().size=size;
        internal static void BindFridge(Transform packedRoot,out Transform shelf,out Transform hinge)
        {
            hinge=packedRoot.Find("FridgeDoor");hinge.localPosition=new Vector3(-1.369f,0,1.095f);
            shelf=Node(packedRoot,"FoodShelf",new Vector3(FridgeAccessGeometry.ShelfX,FridgeAccessGeometry.ShelfY,FridgeAccessGeometry.ShelfZ));
            shelf.localRotation=Quaternion.Euler(0,90,0);
            var body=packedRoot.Find("FridgeBody");
            Box(body,"Fridge back",new Vector3(-1.854f,.41f,1.35f),new Vector3(.035f,.82f,.51f));
            foreach(float z in new[]{1.102f,1.598f})
                Box(body,"Fridge side",new Vector3(-1.61f,.41f,z),new Vector3(.52f,.82f,.037f));
            foreach(float h in new[]{.065f,.32f,.55f,.795f})
                Box(body,"Fridge shelf",new Vector3(-1.61f,h,1.35f),new Vector3(.50f,.026f,.47f));
            Box(hinge,"Door panel",new Vector3(.030f,.431f,.255f),new Vector3(.055f,.735f,.518f));
        }
        internal static void FurnishComfort(ApartmentLayout layout)
        {
            // The later apartment used to contain only a sofa here. Use the same 1.04×2.31m
            // occupied footprint and richer comfort-room finishes; do not replace its shell.
            // The retired sofa authoring asset is not loaded into a live room. Building then
            // disabling it used to inflate boot decode, tangent calculation and mesh memory.
            var bed=Node(layout.Root,"Sleeping nook",new Vector3(-1.052f,0,1.015f));
            bed.gameObject.AddComponent<ApartmentPackedScene>().Populate("StarterDorm/",new[]{"Bed","Bedding"},"ApartmentArt/");
            layout.BedSide=Node(layout.Root,"BedSide",new Vector3(-1.02f,0,.55f));
            layout.BedSide.localRotation=Quaternion.Euler(0,270,0);
            BedSolid(layout.BedSide,bed,"Bed",new Vector3(-.79f,.26f,-.735f),new Vector3(1.04f,.52f,2.31f));
            BedSolid(layout.BedSide,bed,"Bed headboard",new Vector3(-.79f,.45f,-1.865f),new Vector3(1.01f,.90f,.05f));
            var fridge=Node(layout.Root,"Kitchen refrigerator",Vector3.zero);
            var rot=Quaternion.Euler(0,180f,0);fridge.localRotation=rot;
            fridge.localPosition=new Vector3(2.074f,0,-1.14f)-rot*new Vector3(-1.61f,0,1.35f);
            fridge.gameObject.AddComponent<ApartmentPackedScene>().Populate("StarterDorm/",new[]{"FridgeBody","FridgeDoor"},"ApartmentArt/");
            BindFridge(fridge,out var shelf,out var door);layout.FridgeShelf=shelf;layout.FridgeDoor=door;
        }
    }
}
