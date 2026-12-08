using System;
using System.IO;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

// Local development mailbox. Only fixed Snow Trails checks/build actions are accepted.
[InitializeOnLoad]
public static class SnowTrailsLocalChecks
{
    const string Folder="Temp/SnowTrailsChecks";
    static double next;
    static SnowTrailsLocalChecks(){EditorApplication.update+=Poll;Directory.CreateDirectory(Folder);}
    static void Poll()
    {
        if(EditorApplication.timeSinceStartup<next||EditorApplication.isCompiling||EditorApplication.isUpdating||BuildPipeline.isBuildingPlayer)return;
        next=EditorApplication.timeSinceStartup+.4;
        string path=Folder+"/request.json";if(!File.Exists(path))return;
        var request=JsonConvert.DeserializeObject<Request>(File.ReadAllText(path));File.Delete(path);
        try
        {
            object result=null;
            switch(request.action)
            {
                case "regression":result=new{rules=SnowTrailsChecks.Run(),leave=SnowTrailsLeaveChecks.Run(),catalog=SnowTrailsCatalogChecks.Run(),ui=SnowTrailsUiChecks.Run(),flow=SnowTrailsFlowChecks.Run()};break;
                case "state":result=SnowTrailsStateChecks.Begin();break;
                case "audit":result=SnowTrailsAuditChecks.Begin();break;
                case "economy":result=SnowTrailsEconomyChecks.Begin();break;
                case "monetization":result=SnowTrailsMonetizationChecks.Run();break;
                case "volume":result=SnowTrailsVolumeChecks.Begin();break;
                case "sfx":result=SnowTrailsSfxChecks.Begin();break;
                case "music":result=SnowTrailsMusicChecks.Begin();break;
                case "debug":result=SnowTrailsDebugChecks.Run(UnityEngine.Object.FindObjectOfType<SnowTrails.SnowGame>());break;
                case "december":result=SnowTrailsDecemberChecks.Run();break;
                case "upgrade":result=SnowTrailsUpgradeChecks.Begin();break;
                case "layout":SnowTrailsLayoutChecks.Run();result=new{passed=true};break;
                case "play":EditorApplication.isPlaying=true;result=new{playing=true};break;
                case "stop":EditorApplication.isPlaying=false;result=new{playing=false};break;
                case "motion":result=SnowTrailsMotionChecks.Begin();break;
                case "liveLayout":result=SnowTrailsLayoutChecks.Live();break;
                case "build":SnowTrailsAndroidBuild.Queue();result=new{queued=true};break;
                default:throw new InvalidOperationException("Unknown check action.");
            }
            File.WriteAllText(Folder+"/"+request.id+".json",JsonConvert.SerializeObject(new{success=true,result},Formatting.Indented));
        }catch(Exception error){File.WriteAllText(Folder+"/"+request.id+".json",JsonConvert.SerializeObject(new{success=false,error=error.ToString()},Formatting.Indented));Debug.LogException(error);}
    }
    sealed class Request{public string action,id;}
}
