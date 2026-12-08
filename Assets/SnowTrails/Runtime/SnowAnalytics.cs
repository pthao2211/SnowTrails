using System;
using System.Collections.Generic;
using UnityEngine;
#if SNOW_FIREBASE
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
#endif

namespace SnowTrails
{
    // Game events for Firebase Analytics. Without the SNOW_FIREBASE define (SDK not installed)
    // every call is a no-op, so gameplay never depends on Firebase being available.
    public static class SnowAnalytics
    {
        public static readonly string[] BoosterIds={"undo","repair_ice","hint"};
        const int MaxQueued=64;
        static readonly Queue<KeyValuePair<string,object[]>> pending=new Queue<KeyValuePair<string,object[]>>();
        static bool ready,failed,started;
        public static bool Ready=>ready;
        public static event Action OnReady;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
#if SNOW_FIREBASE
            if(started)return;started=true;
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(t=>{
                if(t.Exception!=null||t.Result!=DependencyStatus.Available)
                {failed=true;pending.Clear();Debug.LogWarning("Firebase unavailable: "+(t.Exception!=null?t.Exception.GetBaseException().Message:t.Result.ToString()));return;}
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                ready=true;
                while(pending.Count>0){var e=pending.Dequeue();Send(e.Key,e.Value);}
                OnReady?.Invoke();
            });
#endif
        }

        // args: name/value pairs, values are string, int, long, float or double.
        public static void Log(string name,params object[] args)
        {
#if SNOW_FIREBASE
            if(failed)return;
            if(!ready){if(pending.Count<MaxQueued)pending.Enqueue(new KeyValuePair<string,object[]>(name,args));return;}
            Send(name,args);
#endif
        }

#if SNOW_FIREBASE
        static void Send(string name,object[] args)
        {
            try
            {
                var list=new List<Parameter>();
                for(int i=0;i+1<args.Length;i+=2)
                {
                    string key=(string)args[i];object v=args[i+1];
                    if(v is string s)list.Add(new Parameter(key,s));
                    else if(v is int n)list.Add(new Parameter(key,(long)n));
                    else if(v is long l)list.Add(new Parameter(key,l));
                    else if(v is float f)list.Add(new Parameter(key,(double)f));
                    else if(v is double d)list.Add(new Parameter(key,d));
                    else if(v is bool b)list.Add(new Parameter(key,b?1L:0L));
                }
                FirebaseAnalytics.LogEvent(name,list.ToArray());
            }
            catch(Exception e){Debug.LogWarning("Analytics event "+name+" failed: "+e.Message);}
        }
#endif

        // GA4 recommended events where one exists, so the Firebase console reports them natively.
        public static void LevelStart(int level,int hearts)=>Log("level_start","level_name","level_"+level,"level",level,"hearts",hearts);
        public static void LevelWin(int level,int moves,bool firstClear)=>Log("level_end","level_name","level_"+level,"level",level,"success",1,"result","win","moves",moves,"first_clear",firstClear);
        public static void LevelLose(int level,int moves,string reason)=>Log("level_end","level_name","level_"+level,"level",level,"success",0,"result",reason,"moves",moves);
        public static void BoosterUse(int booster,int level)=>Log("booster_use","booster",BoosterIds[booster],"level",level);
        public static void Spend(string item,int coins)=>Log("spend_virtual_currency","item_name",item,"virtual_currency_name","coins","value",coins);
        public static void Earn(string source,int coins)=>Log("earn_virtual_currency","item_name",source,"virtual_currency_name","coins","value",coins);
        public static void ShopView()=>Log("shop_view");
        public static void AdReward(string placement)=>Log("ad_reward","placement",placement);
    }
}
