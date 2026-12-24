using UnityEngine;

namespace StreamerLifeTrue
{
    // A compact physical interior, separate from the later comfort room. The shell does not
    // own an extra player, camera, computer, career, audio listener or save file.
    public sealed class StarterDormShell : MonoBehaviour
    {
        private static readonly string[] Groups = {
            "Shell","Bed","Bedding","Wardrobe","WritingDesk","Storage","Entry","Blackout",
            "Window","CeilingLight","FridgeBody","FridgeDoor"
        };
        public Transform Door {get; private set;}
        public Transform Spawn {get; private set;}
        public Transform Desk {get; private set;}
        public Transform Delivery {get; private set;}
        public Transform BedSide {get; private set;}
        public Transform FridgeDoor {get; private set;}
        public Transform FridgeShelf {get; private set;}
        public Transform Window {get; private set;}
        public static StarterDormShell Create(Transform parent)
        {
            var g = new GameObject("Стартовая комната • общежитие");
            g.transform.SetParent(parent,false);
            try
            {
                var shell=g.AddComponent<StarterDormShell>();
                g.AddComponent<ApartmentPackedScene>().Populate("StarterDorm/", Groups);
                shell.Bind();
                return shell;
            }
            catch {g.SetActive(false);Destroy(g);throw;}
        }
        private Transform Anchor(string id,float x,float y,float z,float yaw=0)
        {
            var t=new GameObject(id).transform;t.SetParent(transform,false);
            t.localPosition=new Vector3(x,y,z);t.localRotation=Quaternion.Euler(0,yaw,0);return t;
        }
        private static BoxCollider Solid(Transform t,string id,Vector3 center,Vector3 size)
        {
            var node=new GameObject(id).transform;node.SetParent(t,false);
            var c=node.gameObject.AddComponent<BoxCollider>();c.center=center;c.size=size;return c;
        }
        private void Bind()
        {
            Door=Anchor("EntranceDoor",-.35f,0,1.95f,180);
            Spawn=Anchor("EntrySpawn",-.35f,0,1.20f,164);
            Desk=Anchor("WorkstationAnchor",1.48f,0,-.14f,90);
            Delivery=Anchor("DeliveryShelf",.61f,.752f,1.66f);
            Window=Anchor("ClosedWindow",.54f,1.4f,-1.90f);
            BedSide=Anchor("BedSide",.035f,0,-.47f,270);
            FridgeShelf=Anchor("FoodShelf",-1.55f,.563f,1.35f,90);
            FridgeDoor=transform.Find("FridgeDoor");
            FridgeDoor.localPosition=new Vector3(-1.369f,0,1.095f);
            var t=Anchor("Simple collision",0,0,0);
            Solid(t,"Floor",new Vector3(0,-.05f,0),new Vector3(4.2f,.10f,4.2f));
            Solid(t,"Ceiling",new Vector3(0,2.55f,0),new Vector3(4.2f,.10f,4.2f));
            Solid(t,"West",new Vector3(-2,1.25f,0),new Vector3(.20f,2.5f,4.2f));
            Solid(t,"East",new Vector3(2,1.25f,0),new Vector3(.20f,2.5f,4.2f));
            Solid(t,"South and closed casement",new Vector3(0,1.25f,-2),new Vector3(4.2f,2.5f,.2f));
            Solid(t,"North left",new Vector3(-1.45f,1.25f,2),new Vector3(1.3f,2.5f,.20f));
            Solid(t,"North right",new Vector3(1.1f,1.25f,2),new Vector3(2f,2.5f,.20f));
            Solid(Door,"Entry panel",new Vector3(0,1.04f,0),new Vector3(.86f,2.08f,.055f));
            Solid(t,"Bed",new Vector3(-.79f,.26f,-.735f),new Vector3(1.04f,.52f,2.31f));
            Solid(t,"Bed headboard",new Vector3(-.79f,.45f,-1.865f),new Vector3(1.01f,.90f,.05f));
            Solid(t,"Wardrobe",new Vector3(1.55f,1f,1.355f),new Vector3(.73f,2.03f,1.21f));
            Solid(t,"Writing table",new Vector3(.835f,.38f,-1.56f),new Vector3(2.17f,.756f,.70f));
            Solid(t,"Parcel shelf",new Vector3(.61f,.73f,1.66f),new Vector3(.65f,.044f,.40f));
            Solid(t,"Fridge back",new Vector3(-1.854f,.41f,1.35f),new Vector3(.035f,.82f,.51f));
            foreach(float z in new[]{1.102f,1.598f})
                Solid(t,"Fridge side",new Vector3(-1.61f,.41f,z),new Vector3(.52f,.82f,.037f));
            foreach(float h in new[]{.065f,.32f,.55f,.795f})
                Solid(t,"Fridge shelf",new Vector3(-1.61f,h,1.35f),new Vector3(.50f,.026f,.47f));
            Solid(FridgeDoor,"Door panel",new Vector3(.030f,.431f,.255f),new Vector3(.055f,.735f,.518f));
        }
    }
}
