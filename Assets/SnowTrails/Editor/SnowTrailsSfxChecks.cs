using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using SnowTrails;
using UnityEngine;

public static class SnowTrailsSfxChecks
{
    const string Folder="Captures/Audio-Tuning-2026-12-01";
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static SnowGame game;static SnowAudio audio;static SnowRewardedAds ads;
    static AudioSource effects,wallet,music,result;static string before;static int checks;static float outputPeak;
    public static bool Running;
    static readonly List<object> clips=new List<object>();
    static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
    public static object Begin()
    {
        if(Running)return new{running=true};
        game=UnityEngine.Object.FindObjectOfType<SnowGame>();
        if(!game||!game.Ready||game.IsEditorPreview||game.Session.Run!=null)throw new Exception("Start on the real Home with no active attempt.");
        audio=game.GetComponent<SnowAudio>();ads=game.GetComponent<SnowRewardedAds>();
        if(ads.Showing)throw new Exception("Do not interrupt a real ad.");
        effects=(AudioSource)typeof(SnowAudio).GetField("effects",Private).GetValue(audio);
        wallet=(AudioSource)typeof(SnowAudio).GetField("wallet",Private).GetValue(audio);
        music=(AudioSource)typeof(SnowAudio).GetField("music",Private).GetValue(audio);
        result=(AudioSource)typeof(SnowAudio).GetField("result",Private).GetValue(audio);
        before=JsonConvert.SerializeObject(game.Profile);checks=0;outputPeak=0;clips.Clear();
        Directory.CreateDirectory(Folder);Running=true;game.StartCoroutine(Guard());return new{running=true,folder=Folder};
    }
    static IEnumerator Guard()
    {
        var run=Run();Exception error=null;
        while(true){bool next=false;try{next=run.MoveNext();}catch(Exception e){error=e;}if(error!=null||!next)break;yield return run.Current;}
        audio.StopWallet();effects.Stop();result.Stop();
        typeof(SnowRewardedAds).GetField("showing",Private).SetValue(ads,false);
        typeof(SnowAudio).GetMethod("OnApplicationPause",Private).Invoke(audio,new object[]{false});
        game.EditorRunningChecks=false;if(game.IsEditorPreview)game.EndPreview();game.ShowScreen("home");audio.Apply();
        bool preserved=before==JsonConvert.SerializeObject(game.Profile);Running=false;
        var report=new{passed=error==null&&preserved,checks,playerSavePreserved=preserved,error=error?.ToString(),outputPeak,clips,
            scope="Editor imported-clip PCM and source output; independent Music/SFX/ad/background gates; real preview win and wallet timing/cancellation; no subjective loudness or physical-device claim"};
        File.WriteAllText(Folder+"/sfx-checks.json",JsonConvert.SerializeObject(report,Formatting.Indented));
        if(error!=null)Debug.LogException(error);else Debug.Log("Selected SFX checks passed: "+checks);
    }
    static IEnumerator WaitFor(Func<bool> condition,float timeout,string why)
    {
        float until=Time.realtimeSinceStartup+timeout;
        while(!condition()&&Time.realtimeSinceStartup<until)yield return null;
        Check(condition(),why);
    }
    static IEnumerator Coins(bool reduce)
    {
        game.Profile.reducedMotion=reduce;game.ShowScreen("home");yield return new WaitForSecondsRealtime(.4f);
        var routine=(IEnumerator)typeof(SnowGame).GetMethod("CoinsToHud",Private).Invoke(game,new object[]{30,new Vector2(215,-466)});
        game.StartCoroutine(routine);yield return null;
        Check(game.PresentingCoins&&wallet.isPlaying,"Wallet must start during flight/count, not after it");
        Check(wallet.clip.name==(reduce?"wallet-short":"wallet"),"Wrong wallet variant");
        int flying=UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Image>().Count(i=>i.name=="Flying coin");
        Check(reduce?flying==0:flying==9,"ReduceMotion must omit the flying coins");
        yield return new WaitForSecondsRealtime(reduce?.20f:.35f);
        Check(game.PresentingCoins&&wallet.isPlaying,"Wallet clipped early");
        Check(game.Profile.coins==1000,"Coin animation cannot award currency");
        var finish=WaitFor(()=>!game.PresentingCoins,2.2f,"Wallet never finished");while(finish.MoveNext())yield return finish.Current;
        Check(!wallet.isPlaying&&!game.UiInputBlocked,"Wallet/input did not settle");
    }
    static IEnumerator Run()
    {
        var pendingRoot=new GameObject("SFX unready-owner check");
        var pendingGame=pendingRoot.AddComponent<SnowGame>();pendingGame.enabled=false;
        var pendingAudio=pendingRoot.AddComponent<SnowAudio>();pendingAudio.Setup(pendingGame,null);
        pendingAudio.Apply();pendingAudio.Play("tap");pendingAudio.PlayWallet(false);pendingAudio.Haptic();
        Check(!pendingRoot.GetComponents<AudioSource>().Any(s=>s.isPlaying),"Unready owner must stay silent without throwing");
        UnityEngine.Object.Destroy(pendingRoot);yield return null;
        game.PreviewLevel(1);game.EditorRunningChecks=true;game.ShowScreen("home");
        game.Profile.sound=true;game.Profile.music=true;game.Profile.volume=.5f;game.Profile.reducedMotion=false;audio.Apply();
        foreach(string key in new[]{"tap","move","collect","win","lose","wallet","wallet-short"})
        {
            var clip=Resources.Load<AudioClip>("SnowTrails/Audio/"+key);Check(clip,"Missing selected clip: "+key);
            clip.LoadAudioData();yield return null;
            var samples=new float[clip.samples*clip.channels];Check(clip.GetData(samples,0),"Cannot decode: "+key);
            float peak=samples.Max(s=>Mathf.Abs(s));Check(peak>0&&peak<.8f,"Empty/clipped selected audio: "+key);
            Check(clip.channels==2&&clip.frequency==44100,"Selected recording changed format: "+key);
            if(key=="tap")Check(peak>.35f&&peak<.36f,"Button gain must be +3dB without clipping");
            clips.Add(new{key,seconds=clip.length,peak,clip.samples,clip.channels});
        }
        Check(Mathf.Abs(audio.WalletDuration(false)-.9438095f)<.001f,"Wallet must keep the selected B original speed");
        Check(Mathf.Abs(audio.WalletDuration(true)-.9438095f)<.001f,"ReduceMotion keeps exact selected B");
        Check(effects.volume==.5f&&wallet.volume==.5f&&effects.pitch==1&&wallet.pitch==1,"Preview gains/pitch changed at playback");
        audio.Play("move");Check(effects.isPlaying,"Selected movement did not play");
        var buffer=new float[2048];
        for(int n=0;n<8;n++){yield return new WaitForSecondsRealtime(.025f);effects.GetOutputData(buffer,0);outputPeak=Mathf.Max(outputPeak,buffer.Max(v=>Mathf.Abs(v)));}
        Check(outputPeak>0,"No SFX signal at the source output");effects.Stop();
        foreach(var key in new[]{"win","lose","wallet"})
            Check(Resources.Load<AudioClip>("SnowTrails/Audio/"+key).loadState==AudioDataLoadState.Loaded,"Result/wallet must be decoded before first use");
        audio.Play("move");audio.Play("lose");
        Check(result.isPlaying&&result.clip.name=="lose"&&!effects.isPlaying,"Lose must replace the preceding move on a dedicated result source");
        audio.Play("win");Check(result.isPlaying&&result.clip.name=="win","Win must replace a stale Lose");
        audio.PlayWallet(false);yield return new WaitForSecondsRealtime(.2f);
        Check(!result.isPlaying&&wallet.isPlaying,"Early Claim must fade the result before the wallet continues");
        audio.StopWallet();audio.Play("lose");
        audio.PlayWallet(false);Check(wallet.isPlaying,"Dedicated wallet source not playing");
        game.Profile.sound=false;audio.Apply();yield return null;
        Check(!wallet.isPlaying&&!effects.isPlaying&&!result.isPlaying&&wallet.mute&&effects.mute&&result.mute,"SFX Off did not stop reward/result sound");
        audio.Play("win");audio.PlayWallet(false);Check(!effects.isPlaying&&!wallet.isPlaying&&!result.isPlaying,"SFX Off leaked sound");
        Check(music.isPlaying,"SFX Off muted Music");
        game.Profile.sound=true;game.Profile.music=false;audio.Apply();audio.Play("collect");
        Check(!music.isPlaying&&effects.isPlaying&&!effects.mute,"Music and SFX not independent");effects.Stop();
        audio.PlayWallet(false);typeof(SnowRewardedAds).GetField("showing",Private).SetValue(ads,true);audio.Apply();
        Check(!wallet.isPlaying&&wallet.mute&&effects.mute,"Ad did not stop all SFX");
        typeof(SnowRewardedAds).GetField("showing",Private).SetValue(ads,false);audio.Apply();
        Check(!wallet.isPlaying&&!wallet.mute,"Ad close replayed a stale wallet");
        audio.PlayWallet(false);typeof(SnowAudio).GetMethod("OnApplicationPause",Private).Invoke(audio,new object[]{true});
        Check(!wallet.isPlaying&&wallet.mute,"Background did not stop wallet");
        typeof(SnowAudio).GetMethod("OnApplicationPause",Private).Invoke(audio,new object[]{false});
        Check(!wallet.isPlaying&&!wallet.mute,"Resume replayed stale wallet");

        game.EditorRunningChecks=false;
        var coins=Coins(false);while(coins.MoveNext())yield return coins.Current;
        coins=Coins(true);while(coins.MoveNext())yield return coins.Current;
        game.Profile.reducedMotion=false;
        var cancelled=(IEnumerator)typeof(SnowGame).GetMethod("CoinsToHud",Private).Invoke(game,new object[]{30,new Vector2(215,-466)});
        game.StartCoroutine(cancelled);yield return new WaitForSecondsRealtime(.15f);game.ShowScreen("shop");
        var cancelledWait=WaitFor(()=>!game.PresentingCoins,.3f,"Changing view left a stale coin presentation");while(cancelledWait.MoveNext())yield return cancelledWait.Current;
        Check(!wallet.isPlaying&&!(bool)typeof(SnowGame).GetField("rewardTransition",Private).GetValue(game),"Changing view left a stale wallet animation");
        yield return new WaitForSecondsRealtime(.5f);Check(!game.UiInputBlocked,"Shop entrance did not settle after cancelled reward");

        game.PreviewLevel(1);game.Profile.sound=true;game.Profile.music=true;yield return new WaitForSecondsRealtime(.75f);
        foreach(var direction in HintSolver.Solve(game.Session.Level,game.Session.Board))
        {
            game.Attempt(direction);yield return new WaitForSecondsRealtime(.03f);
            var wait=WaitFor(()=>!game.IsMoving,1f,"Preview movement failed to settle");while(wait.MoveNext())yield return wait.Current;
            yield return new WaitForSecondsRealtime(.04f);
        }
        Check(game.ModalKey=="win"&&game.Session.Won,"Real movement did not show Win");
        Check(result.isPlaying&&result.clip.name=="win","Win A did not play on the real win event");
        yield return new WaitForSecondsRealtime(.7f);
        int saved=game.Profile.coins;Check(saved==1030,"Preview win did not award once");
        var view=UnityEngine.Object.FindObjectsOfType<SnowUiView>().First(v=>v.key=="win");game.OnControl(view,view.Find("395:2867"));
        var started=WaitFor(()=>game.PresentingCoins,1.3f,"Claim did not start wallet on Home");while(started.MoveNext())yield return started.Current;
        Check(game.ScreenKey=="home"&&wallet.isPlaying&&game.UiInputBlocked,"Real Claim is not using wallet source");
        yield return new WaitForSecondsRealtime(.45f);Check(music.volume<.4f,"Music did not duck for wallet");
        var complete=WaitFor(()=>!game.PresentingCoins,2.5f,"Real Claim never settled");while(complete.MoveNext())yield return complete.Current;
        Check(game.Profile.coins==saved&&!wallet.isPlaying&&!game.UiInputBlocked,"Claim double-awarded or left inputs locked");
    }
}
