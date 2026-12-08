using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SnowTrails
{
    public sealed class SnowHorizontalMotion:MonoBehaviour
    {
        public bool Busy {get;private set;}
        public const float Duration=.32f;
        static bool Target(string n)=>n=="Resource / Tim"||n=="Resource / Xu"||n=="Button / Chọn nhân vật"||n=="Button / Cài đặt"||n=="Selection / active tab";
        public static Dictionary<string,float> Capture(SnowUiView view)
        {
            var values=new Dictionary<string,float>();if(!view)return values;
            foreach(var e in view.Elements)if(Target(e.sourceName))values[e.sourceName]=((RectTransform)e.transform).anchoredPosition.x;
            return values;
        }
        public void Play(SnowUiView view,Dictionary<string,float> from,bool reduced)
        {if(!reduced&&from.Count>0)StartCoroutine(Slide(view,from));}
        IEnumerator Slide(SnowUiView view,Dictionary<string,float> from)
        {
            Busy=true;var nodes=view.Elements.Where(e=>Target(e.sourceName)&&from.ContainsKey(e.sourceName)).ToArray();
            var end=nodes.Select(e=>((RectTransform)e.transform).anchoredPosition).ToArray();
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/Duration){float a=SnowUiMotion.Ease(t);for(int i=0;i<nodes.Length;i++){var r=(RectTransform)nodes[i].transform;r.anchoredPosition=new Vector2(Mathf.Lerp(from[nodes[i].sourceName],end[i].x,a),end[i].y);}yield return null;}
            for(int i=0;i<nodes.Length;i++)if(nodes[i])((RectTransform)nodes[i].transform).anchoredPosition=end[i];Busy=false;
        }
        public static void Focus(RectTransform ring,float from,bool reduced)
        {if(!reduced&&ring)ring.gameObject.AddComponent<SnowFocusSlide>().Play(from);}
    }
    public sealed class SnowFocusSlide:MonoBehaviour
    {
        public void Play(float from){StartCoroutine(Slide(from));}
        IEnumerator Slide(float from){var r=(RectTransform)transform;var end=r.anchoredPosition;for(float t=0;t<1;t+=Time.unscaledDeltaTime/.22f){r.anchoredPosition=new Vector2(Mathf.Lerp(from,end.x,SnowUiMotion.Ease(t)),end.y);yield return null;}r.anchoredPosition=end;Destroy(this);}
    }
}
