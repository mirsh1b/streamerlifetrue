#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class StreamerDesktopProbe
    {
        private void VerifyGlassOcclusion(Transform anchor,Camera view,Button target)
        {
            var coarse=new GameObject("Тестовый корпус монитора",typeof(BoxCollider));coarse.transform.SetParent(anchor,false);
            coarse.transform.localPosition=new Vector3(0,0,-.013f);coarse.GetComponent<BoxCollider>().size=new Vector3(.60f,.35f,.073f);
            desktop.ConfigurePhysicalMonitorOcclusion(coarse.transform);Physics.SyncTransforms();
            Check("bezel proxy cannot block its own screen",RayHits(target));
            var blocker=new GameObject("Тестовый непрозрачный микрофон",typeof(BoxCollider));
            blocker.transform.SetParent(anchor,false);
            var rect=(RectTransform)target.transform;var center=rect.TransformPoint(rect.rect.center);
            blocker.transform.position=Vector3.Lerp(view.transform.position,center,.55f);blocker.GetComponent<BoxCollider>().size=Vector3.one*.07f;
            Physics.SyncTransforms();Check("real prop in front of glass blocks physical button",!RayHits(target));
            desktop.SetViewMode(ComputerViewMode.Focus);
            Check("same desktop button is unobstructed in direct view",RayHits(target));
            desktop.SetViewMode(ComputerViewMode.Physical);
            blocker.transform.position=center+(center-view.transform.position).normalized*.18f;Physics.SyncTransforms();
            Check("object behind the screen does not block physical interaction",RayHits(target));
            blocker.SetActive(false);Destroy(blocker);
        }
        private bool RayHits(Button b)
        {
            Canvas.ForceUpdateCanvases();var r=(RectTransform)b.transform;
            var hit=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(EventCamera(),r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();desktop.ProbeCanvas.GetComponent<GraphicRaycaster>().Raycast(hit,hits);
            return hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==b;
        }
    }
}
#endif
