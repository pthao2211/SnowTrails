using System;
using System.Collections;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using SnowTrails;
using UnityEngine;
public static class SnowTrailsStateChecks
{
 static SnowGame game;static string before;static int checks;public static bool Running;
 static void Check(bool b,string s){checks++;if(!b)throw new Exception(s);}
 public static object Begin(){game=UnityEngine.Object.FindObjectOfType<SnowGame>();if(!game||!game.Ready||Running||game.IsEditorPreview)throw new Exception("Need ready player Home");before=JsonConvert.SerializeObject(game.Profile);checks=0;Running=true;game.StartCoroutine(Guard());return new{running=true};}
 static IEnumerator Guard(){var it=Run();Exception error=null;while(true){bool next=false;try{next=it.MoveNext();}catch(Exception e){error=e;}if(error!=null||!next)break;yield return it.Current;}game.EditorRunningChecks=false;if(game.IsEditorPreview)game.EndPreview();game.ShowScreen("home");Running=false;Directory.CreateDirectory("Captures/State-Regression");File.WriteAllText("Captures/State-Regression/checks.json",JsonConvert.SerializeObject(new{passed=error==null&&before==JsonConvert.SerializeObject(game.Profile),checks,playerSavePreserved=before==JsonConvert.SerializeObject(game.Profile),error=error?.ToString()},Formatting.Indented));}
 static IEnumerator Run(){game.PreviewLevel(1);game.EditorRunningChecks=true;game.ShowScreen("home");game.OpenDebugLevels();yield return null;
 var modal=UnityEngine.Object.FindObjectsOfType<SnowUiView>().First(v=>v.key=="debugLevels");
 foreach(string id in new[]{"395:2795","395:2796"}){var e=modal.Find(id);var r=(RectTransform)e.transform;var pos=r.anchoredPosition;var scale=r.localScale;var motion=e.GetComponent<SnowButtonMotion>();motion.OnPointerExit(null);yield return new WaitForSecondsRealtime(.2f);Check(Vector2.Distance(r.anchoredPosition,pos)<.01f,"Idle exit moved Debug button");e.gameObject.SetActive(false);e.gameObject.SetActive(true);Check(Vector2.Distance(r.anchoredPosition,pos)<.01f,"Disable restored stale layout");motion.OnPointerDown(null);yield return new WaitForSecondsRealtime(.08f);motion.OnPointerUp(null);yield return new WaitForSecondsRealtime(.25f);Check(Vector2.Distance(r.anchoredPosition,pos)<.01f&&Vector3.Distance(r.localScale,scale)<.001f,"Press release drifted Debug button");}
 for(int level=1;level<=15;level++){game.PreviewLevel(level,level%3);yield return null;var board=UnityEngine.Object.FindObjectsOfType<SnowBoardView>().First(b=>b.gameObject.activeInHierarchy);var root=(RectTransform)board.transform;var view=board.GetComponentInParent<SnowUiView>();foreach(string id in new[]{"366:33","366:34","366:35"}){var e=view.Find(id);Check(e!=null,"Missing board surface");var r=(RectTransform)e.transform;float inset=id=="366:35"?7:0;float expected=board.BoardSize.y-(id=="366:33"?10:inset*2);Check(Mathf.Abs(r.rect.height-expected)<.01f,"Stale board backdrop at Lv"+level+"/"+id);}
 foreach(Transform cell in board.transform.Find("Runtime Grid")){if(!cell.name.StartsWith("Cell "))continue;var r=(RectTransform)cell;Check(r.anchoredPosition.x>=0&&-r.anchoredPosition.y>=0&&r.anchoredPosition.x+r.rect.width<=root.rect.width+.01f&&-r.anchoredPosition.y+r.rect.height<=root.rect.height+.01f,"Cell outside board at Lv"+level);}
 if(level==15){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot("Captures/State-Regression/level15.png");}
 // Exercise the actual animated movement path, not only the solver/catalog.
 game.ShowScreen("game");game.Profile.sound=false;int moves=0;
 foreach(char c in game.Session.Level.solution){game.Attempt((Direction)"UDLR".IndexOf(c));float until=Time.realtimeSinceStartup+5;while(game.IsMoving&&Time.realtimeSinceStartup<until)yield return null;yield return null;moves++;Check(!game.IsMoving&&game.Session.Board.moves==moves,"Animated route diverged at Lv"+level+" move"+moves);}
 Check(game.Session.Won&&game.ModalKey=="win"&&game.Profile.hearts==5,"Win result/lives incorrect at Lv"+level);
 }
 }
}
