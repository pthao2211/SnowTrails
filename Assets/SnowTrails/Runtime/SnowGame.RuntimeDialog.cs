using UnityEngine;

namespace SnowTrails
{
    public sealed partial class SnowGame
    {
        void PlaceRuntimeElement(string id,float x,float y,float w,float h)
        {
            var e=modal.Find(id);if(!e)return;var r=(RectTransform)e.transform;
            r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);
        }
        void LayoutRuntimeDialog(float top,float height)
        {
            PlaceRuntimeElement("395:2784",20,top,390,height);
            PlaceRuntimeElement("395:2785",65.57f,top-42,298.85f,86.82f);
            PlaceRuntimeElement("395:2789",367,top-22,51.81f,54.18f);
        }
    }
}
