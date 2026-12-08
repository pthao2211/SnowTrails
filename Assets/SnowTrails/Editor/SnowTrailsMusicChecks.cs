using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using SnowTrails;
using UnityEngine;

public static class SnowTrailsMusicChecks
{
    const string Folder="Captures/Audio-Snowy-Village";
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static SnowGame game;static SnowAudio audio;static SnowRewardedAds ads;static AudioSource music,effects;
    static string before;static int checks;static float peak;public static bool Running;
    static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
    public static object Begin()
    {
        if(Running)return new{running=true};
        game=UnityEngine.Object.FindObjectOfType<SnowGame>();if(!game||!game.Ready)throw new Exception("Game is not ready");
        before=JsonConvert.SerializeObject(game.Profile);checks=0;peak=0;Directory.CreateDirectory(Folder);
        audio=game.GetComponent<SnowAudio>();ads=game.GetComponent<SnowRewardedAds>();
        music=(AudioSource)typeof(SnowAudio).GetField("music",Flags).GetValue(audio);
        effects=(AudioSource)typeof(SnowAudio).GetField("effects",Flags).GetValue(audio);
        Running=true;game.StartCoroutine(Guard());return new{running=true,folder=Folder};
    }
    static IEnumerator Guard()
    {
        var run=Run();Exception error=null;
        while(true){bool next=false;try{next=run.MoveNext();}catch(Exception e){error=e;}if(error!=null||!next)break;yield return run.Current;}
        typeof(SnowRewardedAds).GetField("showing",Flags).SetValue(ads,false);
        typeof(SnowAudio).GetMethod("OnApplicationPause",Flags).Invoke(audio,new object[]{false});
        game.EditorRunningChecks=false;if(game.IsEditorPreview)game.EndPreview();game.ShowScreen("home");audio.Apply();Running=false;
        bool preserved=before==JsonConvert.SerializeObject(game.Profile);
        File.WriteAllText(Folder+"/music-checks.json",JsonConvert.SerializeObject(new{passed=error==null&&preserved,checks,playerSavePreserved=preserved,error=error?.ToString(),clip=music.clip.name,seconds=music.clip.length,pitch=music.pitch,menuGain=SnowAudio.MenuMusicVolume,gameplayGain=SnowAudio.GameplayMusicVolume,sourceOutputPeak=peak,scope="Editor playback, tab continuity, toggle resume, simulated ad/background gates, loop and credits; no subjective loudness claim"},Formatting.Indented));
    }
    static IEnumerator Run()
    {
        Check(!ads.Showing,"Do not interrupt an active ad");
        game.PreviewLevel(1);game.EditorRunningChecks=true;game.ShowScreen("home");game.Profile.music=true;game.Profile.sound=true;game.Profile.volume=.5f;
        yield return new WaitForSecondsRealtime(1.2f);
        Check(music.clip.name=="snowy-village"&&music.clip.length>129&&music.clip.length<130,"Wrong original track");
        Check(music.clip.channels==2&&music.pitch==1&&music.loop&&music.spatialBlend==0,"Original stereo/pitch or looping changed");
        Check(music.isPlaying&&Mathf.Abs(music.volume-.5f)<.01f,"Menu mix not ready");
        float position=music.time;int sourceId=music.GetInstanceID();
        foreach(var key in new[]{"shop","journey","home"}){game.ShowScreen(key);yield return new WaitForSecondsRealtime(.3f);Check(music.time>position&&music.GetInstanceID()==sourceId,"Tab restarted music");position=music.time;}
        game.Profile.music=false;audio.Apply();yield return new WaitForSecondsRealtime(.2f);position=music.time;
        yield return new WaitForSecondsRealtime(.3f);Check(!music.isPlaying&&Mathf.Abs(music.time-position)<.1f,"Music Off did not pause");
        game.Profile.music=true;audio.Apply();yield return new WaitForSecondsRealtime(.7f);Check(music.isPlaying&&music.time>position,"Music On restarted instead of resuming");
        typeof(SnowRewardedAds).GetField("showing",Flags).SetValue(ads,true);audio.Apply();yield return new WaitForSecondsRealtime(.2f);
        Check(!music.isPlaying&&effects.mute,"Ad gate did not silence game");
        typeof(SnowRewardedAds).GetField("showing",Flags).SetValue(ads,false);audio.Apply();yield return new WaitForSecondsRealtime(.7f);Check(music.isPlaying&&!effects.mute,"Ad gate did not restore game audio");
        typeof(SnowAudio).GetMethod("OnApplicationPause",Flags).Invoke(audio,new object[]{true});yield return new WaitForSecondsRealtime(.2f);Check(!music.isPlaying&&effects.mute,"Background gate failed");
        typeof(SnowAudio).GetMethod("OnApplicationPause",Flags).Invoke(audio,new object[]{false});yield return new WaitForSecondsRealtime(.7f);Check(music.isPlaying,"Foreground did not resume");
        music.time=music.clip.length-.3f;yield return new WaitForSecondsRealtime(.8f);Check(music.isPlaying&&music.time<1.5f,"Original loop did not wrap");
        game.ShowScreen("game");yield return new WaitForSecondsRealtime(.5f);Check(Mathf.Abs(music.volume-.42f)<.01f,"Gameplay music is not quieter");
        var samples=new float[8192];
        for(int i=0;i<10;i++){music.GetOutputData(samples,0);peak=Mathf.Max(peak,samples.Max(v=>Mathf.Abs(v)));yield return new WaitForSecondsRealtime(.1f);}
        Check(peak>0,"No decoded audio at source output");
        game.Open("settingsOverlay");yield return new WaitForSecondsRealtime(.8f);
        var credit=UnityEngine.Object.FindObjectsOfType<TMPro.TMP_Text>().First(t=>t.name=="Music credit - Louswan");
        Check(credit.text.Contains("Louswan")&&credit.text.Contains("creativecommons.org/licenses/by/3.0/"),"Attribution is missing");
        yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Folder+"/settings-credits.png");
        yield return null;
    }
}
