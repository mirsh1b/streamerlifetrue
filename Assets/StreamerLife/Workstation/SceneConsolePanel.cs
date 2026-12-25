using UnityEngine;

namespace StreamerLifeTrue
{
    // Created only on an equipped device, never on its store/parcel model.
    internal sealed class SceneConsolePanel
    {
        readonly Transform root,indicator;
        readonly BoxCollider[] faces=new BoxCollider[3];
        readonly Transform[] caps=new Transform[3];
        int pushed=-1;float pulse;
        internal bool Mounted=>root&&root.gameObject.activeInHierarchy;
        internal SceneConsolePanel(Transform root)
        {
            this.root=root;
            for(int i=0;i<3;i++)
            {
                caps[i]=root.Find("KeyCap"+i);
                var hit=new GameObject("Клавиша • "+Name(i));hit.transform.SetParent(root,false);
                hit.transform.localPosition=new Vector3((i-1)*.029f,.021f,0);
                faces[i]=hit.AddComponent<BoxCollider>();faces[i].size=new Vector3(.022f,.007f,.021f);
            }
            var art=root.GetComponent<SmallPropMesh>();if(!art)art=root.gameObject.AddComponent<SmallPropMesh>();
            var white=art.Surface("Индикация активной сцены",new Color(.95f,.95f,.91f),.04f,.36f);
            // A single bright registration mark moves under the selected symbol: no colour coding.
            var v=new[]{new Vector3(-.0053f,0,-.0018f),new Vector3(0,0,.0022f),new Vector3(.0053f,0,-.0018f)};
            indicator=art.MeshObject(root,"Активная сцена",v,new[]{0,1,2},null,white).transform;
            SetScene(BroadcastScene.Game);
        }
        internal static string Name(int key)=>key==0?"Игра":key==1?"Игра и камера":"Ведущий";
        internal static string Hint(int key)=>key==0?"ЛКМ   Сцена: игра":key==1?"ЛКМ   Сцена: игра и камера":key==2?"ЛКМ   Сцена: ведущий":null;
        internal static BroadcastScene Scene(int key)=>key==0?BroadcastScene.Game:key==1?BroadcastScene.PictureInPicture:BroadcastScene.Room;
        internal int Aim(Ray ray)
        {
            // Only a *first*, solid, in-range hit qualifies; neighboring keys, screens and boxes cannot click through.
            if(!Mounted||!Physics.Raycast(ray,out var hit,1.45f,ApartmentWalker.SolidMask,QueryTriggerInteraction.Ignore))return -1;
            for(int i=0;i<faces.Length;i++)if(hit.collider==faces[i])return i;
            return -1;
        }
        internal void SetScene(BroadcastScene scene)
        {
            int n=scene==BroadcastScene.Room?2:scene==BroadcastScene.PictureInPicture?1:0;
            indicator.localPosition=new Vector3((n-1)*.029f,.01835f,-.019f);
        }
        internal void Press(int i)
        {
            if(i<0||i>=caps.Length||!Mounted)return;
            ResetKey();pushed=i;pulse=.115f;Tick(0);
        }
        void ResetKey()
        {
            if(pushed>=0&&caps[pushed]){var p=caps[pushed].localPosition;p.y=0;caps[pushed].localPosition=p;}
            pushed=-1;
        }
        internal void Tick(float dt)
        {
            if(pushed<0)return;
            pulse-=Mathf.Max(0,dt);
            if(pulse<=0){ResetKey();return;}
            if(caps[pushed]){var p=caps[pushed].localPosition;p.y=-.0016f*Mathf.Min(1,pulse/.073f);caps[pushed].localPosition=p;}
        }
    }
}
