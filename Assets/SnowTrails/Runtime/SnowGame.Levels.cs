using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnowTrails
{
    public sealed partial class SnowGame
    {
        public bool EditorRunningChecks;
        public bool RepairMode {get;private set;}
        public bool HintVisible {get;private set;}=true;
        bool hintComputing;
        int hintRequest;
        TMP_Text tutorialLabel;
        string lessonId;
        public RectTransform ObjectiveIcon {get{var e=screen?screen.Find("338:48"):null;return e?(RectTransform)e.transform:null;}}
        public bool Ready=>store!=null&&models!=null&&screen&&ScreenKey!="loading";
        void CancelBoardActions(){RepairMode=false;hintComputing=false;hintRequest++;if(board)board.SetRepairTargets(null);HideRepairFocus();}
        void RefreshBoosterHud()
        {
            if(!screen||ScreenKey!="game")return;string[] counts={"303:223","303:231","303:239"};for(int i=0;i<3;i++)screen.Text(counts[i],Profile.unlocked[i]?Profile.stock[i].ToString():"–");
        }
        public void UseBooster(int index)
        {
            if(modal||IsMoving||Session.Run==null||Session.Won)return;
            if(!Profile.unlocked[index]){Message(new[]{"Undo unlocks at Level 2.","Repair Ice unlocks at Level 4.","Hint unlocks at Level 6."}[index]);return;}
            if(index==2&&Session.Run.hint!=null&&Session.Run.hintCursor<Session.Run.hint.Count){HintVisible=!HintVisible;board.DrawHint();return;}
            if(hintComputing){if(index==2){CancelBoardActions();Message("Hint cancelled. No Hint used.");}return;}
            if(index==1&&RepairMode){CancelBoardActions();UpdateTutorial();return;}
            if(Profile.stock[index]==0){OfferBooster(index);return;}
            if(index==0)
            {
                CancelBoardActions();int from=Session.Board.player;string error;if(!Session.Undo(out error)){Message(error);return;}Refresh();StartCoroutine(board.Restored(from));FinishTutorial("undo");
            }
            else if(index==1)
            {
                var valid=SnowRules.RepairCandidates(Session.Level,Session.Board);if(valid.Count==0){Message("No adjacent melted tile to repair.");return;}
                RepairMode=true;board.SetRepairTargets(valid);ShowRepairFocus();UpdateTutorial();
            }
            else{RepairMode=false;board.SetRepairTargets(null);StartCoroutine(ComputeHint());}
        }
        public void RepairTile(int cell)
        {
            if(!RepairMode||IsMoving||modal)return;string error;if(!Session.Repair(cell,out error)){Message(error);return;}
            CancelBoardActions();Refresh();StartCoroutine(board.Restored(-1,cell));FinishTutorial("repair");
        }
        IEnumerator ComputeHint()
        {
            int request=++hintRequest;hintComputing=true;var state=Session.Board;var solver=new HintSolver(Session.Level,state);Message("Finding a route... Tap Hint to cancel.");
            while(solver.Status==SolveStatus.Searching){solver.Step(500);if(request!=hintRequest||ScreenKey!="game"||modal){hintComputing=false;yield break;}yield return null;}
            if(request!=hintRequest){hintComputing=false;yield break;}hintComputing=false;
            if(solver.Status!=SolveStatus.Solved){Message(solver.Status==SolveStatus.NoSolution?"No path from here. No Hint used.":"The search could not finish. No Hint used.");yield break;}
            string error;if(!Session.ApplyHint(solver.Path,state,out error)){Message(error);yield break;}HintVisible=true;board.DrawHint();Refresh();FinishTutorial("hint");
        }
        void OfferBooster(int index)
        {
            ConfirmBoosterPurchase(index,true);
        }
        void BeginLevelTutorial()
        {
            lessonId=Session.Level.tutorial;tutorialLabel=null;
            if(string.IsNullOrEmpty(lessonId)||Profile.tutorials.Contains(lessonId)||(lessonId=="basics"&&Profile.tutorialSeen))return;
            var panel=SnowRoundedGraphic.Make(screen.transform,"Tutorial · "+lessonId,22,215,386,66,new Color(1,.99f,.95f),new Color(.95f,.98f,1),18);panel.stroke=new Color(.65f,.92f,1);panel.weight=1.5f;tutorial=panel.gameObject;
            tutorialLabel=SnowUiView.Label(panel.transform,"",10,4,310,58,14,new Color(.06f,.15f,.36f));tutorialLabel.enableWordWrapping=true;
            var skip=SnowUiView.Image(panel.transform,"Skip tutorial",null,329,16,51,34);skip.color=Color.clear;skip.raycastTarget=true;var button=skip.gameObject.AddComponent<Button>();button.onClick.AddListener(()=>FinishTutorial(lessonId));SnowUiView.Label(skip.transform,"Skip",0,0,51,34,12,new Color(.08f,.3f,.5f));UpdateTutorial();
        }
        void UpdateTutorial()
        {
            if(!tutorial||!tutorialLabel||Session.Run==null)return;var s=Session.Board;
            switch(lessonId)
            {
                case "basics":tutorialLabel.text=s.moves==0?"Swipe right to move one tile.":s.moves==1?"Ice melts behind you. You cannot step back.":s.food==0?"All food collected! Now go home.":"Collect all the food, then go home. Watch the counter above.";break;
                case "undo":tutorialLabel.text=s.moves==0?"Take a safe step, then tap Undo to try it.":"Tap Undo to restore the previous move, including melted ice.";break;
                case "repair":tutorialLabel.text=RepairMode?"Tap a highlighted melted tile next to your character. No diagonal repair.":s.moves==0?"Move once to leave a melted tile, then try Repair Ice.":"Tap Repair Ice, then choose one adjacent melted tile yourself.";break;
                case "hint":tutorialLabel.text="Tap Hint to see a complete route. You still move yourself.";break;
                case "arrow":tutorialLabel.text="Arrow tile: enter from any side, but leave only in its arrow direction.";break;
                case "snowball":tutorialLabel.text="Walk around the snowball. Push it into a melted tile to rebuild the path.";break;
            }
        }
        void FinishTutorial(string id)
        {
            if(id!=lessonId||string.IsNullOrEmpty(id)||!tutorial)return;
            if(!Commit(p=>{if(!p.tutorials.Contains(id))p.tutorials.Add(id);if(id=="basics")p.tutorialSeen=true;}))return;
            tutorial.SetActive(false);Destroy(tutorial);tutorial=null;tutorialLabel=null;
        }
        void OnLevelMove(MoveResult move)
        {
            if(move.won)FinishTutorial(lessonId);else if(move.filled)FinishTutorial("snowball");else if(Session.Level.arrows[move.from]>=0)FinishTutorial("arrow");UpdateTutorial();
        }
        static int UnlockBoosterAt(int level){return level==2?0:level==4?1:level==6?2:-1;}
        void ShowBoosterUnlock(int index,bool firstUnlock)
        {
            CancelBoardActions();RemoveModal();back.Clear();modal=CreateView("restart");modal.key="boosterUnlock";
            string[] names={"UNDO","REPAIR ICE","HINT"};int[] gifts={3,2,1};
            string[] descriptions={"Restore your previous move,\nincluding ice and collected food.","Choose one melted tile next to you\nto rebuild. No diagonal repair.","See a full route from where you are.\nFollow the route yourself."};
            modal.Text("395:2788","NEW BOOSTER!");var title=modal.Find("395:2788").GetComponent<TMP_Text>();title.enableAutoSizing=true;title.fontSizeMin=22;title.fontSizeMax=29;
            var hero=modal.Find("395:2793");var heroRect=(RectTransform)hero.transform;heroRect.anchoredPosition=new Vector2(163,-337);heroRect.sizeDelta=new Vector2(104,86);
            var halo=SnowUiView.Rect(hero.transform.parent,"Booster glow · native vector",139,304,152,152);halo.SetSiblingIndex(hero.transform.GetSiblingIndex());var glow=halo.gameObject.AddComponent<SnowBoosterGlow>();glow.color=new[]{new Color(.12f,.67f,1),new Color(.65f,.38f,1),new Color(1,.64f,.17f)}[index];glow.raycastTarget=false;
            hero.GetComponent<Image>().sprite=SnowArt.Get(new[]{"figma-9b9d660","figma-2a1416d5","figma-fe2f2069"}[index]);hero.GetComponent<Image>().preserveAspect=true;
            SnowUiView.Label(hero.transform.parent,names[index],35,425,360,34,25,new Color(.04f,.13f,.34f));
            var body=modal.Find("395:2794").GetComponent<TMP_Text>();body.text=descriptions[index];body.fontSize=17;body.enableWordWrapping=true;var bodyRect=(RectTransform)body.transform;bodyRect.anchoredPosition=new Vector2(35,-464);bodyRect.sizeDelta=new Vector2(360,54);
            SnowUiView.Label(hero.transform.parent,firstUnlock?"WELCOME GIFT  +"+gifts[index]:"Available from Level "+new[]{2,4,6}[index],35,525,360,27,17,new Color(.12f,.35f,.60f));
            modal.Find("395:2796").gameObject.SetActive(false);var next=(RectTransform)modal.Find("395:2795").transform;next.anchoredPosition=new Vector2(51,-570);modal.ReplaceText("Restart","Continue");
            InstallUnlockDemo(modal,index);Refresh();StartCoroutine(FadeModal(modal));
        }
        IEnumerator RevealBooster(RectTransform hero)
        {
            if(Profile.reducedMotion)yield break;Vector2 position=hero.anchoredPosition;
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/.45f){if(!hero)yield break;float scale=1-.15f*Mathf.Pow(1-t,3)+.04f*Mathf.Sin(t*Mathf.PI);hero.localScale=Vector3.one*scale;hero.anchoredPosition=position+hero.rect.center*(1-scale);yield return null;}
            if(hero){hero.localScale=Vector3.one;hero.anchoredPosition=position;}
        }
        public void DismissBoosterUnlock(){if(ModalKey=="boosterUnlock")Back();}
        void AfterLevelWon()
        {
            Open("win");if(Session.Level.id==15)modal.Text("395:2848","JAPAN COMPLETE!");
        }
        void NextLevel()
        {
            if(Session.Run==null||!Session.Won)return;int current=Session.Level.id,next=current+1;if(LevelCatalog.Contains(next)){StartLevel(next);return;}
            #if UNITY_EDITOR || DEVELOPMENT_BUILD || SNOWTRAILS_TEST_BUILD
            if(IsEditorPreview){RemoveModal();OpenDebugLevels();return;}
            #endif
            ShowScreen("journey");if(current==15)ShowJapanReward();else Message("No next level data yet.");
        }
        void ShowJapanReward()
        {
            if(!Profile.completed.Contains(15)){Open("milestoneLocked");return;}
            if(Profile.japanReward){Message("Japan rewards already claimed.");return;}
            Simple("JAPAN COMPLETE!","Claim 100 coins and 1 Undo for completing Japan.","Claim rewards",()=>
            {
                if(!Commit(p=>{if(p.japanReward)return;p.japanReward=true;p.coins+=100;p.stock[0]++;p.receipts.Add("milestone:japan:15");}))return;
                Message("Rewards claimed! France is coming next.");
            });
        }
        // Test builds use a separate profile; regular player progress is preserved.
        #if UNITY_EDITOR || DEVELOPMENT_BUILD || SNOWTRAILS_TEST_BUILD
        ProfileStore playerStore;
        SnowSession playerSession;
        public bool IsEditorPreview=>playerStore!=null;
        public void PreviewLevel(int level,int character=0)
        {
            if(rewardedAds)rewardedAds.PrepareTestAds();
            if(!Ready||IsMoving||!LevelCatalog.Contains(level))return;if(playerStore==null){playerStore=store;playerSession=Session;}
            var test=new ProfileStore(System.IO.Path.Combine(Application.temporaryCachePath,"snow-trails-level-preview.json"));string error;
            if(!test.Commit(p=>{p.coins=1000;p.hearts=5;p.nextHeartTicks=0;p.currentLevel=Math.Max(15,level);p.completed.Clear();p.receipts.Clear();p.owned=new[]{true,true,true};p.unlocked=new[]{false,false,false};p.stock=new[]{0,0,0};p.selectedCharacter=Mathf.Clamp(character,0,2);p.checkpoint=null;p.tutorialSeen=false;p.tutorials.Clear();p.japanReward=false;},out error)){Message(error);return;}
            store=test;Session=new SnowSession(store);StartLevel(level);
        }
        public void EndPreview()
        {
            if(playerStore==null||IsMoving)return;store=playerStore;Session=playerSession;playerStore=null;playerSession=null;ShowScreen(Session.Run!=null&&!Session.Won?"game":"home");
        }
        #endif
    }
}
