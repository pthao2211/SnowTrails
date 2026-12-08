using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SnowTrails;
using UnityEditor;
using UnityEngine;

public static class SnowTrailsChecks
{
    static int assertions;
    static void Check(bool value,string why){assertions++;if(!value)throw new Exception("Snow Trails check failed: "+why);}
    public static object Run()
    {
        assertions=0;string file=Path.Combine(Application.temporaryCachePath,"snow-trails-check-"+Guid.NewGuid().ToString("N")+".json");
        try
        {
            var level=LevelCatalog.Get(1);level.Validate();var initial=level.Initial();
            var invalid=SnowRules.TryMove(level,initial,Direction.Left);Check(!invalid.valid&&SnowSession.Same(initial,invalid.next),"Invalid move must be unchanged");
            var path=HintSolver.Solve(level,initial);Check(path!=null&&path.Count==7,"Exact Figma board has a seven-move solution");
            var end=initial;foreach(var d in path){var step=SnowRules.TryMove(level,end,d);Check(step.valid,"Solver path must use real rules");end=step.next;}Check(end.player==level.goal&&end.food==0,"Solution collects all food and goes home");
            var gate=new BoardState{player=14,food=level.food};Check(!SnowRules.TryMove(level,gate,Direction.Down).valid,"Cannot enter home before food is collected");
            var clock=new SnowProfile();clock.LoseHeart(new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc));clock.SyncHearts(new DateTime(2026,1,1,0,29,59,DateTimeKind.Utc));Check(clock.hearts==4,"No premature life");clock.SyncHearts(new DateTime(2026,1,1,0,30,0,DateTimeKind.Utc));Check(clock.hearts==5&&clock.nextHeartTicks==0,"Exactly 30 minutes restores a life");
            clock.hearts=0;clock.nextHeartTicks=new DateTime(2026,1,1,0,30,0,DateTimeKind.Utc).Ticks;clock.SyncHearts(new DateTime(2026,1,1,2,45,0,DateTimeKind.Utc));Check(clock.hearts==5,"Offline recovery catches up and caps at five");
            var store=new ProfileStore(file);var session=new SnowSession(store);string error;Check(session.Start(1,out error),"Start Level 1");Check(store.Data.unlocked.All(x=>!x)&&store.Data.stock.All(x=>x==0),"Level 1 keeps all boosters locked with no demo grants");
            MoveResult move;foreach(var d in new[]{Direction.Down,Direction.Down,Direction.Right,Direction.Right,Direction.Up,Direction.Up,Direction.Left})Check(session.Move(d,out move,out error),"Dead-end test path");
            Check(session.Stuck&&store.Data.hearts==4,"First dead end consumes exactly one life");Check(!session.Move(Direction.Left,out move,out error)&&store.Data.hearts==4,"Invalid repeated action does not charge another life");
            var reopened=new SnowSession(new ProfileStore(file));Check(reopened.Run==null,"Relaunch discards unfinished board");var loaded=new ProfileStore(file);Check(loaded.Data.hearts==4,"Relaunch keeps spent life");
            session=new SnowSession(loaded);Check(session.Start(1,out error),"Restart with remaining lives");foreach(var d in path)Check(session.Move(d,out move,out error),"Win solution");Check(loaded.Data.coins==30&&loaded.Data.currentLevel==2&&loaded.Data.completed.SequenceEqual(new[]{1}),"Win saves progress and first-clear reward");
            Check(session.Start(1,out error),"Replay unlocked level");foreach(var d in path)session.Move(d,out move,out error);Check(loaded.Data.coins==30&&loaded.Data.currentLevel==2,"Replay does not duplicate reward or regress progress");
            loaded.Commit(p=>{p.currentLevel=10;p.coins=123;p.stock[0]=2;},out error);var progress=new ProfileStore(file);new SnowSession(progress);Check(progress.Data.currentLevel==10&&progress.Data.coins==123&&progress.Data.stock[0]==2,"Persistent level 10 and resources survive a fresh launch independently of the current one-level catalog");
            var repairedBoard=initial;repairedBoard.player=7;repairedBoard.melted=Bits.At(2)|Bits.At(1);BoardState after;Check(SnowRules.TryRepair(level,repairedBoard,2,out after),"Orthogonal repair works");Check(!SnowRules.TryRepair(level,repairedBoard,1,out after),"Diagonal repair is rejected");
            var limit=new HintSolver(level,initial,1);limit.Step();Check(limit.Status==SolveStatus.LimitReached,"Hint limit is not mistaken for no solution");
            return new {passed=true,assertions=assertions,levelCount=LevelCatalog.All.Count,solution=path.Select(x=>x.ToString()).ToArray()};
        }
        finally{foreach(var path in new[]{file,file+".bak",file+".tmp"})if(File.Exists(path))File.Delete(path);}
    }
    [MenuItem("Snow Trails/Run core checks")]
    static void Menu(){Debug.Log(Newtonsoft.Json.JsonConvert.SerializeObject(Run()));}
}
