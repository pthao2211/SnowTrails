using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnowTrails
{
    public sealed partial class SnowGame
    {
        GameObject repairFocus;
        void HideRepairFocus(){if(repairFocus){Destroy(repairFocus);repairFocus=null;}if(tutorial)tutorial.SetActive(true);}
        void ShowRepairFocus()
        {
            HideRepairFocus();if(tutorial)tutorial.SetActive(false);
            var panel=SnowRoundedGraphic.Make(screen.transform,"Repair focus · choose a tile",20,157,390,72,new Color(.92f,.98f,1),new Color(.7f,.91f,1),19);repairFocus=panel.gameObject;
            SnowUiView.Image(panel.transform,"Selected repair",SnowArt.Get("figma-2a1416d5"),10,8,54,54,true);
            var text=SnowUiView.Label(panel.transform,"REPAIR ICE\nChoose a glowing adjacent tile",67,6,266,59,16,new Color(.05f,.16f,.35f));text.enableWordWrapping=true;
            var close=SnowRoundedGraphic.Make(panel.transform,"Cancel repair",341,16,38,38,new Color(.85f,.97f,1),new Color(.53f,.83f,1),12);close.raycastTarget=true;
            var button=close.gameObject.AddComponent<Button>();button.targetGraphic=close;button.onClick.AddListener(()=>{CancelBoardActions();UpdateTutorial();});close.gameObject.AddComponent<SnowButtonMotion>();SnowUiView.Label(close.transform,"×",0,0,38,38,28,new Color(.06f,.25f,.5f));
        }
        void InstallUnlockDemo(SnowUiView view,int index)
        {
            var dialog=view.transform.Cast<Transform>().First(t=>t.name.StartsWith("Dialog /"));
            var panel=view.Find("395:2784");LayoutRuntimeDialog(282,520);
            var hero=view.Find("395:2793");var heroRect=(RectTransform)hero.transform;heroRect.anchoredPosition=new Vector2(177,-344);heroRect.sizeDelta=new Vector2(76,72);
            // Layout all content together; individual buttons never drift in separately.
            foreach(Transform child in dialog)
            {
                if(child.name==new[]{"UNDO","REPAIR ICE","HINT","ARROW TILE","SNOWBALL"}[index])((RectTransform)child).anchoredPosition=new Vector2(35,-432);
                if(child.name.StartsWith("WELCOME GIFT")||child.name.StartsWith("Available from"))((RectTransform)child).anchoredPosition=new Vector2(35,-656);
                if(child.name.StartsWith("Booster glow")){var r=(RectTransform)child;r.anchoredPosition=new Vector2(155,-323);r.sizeDelta=new Vector2(120,120);}
            }
            var body=(RectTransform)view.Find("395:2794").transform;body.anchoredPosition=new Vector2(35,-588);body.sizeDelta=new Vector2(360,58);
            var buttonElement=view.Find("395:2795");((RectTransform)buttonElement.transform).anchoredPosition=new Vector2(136.5f,-698);
            var demo=SnowRoundedGraphic.Make(dialog,"Native animated lesson",64,476,302,96,new Color(.78f,.95f,1),new Color(.57f,.83f,.97f),18);
            demo.gameObject.AddComponent<SnowLessonDemo>().Setup(index,Profile.reducedMotion,buttonElement.GetComponent<Button>());
        }
        void ShowMechanicIntro(int index)
        {
            string lesson=index==3?"arrow":"snowball";if(Profile.tutorials.Contains(lesson))return;
            ShowBoosterUnlock(0,false);modal.Text("395:2788","NEW MECHANIC!");
            var dialog=modal.transform.Cast<Transform>().First(t=>t.name.StartsWith("Dialog /"));
            foreach(Transform t in dialog)if(t.name=="UNDO"||t.name.StartsWith("Available from")||t.name=="Native animated lesson")Destroy(t.gameObject);
            SnowUiView.Label(dialog,index==3?"ARROW TILE":"SNOWBALL",35,432,360,34,25,new Color(.04f,.13f,.34f));
            var hero=modal.Find("395:2793").GetComponent<Image>();hero.sprite=index==3?SnowArt.Get("tile-ice"):SnowArt.Icon("Snowball");
            if(index==3)SnowUiView.Label(hero.transform,"→",0,0,76,72,46,new Color(.1f,.45f,.72f));
            modal.Text("395:2794",index==3?"Enter from any side. Leave only\nin the arrow's direction.":"Push a snowball into a melted tile\nto rebuild the path.");
            var demo=SnowRoundedGraphic.Make(dialog,"Native mechanic demonstration",64,476,302,96,new Color(.78f,.95f,1),new Color(.57f,.83f,.97f),18);
            demo.gameObject.AddComponent<SnowLessonDemo>().Setup(index,Profile.reducedMotion,modal.Find("395:2795").GetComponent<Button>());
        }
    }
    public sealed class SnowLessonDemo:MonoBehaviour
    {
        Image[] tiles=new Image[3];Image actor,ball;TMP_Text arrow;Button next;int kind;bool reduced;float started;
        public void Setup(int index,bool reduce,Button continueButton)
        {
            kind=index;reduced=reduce;next=continueButton;next.interactable=false;started=Time.unscaledTime;
            for(int i=0;i<3;i++)tiles[i]=SnowUiView.Image(transform,"Lesson tile "+i,SnowArt.Get("tile-ice"),40+i*75,17,66,66);
            actor=SnowUiView.Image(transform,"Lesson penguin",SnowArt.Animal(0,Direction.Right),45,17,56,60,true);
            if(kind==4)ball=SnowUiView.Image(transform,"Lesson snowball",SnowArt.Icon("Snowball"),125,23,46,46,true);
            arrow=SnowUiView.Label(transform,"",0,0,302,96,27,new Color(1,.72f,.08f));arrow.transform.SetSiblingIndex(3);
        }
        void Update()
        {
            if(!next)return;float elapsed=Time.unscaledTime-started;next.interactable=elapsed>=1.8f;
            float t=reduced?.72f:((elapsed%3)/3);float step=SnowUiMotion.Ease(Mathf.Clamp01((t-.12f)/.35f));
            tiles[0].sprite=SnowArt.Get(kind==1?"tile-ice":t>.38f&&(kind!=0||t<.62f)?"tile-empty":"tile-ice");
            tiles[1].sprite=SnowArt.Get(kind==1?(t<.5f?"tile-empty":"tile-ice"):"tile-ice");
            tiles[2].sprite=SnowArt.Get(kind==4&&t<.62f?"tile-empty":"tile-ice");
            float position=kind==3?1+step:kind==1?0:kind==0?(t<.62f?step:1-SnowUiMotion.Ease((t-.62f)/.24f)):step;
            actor.rectTransform.anchoredPosition=new Vector2(45+75*position,-17);
            if(ball){ball.rectTransform.anchoredPosition=new Vector2(125+75*step,-23);ball.color=new Color(1,1,1,t>.62f?0:1);}
            arrow.text=kind==1?(t>.48f?"+":""):kind==2?"→    →":kind==3?"       →":"";
        }
    }
}
