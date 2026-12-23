using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Finite catalog of physical, reusable surfaces. Changing ink swaps only the cloth slot, never mouse/keyboard materials.
    internal sealed class DeskMatRig
    {
        private readonly Transform root,starter,keyboard,phones,monitor,screen,sketch;
        private readonly Vector3 keyboardHome,phonesHome,monitorHome,screenHome,sketchHome;
        private Transform small,desk;
        private static readonly Vector3 CompactAt=new Vector3(.315f,.74014f,-.112f);
        private static readonly Vector3 WideAt=new Vector3(.008f,.74014f,-.005f);
        public string Current {get; private set;}
        public DeskMatRig(Transform root,Transform starter,Transform keyboard,Transform phones,Transform monitor,Transform screen,Transform sketch)
        {
            this.root=root;this.starter=starter;this.keyboard=keyboard;this.phones=phones;this.monitor=monitor;this.screen=screen;this.sketch=sketch;
            keyboardHome=keyboard.localPosition;phonesHome=phones.localPosition;monitorHome=monitor.localPosition;screenHome=screen.localPosition;sketchHome=sketch.localPosition;
            Current="mat_starter";
        }
        public void Set(string sku)
        {
            bool compact=sku=="mat_small_ink" || sku=="mat_small_wave" || sku=="mat_small_grid" || sku=="mat_small_amber";
            bool wide=sku=="mat_desk_ink" || sku=="mat_desk_wave" || sku=="mat_desk_grid" || sku=="mat_desk_amber";
            if(!compact && !wide)sku="mat_starter";
            if(Current==sku)return;
            Material ink=null;Transform chosen=null;
            if(compact||wide)
            {
                ink=Resources.Load<Material>("Workstation/Mats/"+sku);
                if(!ink)throw new InvalidOperationException("Missing physical cloth finish "+sku);
                if(compact){if(!small)small=Build("MousePadSmall",CompactAt);chosen=small;}
                else {if(!desk)desk=Build("MousePadDesk",WideAt);chosen=desk;}
                var r=chosen.GetComponent<MeshRenderer>();var mats=r.sharedMaterials;
                // The original rubber edge remains on slot 0, cloth is an independently authored source submesh on slot 1.
                if(mats.Length!=2)throw new InvalidOperationException("Unexpected mat material layout.");
                mats[1]=ink;r.sharedMaterials=mats;
            }
            starter.gameObject.SetActive(!compact&&!wide);
            if(small)small.gameObject.SetActive(compact);if(desk)desk.gameObject.SetActive(wide);
            var raised=wide ? Vector3.up*.00305f : Vector3.zero;
            keyboard.localPosition=keyboardHome+raised;phones.localPosition=phonesHome+raised;
            monitor.localPosition=monitorHome+raised;screen.localPosition=screenHome+raised;sketch.localPosition=sketchHome+raised;
            Current=sku;
        }
        private Transform Build(string key,Vector3 position)
        {
            var prefab=Resources.Load<GameObject>("Workstation/"+key);
            if(!prefab)throw new InvalidOperationException("Missing licensed desk mat "+key);
            var copy=UnityEngine.Object.Instantiate(prefab,root,false).transform;
            copy.name=key;copy.localPosition=position;return copy;
        }
        internal float ContactHeight(Vector2 centre)
        {
            bool wide=Current!=null&&Current.StartsWith("mat_desk_",StringComparison.Ordinal);
            var c=wide?WideAt:CompactAt;
            var w=wide ? .550f : (Current=="mat_starter" ? .1325f : .170f);
            var h=wide ? .230f : (Current=="mat_starter" ? .102f : .135f);
            float edge=Mathf.Min(w-Mathf.Abs(centre.x-c.x),h-Mathf.Abs(centre.y-c.z));
            return .00305f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.045f,.017f,edge));
        }
    }
}
