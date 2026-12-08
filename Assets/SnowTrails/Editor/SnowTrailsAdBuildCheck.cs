using System.IO;
using System.Text.RegularExpressions;
using SnowTrails;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public sealed class SnowTrailsAdBuildCheck:IPreprocessBuildWithReport
{
    public int callbackOrder=>-100;
    public void OnPreprocessBuild(BuildReport report)
    {if(report.summary.platform==BuildTarget.Android)ValidateAndroid();}
    public static void ValidateAndroid()
    {
        var config=SnowMonetizationConfig.Load();if(!config.liveAds)return;
        var settings=File.ReadAllText("Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset");
        var app=Regex.Match(settings,@"adMobAndroidAppId:\s*(ca-app-pub-[0-9]{16}~[0-9]{10})");
        if(!app.Success||app.Value.Contains("3940256099942544"))throw new BuildFailedException("Configure the publisher Android AdMob App ID before a live ads build.");
        string prefix=app.Groups[1].Value.Split('~')[0]+"/";
        foreach(string unit in new[]{config.androidRewardedUnit,config.androidWinRewardedUnit})
            if(!SnowMonetizationConfig.IsLiveRewardedUnit(unit)||!unit.StartsWith(prefix))throw new BuildFailedException("Both rewarded placements must match the Android AdMob publisher App ID.");
    }
}
