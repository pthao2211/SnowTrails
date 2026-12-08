using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using SnowTrails;
using UnityEngine;

public static class SnowTrailsDebugChecks
{
    public static object Run(SnowGame game)
    {
        int checks=0;Action<bool,string> check=(ok,message)=>{checks++;if(!ok)throw new Exception("Debug check: "+message);};
        string path=Path.Combine(Application.temporaryCachePath,"debug-pack-check-"+Guid.NewGuid().ToString("N")+".json");
        string player=JsonConvert.SerializeObject(game.Profile);LevelCatalog.CheckPackPath=path;LevelCatalog.ResetForChecks();
        try
        {
            check(LevelCatalog.All.Count>=15,"At least the 15 Japan levels are built in");game.ShowScreen("home");game.OpenDebugLevels();check(game.ModalKey=="debugLevels","Debug opens a native modal");
            check(UnityEngine.Object.FindObjectsOfType<TMPro.TMP_InputField>().Any(f=>f.contentType==TMPro.TMP_InputField.ContentType.IntegerNumber),"Numeric input");
            string error;
            foreach(string id in new[]{"","0","-1","abc","999999999","99999999999999999999"}){check(!game.OpenDebugLevel(id,out error),"Reject missing or invalid ID "+id);check(JsonConvert.SerializeObject(game.Profile)==player,"Rejected ID preserves player save");}
            for(int id=1;id<=15;id++){check(game.OpenDebugLevel(id.ToString(),out error),"Open Lv"+id);check(game.Session.Level.id==id&&game.Session.Level.name=="Lv"+id,"Exact ID/name");}
            game.EndPreview();check(JsonConvert.SerializeObject(game.Profile)==player,"Return restores player data");
            game.PreviewLevel(1);var original=game.Session.Level;
            var record=JsonConvert.DeserializeObject<LevelRecord[]>(Resources.Load<TextAsset>("SnowTrails/levels").text)[0];record.id=128;record.name="Lv128";
            string pack=JsonConvert.SerializeObject(new{schema=1,levels=new[]{record}});
            check(LevelCatalog.ImportPack(pack,out error),"Import named, nonsequential Lv128");check(LevelCatalog.Contains(128)&&File.Exists(path),"Pack persists");
            LevelCatalog.ResetForChecks();check(LevelCatalog.Contains(128),"Imported pack reloads after cache reset");check(ReferenceEquals(game.Session.Level,original),"Active run retains original definition");
            check(game.OpenDebugLevel("128",out error)&&game.Session.Level.id==128,"Open imported ID above 15");
            string before=File.ReadAllText(path);check(!LevelCatalog.ImportPack("{\"schema\":1,\"levels\":[{\"id\":129,\"name\":\"Lv129\",\"rows\":[\"S..\",\".H.\"]}]}",out error),"Reject map with no food");check(File.ReadAllText(path)==before,"Invalid import preserves pack");
            record.id=129;record.name="";check(!LevelCatalog.ImportPack(JsonConvert.SerializeObject(new[]{record}),out error),"Unnamed level cannot be imported");
            check(!game.OpenDebugLevel("129",out error)&&game.Session.Level.id==128,"Missing ID preserves active test level");
            game.EndPreview();check(JsonConvert.SerializeObject(game.Profile)==player,"Custom level does not alter player progress");
            return new{passed=true,checks=checks,covered="Lv1..Lv15; native numeric Debug input; invalid/missing IDs; imported Lv128 persisted/reloaded; unnamed/invalid map rejection; player save isolation"};
        }
        finally
        {
            game.EndPreview();LevelCatalog.CheckPackPath=null;LevelCatalog.ResetForChecks();
            foreach(var file in new[]{path,path+".bak",path+".tmp"})if(File.Exists(file))File.Delete(file);
        }
    }
}
