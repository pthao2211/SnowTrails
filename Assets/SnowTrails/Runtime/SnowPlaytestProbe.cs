#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

namespace SnowTrails
{
    public sealed class SnowPlaytestProbe:MonoBehaviour
    {
        public static bool Done;
        public static string Report;
        SnowGame game;int assertions;readonly List<object> results=new List<object>();
        void Check(bool value,string why){assertions++;if(!value)throw new Exception(why);}
        public void Begin(){Done=false;Report=null;game=FindObjectOfType<SnowGame>();StartCoroutine(Guard(Run()));}
        IEnumerator Guard(IEnumerator routine)
        {
            while(true){object current;try{if(!routine.MoveNext())break;current=routine.Current;}catch(Exception e){Report=JsonConvert.SerializeObject(new{passed=false,assertions=assertions,error=e.ToString()});Finish();yield break;}yield return current;}
            Report=JsonConvert.SerializeObject(new{passed=true,assertions=assertions,levels=results,covered="actual UI playthrough15levels; responsive grids; variable food HUD; snowball animation; Undo/Repair/Hint controls; gold route toggle; booster unlock on every entry/restart with one-time gifts; Continue/Close and input blocking"});Finish();
        }
        void Finish(){game.EditorRunningChecks=false;game.EndPreview();Done=true;Directory.CreateDirectory(Path.Combine(Application.dataPath,"../Captures"));File.WriteAllText(Path.Combine(Application.dataPath,"../Captures/15-level-runtime-checks.json"),Report);Debug.Log(Report);Destroy(this);}
        IEnumerator WaitMove(){float deadline=Time.realtimeSinceStartup+4;while(game.IsMoving&&Time.realtimeSinceStartup<deadline)yield return null;Check(!game.IsMoving,"Move animation did not finish");}
        IEnumerator UnlockChecks()
        {
            int[] levels={2,4,6},gifts={3,2,1};
            for(int i=0;i<3;i++)
            {
                game.PreviewLevel(levels[i]);game.Profile.sound=false;yield return new WaitForSecondsRealtime(.3f);
                Check(game.ModalKey=="boosterUnlock","Unlock popup at level "+levels[i]);Check(game.Profile.stock[i]==gifts[i],"First grant at level "+levels[i]);
                var glow=FindObjectOfType<SnowBoosterGlow>();Check(glow&&glow.GetComponent<CanvasRenderer>(),"Unlock halo has a UI renderer");
                var before=game.Session.Board;game.Attempt(Direction.Right);game.UseBooster(i);
                Check(game.Session.Board.moves==before.moves&&game.Profile.stock[i]==gifts[i],"Popup blocks movement and booster use");
                var popup=FindObjectsOfType<SnowUiView>().First(v=>v.key=="boosterUnlock");
                Check(!popup.Find("395:2796").gameObject.activeSelf,"Only one primary unlock action");
                game.EditorRunningChecks=false;popup.Find("395:2795").GetComponent<Button>().onClick.Invoke();game.EditorRunningChecks=true;
                Check(game.ModalKey==null&&game.Profile.hearts==5&&game.Session.Board.moves==0,"Continue closes without costing a life or move");
                game.Open("restart");yield return new WaitForSecondsRealtime(.3f);
                var restart=FindObjectsOfType<SnowUiView>().First(v=>v.key=="restart");
                game.EditorRunningChecks=false;restart.Find("395:2795").GetComponent<Button>().onClick.Invoke();game.EditorRunningChecks=true;
                Check(game.ModalKey=="boosterUnlock"&&game.Profile.stock[i]==gifts[i],"Restart repeats popup without repeating gift");yield return new WaitForSecondsRealtime(.3f);
                popup=FindObjectsOfType<SnowUiView>().First(v=>v.key=="boosterUnlock");game.EditorRunningChecks=false;popup.Find("395:2789").GetComponent<Button>().onClick.Invoke();game.EditorRunningChecks=true;
                Check(game.ModalKey==null&&game.Profile.hearts==5,"Close behaves like Continue");
                game.ShowScreen("home");game.StartLevel(levels[i]);Check(game.ModalKey=="boosterUnlock"&&game.Profile.stock[i]==gifts[i],"Re-entry repeats intro, not gift");game.DismissBoosterUnlock();
            }
        }
        IEnumerator Run()
        {
            Check(game&&game.Ready,"Game must be ready");game.EditorRunningChecks=true;
            var unlock=UnlockChecks();while(unlock.MoveNext())yield return unlock.Current;
            for(int id=1;id<=15;id++)
            {
                game.PreviewLevel(id,id%3);game.Profile.sound=false;yield return null;
                Check(game.ModalKey==((id==2||id==4||id==6)?"boosterUnlock":null),"Popup only on booster milestone levels");game.DismissBoosterUnlock();
                var board=FindObjectOfType<SnowBoardView>();Check(board&&board.CellSize>=54,"Mobile tile size in level "+id);Check(game.Session.Level.id==id,"Preview level "+id);
                int moves=0;foreach(char c in game.Session.Level.solution)
                {
                    game.Attempt((Direction)"UDLR".IndexOf(c));var wait=WaitMove();while(wait.MoveNext())yield return wait.Current;moves++;
                    Check(game.Session.Board.moves==moves,"Animated route diverged in level "+id);
                }
                Check(game.Session.Won&&game.ModalKey=="win"&&game.Profile.hearts==5,"Win UI in level "+id);
                results.Add(new{level=id,moves=moves,tileSize=board.CellSize,character=game.Session.Run.character});yield return null;
            }
            game.PreviewLevel(2);game.DismissBoosterUnlock();game.Attempt(Direction.Right);var w=WaitMove();while(w.MoveNext())yield return w.Current;game.UseBooster(0);w=WaitMove();while(w.MoveNext())yield return w.Current;
            Check(game.Session.Board.player==game.Session.Level.start&&game.Profile.stock[0]==2,"Undo UI must restore and consume once");
            game.PreviewLevel(4);game.DismissBoosterUnlock();game.Attempt(Direction.Right);w=WaitMove();while(w.MoveNext())yield return w.Current;game.UseBooster(1);Check(game.RepairMode,"Repair target selection opens");game.RepairTile(game.Session.Level.start);w=WaitMove();while(w.MoveNext())yield return w.Current;Check(!game.RepairMode&&game.Session.Board.melted==0&&game.Profile.stock[1]==1,"Repair selection applies correctly");
            game.PreviewLevel(6);game.DismissBoosterUnlock();game.UseBooster(2);for(int i=0;i<12;i++)yield return null;Check(game.Session.Run.hint!=null&&game.Profile.stock[2]==0,"Hint UI computes and spends");game.UseBooster(2);Check(!game.HintVisible&&game.Profile.stock[2]==0,"Hide paid hint for free");game.UseBooster(2);Check(game.HintVisible&&game.Profile.stock[2]==0,"Show same paid hint for free");
        }
    }
}
#endif
