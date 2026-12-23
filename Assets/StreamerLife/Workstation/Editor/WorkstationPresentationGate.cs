using System;
using System.IO;
using UnityEngine;

namespace StreamerLifeTrue.EditorAssets
{
    // Called with the real Unity asset database from WorkstationNativeGate. No scene opening, save data or PlayerPrefs.
    internal static class WorkstationPresentationGate
    {
        public static void Validate()
        {
            var fixture=new GameObject("STL transient presentation validation");
            try
            {
                fixture.hideFlags=HideFlags.DontSave;
                fixture.transform.SetPositionAndRotation(new Vector3(1,.2f,-1),Quaternion.Euler(0,37,0));
                var rig=WorkstationRig.Create(fixture.transform);
                Require(rig && rig==WorkstationRig.Create(fixture.transform),"duplicate workstation root");
                var slab=rig.DeskSurface.GetComponent<MeshRenderer>();var refs=slab.sharedMaterials;
                int wood=Array.FindIndex(refs,m=>m.name=="AshDesktop");Require(wood>=0,"native AshDesktop material slot");
                var color=refs[wood].GetColor("_BaseColor");var tex=refs[wood].GetTexture("_BaseColorMap");
                var rough=refs[wood].GetTexture("_MaskMap");var normals=refs[wood].GetTexture("_NormalMap");
                var block=new MaterialPropertyBlock();var colorID=Shader.PropertyToID("_BaseColor");
                for(int index=0;index<6;index++)
                {
                    rig.SetDeskFinish(index);Require(rig.DeskFinishIndex==index,"finish index "+index);
                    slab.GetPropertyBlock(block,wood);Vector4 c=block.GetVector(colorID);Require(c.w==1 && c.x>0,"tint readback "+index);
                    if(index==5)Require(c.x<.11f && c.y<.17f && c.z<.24f && block.GetFloat("_SmoothnessRemapMax")<.7f,"matte black");
                    for(int i=0;i<refs.Length;i++)if(i!=wood)
                    { slab.GetPropertyBlock(block,i);Require(block.isEmpty,"foreign material slot modified"); }
                }
                Require(slab.sharedMaterials[wood]==refs[wood] && refs[wood].GetColor("_BaseColor")==color &&
                    refs[wood].GetTexture("_BaseColorMap")==tex && refs[wood].GetTexture("_MaskMap")==rough &&
                    refs[wood].GetTexture("_NormalMap")==normals,"shared HDRP scan was replaced or mutated");
                rig.SetDeskFinish(-15);Require(rig.DeskFinishIndex==0,"invalid finish must return to natural ash");

                var budget=rig.OldMicrophone.localPosition;rig.SetMicrophoneInstalled(true);
                var skin=rig.NewMicrophone.GetComponentInChildren<SkinnedMeshRenderer>();
                Require(skin && skin.bones.Length==4 && skin.sharedMesh.isReadable,"registered studio skin");
                var first=Baked(skin);var fixedClamp=skin.bones[0].position;
                rig.SetStreamingMicPose(true);for(int i=0;i<19;i++)rig.AdvancePresentation(1/60f);
                float mid=rig.StreamingMicPose;Require(mid>.05f && mid<.99f,"first continuous transition");
                rig.SetStreamingMicPose(true);Require(rig.StreamingMicPose==mid,"repeat live event restarted pose");
                rig.SetStreamingMicPose(false);Require(rig.StreamingMicPose==mid,"reversing target snapped before tick");
                rig.AdvancePresentation(1/60f);Require(Mathf.Abs(rig.StreamingMicPose-mid)<.13f,"discontinuity at reversal");
                rig.SetStreamingMicPose(true);for(int i=0;i<180;i++)rig.AdvancePresentation(1/60f);
                var live=Baked(skin);Require(rig.StreamingMicPose==1 && first.Length==live.Length,"completed native studio pose");
                int fixedVertices=0,movedVertices=0;for(int i=0;i<first.Length;i++)
                {
                    float d=(live[i]-first[i]).sqrMagnitude;
                    if(d<1e-8f)fixedVertices++;if(d>.12f*.12f)movedVertices++;
                }
                Require(fixedVertices>200 && movedVertices>2000,"native studio skin did not pivot at a fixed clamp");
                Require((skin.bones[0].position-fixedClamp).sqrMagnitude<1e-9f,"clamp or desk moved");
                Require((rig.OldMicrophone.localPosition-budget).magnitude>.4f,"budget mic not placed at front");
                rig.SetMicrophoneInstalled(false);Require(rig.OldMicrophone.gameObject.activeSelf && !rig.NewMicrophone.gameObject.activeSelf,"hardware swap");
                rig.SetStreamingMicPose(false);for(int i=0;i<180;i++)rig.AdvancePresentation(1/60f);
                Require((rig.OldMicrophone.localPosition-budget).sqrMagnitude<1e-9f && rig.StreamingMicPose==0,"restoration of parked pose");
                Debug.Log($"STL native presentation gate OK: six independent finishes; {fixedVertices} stationary and {movedVertices} moved studio vertices; both variants docked.");
            }
            finally { UnityEngine.Object.DestroyImmediate(fixture); }
        }
        private static Vector3[] Baked(SkinnedMeshRenderer renderer)
        {
            var mesh=new Mesh();try{renderer.BakeMesh(mesh,false);return mesh.vertices;}
            finally{UnityEngine.Object.DestroyImmediate(mesh);}
        }
        private static void Require(bool ok,string context)
        { if(!ok)throw new InvalidDataException("Streamer Life presentation native validation: "+context); }
    }
}
