using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using SnowTrails;
using UnityEditor;
using UnityEngine;

public static class SnowTrailsDecemberChecks
{
    public static object Run()
    {
        string file=Path.Combine(Application.temporaryCachePath,"snow-december-"+Guid.NewGuid().ToString("N")+".json");
        var root=new GameObject("Isolated December rescue checks");var game=root.AddComponent<SnowGame>();game.enabled=false;int checks=0;
        Action<bool,string> check=(ok,reason)=>{checks++;if(!ok)throw new Exception(reason);};
        try{
            var store=new ProfileStore(file);string error;store.Commit(p=>{p.coins=1000;p.currentLevel=15;p.unlocked=new[]{true,true,true};p.stock=new[]{2,2,2};},out error);
            var session=new SnowSession(store);typeof(SnowGame).GetField("store",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(game,store);
            typeof(SnowGame).GetProperty("Session").GetSetMethod(true).Invoke(game,new object[]{session});
            check(session.Start(1,out error),"Start isolated level");MoveResult move;
            foreach(char d in "DDRRUUL")check(session.Move((Direction)"UDLR".IndexOf(d),out move,out error),"Create blocked path "+d);
            check(session.Stuck,"Test path reaches a genuine blocked state");int lives=store.Data.hearts;var board=session.Board;
            check(game.PurchaseRescue(out error),"Rescue purchase succeeds: "+error);
            check(store.Data.coins==800&&store.Data.stock[1]==3,"Exactly200 charged and one Repair stored");
            check(SnowSession.Same(board,session.Board),"Buying does not mutate the board before choosing a tile");
            typeof(SnowGame).GetMethod("CancelBoardActions",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(game,null);
            check(store.Data.stock[1]==3&&store.Data.coins==800,"Cancel keeps the paid Repair and never refunds/spends again");
            check(new ProfileStore(file).Data.stock[1]==3,"Paid Repair survives a save reload");
            check(session.Repair(SnowRules.RepairCandidates(session.Level,session.Board)[0],out error),"A valid tile consumes the stored Repair");
            check(store.Data.stock[1]==2&&store.Data.coins==800,"Placing Repair consumes one item without a second charge");
            check(store.Data.hearts==lives,"Purchase/cancel/repair do not charge an extra life");
            store.Commit(p=>p.coins=199,out error);int stock=store.Data.stock[1];
            check(!game.PurchaseRescue(out error)&&store.Data.coins==199&&store.Data.stock[1]==stock,"Insufficient balance is atomic");
            var models=JsonConvert.DeserializeObject<UiModel[]>(Resources.Load<TextAsset>("SnowTrails/ui-scenes").text);
            check(models.Length==45,"All45 runtime views included");
            check(models.Select(m=>m.key).Distinct().Count()==45,"No duplicate view keys");
            return new{passed=true,assertions=checks,isolatedSave=true,coverage="buy200/cancel-retain/reload/place/no-extra-life/insufficient-funds/all45views"};
        }finally{UnityEngine.Object.DestroyImmediate(root);foreach(var f in new[]{file,file+".bak",file+".tmp"})if(File.Exists(f))File.Delete(f);}
    }
}
