using System;
using SnowTrails;
using UnityEngine;

public static class SnowTrailsMonetizationChecks
{
    public static object Run()
    {
        int count=0;Action<bool,string> check=(ok,why)=>{count++;if(!ok)throw new Exception("Monetization: "+why);};
        var config=new SnowMonetizationConfig();
        check(config.ResolveRewardedUnit(RuntimePlatform.Android,false)=="ca-app-pub-3940256099942544/5224354917","Android defaults to official sample");
        check(config.ResolveRewardedUnit(RuntimePlatform.IPhonePlayer,false)=="ca-app-pub-3940256099942544/1712485313","iOS defaults to official sample");
        config.liveAds=true;
        check(config.ResolveRewardedUnit(RuntimePlatform.Android,false)==null,"Missing live Android unit must fail closed");
        check(config.ResolveRewardedUnit(RuntimePlatform.IPhonePlayer,false)==null,"Missing live iOS unit must fail closed");
        config.androidRewardedUnit="ca-app-pub-3940256099942544/5224354917";
        check(config.ResolveRewardedUnit(RuntimePlatform.Android,false)==null,"Sample publisher cannot pass as production");
        config.androidRewardedUnit="ca-app-pub-0000000000000000/0000000000";
        check(config.ResolveRewardedUnit(RuntimePlatform.Android,false)==config.androidRewardedUnit,"Configured unit is selected without making ad requests");
        check(config.ResolveRewardedUnit(RuntimePlatform.Android,true)=="ca-app-pub-3940256099942544/5224354917","Editor always uses sample ads");
        check(config.ResolveRewardedUnit(RuntimePlatform.WindowsPlayer,false)==null,"Unsupported live platform stays disabled");
        foreach(var bad in new[]{"","ca-app-pub-a/b"," ca-app-pub-0000000000000000/0000000000","https://example.com/","ca-app-pub-0000000000000000/0000000000\n"})check(!SnowMonetizationConfig.IsLiveRewardedUnit(bad),"Reject malformed ID");
        config.androidWinRewardedUnit="ca-app-pub-0000000000000000/0000000001";
        check(config.ResolveRewardedUnit(RuntimePlatform.Android,false,SnowAdPlacement.WinCoins)==config.androidWinRewardedUnit,"Win reward must use its own placement");
        check(config.ResolveRewardedUnit(RuntimePlatform.Android,true,SnowAdPlacement.WinCoins).Contains("3940256099942544"),"Debug win uses official sample");
        var actual=SnowMonetizationConfig.Load();
        check(actual.liveAds&&!actual.enableGooglePlayPurchases,"Publisher ads configured; payments remain disabled");
        check(actual.androidRewardedUnit=="ca-app-pub-5013657897018176/7870121155","Life unit matches created AdMob unit");
        check(actual.androidWinRewardedUnit=="ca-app-pub-5013657897018176/8401759148","Win unit matches created AdMob unit");
        check(actual.ResolveRewardedUnit(RuntimePlatform.IPhonePlayer,false)==null,"Unconfigured iOS never requests Android publisher unit");
        SnowTrailsAdBuildCheck.ValidateAndroid();count++;
        return new{passed=true,checks=count,liveAdsRequested=false,realPaymentsEnabled=false,androidPublisherConfigured=true};
    }
}
