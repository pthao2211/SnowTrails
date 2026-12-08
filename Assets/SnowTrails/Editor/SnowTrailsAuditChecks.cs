using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using SnowTrails;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class SnowTrailsAuditChecks
{
    const string Folder="Captures/UI-Audit-2026-12-05";
    static SnowGame game;static int checks;static string before;static readonly BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    public static bool Running;
    static void Check(bool value,string reason){checks++;if(!value)throw new Exception(reason);}
    static SnowUiView Modal()=>UnityEngine.Object.FindObjectsOfType<SnowUiView>().First(v=>v.key==game.ModalKey);
    static Rect Box(Transform t){var r=(RectTransform)t;var corners=new Vector3[4];r.GetWorldCorners(corners);return Rect.MinMaxRect(corners[0].x,corners[0].y,corners[2].x,corners[2].y);}
    static void Back()=>typeof(SnowGame).GetMethod("Back",Flags).Invoke(game,null);
    static IEnumerator Shot(string name){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Folder+"/"+name+".png");yield return null;}
    public static object Begin()
    {
        game=UnityEngine.Object.FindObjectOfType<SnowGame>();if(Running||!game||!game.Ready||game.IsEditorPreview)throw new Exception("Start audit on real Home, ready and outside preview");
        Directory.CreateDirectory(Folder);before=JsonConvert.SerializeObject(game.Profile);checks=0;Running=true;game.StartCoroutine(Guard());return new{running=true};
    }
    static IEnumerator Guard()
    {
        var run=Run();Exception error=null;
        while(true){bool next=false;try{next=run.MoveNext();}catch(Exception e){error=e;}if(error!=null||!next)break;yield return run.Current;}
        game.EditorRunningChecks=false;if(game.IsEditorPreview)game.EndPreview();game.ShowScreen("home");Running=false;
        bool preserved=before==JsonConvert.SerializeObject(game.Profile);
        File.WriteAllText(Folder+"/audit-checks.json",JsonConvert.SerializeObject(new{passed=error==null&&preserved,checks,playerSavePreserved=preserved,error=error?.ToString()},Formatting.Indented));
    }
    static IEnumerator Run()
    {
        game.PreviewLevel(1);game.EditorRunningChecks=true;game.ShowScreen("home");
        game.OpenDebugLevels();yield return null;var v=Modal();Canvas.ForceUpdateCanvases();
        var header=Box(v.Find("395:2785").transform);var input=Box(v.GetComponentInChildren<TMP_InputField>().transform);
        Check(!header.Overlaps(input),"Debug input overlaps heading");
        var open=Box(v.Find("395:2795").transform);var close=Box(v.Find("395:2796").transform);
        Check(Mathf.Abs(open.y-close.y)<1&&!open.Overlaps(close),"Debug actions must share a row without overlap");
        var import=v.GetComponentsInChildren<Button>().First(b=>b.name=="Import level pack");
        Check(Box(v.Find("395:2784").transform).Contains(Box(import.transform).center),"Import button falls outside popup");
        yield return Shot("debug");Back();
        typeof(SnowGame).GetMethod("Simple",Flags).Invoke(game,new object[]{"JAPAN COMPLETE!","Claim 100 coins and 1 Undo\nfor completing Japan.","Claim rewards",(Action)(()=>{})});yield return null;v=Modal();Canvas.ForceUpdateCanvases();
        Check(!Box(v.Find("395:2793").transform).Overlaps(Box(v.Find("395:2785").transform)),"Custom hero overlaps heading");
        Check(!Box(v.Find("395:2794").transform).Overlaps(Box(v.Find("395:2795").transform)),"Custom message overlaps actions");yield return Shot("custom");Back();
        foreach(int level in new[]{2,4,6,7,9})
        {
            game.PreviewLevel(level);yield return new WaitForSecondsRealtime(.1f);v=Modal();Canvas.ForceUpdateCanvases();
            Check(!Box(v.Find("395:2793").transform).Overlaps(Box(v.Find("395:2785").transform)),"Intro hero overlaps heading at"+level);
            var panel=Box(v.Find("395:2784").transform);var action=Box(v.Find("395:2795").transform);
            Check(panel.Contains(action.min)&&panel.Contains(action.max),"Intro action outside panel at"+level);
            yield return Shot("intro-"+level);yield return new WaitForSecondsRealtime(1.9f);game.DismissBoosterUnlock();
        }
        game.ShowScreen("journey");yield return null;var journey=UnityEngine.Object.FindObjectsOfType<SnowUiView>().First(x=>x.key=="journey");
        Check(journey.GetComponentsInChildren<SnowReadabilityGradient>().Length==7,"All seven country title scrims must use horizontal gradient");
        foreach(var e in journey.Elements.Where(e=>e.sourceName=="Artwork / Repair"||e.sourceName=="Artwork / Hint"||e.sourceName=="Artwork / Undo"))
        {
            string key=e.sourceName.EndsWith("Repair")?"sync-63f9bfef":e.sourceName.EndsWith("Hint")?"sync-23538483":"sync-fb32b2e0";
            Check(e.GetComponent<Image>().sprite==SnowArt.Get(key),"Wrong reward icon "+e.sourceId);
        }
        yield return Shot("journey");
        for(int country=1;country<7;country++){typeof(SnowGame).GetMethod("OpenFutureCountry",Flags).Invoke(game,new object[]{country,true});yield return null;var reward=Modal();var text=reward.Find("395:3704").GetComponent<TMP_Text>();Canvas.ForceUpdateCanvases();text.ForceMeshUpdate();Check(text.preferredHeight<=text.rectTransform.rect.height+2,"Reward description overflows at country"+country);Check(!Box(text.transform).Overlaps(Box(reward.Find("395:3705").transform)),"Reward text overlaps action at country"+country);yield return Shot("reward-"+country);Back();}
        game.ShowScreen("home");game.EditorRunningChecks=false;game.Open("charactersOverlay");yield return new WaitForSecondsRealtime(1f);
        var cards=Modal().Elements.Where(e=>e.sourceName.StartsWith("Thẻ nhân vật /")).Select(e=>e.sourceName).ToArray();Check(cards.Length==3,"Three character choices");
        foreach(var card in cards){var current=Modal();var target=current.Elements.First(e=>e.sourceName==card);game.OnControl(current,target);yield return new WaitForSecondsRealtime(.3f);Check(Modal().GetComponent<SnowUiMotion>()==null,"Character preview restarts popup enter animation");}
        yield return Shot("characters");
    }
}
