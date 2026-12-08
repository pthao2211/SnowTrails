using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// One-shot connection request for this user's already running local Unity MCP server.
[InitializeOnLoad]
public static class SnowTrailsUiUpgradeInstaller
{
    static SnowTrailsUiUpgradeInstaller(){EditorApplication.delayCall+=ConnectIfRequested;}
    static void ConnectIfRequested()
    {
        const string marker="Temp/SnowTrailsChecks/connect-ui-upgrade.request";
        if(!File.Exists(marker))return;File.Delete(marker);
        try{
            var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("MCPForUnity.Editor.Services.MCPServiceLocator")).FirstOrDefault(t=>t!=null);
            if(type==null)return;var bridge=type.GetProperty("Bridge").GetValue(null,null);
            bridge.GetType().GetMethod("StartAsync").Invoke(bridge,null);
            Debug.Log("Snow Trails UI upgrade: requested local MCP editor connection.");
        }catch(Exception e){Debug.LogWarning("MCP connection request: "+e.Message);}
    }
}
