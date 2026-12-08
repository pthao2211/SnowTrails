using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using SnowTrails;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class SnowTrailsLayoutChecks
{
    const string Folder="Captures/Responsive-UI";
    [MenuItem("Snow Trails/Verify responsive UI")]
    public static void Run()
    {
        Directory.CreateDirectory(Folder);
        RebuildFont();
        var models=JsonConvert.DeserializeObject<List<UiModel>>(Resources.Load<TextAsset>("SnowTrails/ui-scenes").text);
        int checks=0;var results=new List<object>();
        var root=new GameObject("Isolated layout verification");
        try
        {
            var camera=root.AddComponent<Camera>();camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.03f,.64f,1);camera.nearClipPlane=.1f;camera.farClipPlane=100;
            var canvas=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));canvas.transform.SetParent(root.transform,false);
            var c=canvas.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=10;
            foreach(var device in new[]{new Vector4(430,932,59,34),new Vector4(393,852,59,34),new Vector4(360,800,28,24),new Vector4(360,640,24,24)})
            {
                int width=(int)device.x,height=(int)device.y;float safeHeight=height-device.z-device.w;float logicalHeight=safeHeight/width*430;
                var rt=new RenderTexture(width,height,24);camera.targetTexture=rt;camera.aspect=(float)width/height;camera.orthographicSize=height/2f;
                Canvas.ForceUpdateCanvases();
                var safe=SnowUiView.Rect(canvas.transform,"Safe content",0,0,430,logicalHeight);safe.anchorMin=safe.anchorMax=new Vector2(.5f,.5f);safe.pivot=new Vector2(.5f,.5f);safe.localScale=Vector3.one*(width/430f);safe.anchoredPosition=new Vector2(0,(device.w-device.z)/2);
                foreach(var model in models)
                {
                    var view=SnowUiView.Build(model,safe);SnowResponsiveView.Attach(view,logicalHeight);
                    SnowResponsiveView.ApplyForViewport(view,logicalHeight,new Vector2(width,height),new Rect(0,device.w,width,safeHeight));Canvas.ForceUpdateCanvases();
                    var background=view.transform.Find("Original artwork · unchanged") as RectTransform;
                    if(background)
                    {
                        float units=430f/width;Vector2 p=background.anchoredPosition;
                        float w=background.rect.width*background.localScale.x,h=background.rect.height*background.localScale.y;
                        if(p.x>.1f||p.x+w<429.9f||p.y<device.z*units-.1f||p.y-h>-logicalHeight-device.w*units+.1f)throw new Exception("Background leaves a margin: "+model.key+" "+width+"x"+height);
                        if(Mathf.Abs(background.localScale.x-background.localScale.y)>.001f)throw new Exception("Artwork was stretched");checks+=2;
                    }
                    foreach(var text in view.GetComponentsInChildren<TMP_Text>())
                    {
                        text.ForceMeshUpdate();if(text.font.faceInfo.styleName=="ExtraLight")throw new Exception("Wrong light font: "+model.key);
                        checks++;
                    }
                    var nav=view.Elements.FirstOrDefault(e=>e.sourceName.StartsWith("Navigation /"));
                    if(nav){var r=(RectTransform)nav.transform;if(-r.anchoredPosition.y+r.rect.height>logicalHeight-23)throw new Exception("Navigation overlaps debug/home indicator: "+model.key);checks++;}
                    if(new[]{"home","shop","journey","settingsOverlay","charactersOverlay","game"}.Contains(model.key))
                    {
                        foreach(var bleed in view.GetComponentsInChildren<SnowFullBleed>())bleed.Fit();
                        Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
                        var png=new Texture2D(width,height,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,width,height),0,0);png.Apply();
                        File.WriteAllBytes(Folder+"/"+model.key+"-"+width+"x"+height+".png",png.EncodeToPNG());UnityEngine.Object.DestroyImmediate(png);RenderTexture.active=null;
                    }
                    results.Add(new{screen=model.key,width,height,safeHeight,logicalHeight});UnityEngine.Object.DestroyImmediate(view.gameObject);
                }
                UnityEngine.Object.DestroyImmediate(safe.gameObject);camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);
            }
            var report=new{passed=true,checks,screens=models.Count,devices=4,font=SnowArt.Font.faceInfo.styleName,results,physicalDeviceTested=false};
            File.WriteAllText(Folder+"/layout-verification.json",JsonConvert.SerializeObject(report,Formatting.Indented));Debug.Log("RESPONSIVE UI VERIFIED: "+checks);
        }
        finally{UnityEngine.Object.DestroyImmediate(root);}
    }
    static void RebuildFont()
    {
        string path="Assets/SnowTrails/Resources/SnowTrails/NunitoBlack.asset";
        var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/SnowTrails/Fonts/Nunito-Black.ttf");
        var existing=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if(existing&&existing.faceInfo.styleName!="ExtraLight")return;
        var asset=TMP_FontAsset.CreateFontAsset(font,90,10,GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);
        asset.name="Nunito Black · Snow Trails";asset.atlasTextures[0].name="Nunito Black Atlas";asset.material.name="Nunito Black Material";
        asset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 ·!?+–—/.,:'₫→↑↓←∞×");
        AssetDatabase.CreateAsset(asset,path);AssetDatabase.AddObjectToAsset(asset.atlasTextures[0],asset);AssetDatabase.AddObjectToAsset(asset.material,asset);AssetDatabase.SaveAssets();
    }
    public static object Live()
    {
        var game=UnityEngine.Object.FindObjectOfType<SnowGame>();if(!game||!game.Ready)throw new Exception("Game not ready");
        var results=new List<object>();
        try
        {
            for(int id=1;id<=15;id++)
            {
                game.PreviewLevel(id,id%3);game.DismissBoosterUnlock();
                var view=UnityEngine.Object.FindObjectsOfType<SnowUiView>().First(v=>v.key=="game");
                var root=(RectTransform)view.transform.parent;SnowResponsiveView.Apply(view,root.rect.height);Canvas.ForceUpdateCanvases();
                var board=view.Find("285:71").GetComponent<RectTransform>();var booster=view.Find("285:121").GetComponent<RectTransform>();
                // Both controls share the top-left view coordinate system.
                float bottom=-board.anchoredPosition.y+board.rect.height*board.localScale.y;
                if(bottom>-booster.anchoredPosition.y-10)throw new Exception("Board overlaps boosters: "+id);
                var runtime=UnityEngine.Object.FindObjectOfType<SnowBoardView>();float tile=runtime.CellSize*board.localScale.x;
                if(tile<44)throw new Exception("Unreadable grid: "+id+" tile="+tile);
                results.Add(new{level=id,tile,bottom,boosterTop=-booster.anchoredPosition.y});
            }
        }
        finally{game.EndPreview();}
        var home=UnityEngine.Object.FindObjectsOfType<SnowUiView>().First(v=>v.key=="home");
        var timer=home.Elements.First(e=>e.sourceName=="Temps de recharge").GetComponent<TMP_Text>();
        game.Refresh();float maximum=timer.fontSizeMax;for(int i=0;i<180;i++){game.Refresh();timer.ForceMeshUpdate();}
        if(timer.fontSizeMax!=maximum)throw new Exception("HUD font shrinks during refresh");
        var report=new{passed=true,levels=results,stableHudFont=true,screen=new{Screen.width,Screen.height,safe=Screen.safeArea.ToString()},physicalDeviceTested=false};
        File.WriteAllText(Folder+"/live-verification.json",JsonConvert.SerializeObject(report,Formatting.Indented));return report;
    }
}
