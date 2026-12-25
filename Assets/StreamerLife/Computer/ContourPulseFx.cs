using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace StreamerLifeTrue
{
    // A fixed pool draws short abstract light marks from events the local match actually emitted.
    // These are purely decorative. They neither determine hits nor affect controls or game state.
    internal sealed class ContourPulseFx
    {
        private const int Count=12;
        private sealed class Slot {internal Transform Line,Mark;internal float Base;internal double At,Until;internal bool Contact;}
        private readonly Slot[] pool=new Slot[Count];
        private readonly Transform origin;
        private readonly Material ours,theirs;
        private int next;
        private ContourRound observed;
        private int rivalCount,friendCount;
        internal ContourPulseFx(Transform parent,int layer,Material playerInk,Material rivalInk)
        {
            var g=new GameObject("КОНТУР • световые контакты");g.layer=layer;g.transform.SetParent(parent,false);
            origin=g.transform;ours=playerInk;theirs=rivalInk;
            for(int i=0;i<Count;i++)pool[i]=new Slot{Line=Piece("Импульс",layer),Mark=Piece("Отклик",layer)};
        }
        private Transform Piece(string name,int layer)
        {
            var p=GameObject.CreatePrimitive(PrimitiveType.Cube);p.name=name;p.layer=layer;p.transform.SetParent(origin,false);
            var col=p.GetComponent<Collider>();col.enabled=false;UnityEngine.Object.Destroy(col);
            var r=p.GetComponent<Renderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            p.SetActive(false);return p.transform;
        }
        internal void Fire(ContourRound round,ContourPulse result,Vector3 muzzleWorld,bool reduced)
        {
            if(reduced||!result.Fired)return;
            var from=origin.InverseTransformPoint(muzzleWorld);
            var at=result.Hit?round.Bots[result.Target].Center:round.VisualEndpoint();
            Emit(from,V(at),round.Elapsed,result.Tagged?.12f:.065f,result.Hit,ours);
        }
        internal void Tick(ContourRound round,bool reduced)
        {
            if(!ReferenceEquals(observed,round)){Clear();observed=round;rivalCount=round.RivalPulses;friendCount=round.Teammate?.Signals??0;}
            if(reduced){Clear();rivalCount=round.RivalPulses;friendCount=round.Teammate?.Signals??0;return;}
            if(round.RivalPulses!=rivalCount){
                rivalCount=round.RivalPulses;
                if(round.LastRivalIndex>=0)Emit(V(round.LastRivalOrigin),V(round.LastRivalContact),round.Elapsed,.083f,false,theirs);
            }
            var partner=round.Teammate;
            if(partner!=null&&partner.Signals!=friendCount){
                friendCount=partner.Signals;
                if(partner.LastHit)Emit(V(partner.LastOrigin),V(partner.LastContact),round.Elapsed,.075f,true,ours);
            }
            foreach(var p in pool){
                if(!p.Line.gameObject.activeSelf&&!p.Mark.gameObject.activeSelf)continue;
                double left=p.Until-round.Elapsed;
                if(left<=0){p.Line.gameObject.SetActive(false);p.Mark.gameObject.SetActive(false);continue;}
                float t=Mathf.Clamp01((float)((round.Elapsed-p.At)/(p.Until-p.At)));
                if(t>.70f)p.Line.gameObject.SetActive(false);
                if(p.Contact)p.Mark.localScale=Vector3.one*p.Base*(1+.75f*t);
            }
        }
        private void Emit(Vector3 start,Vector3 end,double now,float size,bool contact,Material ink)
        {
            var p=pool[next];next=(next+1)%Count;
            p.At=now;p.Until=now+(contact?.13:.09);p.Base=size;p.Contact=contact;
            var delta=end-start;float length=delta.magnitude;if(length<.025f)return;
            p.Line.localPosition=(start+end)*.5f;p.Line.localRotation=Quaternion.LookRotation(delta.normalized);
            p.Line.localScale=new Vector3(.012f,.012f,length);p.Line.GetComponent<Renderer>().sharedMaterial=ink;p.Line.gameObject.SetActive(true);
            p.Mark.localPosition=end;p.Mark.localScale=Vector3.one*size;p.Mark.localRotation=Quaternion.Euler(25,35,45);
            p.Mark.GetComponent<Renderer>().sharedMaterial=ink;p.Mark.gameObject.SetActive(contact);
        }
        internal void Clear(){foreach(var p in pool){p.Line.gameObject.SetActive(false);p.Mark.gameObject.SetActive(false);}}
        private static Vector3 V(ContourPoint p)=>new Vector3((float)p.X,(float)p.Y,(float)p.Z);
    }
}
