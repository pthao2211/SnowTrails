using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SnowTrails
{
    public sealed class SnowVolumeControl:MonoBehaviour,IPointerUpHandler,IEndDragHandler
    {
        SnowGame game;Slider slider;TMP_Text value;bool pending;float saveAt;
        public static void Create(SnowGame game,Transform parent)
        {
            var row=SnowUiView.Rect(parent,"Volume / master",48,278,334,72);
            SnowUiView.Label(row,"Volume",0,0,220,28,22,new Color(.06f,.15f,.36f)).alignment=TextAlignmentOptions.Left;
            var percentage=SnowUiView.Label(row,"75%",254,0,80,28,20,new Color(.06f,.15f,.36f));percentage.alignment=TextAlignmentOptions.Right;
            var root=SnowUiView.Rect(row,"Volume slider",0,28,334,44);
            var hit=root.gameObject.AddComponent<Image>();hit.color=new Color(1,1,1,.001f);
            var track=SnowRoundedGraphic.Make(root,"Track",0,15,334,14,new Color(.70f,.87f,.94f),new Color(.52f,.76f,.86f),7);track.raycastTarget=false;
            var area=SnowUiView.Rect(root,"Fill area",0,15,334,14);
            var fill=SnowRoundedGraphic.Make(area,"Fill",0,0,0,0,new Color(.30f,1,.77f),new Color(.02f,.77f,.66f),7);
            fill.rectTransform.anchorMin=Vector2.zero;fill.rectTransform.anchorMax=Vector2.one;fill.rectTransform.sizeDelta=Vector2.zero;fill.raycastTarget=false;
            var handles=SnowUiView.Rect(root,"Handle area",14,22,306,0);
            var handle=SnowRoundedGraphic.Make(handles,"Handle",0,0,28,28,Color.white,new Color(.76f,.95f,1),14);handle.stroke=new Color(.02f,.72f,.70f);handle.weight=2;handle.raycastTarget=false;
            handle.rectTransform.pivot=new Vector2(.5f,.5f);
            var slider=root.gameObject.AddComponent<Slider>();slider.minValue=0;slider.maxValue=100;slider.wholeNumbers=true;slider.direction=Slider.Direction.LeftToRight;
            slider.fillRect=fill.rectTransform;slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;slider.value=Mathf.RoundToInt(game.CurrentVolume*100);
            var control=root.gameObject.AddComponent<SnowVolumeControl>();control.game=game;control.slider=slider;control.value=percentage;
            percentage.text=slider.value.ToString("0")+"%";
            slider.onValueChanged.AddListener(control.Changed);
        }
        void Changed(float percent)
        {
            if(!game||!game.Ready)return;
            value.text=percent.ToString("0")+"%";game.PreviewVolume(percent/100);
            pending=true;saveAt=Time.unscaledTime+.25f;
        }
        void Update(){if(pending&&Time.unscaledTime>=saveAt)Flush();}
        void Flush()
        {
            if(!pending)return;pending=false;
            if(game&&game.Ready&&!game.SaveVolume())
            {slider.SetValueWithoutNotify(Mathf.RoundToInt(game.CurrentVolume*100));value.text=slider.value.ToString("0")+"%";}
        }
        public void OnPointerUp(PointerEventData e){Flush();}
        public void OnEndDrag(PointerEventData e){Flush();}
        void OnDisable(){Flush();}
    }
}
