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
            // Browser changes a button's background after creating the widget (e.g. active tab).
            // A two-tone corner stays legible on either pale or dark backgrounds.
            void Corners(float edge,float tick,float stroke,Color ink){
                m.Quad(edge,edge,tick,stroke,ink);m.Quad(edge,edge,stroke,tick,ink);
                m.Quad(w-edge-tick,edge,tick,stroke,ink);m.Quad(w-edge-stroke,edge,stroke,tick,ink);
                m.Quad(edge,h-edge-stroke,tick,stroke,ink);m.Quad(edge,h-edge-tick,stroke,tick,ink);
                m.Quad(w-edge-tick,h-edge-stroke,tick,stroke,ink);m.Quad(w-edge-stroke,h-edge-tick,stroke,tick,ink);
            }
            Color inner=color,outer=color==DeskPalette.Ink?DeskPalette.White:DeskPalette.Ink;
            Corners(1.0f,7,3.8f,outer);Corners(2.1f,5,1.6f,inner);
        }
    }
}
