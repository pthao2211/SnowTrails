using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using SnowTrails;
using UnityEngine;
using UnityEngine.UI;

public static class SnowTrailsUpgradeChecks
{
    const string Folder="Captures/UI-Upgrade-v3.5";
    static SnowGame game;static string before;public static bool Running;
    static readonly BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    static void Invoke(string method){typeof(SnowGame).GetMethod(method,Private).Invoke(game,null);}
    public static object Begin()
    {
        if(Running)return new{running=true};game=UnityEngine.Object.FindObjectOfType<SnowGame>();if(!game||!game.Ready)throw new Exception("Game not ready");
        Directory.CreateDirectory(Folder);before=JsonConvert.SerializeObject(game.Profile);Running=true;game.StartCoroutine(Guard());return new{running=true,folder=Folder};
    }
    static IEnumerator Guard()
    {
        var run=Run();Exception error=null;
        while(true){bool next=false;try{next=run.MoveNext();}catch(Exception e){error=e;}if(error!=null||!next)break;yield return run.Current;}
        game.EditorRunningChecks=false;if(game.IsEditorPreview)game.EndPreview();Running=false;
        File.WriteAllText(Folder+"/upgrade-checks.json",JsonConvert.SerializeObject(new{passed=error==null&&before==JsonConvert.SerializeObject(game.Profile),playerSavePreserved=before==JsonConvert.SerializeObject(game.Profile),error=error?.ToString()},Formatting.Indented));
    }
    static IEnumerator Shot(string name){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Folder+"/"+name+".png");yield return null;}
    static SnowUiView Modal()=>UnityEngine.Object.FindObjectsOfType<SnowUiView>().First(v=>v.key==game.ModalKey);
    static IEnumerator Run()
    {
        game.PreviewLevel(1);yield return new WaitForSecondsRealtime(.7f);game.ShowScreen("home");yield return new WaitForSecondsRealtime(.3f);
        game.Open("settingsOverlay");yield return new WaitForSecondsRealtime(.68f);yield return Shot("settings");
        foreach(var shape in UnityEngine.Object.FindObjectsOfType<SnowRoundedGraphic>())if(!shape.GetComponent<CanvasRenderer>()||shape.canvasRenderer.GetMesh().vertexCount==0)throw new Exception("Native UI shape did not render: "+shape.name);
        Invoke("Back");yield return new WaitForSecondsRealtime(.25f);game.Open("charactersOverlay");yield return new WaitForSecondsRealtime(.68f);yield return Shot("characters");
        game.ShowScreen("home");game.Profile.hearts=4;game.Profile.nextHeartTicks=DateTime.UtcNow.AddMinutes(20).Ticks;game.Open("livesInfo");yield return new WaitForSecondsRealtime(.68f);yield return Shot("refill-four");
        game.PreviewLevel(2);yield return new WaitForSecondsRealtime(.68f);yield return Shot("undo-lesson");yield return new WaitForSecondsRealtime(1.3f);game.DismissBoosterUnlock();
        game.PreviewLevel(4);yield return new WaitForSecondsRealtime(2f);game.DismissBoosterUnlock();yield return new WaitForSecondsRealtime(.3f);
        MoveResult move;string error;game.Session.Move(Direction.Right,out move,out error);game.ShowScreen("game");game.UseBooster(1);yield return new WaitForSecondsRealtime(.15f);yield return Shot("repair-target");
        game.PreviewLevel(7);yield return new WaitForSecondsRealtime(.7f);yield return Shot("arrow-lesson");
        game.PreviewLevel(1);foreach(char c in "RRRRDDD")game.Session.Move((Direction)"UDLR".IndexOf(c),out move,out error);Invoke("AfterLevelWon");yield return new WaitForSecondsRealtime(.7f);yield return Shot("win");
        var modal=Modal();game.OnControl(modal,modal.Find("395:2867"));yield return new WaitForSecondsRealtime(.7f);yield return Shot("coin-flight");yield return new WaitForSecondsRealtime(2.1f);yield return Shot("home-after-claim");
        if(game.Profile.coins!=1030||game.ScreenKey!="home"||game.UiInputBlocked)throw new Exception("Claim/coin-flight did not settle correctly");
        game.PreviewLevel(1);foreach(char c in "DDRRUUL")game.Session.Move((Direction)"UDLR".IndexOf(c),out move,out error);game.Open("stuck");yield return new WaitForSecondsRealtime(.7f);yield return Shot("no-moves");
    }
}
