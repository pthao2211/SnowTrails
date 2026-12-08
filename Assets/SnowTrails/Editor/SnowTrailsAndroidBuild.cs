using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class SnowTrailsAndroidBuild
{
    public const string Version="0.4.0";
    public const int VersionCode=20;
    // Play builds have no Debug button or level picker; test builds keep both.
    static bool PlayBuild=>SessionState.GetBool("SnowTrails.BuildPlay",false);
    public static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"../Builds/Android/"+(PlayBuild?"SnowTrails-":"SnowTrails-Test-")+Version+".apk"));
    [MenuItem("Snow Trails/Build Android Play APK")]
    public static void QueuePlay(){SessionState.SetBool("SnowTrails.BuildPlay",true);Queue(false);}
    [MenuItem("Snow Trails/Build Android Test APK")]
    public static void Queue(){Queue(true);}
    static void Queue(bool test)
    {
        if(test)SessionState.SetBool("SnowTrails.BuildPlay",false);
        if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>Queue(!PlayBuild);return;}
        SessionState.SetBool("SnowTrails.BuildAndroidPending",true);
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
        {
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android)){SessionState.SetBool("SnowTrails.BuildAndroidPending",false);throw new Exception("Install Android Build Support for Unity 2022.3.62f3 first.");}
        }
        EditorApplication.delayCall+=BuildPending;
    }
    [InitializeOnLoadMethod] static void Resume(){if(SessionState.GetBool("SnowTrails.BuildAndroidPending",false))EditorApplication.delayCall+=BuildPending;EditorApplication.update-=RestorePendingIdentity;EditorApplication.update+=RestorePendingIdentity;EditorApplication.update-=PollPending;EditorApplication.update+=PollPending;}
    static double nextBuildCheck;
    static void PollPending()
    {
        if(!SessionState.GetBool("SnowTrails.BuildAndroidPending",false)||EditorApplication.timeSinceStartup<nextBuildCheck)return;
        nextBuildCheck=EditorApplication.timeSinceStartup+.5;
        BuildPending();
    }
    static double nextRestoreCheck;
    static void RestorePendingIdentity()
    {
        if(EditorApplication.timeSinceStartup<nextRestoreCheck)return;nextRestoreCheck=EditorApplication.timeSinceStartup+1;
        string marker=Path.Combine(Path.GetDirectoryName(Output),"editor-identity-restore.json"),receipt=Path.Combine(Path.GetDirectoryName(Output),"build-report.json");
        if(!File.Exists(marker)){EditorApplication.update-=RestorePendingIdentity;return;}
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||BuildPipeline.isBuildingPlayer||!File.Exists(receipt)||File.GetLastWriteTimeUtc(receipt)<File.GetLastWriteTimeUtc(marker))return;
        var identity=JsonUtility.FromJson<EditorIdentity>(File.ReadAllText(marker));
        if(identity==null||string.IsNullOrEmpty(identity.company)||string.IsNullOrEmpty(identity.product))return;
        PlayerSettings.companyName=identity.company;PlayerSettings.productName=identity.product;AssetDatabase.SaveAssets();
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(Output),"editor-identity-restored.json"),JsonUtility.ToJson(identity,true));File.Delete(marker);EditorApplication.update-=RestorePendingIdentity;
    }
    static void BuildPending()
    {
        if(!SessionState.GetBool("SnowTrails.BuildAndroidPending",false))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=BuildPending;return;}
        SessionState.SetBool("SnowTrails.BuildAndroidPending",false);
        Build();
    }
    public static void Build()
    {
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))throw new Exception("Android Build Support is not available.");
        string editorCompany=PlayerSettings.companyName,editorProduct=PlayerSettings.productName;
        try {
        bool play=PlayBuild;
        PlayerSettings.companyName="SnowTrails";PlayerSettings.productName=play?"Snow Trails":"Snow Trails Test";
        // Same package as the installed test build, so installing over it keeps the player's save.
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.snowtrails.game.playtest");PlayerSettings.bundleVersion=Version;PlayerSettings.Android.bundleVersionCode=VersionCode;
        SnowTrailsAppIcon.Configure();
        // Vulkan crashed in UnityGfxDeviceW before the first scene on BlueStacks Pie64.
        // This UI-based 2D game does not need parallel graphics jobs or Vulkan.
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3});
        PlayerSettings.graphicsJobs=false;PlayerSettings.MTRendering=false;
        PlayerSettings.SetMobileMTRendering(BuildTargetGroup.Android,false);
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;PlayerSettings.allowedAutorotateToLandscapeLeft=false;PlayerSettings.allowedAutorotateToLandscapeRight=false;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64|AndroidArchitecture.ARMv7;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel24;PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)35;
        PlayerSettings.Android.useCustomKeystore=false;PlayerSettings.Android.buildApkPerCpuArchitecture=false;PlayerSettings.Android.useAPKExpansionFiles=false;
        EditorUserBuildSettings.buildAppBundle=false;EditorUserBuildSettings.exportAsGoogleAndroidProject=false;EditorUserBuildSettings.development=false;EditorUserBuildSettings.connectProfiler=false;EditorUserBuildSettings.allowDebugging=false;
        Directory.CreateDirectory(Path.GetDirectoryName(Output));
        // Keep incomplete builds separate from the APK offered for installation.
        string staging=Path.ChangeExtension(Output,"pending.apk");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/SnowTrails/Scenes/SnowTrails.unity"},locationPathName=staging,target=BuildTarget.Android,options=BuildOptions.CompressWithLz4,extraScriptingDefines=play?new string[0]:new[]{"SNOWTRAILS_TEST_BUILD"}});
        bool succeeded=report.summary.result==BuildResult.Succeeded&&report.summary.totalErrors==0&&File.Exists(staging);
        if(succeeded){if(File.Exists(Output))File.Replace(staging,Output,Output+".previous");else File.Move(staging,Output);}
        string summary=JsonUtility.ToJson(new BuildReceipt{result=report.summary.result.ToString(),path=Output,bytes=succeeded?new FileInfo(Output).Length:0,payloadBytes=(long)report.summary.totalSize,errors=(int)report.summary.totalErrors,version=Version,levels=15,debug=!play},true);
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(Output),"build-report.json"),summary);
        if(!succeeded)throw new Exception("APK build failed: "+summary);Debug.Log("Snow Trails APK ready: "+summary);
        } finally {PlayerSettings.companyName=editorCompany;PlayerSettings.productName=editorProduct;AssetDatabase.SaveAssets();}
    }
    [Serializable] class EditorIdentity{public string company,product;}
    [Serializable] class BuildReceipt{public string result,path,version;public long bytes,payloadBytes;public int errors,levels;public bool debug;}
}
