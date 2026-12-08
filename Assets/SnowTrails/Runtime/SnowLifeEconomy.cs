using System;

namespace SnowTrails
{
    public static class SnowLifeEconomy
    {
        public static int FullRefillCost=>SnowTuning.LifeRefillCost;
        public static int DailyLifeAdLimit=>SnowTuning.DailyLifeAds;
        public static bool BuyFull(ProfileStore store,DateTime utc,out string error)
        {
            store.Data.SyncHearts(utc);
            if(store.Data.hearts!=0){error="Wait for lives to refill. Purchases are available at 0 lives only.";return false;}
            if(store.Data.coins<FullRefillCost){error="Not enough coins.";return false;}
            return store.Commit(p=>{if(p.hearts!=0||p.coins<FullRefillCost)throw new InvalidOperationException("The refill is no longer available.");p.coins-=FullRefillCost;p.hearts=5;p.nextHeartTicks=0;},out error);
        }
        public static bool CanWatch(SnowProfile p,DateTime utc,DateTime local)
        {p.SyncHearts(utc);return p.hearts==0&&p.LifeAdsRemaining(local)>0;}
        public static bool GrantLifeAd(ProfileStore store,string receipt,DateTime utc,DateTime local,out bool granted,out string error)
        {
            granted=false;error=null;
            if(string.IsNullOrEmpty(receipt)){error="Missing ad receipt.";return false;}
            if(store.Data.receipts.Contains(receipt))return true;
            bool awarded=false;
            bool saved=store.Commit(p=>{
                p.SyncLifeAdDay(local);p.SyncHearts(utc);
                if(p.receipts.Contains(receipt)||p.lifeAdsUsed>=DailyLifeAdLimit)return;
                p.receipts.Add(receipt);p.lifeAdsUsed++;p.hearts=Math.Min(5,p.hearts+1);
                if(p.hearts==5)p.nextHeartTicks=0;else if(p.nextHeartTicks==0)p.nextHeartTicks=utc.AddMinutes(SnowTuning.HeartRefillMinutes).Ticks;
                awarded=true;
            },out error);
            granted=saved&&awarded;return saved;
        }
    }
}
