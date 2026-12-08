using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SnowTrails
{
    // A vertical shop can contain a horizontal offer carousel without trapping vertical swipes.
    public sealed class SnowAxisScroll : ScrollRect
    {
        ScrollRect outer; bool routeOuter, dragging; Coroutine snap;
        public int Page { get; private set; }
        public float PageStep = 388;
        public override void OnBeginDrag(PointerEventData e)
        {
            if(snap!=null)StopCoroutine(snap);
            routeOuter=horizontal&&!vertical&&Mathf.Abs(e.delta.y)>Mathf.Abs(e.delta.x);
            outer=transform.parent?transform.parent.GetComponentInParent<ScrollRect>():null;
            dragging=true;
            if(routeOuter&&outer)outer.OnBeginDrag(e);else base.OnBeginDrag(e);
        }
        public override void OnDrag(PointerEventData e){if(routeOuter&&outer)outer.OnDrag(e);else base.OnDrag(e);}
        public override void OnEndDrag(PointerEventData e)
        {
            dragging=false;
            if(routeOuter&&outer){outer.OnEndDrag(e);return;}
            base.OnEndDrag(e);
            if(horizontal&&!vertical)snap=StartCoroutine(Snap());
        }
        IEnumerator Snap()
        {
            int count=Mathf.Max(1,ActivePages()); float from=content.anchoredPosition.x;
            Page=Mathf.Clamp(Mathf.RoundToInt((-from-velocity.x*.08f)/PageStep),0,count-1);
            float target=Mathf.Clamp(-Page*PageStep,-Mathf.Max(0,content.rect.width-viewport.rect.width),0);StopMovement();
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/.22f){var p=content.anchoredPosition;p.x=Mathf.Lerp(from,target,SnowUiMotion.Ease(t));content.anchoredPosition=p;yield return null;}
            var end=content.anchoredPosition;end.x=target;content.anchoredPosition=end;
        }
        protected override void LateUpdate()
        {
            base.LateUpdate();if(!horizontal||vertical||!content)return;
            Page=Mathf.Clamp(Mathf.RoundToInt(-content.anchoredPosition.x/PageStep),0,Mathf.Max(0,ActivePages()-1));
            Transform marker=null;if(transform.parent)foreach(Transform child in transform.parent)if(child.name=="Shop / bundle swipe indicator · 4 dots"){marker=child;break;}
            if(marker)for(int i=0;i<marker.childCount;i++)
            {
                var g=marker.GetChild(i).GetComponent<Graphic>();var dot=g as SnowEllipseGraphic;
                Color col=i==Page?Color.white:new Color(.55f,.4f,.8f,.6f);
                if(dot){dot.top=dot.bottom=col;dot.SetVerticesDirty();}else if(g is SnowRoundedGraphic rounded){rounded.top=rounded.bottom=col;rounded.SetVerticesDirty();}else if(g)g.color=col;
            }
        }
        int ActivePages(){int n=0;if(content)foreach(Transform child in content)if(child.gameObject.activeSelf)n++;return n;}
        public static void Install(RectTransform viewport,string axis)
        {
            if(viewport.childCount==0)return;
            var hit=viewport.GetComponent<Image>();if(!hit)hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            if(!viewport.GetComponent<RectMask2D>())viewport.gameObject.AddComponent<RectMask2D>();
            var scroll=viewport.gameObject.AddComponent<SnowAxisScroll>();scroll.viewport=viewport;
            scroll.content=viewport.GetChild(0) as RectTransform;
            scroll.horizontal=axis=="horizontal";scroll.vertical=axis=="vertical";
            scroll.movementType=MovementType.Clamped;scroll.inertia=true;scroll.decelerationRate=.08f;
            scroll.scrollSensitivity=24;
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SnowEllipseGraphic : MaskableGraphic
    {
        public Color top,bottom; public Color stroke; public float weight;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;const int count=96;
            vh.AddVert(r.center,Color.Lerp(bottom,top,.5f),Vector2.zero);
            for(int i=0;i<=count;i++){
                float a=i*Mathf.PI*2/count;var p=r.center+new Vector2(Mathf.Cos(a)*r.width/2,Mathf.Sin(a)*r.height/2);
                vh.AddVert(p,Color.Lerp(bottom,top,Mathf.InverseLerp(r.yMin,r.yMax,p.y)),Vector2.zero);
                if(i>0)vh.AddTriangle(0,i,i+1);
            }
        }
    }
}
