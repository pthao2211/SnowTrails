using System;
using System.Collections.Generic;
using UnityEngine;
#if SNOW_FIREBASE
using Firebase.Extensions;
using Firebase.RemoteConfig;
#endif

namespace SnowTrails
{
    // Economy and difficulty values that can be tuned from Firebase Remote Config without a new build.
    // Defaults are the shipped values; remote values are clamped so a typo can never break the game.
    public static class SnowTuning
    {
        public const string KeyLevelClearCoins="level_clear_coins",KeyLifeRefillCost="life_refill_cost",KeyDailyLifeAds="daily_life_ads",KeyHeartRefillMinutes="heart_refill_minutes";
        public static int LevelClearCoins {get;private set;}=30;
        public static int LifeRefillCost {get;private set;}=300;
        public static int DailyLifeAds {get;private set;}=3;
        public static int HeartRefillMinutes {get;private set;}=30;
        public static Dictionary<string,object> Defaults=>new Dictionary<string,object>{
            {KeyLevelClearCoins,30L},{KeyLifeRefillCost,300L},{KeyDailyLifeAds,3L},{KeyHeartRefillMinutes,30L}};
        public static void Apply(Func<string,long> read)
        {
            LevelClearCoins=Clamp(read(KeyLevelClearCoins),0,500);
            LifeRefillCost=Clamp(read(KeyLifeRefillCost),0,5000);
            DailyLifeAds=Clamp(read(KeyDailyLifeAds),0,10);
            HeartRefillMinutes=Clamp(read(KeyHeartRefillMinutes),1,240);
        }
        public static void Reset()=>Apply(k=>(long)Defaults[k]);
        static int Clamp(long v,int min,int max)=>(int)Math.Max(min,Math.Min(max,v));
    }

    public static class SnowRemoteConfig
    {
        public static event Action Updated;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
#if SNOW_FIREBASE
            if(SnowAnalytics.Ready)Fetch();else SnowAnalytics.OnReady+=Fetch;
#endif
        }
#if SNOW_FIREBASE
        static void Fetch()
        {
            SnowAnalytics.OnReady-=Fetch;
            var rc=FirebaseRemoteConfig.DefaultInstance;
            rc.SetDefaultsAsync(SnowTuning.Defaults).ContinueWithOnMainThread(_=>{
                ApplyActive(rc); // cached values from the last session apply immediately
                rc.FetchAndActivateAsync().ContinueWithOnMainThread(t=>{
                    if(t.IsFaulted||t.IsCanceled){Debug.LogWarning("Remote Config fetch failed: "+t.Exception?.GetBaseException().Message);return;}
                    ApplyActive(rc);
                });
            });
        }
        static void ApplyActive(FirebaseRemoteConfig rc)
        {
            try{SnowTuning.Apply(k=>rc.GetValue(k).LongValue);Updated?.Invoke();}
            catch(Exception e){Debug.LogWarning("Remote Config ignored: "+e.Message);SnowTuning.Reset();}
        }
#endif
    }
}
