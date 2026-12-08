using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SnowTrails;
using UnityEditor;
using UnityEngine;

public static class SnowTrailsCatalogChecks
{
    static int assertions;
    static void Check(bool yes,string message){assertions++;if(!yes)throw new Exception("15-level check: "+message);}
    public static object Run()
    {
        assertions=0;Check(LevelCatalog.All.Count>=15,"Catalog must contain at least the 15 Japan levels");var results=new List<object>();
        foreach(var l in LevelCatalog.All)
        {
            l.Validate();Check(l.width<=6&&l.height<=6,"6x6 cap");var board=l.Initial();var solver=new HintSolver(l,board);while(solver.Status==SolveStatus.Searching)solver.Step(1000);
            Check(solver.Status==SolveStatus.Solved,"Level "+l.id+" must solve without boosters");int pushes=0,fills=0;
            foreach(var d in solver.Path){var m=SnowRules.TryMove(l,board,d);Check(m.valid,"Solver replay "+l.id);if(m.pushed)pushes++;if(m.filled)fills++;board=m.next;}
            Check(board.food==0&&board.player==l.goal,"Win must collect all food");
            if(new[]{9,10,12,13,14,15}.Contains(l.id))Check(fills>=1,"Snowball lesson needs a real fill in "+l.id);
            if(l.id==13)Check(pushes>=2,"Positioning lesson needs multiple pushes");
            var authored=l.Initial();foreach(char c in l.solution){var m=SnowRules.TryMove(l,authored,(Direction)"UDLR".IndexOf(c));Check(m.valid,"Authored route "+l.id);authored=m.next;}Check(authored.food==0&&authored.player==l.goal,"Authored route wins");
            results.Add(new {level=l.id,grid=l.width+"x"+l.height,food=l.TotalFood,steps=solver.Path.Count,pushes=pushes,fills=fills,states=solver.Explored});
        }
        var hard=LevelCatalog.Get(8);var failed=hard.Initial();foreach(char c in "DDDRUU"){var m=SnowRules.TryMove(hard,failed,(Direction)"UDLR".IndexOf(c));Check(m.valid,"LV8 intentional wrong route");failed=m.next;}
        Check(failed.player==6&&!SnowRules.CanMove(hard,failed)&&Bits.Count(failed.food)==1,"LV8 has the specified real dead end at B2");
        string file=Path.Combine(Application.temporaryCachePath,"snow15-check-"+Guid.NewGuid().ToString("N")+".json");
        try
        {
            var store=new ProfileStore(file);var session=new SnowSession(store);string error;
            for(int id=1;id<=15;id++)
            {
                Check(session.Start(id,out error),"Sequential start "+id);if(id==1)Check(store.Data.unlocked.All(x=>!x),"Level1 booster locks");if(id==2)Check(store.Data.stock[0]==3,"Undo grant once");if(id==4)Check(store.Data.stock[1]==2,"Repair grant once");if(id==6)Check(store.Data.stock[2]==1,"Hint grant once");
                foreach(char c in session.Level.solution){MoveResult m;Check(session.Move((Direction)"UDLR".IndexOf(c),out m,out error),"Progression replay");}
                Check(session.Won&&store.Data.hearts==5,"Winning costs no life");
            }
            Check(store.Data.currentLevel==16&&store.Data.completed.Count==15&&store.Data.coins==450,"15 wins persist progress and rewards");
            var stock=(int[])store.Data.stock.Clone();session.Start(2,out error);Check(store.Data.stock.SequenceEqual(stock),"Replay cannot regrant booster gifts");
            MoveResult move;session.Move(Direction.Right,out move,out error);Check(session.Undo(out error),"Unlocked Undo works");Check(session.Board.player==session.Level.start&&store.Data.stock[0]==stock[0]-1,"Undo restores board and spends once");
            session.Start(4,out error);session.Move(Direction.Right,out move,out error);int start=session.Level.start;Check(session.Repair(start,out error),"Adjacent repair works");Check(session.Undo(out error),"Undo after repair");Check(session.Board.melted==0&&store.Data.stock[1]==stock[1]-1,"Undo removes later repair and does not refund it");
            session.Start(6,out error);var requested=session.Board;var hint=HintSolver.Solve(session.Level,requested);Check(session.ApplyHint(hint,requested,out error),"Hint stores a verified route");Check(store.Data.stock[2]==stock[2]-1,"Hint spends once");
        }
        finally{foreach(var p in new[]{file,file+".bak",file+".tmp"})if(File.Exists(p))File.Delete(p);}
        return new {passed=true,assertions=assertions,levels=results.ToArray(),isolatedSave=true};
    }
    [MenuItem("Snow Trails/Validate 15 Level Playtest")]
    public static void Validate(){Debug.Log(Newtonsoft.Json.JsonConvert.SerializeObject(Run()));}
}
