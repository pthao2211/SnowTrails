using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using SnowTrails;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class SnowTrailsMotionChecks
{
    const string Folder="Captures/UI-Motion-v3.5";
    static int checks,views;
    static GameObject fixture;
    static SnowGame game;
    static string before;
    public static bool Running;
    static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
    public static object Begin()
    {
        if(Running)return new{running=true};
        game=UnityEngine.Object.FindObjectOfType<SnowGame>();
        if(!game||!game.Ready)throw new Exception("Open the game in Play mode first");
        Directory.CreateDirectory(Folder);checks=0;views=0;Running=true;
        before=JsonConvert.SerializeObject(game.Profile);game.StartCoroutine(Guard());
        return new{running=true,folder=Folder};
    }
    static IEnumerator Guard()
    {
        var routine=Run();Exception error=null;
        while(true)
        {
            bool next=false;try{next=routine.MoveNext();}catch(Exception e){error=e;}
            if(error!=null||!next)break;yield return routine.Current;
        }
        if(fixture)UnityEngine.Object.Destroy(fixture);
        game.EditorRunningChecks=false;
        if(game.IsEditorPreview)game.EndPreview();game.ShowScreen("home");
        bool savePreserved=before==JsonConvert.SerializeObject(game.Profile);
        Running=false;
        var report=new{passed=error==null&&savePreserved,checks,views,playerSavePreserved=savePreserved,error=error?.ToString(),
            scope="Editor motion, input guards and responsive resting geometry; no APK built in this iteration"};
        File.WriteAllText(Folder+"/motion-checks.json",JsonConvert.SerializeObject(report,Formatting.Indented));
        if(error!=null)Debug.LogException(error);else Debug.Log(JsonConvert.SerializeObject(report));
    }
    static IEnumerator Run()
    {
        // Real controller test: animation cannot accept a second click or a board move.
        game.PreviewLevel(1);yield return new WaitForSecondsRealtime(.68f);
        game.Open("pause");Check(game.UiInputBlocked,"Modal input blocked from its first frame");
        var pause=UnityEngine.Object.FindObjectsOfType<SnowUiView>().First(v=>v.key=="pause");
        var close=pause.Elements.First(e=>e.sourceName=="Button / Close");
        game.OnControl(pause,close);Check(game.ModalKey=="pause","Early close ignored");
        yield return new WaitForSecondsRealtime(.68f);Check(!game.UiInputBlocked,"Entry input lock releases");
        int moves=game.Session.Board.moves;
        game.OnControl(pause,close);Check(game.ModalKey==null&&game.UiInputBlocked,"Close retires visual and keeps input blocked");
        game.Attempt(Direction.Right);Check(game.Session.Board.moves==moves,"Exit cannot leak a board move");
        yield return new WaitForSecondsRealtime(.22f);Check(!game.UiInputBlocked,"Exit input lock releases");
        game.Attempt(Direction.Right);yield return new WaitForSecondsRealtime(.3f);Check(game.Session.Board.moves==moves+1,"Input works after exit");
        game.EndPreview();yield return new WaitForSecondsRealtime(.4f);game.EditorRunningChecks=true;

        fixture=new GameObject("Isolated UI motion verification");
        var camera=fixture.AddComponent<Camera>();camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.03f,.64f,1);camera.nearClipPlane=.1f;camera.farClipPlane=100;
        var canvas=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));canvas.transform.SetParent(fixture.transform,false);
        var c=canvas.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=10;
        var models=JsonConvert.DeserializeObject<List<UiModel>>(Resources.Load<TextAsset>("SnowTrails/ui-scenes").text);
        foreach(bool reduce in new[]{false,true})
        foreach(var model in models.Where(m=>m.key!="game"&&m.key!="loading"))
        {
            var safe=SnowUiView.Rect(canvas.transform,"Safe content",0,0,430,839);safe.anchorMin=safe.anchorMax=new Vector2(.5f,.5f);safe.pivot=new Vector2(.5f,.5f);safe.anchoredPosition=Vector2.zero;
            var view=SnowUiView.Build(model,safe);SnowResponsiveView.Attach(view,839);SnowResponsiveView.ApplyForViewport(view,839,new Vector2(430,932),new Rect(0,34,430,839));Canvas.ForceUpdateCanvases();
            var geometry=view.GetComponentsInChildren<RectTransform>().ToDictionary(r=>r,r=>new[]{r.anchoredPosition.x,r.anchoredPosition.y,r.localScale.x,r.localScale.y});
            bool modal=view.transform.Cast<Transform>().Any(t=>t.name.StartsWith("Dialog /"));
            var motion=view.gameObject.AddComponent<SnowUiMotion>();motion.Play(modal,reduce,model.key,true);
            Check(motion.Entering,"Starts entering: "+model.key);
            yield return new WaitForSecondsRealtime(reduce?.14f:model.key=="stuck"?1.5f:model.key=="livesEmpty"||model.key=="livesInfo"?.85f:.68f);
            Check(!motion.Entering&&view.GetComponent<CanvasGroup>().interactable,"Settled and interactive: "+model.key);
            foreach(var p in geometry)
            {
                if(p.Key.name.StartsWith("Celebration / confetti"))continue;
                Check(Vector2.Distance(p.Key.anchoredPosition,new Vector2(p.Value[0],p.Value[1]))<.02f,"Position drift: "+model.key+"/"+p.Key.name);
                Check(Mathf.Abs(p.Key.localScale.x-p.Value[2])<.001f&&Mathf.Abs(p.Key.localScale.y-p.Value[3])<.001f,"Scale drift: "+model.key+"/"+p.Key.name);
            }
            if(modal){motion.Retire(reduce);float retireDeadline=Time.realtimeSinceStartup+.6f;while(view&&Time.realtimeSinceStartup<retireDeadline)yield return null;Check(!view,"Retired view removed: "+model.key);}
            UnityEngine.Object.Destroy(safe.gameObject);views++;
        }
        foreach(int height in new[]{640,800,852,932})
        {
            float h=height-70;
            var safe=SnowUiView.Rect(canvas.transform,"Safe content",0,0,430,h);safe.anchorMin=safe.anchorMax=new Vector2(.5f,.5f);safe.pivot=new Vector2(.5f,.5f);
            var model=models.First(m=>m.key=="win");var view=SnowUiView.Build(model,safe);SnowResponsiveView.Attach(view,h);
            SnowResponsiveView.ApplyForViewport(view,h,new Vector2(430,height),new Rect(0,30,430,h));Canvas.ForceUpdateCanvases();
            var panel=view.transform.Cast<Transform>().First(t=>t.name.StartsWith("Dialog /")) as RectTransform;
            var position=panel.anchoredPosition;var scale=panel.localScale;
            var motion=view.gameObject.AddComponent<SnowUiMotion>();motion.Play(true,false,"win",true);
            yield return new WaitForSecondsRealtime(.68f);Check(Vector2.Distance(panel.anchoredPosition,position)<.01f&&Vector3.Distance(panel.localScale,scale)<.001f,"Responsive modal remains fitted: "+height);
            UnityEngine.Object.Destroy(safe.gameObject);
        }
        // Render phased proof from the actual animation, using a separate camera.
        var proofSafe=SnowUiView.Rect(canvas.transform,"Proof",0,0,430,932);proofSafe.anchorMin=proofSafe.anchorMax=new Vector2(.5f,.5f);proofSafe.pivot=new Vector2(.5f,.5f);
        camera.aspect=430f/932;camera.orthographicSize=466;var rt=new RenderTexture(430,932,24);camera.targetTexture=rt;
        var background=SnowUiView.Build(models.First(m=>m.key=="home"),proofSafe);SnowResponsiveView.Attach(background,932);
        foreach(string key in new[]{"settingsOverlay","charactersOverlay","win","stuck","adReward"})
        {
            var view=SnowUiView.Build(models.First(m=>m.key==key),proofSafe);SnowResponsiveView.Attach(view,932);
            var motion=view.gameObject.AddComponent<SnowUiMotion>();motion.Play(true,false,key,true);float started=Time.unscaledTime;
            foreach(float at in new[]{.04f,.14f,.28f,.48f,1.35f})
            {
                while(Time.unscaledTime-started<at)yield return null;
                yield return new WaitForEndOfFrame();Canvas.ForceUpdateCanvases();camera.Render();var previous=RenderTexture.active;RenderTexture.active=rt;
                var image=new Texture2D(430,932,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,430,932),0,0);image.Apply();File.WriteAllBytes(Folder+"/"+key+"-"+Mathf.RoundToInt(at*1000)+".png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);RenderTexture.active=previous;
            }
            UnityEngine.Object.Destroy(view.gameObject);yield return null;
        }
        camera.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(rt);
        Check(Mathf.Abs(SnowUiMotion.Pop(1)-1)<.001f,"Pop has exact resting scale");
    }
}
