using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SnowTrails
{
    // Backgrounds cover the physical display; controls occupy the safe viewport.
    public sealed class SnowFullBleed:MonoBehaviour
    {
        public bool cover=true;
        Vector2 authored;RectTransform rect;
        public void Initialize(){rect=(RectTransform)transform;authored=rect.sizeDelta;Fit();}
        public void Fit()
        {
            if(!rect)return;var canvas=GetComponentInParent<Canvas>();if(!canvas)return;
            var corners=new Vector3[4];((RectTransform)canvas.transform).GetWorldCorners(corners);
            Vector3 lo=rect.parent.InverseTransformPoint(corners[0]),hi=rect.parent.InverseTransformPoint(corners[2]);
            Vector2 size=hi-lo,draw=size;
            if(cover)draw=authored*Mathf.Max(size.x/authored.x,size.y/authored.y);
            rect.sizeDelta=cover?authored:size;rect.localScale=cover?Vector3.one*(draw.x/authored.x):Vector3.one;
            rect.anchoredPosition=new Vector2(lo.x+(size.x-draw.x)/2,hi.y-(size.y-draw.y)/2);
        }
    }

    public sealed class SnowResponsiveView:MonoBehaviour
    {
        sealed class Placement{public RectTransform rect;public Vector2 position,size;}
        readonly List<Placement> placements=new List<Placement>();
        SnowUiView view;RectTransform body,background;float bodyHeight,bodyTop;
        Vector2 displayPixels;Rect safePixels;RectTransform scrollViewport;
        public static void Attach(SnowUiView view,float height)
        {
            if(view.GetComponent<SnowResponsiveView>())return;
            var layout=view.gameObject.AddComponent<SnowResponsiveView>();layout.view=view;
            var root=(RectTransform)view.transform;
            var backgroundNodes=new List<RectTransform>();
            foreach(Transform child in root)
            {
                var r=(RectTransform)child;var element=child.GetComponent<SnowUiElement>();
                bool background=element&&(element.sourceName.StartsWith("Background /")||element.sourceName.StartsWith("Nền /")||element.sourceName.StartsWith("Chuyển nền /")||element.sourceName.StartsWith("Artwork /")||element.sourceName.StartsWith("Overlay /"));
                if(background&&!element.sourceName.StartsWith("Overlay /")){backgroundNodes.Add(r);continue;}
                if(background&&r.sizeDelta.y>=900){var bleed=child.gameObject.AddComponent<SnowFullBleed>();bleed.cover=false;bleed.Initialize();continue;}
                layout.placements.Add(new Placement{rect=r,position=r.anchoredPosition,size=r.sizeDelta});
            }
            if(backgroundNodes.Count>0)
            {
                layout.background=SnowUiView.Rect(root,"Original artwork · unchanged",0,0,430,932);
                foreach(var r in backgroundNodes)r.SetParent(layout.background,false);
                layout.background.SetAsFirstSibling();
            }
            if(view.key=="shop"||view.key=="journey")layout.MakeBody();
            Apply(view,height);
        }
        void MakeBody()
        {
            var existing=GetComponentsInChildren<ScrollRect>();
            foreach(var scroll in existing)if(scroll.vertical){scrollViewport=scroll.viewport;return;}
            bodyTop=view.key=="shop"?168:182;float bottom=view.key=="shop"?819:826;bodyHeight=bottom-bodyTop;
            body=SnowUiView.Rect(transform,"Responsive content",0,bodyTop,430,bodyHeight);
            foreach(var p in placements)
                if(-p.position.y>=bodyTop&&-p.position.y<828){p.rect.SetParent(body,false);p.rect.anchoredPosition=p.position+Vector2.up*bodyTop;}
        }
        public static void Apply(SnowUiView view,float height)
        {
            ApplyForViewport(view,height,new Vector2(Screen.width,Screen.height),Screen.safeArea);
        }
        public static void ApplyForViewport(SnowUiView view,float height,Vector2 display,Rect safe)
        {
            if(!view)return;var layout=view.GetComponent<SnowResponsiveView>();if(!layout)return;
            layout.displayPixels=display;layout.safePixels=safe;
            layout.Layout(Mathf.Max(640,height));
        }
        void Layout(float height)
        {
            ((RectTransform)transform).sizeDelta=new Vector2(430,height);
            if(background)
            {
                // Fit artwork to the physical display, independently of control safe-area insets.
                // One uniform scale preserves the artwork; wider phones crop the top/bottom.
                float units=430/Mathf.Max(1,safePixels.width);
                float fullWidth=displayPixels.x*units,fullHeight=displayPixels.y*units;
                float fit=Mathf.Max(fullWidth/430,fullHeight/932);
                float offsetX=(displayPixels.x*.5f-safePixels.center.x)*units;
                float offsetY=(displayPixels.y*.5f-safePixels.center.y)*units;
                if(view.key=="home")offsetY+=Mathf.Max(0,932*fit-fullHeight)*.20f;
                background.localScale=Vector3.one*fit;
                background.anchoredPosition=new Vector2(215+offsetX-215*fit,-height/2+offsetY+466*fit);
            }
            // Re-evaluate dynamic gameplay children after Board.Setup or tutorial creation.
            foreach(var p in placements)
            {
                if(!p.rect||p.rect.parent!=transform)continue;
                var element=p.rect.GetComponent<SnowUiElement>();string name=element?element.sourceName:"";
                Vector2 position=p.position;
                if(name.StartsWith("Navigation /"))position.y=-(height-128);
                else if(view.key=="home")
                {
                    if(name=="Button / Chọn nhân vật")position=new Vector2(16,-16);
                    else if(name.StartsWith("Resource /"))position.y=-26;
                    else if(name=="Button / Cài đặt")position=new Vector2(352,-22);
                    else if(name.StartsWith("Button / Chơi"))position.y=-(height-242);
                }
                else if(view.key=="shop")
                {
                    if(name.StartsWith("Resource /"))position.y=-26;
                    else if(name=="Button / Chọn nhân vật")position.y=-16;
                    else if(name=="Button / Cài đặt")position.y=-22;
                }
                else if(view.key=="journey")
                {
                    if(name.StartsWith("Resource /"))position.y=-26;
                    else if(name=="Button / Chọn nhân vật")position.y=-16;
                    else if(name=="Button / Cài đặt")position.y=-22;
                    else if(name=="Header / xanh hoàng gia")
                    {
                        float units=430/Mathf.Max(1,safePixels.width);
                        float rise=Mathf.Max(33,(displayPixels.y-safePixels.yMax)*units);
                        position=new Vector2(-safePixels.x*units,rise);
                        p.rect.sizeDelta=new Vector2(displayPixels.x*units,p.size.y+rise-33);
                    }
                    else if(name=="Dải vàng")
                    {
                        float units=430/Mathf.Max(1,safePixels.width);
                        position.x=-safePixels.x*units;position.y+=33;p.rect.sizeDelta=new Vector2(displayPixels.x*units,p.size.y);
                    }
                    else if(!name.StartsWith("Navigation /"))position.y+=33;
                }
                else if(view.key=="loading"&&!name.StartsWith("Artwork /"))position.y+=932-height;
                else if(view.key!="game"&&view.key!="shop"&&view.key!="journey"&&view.key!="home"&&view.key!="loading")
                {
                    float scale=Mathf.Min(1,(height-24)/860);p.rect.localScale=Vector3.one*scale;
                    position=new Vector2((430-430*scale)/2+p.position.x*scale,-((height-932*scale)/2)+p.position.y*scale);
                }
                p.rect.anchoredPosition=position;
            }
            if(scrollViewport)
            {
                float top=view.key=="shop"?116:150;
                scrollViewport.anchoredPosition=new Vector2(0,-top);
                scrollViewport.sizeDelta=new Vector2(430,Mathf.Max(200,height-140-top));
            }
            if(body)
            {
                float top=view.key=="shop"?116:150;
                float scale=Mathf.Min(1,(height-140-top)/bodyHeight);
                body.localScale=Vector3.one*scale;body.anchoredPosition=new Vector2((430-430*scale)/2,-top);
            }
            if(view.key=="game")
            {
                foreach(var e in view.Elements)
                {
                    var r=(RectTransform)e.transform;if(e.transform.parent!=transform)continue;
                    if(e.sourceName.StartsWith("Heading /"))r.anchoredPosition=new Vector2(r.anchoredPosition.x,-14);
                    else if(e.sourceId=="285:65"||e.sourceId=="285:67")r.anchoredPosition=new Vector2(r.anchoredPosition.x,-14);
                    else if(e.sourceName.StartsWith("Objective /"))r.anchoredPosition=new Vector2(r.anchoredPosition.x,-88);
                    else if(e.sourceId=="285:71")
                    {
                        float top=Mathf.Min(286,Mathf.Max(234,height-156-r.rect.height));
                        float scale=Mathf.Min(1,(height-156-top)/r.rect.height);
                        r.localScale=Vector3.one*scale;r.anchoredPosition=new Vector2((430-r.rect.width*scale)/2,-top);
                    }
                    else if(e.sourceId=="285:121"||e.sourceId=="285:123"||e.sourceId=="285:125")r.anchoredPosition=new Vector2(r.anchoredPosition.x,-(height-136));
                }
                foreach(Transform child in transform)if(child.name.StartsWith("Tutorial ·"))((RectTransform)child).anchoredPosition=new Vector2(22,-158);
            }
            foreach(var bleed in GetComponentsInChildren<SnowFullBleed>())bleed.Fit();
        }
    }
}
