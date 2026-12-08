using System;
using UnityEngine;

namespace SnowTrails
{
    public sealed partial class SnowGame
    {
        bool UseSampleAds {
            get {
                #if UNITY_EDITOR || DEVELOPMENT_BUILD || SNOWTRAILS_TEST_BUILD
                return IsEditorPreview;
                #else
                return false;
                #endif
            }
        }
        void WatchRewardedAd()
        {
            if(!SnowLifeEconomy.CanWatch(Profile,DateTime.UtcNow,DateTime.Now))
            {if(Profile.hearts>0)Open("livesInfo",false);else Refresh();Message(Profile.hearts>0?"Wait for lives to refill. Life ads are available at 0 lives only.":"Daily life ad limit reached. Come back tomorrow.");return;}
            if(!rewardedAds){Message("Ads are not available yet.");return;}
            bool granted=false;var requestedStore=store;
            bool opened=rewardedAds.Show(receipt=>{
                // Bind the reward to the save that requested it, even if a debug view changes.
                string error;
                bool awarded;
                if(!SnowLifeEconomy.GrantLifeAd(requestedStore,receipt,DateTime.UtcNow,DateTime.Now,out awarded,out error)){Message("Could not save the ad reward. "+error);return;}
                granted|=awarded;
            },()=>{
                if(store!=requestedStore)return;back.Clear();
                if(granted){SnowAnalytics.AdReward("life");Open("adReward",false);}else{Refresh();Message(rewardedAds.Status=="Ready"?"Watch the complete ad to receive 1 life.":rewardedAds.Status);}
            },SnowAdPlacement.Life,UseSampleAds);
            if(!opened)Message(rewardedAds.Status);
        }
        void ResumeAfterLifeRefill()
        {
            if(ScreenKey!="game"||Session.Run==null)return;
            if(Session.Stuck)Open("stuck",false);else if(Session.Won)AfterLevelWon();
        }
    }
}
