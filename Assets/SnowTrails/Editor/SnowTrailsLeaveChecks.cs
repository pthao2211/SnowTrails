using System;
using System.IO;
using SnowTrails;
using UnityEngine;
using UnityEditor;

public static class SnowTrailsLeaveChecks
{
    static int count;
    static void Check(bool value,string why){count++;if(!value)throw new Exception("Home exit check failed: "+why);}
    public static object Run()
    {
        count=0;string path=Path.Combine(Application.temporaryCachePath,"snow-home-check-"+Guid.NewGuid().ToString("N")+".json");
        try
        {
            var store=new ProfileStore(path);var session=new SnowSession(store);string error;MoveResult result;
            foreach(int lives in new[]{5,4,1})
            {
                store.Commit(p=>{p.hearts=lives;p.nextHeartTicks=lives==5?0:DateTime.UtcNow.AddMinutes(20).Ticks;},out error);
                long timer=store.Data.nextHeartTicks;Check(session.Start(1,out error),"Can start with "+lives+" lives");session.Move(Direction.Right,out result,out error);
                Check(session.Abandon(out error),"Confirm Home commits");Check(store.Data.hearts==lives-1,"Home uses one life: "+lives+" to "+(lives-1));Check(session.Run==null,"Home ends the attempt");
                Check(lives==5?store.Data.nextHeartTicks>DateTime.UtcNow.AddMinutes(29).Ticks:store.Data.nextHeartTicks==timer,"Home starts or preserves the recharge timer");
                Check(session.Abandon(out error)&&store.Data.hearts==lives-1,"Repeated Home cannot double charge");Check(new ProfileStore(path).Data.hearts==lives-1,"Spent life is persisted");
            }
            store.Commit(p=>{p.hearts=5;p.nextHeartTicks=0;},out error);session.Start(1,out error);Check(session.Abandon(out error)&&store.Data.hearts==4,"Leaving before the first move still forfeits a life");
            foreach(int lives in new[]{5,1})
            {
                store.Commit(p=>{p.hearts=lives;p.nextHeartTicks=lives==5?0:DateTime.UtcNow.AddMinutes(20).Ticks;},out error);session.Start(1,out error);
                foreach(var d in new[]{Direction.Down,Direction.Down,Direction.Right,Direction.Right,Direction.Up,Direction.Up,Direction.Left})session.Move(d,out result,out error);
                Check(session.Stuck&&store.Data.hearts==lives-1&&session.Run.lifeSpent,"Dead end records its life charge");
                Check(session.Abandon(out error)&&store.Data.hearts==lives-1,"Home after losing never charges again");
            }
            store.Commit(p=>{p.hearts=5;p.nextHeartTicks=0;p.unlocked[0]=true;p.stock[0]=1;},out error);session.Start(1,out error);
            foreach(var d in new[]{Direction.Down,Direction.Down,Direction.Right,Direction.Right,Direction.Up,Direction.Up,Direction.Left})session.Move(d,out result,out error);
            Check(session.Undo(out error)&&!session.Stuck&&!session.Run.stuckCharged&&session.Run.lifeSpent,"Undo rescue keeps the fact a life was spent");Check(session.Abandon(out error)&&store.Data.hearts==4,"Home after a rescued loss does not charge again");
            session.Start(1,out error);foreach(var d in HintSolver.Solve(session.Level,session.Board))session.Move(d,out result,out error);int wonLives=store.Data.hearts;int coins=store.Data.coins;
            Check(session.Won&&session.Abandon(out error)&&store.Data.hearts==wonLives,"Home after winning costs no life");Check(store.Data.coins==coins&&store.Data.completed.Contains(1),"Home preserves the win reward and progress");
            return new {passed=true,assertions=count,cases="active Home 5→4/4→3/1→0; repeated confirmation; pre-move exit; loss then Home; rescued loss then Home; win then Home; persisted counts/timer",isolatedSave=true};
        }
        finally{foreach(var file in new[]{path,path+".bak",path+".tmp"})if(File.Exists(file))File.Delete(file);}
    }
    [MenuItem("Snow Trails/Run Home exit checks")]
    static void Menu(){Debug.Log(Newtonsoft.Json.JsonConvert.SerializeObject(Run()));}
}
