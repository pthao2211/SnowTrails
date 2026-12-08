using UnityEngine;

namespace SnowTrails
{
    // Keep control width consistent; reflow vertical spacing inside the device safe area.
    public sealed class SnowSafeAreaLayout:MonoBehaviour
    {
        Rect previous;Vector2 previousSize;
        void LateUpdate()
        {
            var root=(RectTransform)transform;var canvas=root.GetComponentInParent<Canvas>();if(!canvas||Screen.width<1||Screen.height<1)return;
            var safe=Screen.safeArea;var size=((RectTransform)canvas.transform).rect.size;
            if(safe==previous&&size==previousSize)return;previous=safe;previousSize=size;
            float w=size.x*safe.width/Screen.width,h=size.y*safe.height/Screen.height;
            root.localScale=Vector3.one*(w/430);root.sizeDelta=new Vector2(430,h*430/w);
            root.anchoredPosition=new Vector2((safe.center.x/Screen.width-.5f)*size.x,(safe.center.y/Screen.height-.5f)*size.y);
            foreach(var view in root.GetComponentsInChildren<SnowUiView>())SnowResponsiveView.Apply(view,root.rect.height);
            foreach(var bleed in root.GetComponentsInChildren<SnowFullBleed>())bleed.Fit();
        }
    }
}
