using System;
using UnityEngine;

namespace SnowTrails
{
    public enum SnowAdPlacement { Life,WinCoins }
    [Serializable]
    public sealed class SnowMonetizationConfig
    {
        public bool liveAds,enableGooglePlayPurchases;
        public string androidRewardedUnit="",androidWinRewardedUnit="",iosRewardedUnit="",iosWinRewardedUnit="",googlePlayPublicKey="";
        public static SnowMonetizationConfig Load()
        {
            var asset=Resources.Load<TextAsset>("SnowTrails/monetization");
            if(!asset)return new SnowMonetizationConfig();
            try{return JsonUtility.FromJson<SnowMonetizationConfig>(asset.text)??new SnowMonetizationConfig();}
            catch(Exception){Debug.LogWarning("Snow Trails monetization configuration could not be read. Live services remain disabled.");return new SnowMonetizationConfig();}
        }
        public static bool IsLiveRewardedUnit(string unit)
        {return !string.IsNullOrWhiteSpace(unit)&&System.Text.RegularExpressions.Regex.IsMatch(unit,@"\Aca-app-pub-[0-9]{16}/[0-9]{10}\z")&&!unit.Contains("3940256099942544");}
        public string RewardedUnit(RuntimePlatform platform)
        {return ResolveRewardedUnit(platform,Application.isEditor);}
        public string ResolveRewardedUnit(RuntimePlatform platform,bool preview)
        {return ResolveRewardedUnit(platform,preview,SnowAdPlacement.Life);}
        public string ResolveRewardedUnit(RuntimePlatform platform,bool preview,SnowAdPlacement placement)
        {
            if(!liveAds||preview)return platform==RuntimePlatform.IPhonePlayer?"ca-app-pub-3940256099942544/1712485313":"ca-app-pub-3940256099942544/5224354917";
            if(platform!=RuntimePlatform.Android&&platform!=RuntimePlatform.IPhonePlayer)return null;
            string unit=platform==RuntimePlatform.IPhonePlayer?(placement==SnowAdPlacement.Life?iosRewardedUnit:iosWinRewardedUnit):(placement==SnowAdPlacement.Life?androidRewardedUnit:androidWinRewardedUnit);
            return IsLiveRewardedUnit(unit)?unit:null;
        }
    }
}
