using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace SnowTrails
{
    // Publisher units are separate from the sample units used by isolated Debug runs.
    public sealed class SnowRewardedAds:MonoBehaviour
    {
        sealed class Slot
        {
            public RewardedAd ad;
            public bool loading,requested,test;
            public float retryAt,started,loadedAt;
            public int request;
            public string status="Loading ad...";
            public SnowAdPlacement placement;
        }
        readonly Queue<Action> callbacks=new Queue<Action>();
        readonly Dictionary<int,Slot> slots=new Dictionary<int,Slot>();
        SnowMonetizationConfig config;
        bool initialized,initializing,consentChecked,privacyShowing,showing,earned,destroyed;
        Slot active;
        Action<string> reward;Action closed;string impression;
        public bool Showing=>showing||privacyShowing;
        public bool Ready=>IsReady(GetSlot(SnowAdPlacement.Life,false));
        public string Status {get;private set;}="Loading ad...";
        public bool PrivacyOptionsRequired=>config!=null&&config.liveAds&&!Application.isEditor&&ConsentInformation.PrivacyOptionsRequirementStatus==PrivacyOptionsRequirementStatus.Required;
        bool CanRequest=>config!=null&&(!config.liveAds||Application.isEditor||(consentChecked&&ConsentInformation.CanRequestAds()));
        Slot GetSlot(SnowAdPlacement placement,bool test)
        {
            int key=(int)placement+(test?2:0);Slot slot;
            if(!slots.TryGetValue(key,out slot)){slot=new Slot{placement=placement,test=test};slots.Add(key,slot);}
            return slot;
        }
        void Awake()
        {
            config=SnowMonetizationConfig.Load();
            MobileAds.SetRequestConfiguration(new RequestConfiguration{MaxAdContentRating=MaxAdContentRating.G,TagForChildDirectedTreatment=TagForChildDirectedTreatment.True,TagForUnderAgeOfConsent=TagForUnderAgeOfConsent.True});
            GetSlot(SnowAdPlacement.Life,false).requested=true;GetSlot(SnowAdPlacement.WinCoins,false).requested=true;
            if(!config.liveAds||Application.isEditor){InitializeAds();return;}
            Status="Checking ad privacy options...";
            ConsentInformation.Update(new ConsentRequestParameters{TagForUnderAgeOfConsent=true},error=>Post(()=>{
                consentChecked=true;
                if(error!=null){Status="Ad privacy check unavailable. Please try again later.";if(ConsentInformation.CanRequestAds())InitializeAds();return;}
                ConsentForm.LoadAndShowConsentFormIfRequired(formError=>Post(()=>{
                    if(ConsentInformation.CanRequestAds())InitializeAds();else Status="Ads are unavailable with the current privacy settings.";
                }));
            }));
        }
        void InitializeAds()
        {if(initialized||initializing)return;initializing=true;MobileAds.Initialize(status=>Post(()=>{initializing=false;initialized=true;foreach(var slot in slots.Values)if(slot.requested)Load(slot);}));}
        void Post(Action action){lock(callbacks){if(!destroyed)callbacks.Enqueue(action);}}
        void Update()
        {
            for(int i=0;i<32;i++){Action action;lock(callbacks){if(callbacks.Count==0)break;action=callbacks.Dequeue();}try{action();}catch(Exception e){Debug.LogException(e);}}
            foreach(var slot in slots.Values)
            {
                if(slot.loading&&Time.realtimeSinceStartup-slot.started>45){slot.loading=false;slot.request++;slot.status="Ad loading timed out. Please try again.";slot.retryAt=Time.unscaledTime+10;}
                if(slot.ad!=null&&!showing&&Time.realtimeSinceStartup-slot.loadedAt>3300){slot.ad.Destroy();slot.ad=null;}
                if(initialized&&slot.requested&&!slot.loading&&!Showing&&slot.ad==null&&Time.unscaledTime>=slot.retryAt)Load(slot);
            }
        }
        bool IsReady(Slot slot)=>CanRequest&&!Showing&&slot.ad!=null&&slot.ad.CanShowAd();
        void Load(Slot slot)
        {
            if(!initialized||!CanRequest||Showing||slot.loading)return;
            string unit=config.ResolveRewardedUnit(Application.platform,Application.isEditor||slot.test,slot.placement);
            if(string.IsNullOrEmpty(unit)){slot.status="Ads have not been configured for this platform.";slot.retryAt=Time.unscaledTime+60;return;}
            slot.loading=true;slot.started=Time.realtimeSinceStartup;int request=++slot.request;slot.status="Loading ad...";
            Debug.Log("Snow Ads · "+slot.placement+(Application.isEditor||slot.test?" · sample":" · publisher")+" · loading");
            RewardedAd.Load(unit,new AdRequest(),(loaded,error)=>{
                if(destroyed){loaded?.Destroy();return;}
                Post(()=>{
                    if(request!=slot.request){loaded?.Destroy();return;}slot.loading=false;
                    if(error!=null||loaded==null){slot.status="Ad unavailable. Check your connection and try again.";slot.retryAt=Time.unscaledTime+20;Debug.Log("Snow Ads · "+slot.placement+" · unavailable · "+(error==null?"empty response":error.GetCode().ToString()));return;}
                    slot.ad?.Destroy();slot.ad=loaded;slot.loadedAt=Time.realtimeSinceStartup;slot.status="Ready";
                    Debug.Log("Snow Ads · "+slot.placement+(Application.isEditor||slot.test?" · sample":" · publisher")+" · ready");
                    loaded.OnAdFullScreenContentClosed+=()=>Post(()=>Finish(slot));
                    loaded.OnAdFullScreenContentFailed+=failure=>Post(()=>{slot.status="The ad could not open. No reward was used.";Finish(slot);});
                });
            });
        }
        public void PrepareTestAds()
        {GetSlot(SnowAdPlacement.Life,true).requested=true;GetSlot(SnowAdPlacement.WinCoins,true).requested=true;}
        public bool Show(Action<string> onReward,Action onClosed,SnowAdPlacement placement=SnowAdPlacement.Life,bool test=false)
        {
            var slot=GetSlot(placement,test);slot.requested=true;
            if(!IsReady(slot)){if(!slot.loading&&Time.unscaledTime>=slot.retryAt)Load(slot);Status=CanRequest?slot.status:Status;return false;}
            active=slot;showing=true;earned=false;reward=onReward;closed=onClosed;
            impression=(config.liveAds&&!Application.isEditor&&!test?"admob:":"admob-test:")+placement+":"+Guid.NewGuid().ToString("N");
            try{slot.ad.Show(value=>Post(()=>{if(!showing||active!=slot||earned)return;earned=true;reward?.Invoke(impression);}));return true;}
            catch(Exception e){Debug.LogWarning("Rewarded ad could not open: "+e.Message);slot.status="The ad could not open. Please try again.";Finish(slot);return false;}
        }
        void Finish(Slot slot)
        {
            if(!showing||active!=slot)return;showing=false;active=null;var callback=closed;reward=null;closed=null;
            slot.ad?.Destroy();slot.ad=null;slot.retryAt=Time.unscaledTime+1;Status=slot.status;callback?.Invoke();
        }
        public void OpenPrivacyOptions()
        {
            if(!PrivacyOptionsRequired||Showing)return;privacyShowing=true;
            foreach(var slot in slots.Values){slot.request++;slot.loading=false;slot.ad?.Destroy();slot.ad=null;}
            ConsentForm.ShowPrivacyOptionsForm(error=>Post(()=>{privacyShowing=false;if(CanRequest){InitializeAds();foreach(var slot in slots.Values)slot.retryAt=Time.unscaledTime;}else Status="Ads are unavailable with the current privacy settings.";}));
        }
        void OnDestroy(){destroyed=true;foreach(var slot in slots.Values)slot.ad?.Destroy();lock(callbacks)callbacks.Clear();}
    }
}
