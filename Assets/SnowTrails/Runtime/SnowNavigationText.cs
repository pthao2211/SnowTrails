using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;

namespace SnowTrails
{
    public sealed class SnowNavigationText:MonoBehaviour
    {
        static Font navigationFont;
        IEnumerator Start()
        {
            yield return null;
            var view=GetComponent<SnowUiView>();if(!view)yield break;
            var nav=view.Elements.FirstOrDefault(e=>e.sourceName.StartsWith("Navigation /"));if(!nav)yield break;
            Canvas.ForceUpdateCanvases();
            if(!navigationFont)navigationFont=Resources.Load<Font>("SnowTrails/NavigationFont");
            if(!navigationFont){Debug.LogError("Missing native navigation font");yield break;}
            var labels=SnowUiView.Rect(nav.transform,"Native navigation labels",0,0,430,104);
            foreach(var t in nav.GetComponentsInChildren<TMP_Text>())
            {
                // Keep fixed captions above tab surfaces and independent of TMP scroll-mask materials.
                var origin=nav.transform.InverseTransformPoint(t.transform.position);
                var original=(RectTransform)t.transform;
                var r=SnowUiView.Rect(labels,t.text,origin.x,-origin.y,original.rect.width,original.rect.height);
                var label=r.gameObject.AddComponent<UnityEngine.UI.Text>();label.font=navigationFont;
                label.text=t.text;label.fontSize=Mathf.RoundToInt(t.fontSize);label.color=t.color;
                label.alignment=TextAnchor.MiddleCenter;label.horizontalOverflow=HorizontalWrapMode.Overflow;
                label.verticalOverflow=VerticalWrapMode.Overflow;label.maskable=false;label.raycastTarget=false;
                t.enabled=false;
            }
        }
    }
}
