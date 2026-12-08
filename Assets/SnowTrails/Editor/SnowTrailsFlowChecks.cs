using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using SnowTrails;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class SnowTrailsFlowChecks
{
    static int assertions;
    static void Check(bool condition,string message){assertions++;if(!condition)throw new Exception("Flow regression: "+message);}
    public static object Run()
    {
        assertions=0;
        var live=UnityEngine.Object.FindObjectOfType<SnowGame>();
        var type=typeof(SnowGame);var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var liveStore=live?(ProfileStore)type.GetField("store",flags).GetValue(live):null;
        string liveBefore=liveStore==null?null:JsonConvert.SerializeObject(liveStore.Data);
        var root=new GameObject("Snow Trails isolated flow checks");var game=root.AddComponent<SnowGame>();game.enabled=false;
        string path=Path.Combine(Application.temporaryCachePath,"snow-flow-"+Guid.NewGuid().ToString("N")+".json");
        try
        {
            var store=new ProfileStore(path);var session=new SnowSession(store);string error=null;MoveResult move;
            Action<string,object> set=(name,value)=>type.GetField(name,flags).SetValue(game,value);
            Func<string,object> get=name=>type.GetField(name,flags).GetValue(game);
            Action back=()=>type.GetMethod("Back",flags).Invoke(game,null);
            Func<SnowUiView> modal=()=>get("modal") as SnowUiView;
            Func<SnowUiView> screen=()=>get("screen") as SnowUiView;
            Action<string> click=name=>{var view=modal();var element=view.Elements.First(e=>e.sourceName==name&&e.GetComponent<Button>());game.OnControl(view,element);};
            Action<int> start=level=>{
                game.StopAllCoroutines();store.Commit(p=>{p.hearts=5;p.nextHeartTicks=0;p.coins=1000;p.currentLevel=level;p.selectedCharacter=0;p.completed.Clear();p.japanReward=false;p.unlocked=new[]{true,true,true};p.stock=new[]{3,2,1};p.tutorialSeen=true;p.tutorials=new System.Collections.Generic.List<string>{"basics","undo","repair","hint","arrow","snowball"};},out error);
                Check(session.Start(level,out error),"Start isolated test "+level);game.ShowScreen("game");
            };
            Action lose=()=>{foreach(char c in "DDRRUUL")Check(session.Move((Direction)"UDLR".IndexOf(c),out move,out error),"Dead-end route");Check(session.Stuck,"Test must be stuck");};
            set("store",store);type.GetProperty("Session").GetSetMethod(true).Invoke(game,new object[]{session});
            set("models",JsonConvert.DeserializeObject<System.Collections.Generic.List<UiModel>>(Resources.Load<TextAsset>("SnowTrails/ui-scenes").text).ToDictionary(m=>m.key));
            set("canvasRoot",SnowUiView.Rect(root.transform,"Test viewport",0,0,430,932));

            // X and the hardware-back handler both preserve wins and have an exit.
            foreach(bool useX in new[]{false,true})
            {
                start(1);foreach(char c in "RRRRDDD")session.Move((Direction)"UDLR".IndexOf(c),out move,out error);
                game.Open("win",false);int coins=store.Data.coins;int hearts=store.Data.hearts;
                if(useX)click("Button / Close");else back();
                Check(game.ScreenKey=="home"&&game.ModalKey==null,"Close win returns Home");
                Check(session.Run==null&&store.Data.completed.Contains(1)&&store.Data.currentLevel==2,"Win progress survives close");
                Check(store.Data.coins==coins&&store.Data.hearts==hearts,"Close win changes no reward/life");
            }
            foreach(bool useX in new[]{false,true})
            {
                start(1);lose();store.Commit(p=>p.hearts=1,out error);game.Open("adReward",false);
                if(useX)click("Button / Close");else back();
                Check(game.ModalKey=="stuck"&&session.Stuck&&store.Data.hearts==1,"Reward Back/X restore same stuck context");
            }
            foreach(bool useX in new[]{false,true})
            {
                start(1);session.Move(Direction.Right,out move,out error);string run=session.Run.runId;
                game.Open("pause",false);game.Open("restart");store.Commit(p=>{p.hearts=0;p.nextHeartTicks=DateTime.UtcNow.AddMinutes(20).Ticks;},out error);
                click("Button / Restart");Check(game.ModalKey=="livesEmpty","Zero-life Restart opens refill");
                if(useX)click("Button / Close");else back();
                Check(game.ModalKey==null&&session.Run.runId==run&&store.Data.hearts==0,"Refill close restores board, not Restart loop");
                game.UseBooster(0);Check(session.Board.moves==0&&store.Data.stock[0]==2&&store.Data.hearts==0,"Zero-life board can use Undo to rescue");
            }
            // Classifier boundaries, real handler, and gestures beginning while blocked.
            Direction direction;
            foreach(var delta in new[]{new Vector2(100,100),new Vector2(-100,100),new Vector2(100,-100),new Vector2(-100,-100),new Vector2(2,1)})
                Check(!SnowBoardView.TrySwipe(delta,16,out direction),"Reject diagonal/short gesture");
            var vectors=new[]{Vector2.up*100,Vector2.down*100,Vector2.left*100,Vector2.right*100};
            for(int i=0;i<4;i++)Check(SnowBoardView.TrySwipe(vectors[i],16,out direction)&&direction==(Direction)i,"Four cardinal directions");
            Check(SnowBoardView.TrySwipe(new Vector2(100,20),16,out direction)&&direction==Direction.Right,"Natural axis-aligned swipe tolerates small drift");
            start(1);var board=(SnowBoardView)get("board");var pointer=new PointerEventData(EventSystem.current){position=new Vector2(100,200)};
            board.OnBeginDrag(pointer);pointer.position=new Vector2(200,100);board.OnEndDrag(pointer);Check(session.Board.moves==0,"Diagonal real handler commits no move");
            game.Open("pause",false);pointer.position=new Vector2(100,200);board.OnBeginDrag(pointer);back();pointer.position=new Vector2(200,200);board.OnEndDrag(pointer);Check(session.Board.moves==0,"Gesture beginning under popup is not queued");

            start(8);game.ShowScreen("shop");var shop=screen();game.OnControl(shop,shop.Find("295:146"));
            Check(game.ModalKey==null&&store.Data.coins==1000&&!shop.Find("295:138").gameObject.activeInHierarchy,"Shop has no single booster purchase");
            game.ShowScreen("game");type.GetMethod("ConfirmBoosterPurchase",flags).Invoke(game,new object[]{0,false});
            Check(game.ModalKey=="buyBooster0"&&store.Data.coins==1000&&store.Data.stock[0]==3,"In-game purchase only requests confirmation");
            back();Check(store.Data.coins==1000&&store.Data.stock[0]==3&&game.ModalKey==null,"Cancel purchase consumes nothing");
            type.GetMethod("ConfirmBoosterPurchase",flags).Invoke(game,new object[]{0,false});var oldView=modal();var confirm=oldView.Elements.First(e=>e.sourceName=="Button / Buy");
            game.OnControl(oldView,confirm);game.OnControl(oldView,confirm);
            Check(store.Data.coins==990&&store.Data.stock[0]==4,"Repeated stale confirm cannot purchase twice");
            game.ShowScreen("game");store.Commit(p=>p.stock[2]=0,out error);string savedRun=session.Run.runId;
            game.UseBooster(2);Check(store.Data.coins==990&&store.Data.stock[2]==0,"In-game offer awaits confirmation");click("Button / Buy");
            Check(store.Data.coins==950&&store.Data.stock[2]==1&&session.Run.runId==savedRun,"Buy Hint preserves current attempt");click("Button / Continue");
            store.Commit(p=>{p.coins=0;p.stock[2]=0;},out error);game.UseBooster(2);click("Button / Buy");
            Check(game.ModalKey=="notEnoughCoins"&&store.Data.coins==0&&store.Data.stock[2]==0,"Insufficient coins consume nothing");

            start(1);game.ShowScreen("journey");Check(screen().Find("295:423").GetComponent<TMP_Text>().text=="Unlock after Level 15","France starts locked");
            var france=screen().Elements.First(e=>e.sourceName.StartsWith("Quốc gia /")&&e.sourceName.Contains("Pháp"));game.OnControl(screen(),france);
            Check(modal().Find("395:3704").GetComponent<TMP_Text>().text.Contains("Complete Level 15"),"Locked country explains true prerequisite");
            store.Commit(p=>{p.completed=Enumerable.Range(1,15).ToList();p.currentLevel=16;},out error);game.ShowScreen("journey");
            Check(screen().Find("295:410").GetComponent<TMP_Text>().text=="Completed","Japan status completed");
            Check(screen().Find("295:423").GetComponent<TMP_Text>().text=="Coming soon"&&!screen().Find("295:418").gameObject.activeSelf,"France unlocked but content unavailable");
            Check(screen().Find("295:439").GetComponent<TMP_Text>().text=="CLAIM"&&!screen().Find("295:459").gameObject.activeSelf,"Milestone claimable presentation");
            france=screen().Elements.First(e=>e.sourceName.StartsWith("Quốc gia /")&&e.sourceName.Contains("Pháp"));game.OnControl(screen(),france);
            Check(modal().Find("395:3704").GetComponent<TMP_Text>().text.Contains("New levels"),"Completed prerequisite never asks to complete it again");back();
            type.GetMethod("ShowJapanReward",flags).Invoke(game,null);click("Button / Restart");
            Check(store.Data.coins==1100&&store.Data.stock[0]==4&&screen().Find("295:439").GetComponent<TMP_Text>().text=="CLAIMED","Claim updates reward and label");
            type.GetMethod("ShowJapanReward",flags).Invoke(game,null);Check(store.Data.coins==1100&&store.Data.stock[0]==4,"Repeated milestone cannot duplicate reward");
            game.ShowScreen("home");Check(screen().Find("330:39").GetComponent<TMP_Text>().text=="JOURNEY"&&screen().Find("330:40").GetComponent<TMP_Text>().text=="JAPAN COMPLETE","Home has explicit completion state");
            var play=screen().Elements.First(e=>e.sourceName.StartsWith("Button / Chơi"));game.OnControl(screen(),play);Check(game.ScreenKey=="journey","Completed Home goes to Journey");
            // Zero-life-only purchase; partial lives always wait.
            foreach(int hearts in Enumerable.Range(0,6))
            {
                start(1);store.Commit(p=>{p.hearts=hearts;p.nextHeartTicks=DateTime.UtcNow.AddMinutes(20).Ticks;},out error);
                game.Open("livesInfo",false);
                if(hearts>0){Check(game.ModalKey=="livesInfo"&&!modal().Find("582:47").gameObject.activeInHierarchy,"Remaining lives has no purchase");continue;}
                var buy=modal().Elements.First(e=>e.sourceName=="Button / Buy 5 lives");
                Check(buy.GetComponentInChildren<TMP_Text>().text=="300 COINS","Full refill price");game.OnControl(modal(),buy);Check(store.Data.hearts==5&&store.Data.coins==700,"Zero-life refill transaction");
            }
            start(1);store.Commit(p=>{p.hearts=0;p.nextHeartTicks=DateTime.UtcNow.AddSeconds(-1).Ticks;},out error);
            game.Open("livesInfo",false);type.GetMethod("Refill",flags).Invoke(game,null);Check(store.Data.hearts==1&&store.Data.coins==1000,"Natural recovery blocks purchase without charge");
            start(1);store.Commit(p=>{p.hearts=0;p.coins=299;p.nextHeartTicks=DateTime.UtcNow.AddMinutes(20).Ticks;},out error);
            game.Open("livesEmpty",false);click("Button / Buy 5 lives");Check(game.ModalKey=="notEnoughCoins"&&store.Data.hearts==0&&store.Data.coins==299,"Insufficient full refill preserves resources");
            start(1);game.ShowScreen("home");game.Open("settingsOverlay",false);
            var toggle=modal().Elements.First(e=>e.sourceName.StartsWith("Toggle /"));bool music=store.Data.music;game.OnControl(modal(),toggle);
            Check(store.Data.music!=music,"Toggle commits immediately");back();Check(store.Data.music!=music,"Settings X preserves toggle");
            game.Open("settingsOverlay",false);Check(modal().Elements.First(e=>e.sourceName=="Button / Save").GetComponentInChildren<TMP_Text>().text=="DONE","Settings uses Done acknowledgement");back();
            start(1);foreach(char c in "RRRRDDD")session.Move((Direction)"UDLR".IndexOf(c),out move,out error);
            set("firstClear",true);game.Open("win",false);Check(modal().Find("395:2867").GetComponentInChildren<TMP_Text>().text=="CLAIM","Win exposes base claim");
            click("Button / Home");Check(game.ModalKey=="win"&&store.Data.coins==1030,"Unavailable ad grants no extra coins and keeps base claim");
            click("Button / Next Level");Check(game.ScreenKey=="home"&&store.Data.coins==1030&&session.Run==null,"Claim returns Home without duplicate base grant");
            Check(session.Start(1,out error),"Replay starts");foreach(char c in "RRRRDDD")session.Move((Direction)"UDLR".IndexOf(c),out move,out error);
            set("firstClear",false);game.ShowScreen("game");game.Open("win",false);Check(!modal().Find("395:2868").gameObject.activeSelf&&modal().Find("395:2866").GetComponent<TMP_Text>().text=="+0","Replay hides double-reward action");
            click("Button / Next Level");Check(store.Data.coins==1030&&game.ScreenKey=="home","Replay claim cannot farm coins");
            Check(liveStore==null||liveBefore==JsonConvert.SerializeObject(liveStore.Data),"Live player profile unchanged");
            return new{passed=true,assertions=assertions,isolatedSave=true,covered="Win X/Back, reward X/Back, refill/restart/zero-life rescue, swipe diagonal/cardinal/popup, purchase cancel/confirm/double/insufficient, Journey locked/coming-soon/claim/claimed, completed Home"};
        }
        finally
        {
            game.StopAllCoroutines();UnityEngine.Object.DestroyImmediate(root);
            foreach(var file in new[]{path,path+".bak",path+".tmp"})if(File.Exists(file))File.Delete(file);
        }
    }
}
