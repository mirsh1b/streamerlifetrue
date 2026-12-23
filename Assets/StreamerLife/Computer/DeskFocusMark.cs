using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // Focus is a geometric shape, not just a subtle shade or hue. This still reads on coloured product swatches.
    internal sealed class DeskFocusMark : MonoBehaviour,ISelectHandler,IDeselectHandler
    {
        private DeskFocusGraphic corners;
        internal void Initialize(bool lightButton)
        {
            var node=new GameObject("Фокус клавиатуры",typeof(RectTransform),typeof(DeskFocusGraphic));
            var rect=(RectTransform)node.transform;rect.SetParent(transform,false);
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            corners=node.GetComponent<DeskFocusGraphic>();corners.color=lightButton?DeskPalette.Ink:DeskPalette.White;
            corners.raycastTarget=false;corners.enabled=false;
        }
        public void OnSelect(BaseEventData data){if(corners!=null)corners.enabled=true;}
        public void OnDeselect(BaseEventData data){if(corners!=null)corners.enabled=false;}
        private void OnDisable(){if(corners!=null)corners.enabled=false;}
    }
    internal sealed class DeskFocusGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();var r=GetPixelAdjustedRect();float w=r.width,h=r.height;
            if(w<12||h<12)return;var m=new DeskMesh(v,r);
            const float edge=2f,tick=5f,stroke=1.6f;
            m.Quad(edge,edge,tick,stroke,color);m.Quad(edge,edge,stroke,tick,color);
            m.Quad(w-edge-tick,edge,tick,stroke,color);m.Quad(w-edge-stroke,edge,stroke,tick,color);
            m.Quad(edge,h-edge-stroke,tick,stroke,color);m.Quad(edge,h-edge-tick,stroke,tick,color);
            m.Quad(w-edge-tick,h-edge-stroke,tick,stroke,color);m.Quad(w-edge-stroke,h-edge-tick,stroke,tick,color);
        }
    }
}
