using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
#if SNOW_FIREBASE
using Firebase.Auth;
using Firebase.Extensions;
using Firebase.Firestore;
#endif

namespace SnowTrails
{
    // Merge rules for the local save and the cloud copy. The local file stays the source of truth:
    // progress is never lost (union / max), the wallet comes from whichever copy was saved last,
    // settings and the active level attempt always stay local.
    public static class SnowCloudMerge
    {
        public static SnowProfile ForUpload(SnowProfile local)
        {
            var copy=JsonConvert.DeserializeObject<SnowProfile>(JsonConvert.SerializeObject(local));
            copy.checkpoint=null;return copy;
        }
        // Returns true when anything in local changed.
        public static bool Merge(SnowProfile local,SnowProfile cloud)
        {
            if(cloud==null||cloud.schema!=local.schema)return false;
            string before=JsonConvert.SerializeObject(local);
            local.currentLevel=Math.Max(local.currentLevel,cloud.currentLevel);
            Union(local.completed,cloud.completed);Union(local.tutorials,cloud.tutorials);Union(local.receipts,cloud.receipts);
            for(int i=0;i<3;i++)
            {
                if(cloud.owned!=null&&i<cloud.owned.Length)local.owned[i]|=cloud.owned[i];
                if(cloud.unlocked!=null&&i<cloud.unlocked.Length)local.unlocked[i]|=cloud.unlocked[i];
            }
            local.tutorialSeen|=cloud.tutorialSeen;local.japanReward|=cloud.japanReward;
            if(cloud.savedTicks>local.savedTicks&&Valid(cloud))
            {
                local.coins=cloud.coins;local.stock=(int[])cloud.stock.Clone();
                local.hearts=cloud.hearts;local.nextHeartTicks=cloud.nextHeartTicks;
                local.lifeAdDay=cloud.lifeAdDay;local.lifeAdsUsed=cloud.lifeAdsUsed;
                if(cloud.selectedCharacter>=0&&cloud.selectedCharacter<3&&local.owned[cloud.selectedCharacter])local.selectedCharacter=cloud.selectedCharacter;
            }
            return JsonConvert.SerializeObject(local)!=before;
        }
        static bool Valid(SnowProfile p)=>p.coins>=0&&p.hearts>=0&&p.hearts<=5&&p.stock!=null&&p.stock.Length==3&&p.stock.All(n=>n>=0);
        static void Union<T>(List<T> into,List<T> from){if(from==null)return;foreach(var x in from)if(!into.Contains(x))into.Add(x);}
    }

    // Anonymous Firebase sign-in plus a Firestore copy of the profile at players/{uid}.
    // Does nothing without the SNOW_FIREBASE define, so the game always works offline.
    public sealed class SnowCloudSave:MonoBehaviour
    {
        public static string Status {get;private set;}="Offline";
        public static string UserId {get;private set;}
        const float UploadDelay=4f;
        ProfileStore store;Func<bool> canApply;Action applied;
        SnowProfile pendingCloud;bool dirty,downloaded;float uploadAt;

        public void Attach(ProfileStore target,Func<bool> canApplyNow,Action onApplied)
        {
            store=target;canApply=canApplyNow;applied=onApplied;store.Saved+=OnSaved;
#if SNOW_FIREBASE
            if(SnowAnalytics.Ready)SignIn();else SnowAnalytics.OnReady+=SignIn;
#endif
        }
        void OnDestroy(){if(store!=null)store.Saved-=OnSaved;
#if SNOW_FIREBASE
            SnowAnalytics.OnReady-=SignIn;
#endif
        }
        void OnSaved(){dirty=true;uploadAt=Time.unscaledTime+UploadDelay;}
        void Update()
        {
            if(pendingCloud!=null&&canApply())ApplyCloud();
            if(dirty&&downloaded&&Time.unscaledTime>=uploadAt)Upload();
        }
        void OnApplicationPause(bool pause){if(pause&&dirty&&downloaded)Upload();}

        void ApplyCloud()
        {
            var cloud=pendingCloud;pendingCloud=null;string error;
            if(!store.Commit(p=>SnowCloudMerge.Merge(p,cloud),out error)){Debug.LogWarning("Cloud save merge skipped: "+error);return;}
            dirty=true;uploadAt=Time.unscaledTime;applied?.Invoke();
        }

#if SNOW_FIREBASE
        void SignIn()
        {
            SnowAnalytics.OnReady-=SignIn;
            var auth=FirebaseAuth.DefaultInstance;
            if(auth.CurrentUser!=null){OnSignedIn(auth.CurrentUser.UserId);return;}
            Status="Signing in";
            auth.SignInAnonymouslyAsync().ContinueWithOnMainThread(t=>{
                if(t.IsFaulted||t.IsCanceled){Status="Sign-in failed";Debug.LogWarning("Anonymous sign-in failed: "+t.Exception?.GetBaseException().Message);return;}
                OnSignedIn(t.Result.User.UserId);
            });
        }
        DocumentReference Doc=>FirebaseFirestore.DefaultInstance.Collection("players").Document(UserId);
        void OnSignedIn(string uid)
        {
            if(this==null)return;
            UserId=uid;Status="Syncing";
            Doc.GetSnapshotAsync().ContinueWithOnMainThread(t=>{
                if(this==null)return;
                if(t.IsFaulted||t.IsCanceled){Status="Cloud unavailable";Debug.LogWarning("Cloud load failed: "+t.Exception?.GetBaseException().Message);return;}
                downloaded=true;
                var snap=t.Result;string json;
                if(snap.Exists&&snap.TryGetValue("profile",out json))
                {
                    try{pendingCloud=JsonConvert.DeserializeObject<SnowProfile>(json);}
                    catch(Exception e){Debug.LogWarning("Cloud save ignored: "+e.Message);}
                }
                dirty=true;uploadAt=Time.unscaledTime;Status="Synced";
            });
        }
        void Upload()
        {
            dirty=false;if(string.IsNullOrEmpty(UserId))return;
            var p=store.Data;
            var data=new Dictionary<string,object>{
                {"profile",JsonConvert.SerializeObject(SnowCloudMerge.ForUpload(p))},
                {"schema",p.schema},{"currentLevel",p.currentLevel},{"coins",p.coins},{"completedCount",p.completed.Count},
                {"savedTicks",p.savedTicks},{"appVersion",Application.version},{"updatedAt",FieldValue.ServerTimestamp}};
            Doc.SetAsync(data).ContinueWithOnMainThread(t=>{
                if(t.IsFaulted||t.IsCanceled){dirty=true;uploadAt=Time.unscaledTime+30;Status="Upload failed";Debug.LogWarning("Cloud upload failed: "+t.Exception?.GetBaseException().Message);}
                else Status="Synced";
            });
        }
#else
        void Upload(){dirty=false;}
#endif
    }
}
