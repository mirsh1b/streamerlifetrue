using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace StreamerLifeTrue
{
    // Visuals only. No new targeting, damage, opponent behavior or arena colliders.
    // The packaged neutral CC0 participant is deliberately isolated from the user's studio avatar.
    internal sealed class ContourRivalBank
    {
        const int Bones=24, Frames=17;
        static ContourRivalBank current;
        int users;
        readonly Mesh[] lod=new Mesh[2];
        readonly int[] parent=new int[Bones];
        readonly Vector3[] rest=new Vector3[Bones];
        readonly string[] names=new string[Bones];
        readonly Quaternion[,] poses=new Quaternion[Frames,Bones];
        readonly float[,] footLookup=new float[64,5];
        Material club;
        internal static ContourRivalBank Borrow()
        {
            if(current==null)
            {
                var next=new ContourRivalBank();
                try {next.Load();current=next;}
                catch {next.Clean();throw;}
            }
            current.users++;return current;
        }
        internal void Release(){if(--users==0){Clean();if(current==this)current=null;}}
        void Clean(){foreach(var mesh in lod)if(mesh)UnityEngine.Object.Destroy(mesh);}
        void Load()
        {
            var body=Resources.Load<TextAsset>("Volna/RivalAthlete");
            var anim=Resources.Load<TextAsset>("Volna/RivalWalk");
            club=Resources.Load<Material>("Volna/RivalClub");
            if(!body||!anim||!club)throw new InvalidDataException("Не найдены ресурсы участников КОНТУРА.");
            var data=StudioActorData.Parse(body.bytes);
            if(data.Bones.Length!=Bones||data.Parts.Length!=2)throw new InvalidDataException("Неверная модель участника.");
            var bind=new Matrix4x4[Bones];
            for(int i=0;i<Bones;i++)
            {
                var d=data.Bones[i];names[i]=d.Name;parent[i]=d.Parent;rest[i]=new Vector3(d.Pos[0],d.Pos[1],d.Pos[2]);
                bind[i]=Matrix4x4.Translate(-rest[i]);
            }
            for(int k=0;k<2;k++)
            {
                var t=data.Parts[k];int n=t.VertexCount;
                if(t.IndexCount!=(k==0?4900:1340)*3)throw new InvalidDataException("Неверная детализация участника.");
                var p=new Vector3[n];var normal=new Vector3[n];var uv=new Vector2[n];var w=new BoneWeight[n];
                using(var b=new BinaryReader(new MemoryStream(t.Vertices,false)))
                for(int i=0;i<n;i++)
                {
                    p[i]=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                    normal[i]=new Vector3(b.ReadInt16(),b.ReadInt16(),b.ReadInt16()).normalized;
                    uv[i]=new Vector2(b.ReadUInt16()/65535f,b.ReadUInt16()/65535f);
                    w[i]=new BoneWeight{boneIndex0=b.ReadByte(),boneIndex1=b.ReadByte(),boneIndex2=b.ReadByte(),boneIndex3=b.ReadByte(),
                        weight0=b.ReadByte()/255f,weight1=b.ReadByte()/255f,weight2=b.ReadByte()/255f,weight3=b.ReadByte()/255f};
                }
                var ix=new int[t.IndexCount];for(int i=0;i<ix.Length;i++)ix[i]=t.Triangles[i*2]|t.Triangles[i*2+1]<<8;
                var mesh=new Mesh{name="КОНТУР • участник LOD "+k};lod[k]=mesh;
                mesh.vertices=p;mesh.normals=normal;mesh.uv=uv;mesh.triangles=ix;mesh.boneWeights=w;mesh.bindposes=bind;mesh.RecalculateTangents();mesh.RecalculateBounds();
            }
            using var ms=new MemoryStream(anim.bytes,false);using var reader=new BinaryReader(ms);
            if(reader.ReadUInt32()!=0x324b5752u||reader.ReadUInt16()!=Bones||reader.ReadUInt16()!=Frames)throw new InvalidDataException("Неверный цикл движения участника.");
            for(int f=0;f<Frames;f++)
            {
                float lift=reader.ReadSingle();if(float.IsNaN(lift)||Mathf.Abs(lift)>.2f)throw new InvalidDataException("Высота движения.");
                for(int j=0;j<Bones;j++)
                {
                    var q=new Quaternion(reader.ReadInt16()/32767f,reader.ReadInt16()/32767f,reader.ReadInt16()/32767f,reader.ReadInt16()/32767f);
                    if(Mathf.Abs(1-Quaternion.Dot(q,q))>.002f)throw new InvalidDataException("Поворот участника.");poses[f,j]=q.normalized;
                }
            }
            for(int k=0;k<64;k++)for(int s=0;s<5;s++){footLookup[k,s]=reader.ReadInt16()*.0001f;if(Mathf.Abs(footLookup[k,s])>.20f)throw new InvalidDataException("Опора ног участника.");}
            if(ms.Position!=ms.Length)throw new InvalidDataException("Лишние данные движения.");
        }
        internal sealed class Display
        {
            readonly ContourRivalBank bank;readonly Transform model;readonly Transform[] bones=new Transform[Bones];
            readonly SkinnedMeshRenderer skin;
            Vector3 last;double clock=-1;float travel,blend,yaw;bool valid;
            ContourDisplayPolicy presentation;
            internal Display(ContourRivalBank b,Transform container,int ordinal)
            {
                bank=b;var go=new GameObject("Спортсмен • клуб КОНТУР");go.layer=container.gameObject.layer;model=go.transform;model.SetParent(container,false);
                for(int i=0;i<Bones;i++)
                {
                    var j=new GameObject(b.names[i]);j.layer=go.layer;bones[i]=j.transform;
                    int p=b.parent[i];bones[i].SetParent(p<0?model:bones[p],false);bones[i].localPosition=b.rest[i]-(p<0?Vector3.zero:b.rest[p]);
                }
                skin=go.AddComponent<SkinnedMeshRenderer>();skin.bones=bones;skin.rootBone=bones[0];skin.sharedMesh=b.lod[0];skin.sharedMaterial=b.club;
                skin.localBounds=new Bounds(Vector3.up*.88f,new Vector3(1.55f,2.07f,1.75f));
                skin.quality=SkinQuality.Bone4;skin.updateWhenOffscreen=false;skin.shadowCastingMode=ShadowCastingMode.On;skin.receiveShadows=true;
                travel=(ordinal*.27f)%1f;
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            internal bool VisibleGeometry=>skin&&skin.enabled&&skin.gameObject.activeInHierarchy&&skin.sharedMesh&&skin.bones.Length==Bones;
            internal bool VisibleBody=>VisibleGeometry&&skin.sharedMaterial==bank.club;
#endif
            internal void Hide(){valid=false;}
            internal void Pose(Vector3 pos,float facing,double now,float cameraDistanceSquared)
            {
                var delta=pos-last;delta.y=0;float dist=delta.magnitude;
                bool reset=!valid||now<clock||dist>2.25f;
                float dt=reset?0:Mathf.Clamp((float)(now-clock),0,.25f);
                if(reset){blend=0;yaw=facing;}
                else if(dt>.00001f)
                {
                    // Animate observed ground displacement, not wall time. A paused/stationary
                    // rival rests; teleport/respawn never advances the walk cycle by a room length.
                    float speed=dist/dt;blend=Mathf.MoveTowards(blend,Mathf.Clamp01(speed/1.15f),dt*6f);
                    travel=Mathf.Repeat(travel+dist/1.42f,1);
                    float heading=speed>.17f?Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg:facing;
                    yaw=Mathf.MoveTowardsAngle(yaw,heading,dt*300f);
                }
                last=pos;clock=now;valid=true;
                int l=presentation.SelectLod(cameraDistanceSquared);if(skin.sharedMesh!=bank.lod[l])skin.sharedMesh=bank.lod[l];
                model.localRotation=Quaternion.Euler(0,yaw-facing,0);
                if(!presentation.NeedsSkin(reset,blend,travel))return;
                float phase=travel*16f;int a=(int)phase,b=(a+1)%16;float t=phase-a;a++;
                b++;
                for(int i=0;i<Bones;i++)bones[i].localRotation=Quaternion.SlerpUnclamped(bank.poses[0,i],Quaternion.SlerpUnclamped(bank.poses[a,i],bank.poses[b,i],t),blend);
                // Floor correction measured on the skinned shoe sole, including intermediate
                // idle/walk blends. Linear interpolation of only the two ends sinks the foot.
                float at=travel*64f,kf=blend*4f;int row=(int)at%64,next=(row+1)%64,col=Mathf.Min(3,(int)kf);at-=(int)at;kf-=col;
                float y0=Mathf.Lerp(bank.footLookup[row,col],bank.footLookup[next,col],at);
                float y1=Mathf.Lerp(bank.footLookup[row,col+1],bank.footLookup[next,col+1],at);
                bones[0].localPosition=bank.rest[0]+Vector3.up*Mathf.Lerp(y0,y1,kf);
            }
        }
    }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public sealed partial class ComputerDesktop
    {
        internal int ProbeSportParticipants=>arenaStage?.ProbeVisibleSportBodies??0;
    }
#endif
}
