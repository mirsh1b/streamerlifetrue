using System;
using UnityEngine;
namespace StreamerLifeTrue
{
    // Models only: no wallet/save, real-world webcam, input, builds, scene searches or device purchase.
    public static class EquipmentPreviewMaker
    {
        static Transform Packed(string key,Transform p)
        {
            var item=Resources.Load<GameObject>("Workstation/"+key);
            return item?UnityEngine.Object.Instantiate(item,p,false).transform:null;
        }
        public static GameObject Create(string sku,Transform parent)
        {
            if(!parent||string.IsNullOrEmpty(sku))return null;
            Transform t=null;
            switch(sku)
            {
                case "camera_hd":case "camera_4k":case "camera_cinema":
                    t=Packed("Gear/"+(sku=="camera_hd"?"CameraHd":sku=="camera_4k"?"Camera4K":"CameraCinema"),parent);
                    if(!t)t=OriginalStudioCamera.Create(parent,sku,out _);
                    break;
                case "controller_compact":
                    t=Packed("Gear/SceneController",parent);if(!t)t=OriginalDesktopHardware.Controller(parent);break;
                case "pc_creator":case "pc_performance":case "pc_studio_ultra":case "pc_flagship":
                    t=Packed("Gear/"+(sku=="pc_creator"?"PcCreator":sku=="pc_performance"?"PcPerformance":sku=="pc_studio_ultra"?"PcStudioUltra":"PcFlagship"),parent);
                    if(!t)t=OriginalDesktopHardware.Tower(sku,parent,out _);else MountPackedFans(t,sku);
                    break;
                case "pc_starter":t=Packed("Tower",parent);break;
                case "mic_budget":t=Packed("OldMic",parent);break;
                case EquipmentCatalog.LegacyMic:t=Packed("StudioMic",parent);break;
                case "mic_broadcast":t=Packed("StudioMic",parent);if(t)BroadcastCapsuleVisual.FitPreview(t);break;
                case "monitor_second_21":
                    t=Packed("Monitor",parent);if(t)t.localScale=Vector3.one*.76f;break;
                default:return null; // No fake photograph for a nonexistent merchandise entry.
            }
            return t?t.gameObject:null;
        }
#pragma warning disable CS0649
        [Serializable] sealed class Layout{public Fan[] flagship,performance;}
        [Serializable] sealed class Fan{public float[] p,r,s;}
#pragma warning restore CS0649
        internal static Transform[] MountPackedFans(Transform tower,string sku)
        {
            if(sku!="pc_performance"&&sku!="pc_flagship")return Array.Empty<Transform>();
            var text=Resources.Load<TextAsset>("Workstation/Gear/Fans");if(!text)return Array.Empty<Transform>();
            var layout=JsonUtility.FromJson<Layout>(text.text);var rows=sku=="pc_flagship"?layout?.flagship:layout?.performance;
            if(rows==null)return Array.Empty<Transform>();
            var fans=new Transform[rows.Length];for(int i=0;i<rows.Length;i++){
                var row=rows[i];var axis=new GameObject("Fan bearing").transform;axis.SetParent(tower,false);
                axis.localPosition=V(row.p);axis.localEulerAngles=V(row.r);axis.localScale=V(row.s);fans[i]=Packed("Gear/FanRotor",axis);
            }
            return fans;
        }
        static Vector3 V(float[] f)=>new Vector3(f[0],f[1],f[2]);
    }
}
