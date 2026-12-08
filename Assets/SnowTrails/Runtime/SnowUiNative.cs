using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnowTrails
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SnowEmptyHeart:MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;var centre=r.center+Vector2.up*r.height*.06f;
            const int steps=96;
            vh.AddVert(centre,new Color(.72f,.76f,.81f),Vector2.zero);
            for(int i=0;i<=steps;i++)
            {
                float t=i*Mathf.PI*2/steps,s=Mathf.Sin(t);
                var p=new Vector2(16*s*s*s,13*Mathf.Cos(t)-5*Mathf.Cos(2*t)-2*Mathf.Cos(3*t)-Mathf.Cos(4*t));
                p=centre+Vector2.Scale(p,new Vector2(r.width/34,r.height/31));
                vh.AddVert(p,Color.Lerp(new Color(.66f,.71f,.77f),new Color(.80f,.83f,.87f),Mathf.InverseLerp(r.yMin,r.yMax,p.y)),Vector2.zero);
                if(i>0)vh.AddTriangle(0,i,i+1);
            }
        }
    }
    // Resolution-independent rounded surface: no raster crop or background seam.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SnowRoundedGraphic:MaskableGraphic
    {
        public Color top=Color.white,bottom=Color.white,stroke=Color.white;
        public float radius=18,weight=1.5f;
        const int Steps=10;
        Vector2 Point(Rect r,int i,float inset)
        {
            int corner=i/Steps;float a=(corner*90+(i%Steps)*90f/(Steps-1))*Mathf.Deg2Rad;
            float rad=Mathf.Clamp(radius-inset,0,Mathf.Min(r.width,r.height)/2);
            var c=new Vector2(corner==0||corner==3?r.xMax-rad:r.xMin+rad,corner<2?r.yMax-rad:r.yMin+rad);
            return c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*rad;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;var inner=new Rect(r.x+weight,r.y+weight,Mathf.Max(0,r.width-2*weight),Mathf.Max(0,r.height-2*weight));
            const int n=4*Steps;
            for(int i=0;i<n;i++)vh.AddVert(Point(r,i,0),stroke,Vector2.zero);
            for(int i=0;i<n;i++){var p=Point(inner,i,weight);vh.AddVert(p,Color.Lerp(bottom,top,Mathf.InverseLerp(r.yMin,r.yMax,p.y)),Vector2.zero);}
            vh.AddVert(r.center,Color.Lerp(bottom,top,.5f),Vector2.zero);
            for(int i=0;i<n;i++){int j=(i+1)%n;vh.AddTriangle(i,j,n+j);vh.AddTriangle(i,n+j,n+i);vh.AddTriangle(2*n,n+i,n+j);}
        }
        public static SnowRoundedGraphic Make(Transform parent,string name,float x,float y,float w,float h,Color top,Color bottom,float radius=18)
        {var g=SnowUiView.Rect(parent,name,x,y,w,h).gameObject.AddComponent<SnowRoundedGraphic>();g.top=top;g.bottom=bottom;g.radius=radius;g.raycastTarget=false;return g;}
    }
    public sealed class SnowSwitch:MonoBehaviour
    {
        SnowRoundedGraphic track,thumb;TMP_Text state;
        bool initialized,value;float fraction;
        public void Set(bool on,bool reduce)
        {
            if(!track)
            {
                var rect=(RectTransform)transform;float w=rect.rect.width,h=rect.rect.height;
                var old=GetComponent<Image>();if(old){old.sprite=null;old.color=Color.clear;}
                track=SnowRoundedGraphic.Make(transform,"Native switch track",0,0,w,h,Color.white,Color.white,h/2);track.stroke=new Color(.5f,.65f,.75f);track.weight=1;
                state=SnowUiView.Label(transform,"",2,0,w-2,h,Mathf.Min(12,h*.36f),new Color(.04f,.25f,.38f));
                thumb=SnowRoundedGraphic.Make(transform,"Native sliding thumb",3,3,h-6,h-6,Color.white,new Color(.8f,.95f,1),(h-6)/2);thumb.weight=1;
                fraction=on?1:0;
            }
            if(initialized&&value==on)return;value=on;StopAllCoroutines();
            if(!initialized||reduce){fraction=on?1:0;Draw();}else StartCoroutine(Slide(on?1:0));
            initialized=true;
        }
        IEnumerator Slide(float target)
        {float from=fraction;for(float t=0;t<1;t+=Time.unscaledDeltaTime/.18f){fraction=Mathf.Lerp(from,target,SnowUiMotion.Ease(t));Draw();yield return null;}fraction=target;Draw();}
        void Draw()
        {
            float h=((RectTransform)transform).rect.height,w=((RectTransform)transform).rect.width;
            thumb.rectTransform.anchoredPosition=new Vector2(3+(w-h)*fraction,-3);
            track.top=Color.Lerp(new Color(.75f,.78f,.85f),new Color(.14f,1,.78f),fraction);
            track.bottom=Color.Lerp(new Color(.61f,.65f,.74f),new Color(0,.79f,.68f),fraction);track.SetVerticesDirty();
            state.text=value?"ON":"OFF";state.margin=value?new Vector4(0,0,h-5,0):new Vector4(h-5,0,0,0);
        }
    }
    public sealed class SnowNavArrival:MonoBehaviour
    {
        public void Play(bool reduced){if(!reduced)StartCoroutine(Arrive());}
        IEnumerator Arrive()
        {
            var rect=(RectTransform)transform;var position=rect.anchoredPosition;var scale=rect.localScale;
            try{for(float t=0;t<1;t+=Time.unscaledDeltaTime/.22f){float s=1+.06f*Mathf.Sin(t*Mathf.PI);rect.localScale=scale*s;rect.anchoredPosition=position+Vector2.Scale(rect.rect.center,(Vector2)scale)*(1-s)+Vector2.up*(4*Mathf.Sin(t*Mathf.PI));yield return null;}}
            finally{if(rect){rect.localScale=scale;rect.anchoredPosition=position;}}
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SnowSceneCurtain:MaskableGraphic
    {
        public float aperture;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;var centre=r.center;
            const int steps=128;
            for(int i=0;i<=steps;i++)
            {
                float a=i*Mathf.PI*2/steps;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                float edge=Mathf.Min(r.width*.5f/Mathf.Max(.0001f,Mathf.Abs(d.x)),r.height*.5f/Mathf.Max(.0001f,Mathf.Abs(d.y)));
                vh.AddVert(centre+d*edge,color,Vector2.zero);vh.AddVert(centre+d*Mathf.Min(edge,aperture),color,Vector2.zero);
                if(i>0){int n=i*2;vh.AddTriangle(n-2,n,n+1);vh.AddTriangle(n-2,n+1,n-1);}
            }
        }
    }
    public sealed class SnowTargetPulse:MonoBehaviour
    {
        public bool reduced;SnowRoundedGraphic ring;
        void Awake(){ring=GetComponent<SnowRoundedGraphic>();}
        void Update(){if(!ring)return;ring.stroke=new Color(.4f,1,.8f,reduced?.95f:.78f+.20f*Mathf.Sin(Time.unscaledTime*5));ring.SetVerticesDirty();}
    }
}

