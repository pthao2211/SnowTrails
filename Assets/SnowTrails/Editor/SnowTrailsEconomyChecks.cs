using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using SnowTrails;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class SnowTrailsEconomyChecks
{
    const string Folder="Captures/Economy-Lives-2026-12-08";
    static int checks;static SnowGame game;static string before;static bool running;
    static void Check(bool value,string why){checks++;if(!value)throw new Exception(why);}
    public static object Begin()
    {
        game=UnityEngine.Object.FindObjectOfType<SnowGame>();if(!game||!game.Ready||game.IsEditorPreview||running)throw new Exception("Need ready real Home");
        checks=0;before=JsonConvert.SerializeObject(game.Profile);running=true;Directory.CreateDirectory(Folder);game.StartCoroutine(Guard());return new{running=true};
    }
    static IEnumerator Guard()
    {
        var it=Run();Exception error=null;while(true){bool next=false;try{next=it.MoveNext();}catch(Exception e){error=e;}if(error!=null||!next)break;yield return it.Current;}
        if(game.IsEditorPreview)game.EndPreview();game.EditorRunningChecks=false;game.ShowScreen("home");running=false;bool kept=before==JsonConvert.SerializeObject(game.Profile);
        File.WriteAllText(Folder+"/checks.json",JsonConvert.SerializeObject(new{passed=error==null&&kept,checks,playerSavePreserved=kept,error=error?.ToString()},Formatting.Indented));if(error!=null)Debug.LogException(error);
    }
    static SnowUiView View()=>UnityEngine.Object.FindObjectsOfType<SnowUiView>().First(v=>v.key==game.ModalKey);
    static IEnumerator Shot(string name){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Folder+"/"+name+".png");yield return null;}
    static void Invoke(string name){typeof(SnowGame).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,null);}
    static IEnumerator Run()
    {
        var utc=new DateTime(2026,12,8,4,0,0,DateTimeKind.Utc);var local=new DateTime(2026,12,8,11,0,0);string error;
        string path=Folder+"/profile.json";File.WriteAllText(path,JsonConvert.SerializeObject(new SnowProfile()));var store=new ProfileStore(path);
        for(int h=1;h<=5;h++)
        {
            int hearts=h;store.Commit(p=>{p.hearts=hearts;p.coins=1000;p.nextHeartTicks=utc.AddMinutes(30).Ticks;},out error);
            Check(!SnowLifeEconomy.BuyFull(store,utc,out error)&&store.Data.coins==1000&&store.Data.hearts==h,"Refill must reject remaining lives: "+h);
            Check(!SnowLifeEconomy.CanWatch(store.Data,utc,local),"Life ad must reject remaining lives");
        }
        store.Commit(p=>{p.hearts=0;p.coins=299;p.nextHeartTicks=utc.AddMinutes(30).Ticks;},out error);
        Check(!SnowLifeEconomy.BuyFull(store,utc,out error)&&store.Data.coins==299&&store.Data.hearts==0,"Insufficient refill changed resources");
        store.Commit(p=>p.coins=300,out error);Check(SnowLifeEconomy.BuyFull(store,utc,out error)&&store.Data.coins==0&&store.Data.hearts==5&&store.Data.nextHeartTicks==0,"300 coins must buy exactly five lives");
        Check(!SnowLifeEconomy.BuyFull(store,utc,out error)&&store.Data.coins==0,"Double click charged twice");
        store.Commit(p=>{p.hearts=0;p.coins=1000;p.nextHeartTicks=utc.AddSeconds(-1).Ticks;},out error);
        Check(!SnowLifeEconomy.BuyFull(store,utc,out error)&&store.Data.hearts==1&&store.Data.coins==1000,"Timer race must prevent purchase without charge");
        store.Commit(p=>{p.lifeAdDay=0;p.lifeAdsUsed=0;},out error);
        for(int i=1;i<=3;i++)
        {
            store.Commit(p=>{p.hearts=0;p.nextHeartTicks=utc.AddMinutes(30).Ticks;},out error);
            Check(SnowLifeEconomy.CanWatch(store.Data,utc,local),"Allowed life ad denied");bool granted;
            Check(SnowLifeEconomy.GrantLifeAd(store,"life-ad:"+i,utc,local,out granted,out error)&&granted&&store.Data.hearts==1&&store.Data.lifeAdsUsed==i,"Life ad award/counter incorrect");
            Check(SnowLifeEconomy.GrantLifeAd(store,"life-ad:"+i,utc,local,out granted,out error)&&!granted&&store.Data.lifeAdsUsed==i&&store.Data.hearts==1,"Duplicate callback awarded twice");
            var reloaded=new ProfileStore(path);Check(reloaded.Data.LifeAdsRemaining(local)==3-i,"Daily limit did not survive reload");
        }
        store.Commit(p=>{p.hearts=0;p.nextHeartTicks=utc.AddMinutes(30).Ticks;},out error);
        Check(!SnowLifeEconomy.CanWatch(store.Data,utc,local),"Fourth life ad was allowed");bool award;
        Check(SnowLifeEconomy.GrantLifeAd(store,"fourth",utc,local,out award,out error)&&!award&&store.Data.hearts==0&&store.Data.lifeAdsUsed==3,"Fourth callback exceeded cap");
        int count=store.Data.lifeAdsUsed;store.Commit(p=>{p.coins+=30;p.receipts.Add("win-bonus:test");},out error);Check(store.Data.lifeAdsUsed==count,"Coin reward changed the life-only cap");
        Check(store.Data.LifeAdsRemaining(local.AddDays(1))==3,"Next calendar day did not reset allowance");
        store.Commit(p=>{p.hearts=0;p.nextHeartTicks=utc.AddMinutes(30).Ticks;},out error);
        Check(SnowLifeEconomy.GrantLifeAd(store,"next-day",utc,local.AddDays(1),out award,out error)&&award&&store.Data.lifeAdsUsed==1,"Next day could not grant a life");
        Check(store.Data.LifeAdsRemaining(local)==2,"Clock rollback reset the daily cap");
        store.Commit(p=>{p.lifeAdsUsed=0;p.hearts=0;p.nextHeartTicks=utc.AddSeconds(-1).Ticks;},out error);
        Check(SnowLifeEconomy.GrantLifeAd(store,"timer-during-ad",utc,local.AddDays(1),out award,out error)&&award&&store.Data.hearts==2,"Completed ad lost its reward when a life naturally regenerated");

        game.PreviewLevel(1);game.EditorRunningChecks=true;game.Profile.sound=false;game.ShowScreen("shop");yield return null;
        var shop=UnityEngine.Object.FindObjectsOfType<SnowUiView>().First(v=>v.key=="shop");
        foreach(string id in new[]{"295:136","295:137","295:138","295:295","295:296","295:297"})Check(!shop.Find(id).gameObject.activeInHierarchy,"Removed shop section visible: "+id);
        Check(!shop.Find("707:5585").gameObject.activeInHierarchy&&!shop.Find("707:5427").gameObject.activeInHierarchy,"No Ads offer still visible");
        Check(shop.Find("707:5604").gameObject.activeInHierarchy,"Coin packs removed");
        Check(((RectTransform)shop.Find("707:5266").transform).rect.height==652,"Shop still has removed-section empty space");yield return Shot("shop");
        game.ShowScreen("home");
        for(int h=1;h<=5;h++)
        {
            game.Profile.hearts=h;game.Profile.nextHeartTicks=DateTime.UtcNow.AddMinutes(30).Ticks;game.Open("livesEmpty",false);yield return null;
            Check(game.ModalKey=="livesInfo","Remaining lives must use info only");
            Check(View().Find("395:3006").GetComponentsInChildren<TMP_Text>().Any(t=>t.text=="Got It"),"Wait popup has no visible acknowledgement");
            foreach(string id in new[]{"582:47","582:62","724:6056","724:6062"})Check(!View().Find(id).gameObject.activeInHierarchy,"Partial-life purchase/ad visible");
            if(h==4)yield return Shot("four-lives-wait-only");
        }
        game.Profile.hearts=0;game.Profile.nextHeartTicks=DateTime.UtcNow.AddMinutes(30).Ticks;game.Profile.lifeAdDay=0;game.Profile.lifeAdsUsed=0;
        game.Open("livesInfo",false);yield return null;Check(game.ModalKey=="livesEmpty","Zero lives must show refill choices");
        Check(View().Find("395:2953").GetComponentsInChildren<TMP_Text>().Any(t=>t.text.Contains("300")),"Wrong refill price in UI");
        Check(View().Find("395:2954").GetComponent<Button>().interactable,"Life ad disabled before cap");yield return Shot("zero-lives");
        game.Profile.lifeAdsUsed=3;game.Refresh();Check(!View().Find("395:2954").GetComponent<Button>().interactable,"Ad button not disabled at daily cap");
        Invoke("WatchRewardedAd");Check(game.Profile.hearts==0&&game.Profile.lifeAdsUsed==3&&!game.GetComponent<SnowRewardedAds>().Showing,"Denied life ad reached the SDK or changed resources");yield return Shot("life-ad-limit");
        game.Profile.coins=600;Invoke("Refill");Check(game.Profile.hearts==5&&game.Profile.coins==300,"UI purchase did not charge 300 once");Invoke("Refill");Check(game.Profile.coins==300,"Repeated purchase bypassed zero-heart rule");
        game.Profile.hearts=0;game.Profile.nextHeartTicks=DateTime.UtcNow.AddMinutes(30).Ticks;game.Open("livesEmpty",false);game.Profile.nextHeartTicks=DateTime.UtcNow.AddSeconds(-1).Ticks;
        yield return new WaitForSecondsRealtime(1.3f);Check(game.Profile.hearts==1&&game.ModalKey=="livesInfo","Natural refill left purchase UI active");
    }
}
