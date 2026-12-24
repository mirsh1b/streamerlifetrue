using UnityEngine;

namespace StreamerLifeTrue
{
    public sealed class ApartmentLayout
    {
        public Transform Root { get; internal set; }
        public Transform Spawn { get; internal set; }
        public Transform Seat { get; internal set; }
        public Transform Stand { get; internal set; }
        public Transform Desk { get; internal set; }
        public Transform DeliverySpot { get; internal set; }
        public Transform Door { get; internal set; }
        public Transform Lamp { get; internal set; }
        public Transform LightSwitch { get; internal set; }
        public Transform Window { get; internal set; }
        public Transform BedSide {get; internal set;}
        public Transform FridgeShelf {get; internal set;}
        public Transform FridgeDoor {get; internal set;}
        public ApartmentLighting Lighting { get; internal set; }
        internal ApartmentWallPaint Paint { get; set; }
        internal ApartmentSurfaceFinishes Finishes { get; set; }
        internal ApartmentCurtainFinish Curtain { get; set; }
        /// <summary>Coalesce a saved desk/equipment appearance change into the local room cubemap.</summary>
        public void RefreshReflections() { if (Lighting) Lighting.RefreshSurfaces(); }
        public int CurtainFinishIndex => Curtain.Index;
        public void SetCurtainFinish(int index) { if (Curtain.Apply(index) && Lighting) Lighting.RefreshSurfaces(); }
        public int FloorFinishIndex => Finishes.FloorIndex;
        public int CeilingPaintIndex => Finishes.CeilingIndex;
        public void SetFloorFinish(int index) { if (Finishes.ApplyFloor(index) && Lighting) Lighting.UpdateDiffuseReturns(Paint.DiffuseReturn,Finishes.CeilingDiffuseReturn,Finishes.FloorDiffuseReturn); }
        public void SetCeilingPaint(int index) { if (Finishes.ApplyCeiling(index) && Lighting) Lighting.UpdateDiffuseReturns(Paint.DiffuseReturn,Finishes.CeilingDiffuseReturn,Finishes.FloorDiffuseReturn); }
        public int WallPaintIndex => Paint.Index;
        public void SetWallPaint(int index)
        {
            int before = Paint.Index; Paint.Apply(index);
            if (Paint.Index != before && Lighting) Lighting.UpdateDiffuseReturns(Paint.DiffuseReturn,Finishes.CeilingDiffuseReturn,Finishes.FloorDiffuseReturn);
        }
    }

    public static class ApartmentFactory
    {
        public static ApartmentLayout Build(Transform parent)
        {
            var root = Child(parent, "Квартира • 26,88 м²", Vector3.zero);
            try
            {
                root.gameObject.AddComponent<ApartmentPackedScene>().Populate();
                var a = new ApartmentLayout {
                    Root = root, Spawn = Child(root, "EntrySpawn", new Vector3(-1.10f,0,-2.05f),24),
                    Seat = Child(root, "SeatFloor", new Vector3(.65f,0,1.00f)),
                    Stand = Child(root, "SafeDismount", new Vector3(0,0,.65f)),
                    Desk = Child(root, "WorkstationAnchor", new Vector3(.65f,0,1.80f)),
                    Door = Child(root, "EntranceDoor", new Vector3(-1.10f,0,-2.80f)),
                    DeliverySpot = Child(root, "DeliveryShelf", new Vector3(-2.00f,.76f,-1.85f)),
                    Window = Child(root, "WindowInterior", new Vector3(2.40f,1.60f,1.50f))
                };
                a.Paint = new ApartmentWallPaint(root);
                a.Finishes = new ApartmentSurfaceFinishes(root);
                a.Curtain = new ApartmentCurtainFinish(root);
                InstallCollision(a);
                HomeFurniture.FurnishComfort(a);
                a.Lighting = Child(root,"LightRig", Vector3.zero).gameObject.AddComponent<ApartmentLighting>();
                a.Lighting.Configure();
                return a;
            }
            catch { Object.Destroy(root.gameObject); throw; }
        }

        internal static ApartmentLayout BuildDorm(Transform parent)
        {
            var shell=StarterDormShell.Create(parent);
            var root=shell.transform;
            try {
                root.localPosition=new Vector3(16f,0,0); // allow testing destination occupancy before switching
                var a=new ApartmentLayout{Root=root,Spawn=shell.Spawn,Door=shell.Door,Desk=shell.Desk,
                    Window=shell.Window,DeliverySpot=shell.Delivery,BedSide=shell.BedSide,
                    FridgeShelf=shell.FridgeShelf,FridgeDoor=shell.FridgeDoor,
                    Seat=Child(root,"SeatFloor",new Vector3(.715f,0,-.14f),90f),
                    Stand=Child(root,"SafeDismount",new Vector3(.33f,0,.51f),90f)};
                a.Paint=new ApartmentWallPaint(root);
                a.Finishes=new ApartmentSurfaceFinishes(root,true);a.Curtain=new ApartmentCurtainFinish(root);
                a.Lighting=Child(root,"LightRig",Vector3.zero).gameObject.AddComponent<ApartmentLighting>();
                a.Lighting.Configure(true);
                return a;
            } catch {root.gameObject.SetActive(false);Object.Destroy(root.gameObject);throw;}
        }

        private static Transform Child(Transform parent, string name, Vector3 position, float yaw = 0)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent,false); t.localPosition = position; t.localRotation = Quaternion.Euler(0,yaw,0);
            return t;
        }

        private static void Box(Transform root, string name, Vector3 center, Vector3 size)
        {
            var shape = Child(root, name, center).gameObject.AddComponent<BoxCollider>(); shape.size = size;
        }

        private static void InstallCollision(ApartmentLayout a)
        {
            var t = Child(a.Root, "Simple collision (no scan mesh cooking)", Vector3.zero);
            Box(t, "Floor", new Vector3(0,-.045f,0), new Vector3(5,.09f,5.8f));
            Box(t, "Ceiling", new Vector3(0,2.733f,0), new Vector3(5,.106f,5.8f));
            Box(t, "North", new Vector3(0,1.34f,2.885f), new Vector3(5,2.68f,.17f));
            Box(t, "West", new Vector3(-2.482f,1.34f,0), new Vector3(.164f,2.68f,5.8f));
            // East wall/window: one simple volume includes closed glazing. Never draw artificial glass fog.
            Box(t, "East and closed casement", new Vector3(2.495f,1.34f,0), new Vector3(.19f,2.68f,5.8f));
            Box(t, "South west", new Vector3(-2.05f,1.34f,-2.886f), new Vector3(.9f,2.68f,.172f));
            Box(t, "South east", new Vector3(.95f,1.34f,-2.886f), new Vector3(3.1f,2.68f,.172f));
            Box(a.Door, "Solid entry panel", new Vector3(0,1.07f,-.027f), new Vector3(.965f,2.14f,.075f));
            Box(t, "Parcel console", new Vector3(-2.085f,.38f,-1.85f), new Vector3(.53f,.76f,.91f));
            // Bed and headboard collisions are on their actual BedSide target (HomeFurniture).
            Box(t, "Cupboard", new Vector3(-1.934f,.808f,2.253f), new Vector3(.42f,1.616f,.981f));
            Box(t, "Kitchen and oven", new Vector3(.874f,.435f,-2.50f), new Vector3(2.406f,.87f,.595f));
            Box(t, "Closed blackout drapes", new Vector3(2.188f,1.29f,1.50f),new Vector3(.087f,2.49f,2.32f));
            Box(t, "Radiator", new Vector3(2.30f,.49f,1.49f), new Vector3(.16f,.50f,1.32f));
        }
    }
}
