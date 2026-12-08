using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using SnowTrails;

// Checks the cloud save merge rules without touching Firebase or the real save file.
public static class SnowTrailsCloudChecks
{
    [MenuItem("Snow Trails/Run cloud save checks")]
    static void Menu(){Debug.Log(Run());}
    public static string Run()
    {
        int passed=0;var fails=new List<string>();
        void Check(bool ok,string name){if(ok)passed++;else fails.Add(name);}
        SnowProfile Make(long ticks){return new SnowProfile{savedTicks=ticks};}

        var local=Make(100);local.coins=50;local.currentLevel=4;local.completed.AddRange(new[]{1,2,3});local.music=false;
        local.checkpoint=new RunSave{levelId=4};
        var cloud=Make(200);cloud.coins=900;cloud.currentLevel=7;cloud.completed.AddRange(new[]{1,2,3,4,5,6});cloud.owned[1]=true;cloud.stock=new[]{2,1,0};cloud.unlocked=new[]{true,true,false};cloud.music=true;
        Check(SnowCloudMerge.Merge(local,cloud),"Newer cloud changes local");
        Check(local.currentLevel==7&&local.completed.Count==6,"Progress takes the furthest copy");
        Check(local.coins==900&&local.stock[0]==2,"Wallet comes from the newer copy");
        Check(local.owned[1]&&local.unlocked[1],"Owned characters and unlocked boosters are kept");
        Check(!local.music,"Settings stay local");
        Check(local.checkpoint!=null&&local.checkpoint.levelId==4,"Active attempt stays local");

        var newer=Make(500);newer.coins=40;newer.currentLevel=9;newer.completed.AddRange(new[]{1,2,3,4,5,6,7,8});
        var older=Make(100);older.coins=999;older.currentLevel=3;
        SnowCloudMerge.Merge(newer,older);
        Check(newer.coins==40&&newer.currentLevel==9&&newer.completed.Count==8,"Older cloud copy never rolls back local");

        var a=Make(1);var b=Make(2);b.coins=-5;b.currentLevel=2;
        SnowCloudMerge.Merge(a,b);
        Check(a.coins==0&&a.currentLevel==2,"Invalid cloud wallet is ignored, progress still merges");

        var same=Make(10);same.coins=5;
        Check(!SnowCloudMerge.Merge(same,SnowCloudMerge.ForUpload(same)),"Merging an identical copy changes nothing");
        var withRun=Make(1);withRun.checkpoint=new RunSave();
        Check(SnowCloudMerge.ForUpload(withRun).checkpoint==null&&withRun.checkpoint!=null,"Upload copy strips the active attempt only");

        var wrongSchema=Make(99);wrongSchema.schema=2;wrongSchema.currentLevel=15;var c=Make(1);
        Check(!SnowCloudMerge.Merge(c,wrongSchema)&&c.currentLevel==1,"Unknown save schema is ignored");

        return "{\"passed\":"+(fails.Count==0?"true":"false")+",\"assertions\":"+(passed+fails.Count)+",\"failed\":["+string.Join(",",fails.ConvertAll(f=>"\""+f+"\""))+"]}";
    }
}
