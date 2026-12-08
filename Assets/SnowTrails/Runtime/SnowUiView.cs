using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnowTrails
{
    [Serializable] public class UiNode
    {
        public string id,name,kind,asset,text,align,valign,surface; public float sx,sy,sw,sh;
        public float x,y,w,h,size,opacity=1,outlineWidth,line,angle,radius,weight;
        public bool native,ellipse,clip; public string scroll; public float[] top,bottom,stroke;
        public bool visible=true;
        public float[] color,outline;
        public UiNode[] children;
    }
    [Serializable] public class UiModel { public string key; public UiNode root; }
    [Serializable] public class AssetRef { public string resource; public bool cover; }
    public static class SnowArt
    {
        static Dictionary<string,AssetRef> refs;
        static readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
        public static TMP_FontAsset Font => Resources.Load<TMP_FontAsset>("SnowTrails/NunitoBlack");
        public static Sprite Get(string key,float w=0,float h=0)
        {
            if(refs==null)refs=JsonConvert.DeserializeObject<Dictionary<string,AssetRef>>(Resources.Load<TextAsset>("SnowTrails/asset-refs").text);
            AssetRef asset;if(!refs.TryGetValue(key,out asset))asset=new AssetRef{resource="SnowTrails/Native/"+key};
            string ck=key+(asset.cover?":"+w+":"+h:"");Sprite sprite;if(cache.TryGetValue(ck,out sprite))return sprite;
            var texture=Resources.Load<Texture2D>(asset.resource);if(!texture){Debug.LogError("Missing Snow Trails asset: "+key+" at "+asset.resource);return null;}
            Rect rect=new Rect(0,0,texture.width,texture.height);
            if(asset.cover&&w>0&&h>0){float a=w/h;if(rect.width/rect.height>a){float width=rect.height*a;rect.x=(rect.width-width)/2;rect.width=width;}else{float height=rect.width/a;rect.y=(rect.height-height)/2;rect.height=height;}}
            sprite=Sprite.Create(texture,rect,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name=key;cache[ck]=sprite;return sprite;
        }
        public static Sprite Sliced(string key,float border)
        {
            string cacheKey="sliced:"+key+":"+border;Sprite found;if(cache.TryGetValue(cacheKey,out found))return found;
            var original=Get(key);if(!original)return null;found=Sprite.Create(original.texture,original.rect,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(border,border,border,border));found.name=cacheKey;cache[cacheKey]=found;return found;
        }
        public static Sprite Crop(string file,Rect topLeft)
        {
            string key=file+topLeft;Sprite sprite;if(cache.TryGetValue(key,out sprite))return sprite;
            var tex=Resources.Load<Texture2D>("SnowTrails/Images/"+file);if(!tex)throw new InvalidOperationException("Missing image: "+file);
            sprite=Sprite.Create(tex,new Rect(topLeft.x,tex.height-topLeft.y-topLeft.height,topLeft.width,topLeft.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);cache[key]=sprite;return sprite;
        }
        public static Sprite Icon(string key)
        {
            switch(key){
                case "Fish":return Crop("icons-transparent",new Rect(638,85,298,225));
                case "Carrot":return Crop("icons-transparent",new Rect(959,44,273,282));
                case "PenguinHome":return Crop("icons-transparent",new Rect(18,351,292,298));
                case "RabbitHome":return Crop("icons-transparent",new Rect(334,391,300,259));
                case "SealHome":return Crop("seal-home-soft",new Rect(30,193,1195,866));
                case "Snowball":return Crop("icons-transparent",new Rect(971,390,271,257));
                case "Rock":return Crop("icons-transparent",new Rect(661,384,276,264));
                default: return null;
            }
        }
        public static Sprite Animal(int character,Direction direction)
        {
            Rect[] r;
            if(character==0){r=new[]{new Rect(70,35,520,540),new Rect(650,35,550,540),new Rect(75,635,550,565),new Rect(650,635,550,565)};return Crop("penguin-4-directions",r[(int)direction]);}
            if(character==1){r=new[]{new Rect(305,77,331,422),new Rect(872,79,350,406),new Rect(283,558,432,362),new Rect(823,558,428,363)};return Crop("rabbit-4-directions-clean",r[(int)direction]);}
            r=new[]{new Rect(153,148,418,419),new Rect(758,168,418,413),new Rect(106,757,520,321),new Rect(714,759,521,319)};return Crop("seal-4-directions-clean",r[(int)direction]);
        }
    }
    public sealed class SnowUiView:MonoBehaviour
    {
        public string key;
        public SnowUiElement[] Elements => GetComponentsInChildren<SnowUiElement>(true);
        public SnowUiElement Find(string id) => Elements.FirstOrDefault(e=>e.sourceId==id);
        public void Text(string id,string value){var e=Find(id);if(e){var t=e.GetComponent<TMP_Text>();if(t)t.text=value;}}
        public void ReplaceText(string old,string value){foreach(var e in Elements)if(e.originalText==old){var t=e.GetComponent<TMP_Text>();if(t)t.text=value;}}
        public void Bind(SnowGame game)
        {
            foreach(var e in Elements){var button=e.GetComponent<Button>();if(!button)continue;if(!e.GetComponent<SnowButtonMotion>())e.gameObject.AddComponent<SnowButtonMotion>();var captured=e;button.onClick.AddListener(()=>game.OnControl(this,captured));}
        }
        public static RectTransform Rect(Transform parent,string name,float x,float y,float width,float height)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(width,height);return r;
        }
        public static TMP_Text Label(Transform parent,string text,float x,float y,float w,float h,float size,Color color)
        {
            var t=Rect(parent,text,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();t.text=text;t.font=SnowArt.Font;t.fontSize=size;t.color=color;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;t.enableWordWrapping=false;return t;
        }
        public static Image Image(Transform parent,string name,Sprite sprite,float x,float y,float w,float h,bool preserve=false)
        {
            var im=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Image>();im.sprite=sprite;im.raycastTarget=false;im.preserveAspect=preserve;return im;
        }
        public static SnowUiView Build(UiModel model,Transform parent)
        {
            var root=BuildNode(model.root,parent,true);var view=root.gameObject.AddComponent<SnowUiView>();view.key=model.key;if(model.key=="home"||model.key=="shop"||model.key=="journey")root.gameObject.AddComponent<SnowNavigationText>();return view;
        }
        static Color Col(float[] c) => c!=null&&c.Length>=4?new Color(c[0],c[1],c[2],c[3]):Color.white;
        static RectTransform BuildNode(UiNode n,Transform parent,bool root=false)
        {
            var r=Rect(parent,n.name,n.x,n.y,n.w,n.h);var e=r.gameObject.AddComponent<SnowUiElement>();e.sourceId=n.id;e.sourceName=n.name;e.originalText=n.text;
            if(n.kind=="text")
            {
                var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=SnowArt.Font;t.fontSize=n.size;t.text=n.text;t.color=Col(n.color);t.raycastTarget=false;t.enableWordWrapping=n.h>n.size*2;t.overflowMode=TextOverflowModes.Overflow;
                if(n.line>0)t.lineSpacing=n.line-n.size*1.3f;
                t.alignment=n.align=="LEFT"?(n.valign=="TOP"?TextAlignmentOptions.TopLeft:TextAlignmentOptions.Left):n.align=="RIGHT"?TextAlignmentOptions.Right:TextAlignmentOptions.Center;
                if(n.outline!=null&&n.outlineWidth>0){t.outlineColor=Col(n.outline);t.outlineWidth=Mathf.Clamp(n.outlineWidth/Mathf.Max(1,n.size)*1.4f,0,.3f);t.extraPadding=true;t.fontMaterial.EnableKeyword("OUTLINE_ON");}
            }
            else if(n.kind=="round"){MakeNative(r,n);}
            else if(n.kind=="image"){if(n.asset=="figma-6441d5a"||n.asset=="figma-357e77e1"||n.asset=="figma-832ed06c"||n.asset=="figma-d4264ee"){for(int strip=0;strip<8;strip++)Image(r,"Background part "+strip,SnowArt.Get(n.asset+"-s"+strip),0,n.h*strip/8,n.w,n.h/8);}else {var image=ImageOn(r,SnowArt.Get(n.asset,n.w,n.h),Color.white,n.radius);image.preserveAspect=n.name.StartsWith("Icon /")||n.name=="Button / Chọn nhân vật"||n.name=="Button / Cài đặt";}}
            else if(n.kind=="board" && (n.children==null||n.children.Length==0)){string skin=n.id=="366:33"?"board-depth":n.id=="366:34"?"board-rim":"board-well";ImageOn(r,SnowArt.Get(skin),Color.white);}
            else if(!string.IsNullOrEmpty(n.surface))Image(r,"Card surface",SnowArt.Get(n.surface),n.sx,n.sy,n.sw,n.sh);
            else if(n.color!=null)ImageOn(r,null,Col(n.color));
            if(n.native&&n.kind!="round")MakeNative(r,n,root);
            if(n.children!=null)foreach(var c in n.children)BuildNode(c,r);
            if(!string.IsNullOrEmpty(n.scroll))SnowAxisScroll.Install(r,n.scroll);
            else if(n.clip&&!root&&!n.name.StartsWith("Board /"))r.gameObject.AddComponent<RectMask2D>();
            if(n.angle!=0&&n.kind!="image")r.localRotation=Quaternion.Euler(0,0,n.angle);
            bool control=n.name.StartsWith("Button /")||n.name.StartsWith("Tab /")||n.name.StartsWith("Resource /")||n.name.StartsWith("Toggle /")||n.name.StartsWith("Thẻ nhân vật /")||n.name.StartsWith("Country /")||n.name.StartsWith("Quốc gia /")||n.name.StartsWith("Récompense /")||(n.name.StartsWith("Reward /")&&n.name.Contains("· Level"))||n.name=="Action / Restore Purchases";
            if(control){var im=r.GetComponent<Graphic>();if(!im)im=ImageOn(r,null,Color.clear);im.raycastTarget=true;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=im;b.transition=Selectable.Transition.ColorTint;var colors=b.colors;colors.highlightedColor=Color.white;colors.pressedColor=new Color(.85f,.92f,1);colors.fadeDuration=.08f;b.colors=colors;}
            else if(n.name.StartsWith("Overlay /")){var im=r.GetComponent<Graphic>();if(im)im.raycastTarget=true;}
            if(n.opacity<.999f&&n.kind!="image")r.gameObject.AddComponent<CanvasGroup>().alpha=n.opacity;
            r.gameObject.SetActive(n.visible||root);return r;
        }
        static void MakeNative(RectTransform r,UiNode n,bool onRoot=false)
        {
            var target=n.kind=="round"||onRoot?r:Rect(r,"Editable surface",0,0,n.w,n.h);
            if(n.name=="Fond de lisibilité"){target.gameObject.AddComponent<SnowReadabilityGradient>().raycastTarget=false;}
            else if(n.ellipse){var e=target.gameObject.AddComponent<SnowEllipseGraphic>();e.top=Col(n.top);e.bottom=Col(n.bottom);e.raycastTarget=false;}
            else{var g=target.gameObject.AddComponent<SnowRoundedGraphic>();g.top=Col(n.top);g.bottom=Col(n.bottom);g.stroke=Col(n.stroke);g.weight=n.weight;g.radius=n.radius;g.raycastTarget=false;}
        }
        static Image ImageOn(RectTransform r,Sprite sprite,Color c,float radius=0){Image im;if(radius>0){var rounded=r.gameObject.AddComponent<SnowRoundedImage>();rounded.cornerRadius=radius;im=rounded;}else im=r.gameObject.AddComponent<Image>();im.sprite=sprite;im.color=c;im.raycastTarget=false;return im;}
    }
}
