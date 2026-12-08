using UnityEngine;

namespace SnowTrails
{
    public static class SnowShopLayout
    {
        // No Ads is not sold: the game has no automatic ads to remove.
        const float NoAdsGap=96;
        public static void Apply(SnowUiView view)
        {
            if(view.key!="shop")return;
            foreach(var e in view.Elements)
            {
                var r=(RectTransform)e.transform;
                if(e.sourceId=="295:136"||e.sourceId=="295:137"||e.sourceId=="295:138"||e.sourceId=="295:295"||e.sourceId=="295:296"||e.sourceId=="295:297")e.gameObject.SetActive(false);
                if(e.sourceId=="707:5585"||e.sourceId=="707:5427"||e.sourceId=="717:5986")e.gameObject.SetActive(false);
                if(e.sourceId=="707:5506")r.anchoredPosition=new Vector2(792,r.anchoredPosition.y);
                if(e.sourceId=="707:5268")r.sizeDelta=new Vector2(1180,r.sizeDelta.y);
                if(e.sourceId=="717:5982")r.anchoredPosition=new Vector2(197,r.anchoredPosition.y);
                if(e.sourceId=="295:205"||e.sourceId=="295:206"||e.sourceId=="707:5604")r.anchoredPosition+=Vector2.up*NoAdsGap;
                if(e.sourceName=="Shop / products")r.sizeDelta=new Vector2(430,748-NoAdsGap);
                if(e.sourceName=="Action / Restore Purchases")r.anchoredPosition=new Vector2(110,-690+NoAdsGap);
            }
        }
    }
}
