using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SnowTrails
{
    public sealed class SnowButtonMotion:MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler
    {
        RectTransform rect;Vector2 position;Vector3 scale;Coroutine tween;bool pressed;
        void Awake(){rect=(RectTransform)transform;position=rect.anchoredPosition;scale=rect.localScale;}
        public void OnPointerDown(PointerEventData e){var button=GetComponent<UnityEngine.UI.Selectable>();if(button&&!button.IsInteractable())return;if(tween==null){position=rect.anchoredPosition;scale=rect.localScale;}pressed=true;Animate(.955f,.065f);}
        public void OnPointerUp(PointerEventData e){if(!pressed)return;pressed=false;Animate(1,.18f);}
        public void OnPointerExit(PointerEventData e){if(!pressed)return;pressed=false;Animate(1,.10f);}
        void Animate(float target,float duration)
        {if(!rect)Awake();if(tween!=null)StopCoroutine(tween);tween=StartCoroutine(Tween(target,duration));}
        IEnumerator Tween(float target,float duration)
        {
            float from=rect.localScale.x/Mathf.Max(.001f,scale.x);var game=GetComponentInParent<SnowGame>();bool reduced=game&&game.Profile!=null&&game.Profile.reducedMotion;if(reduced){duration=.04f;if(target<1)target=.985f;}
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/duration){float ease=1-Mathf.Pow(1-t,3);if(target==1&&!reduced){float u=t-1;ease=1+2.3f*u*u*u+1.3f*u*u;}float v=Mathf.LerpUnclamped(from,target,ease);Set(v);yield return null;}Set(target);tween=null;
        }
        void Set(float v){rect.localScale=scale*v;rect.anchoredPosition=position+Vector2.Scale(rect.rect.center,new Vector2(1-v,1-v));}
        void OnDisable(){if(rect&&(pressed||tween!=null)){if(tween!=null)StopCoroutine(tween);Set(1);}tween=null;pressed=false;}
    }
}
