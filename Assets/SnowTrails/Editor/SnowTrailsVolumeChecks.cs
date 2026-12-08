using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SnowTrails;
using UnityEngine;
using UnityEngine.UI;

public static class SnowTrailsVolumeChecks
{
    static SnowGame game;static string before;static int checks;static float peak;static bool running;
    const string Folder="Captures/Volume-Settings";
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
    public static object Begin()
    {
        game=UnityEngine.Object.FindObjectOfType<SnowGame>();if(!game||!game.Ready||running||game.IsEditorPreview)throw new Exception("Need ready real Home");
        before=JsonConvert.SerializeObject(game.Profile);checks=0;peak=0;running=true;Directory.CreateDirectory(Folder);game.StartCoroutine(Guard());return new{running=true};
    }
    static IEnumerator Guard()
    {
        var it=Run();Exception error=null;while(true){bool next=false;try{next=it.MoveNext();}catch(Exception e){error=e;}if(error!=null||!next)break;yield return it.Current;}
        if(game.IsEditorPreview)game.EndPreview();game.EditorRunningChecks=false;game.ShowScreen("home");running=false;
        bool kept=before==JsonConvert.SerializeObject(game.Profile);
        File.WriteAllText(Folder+"/checks.json",JsonConvert.SerializeObject(new{passed=error==null&&kept,checks,playerSavePreserved=kept,mixedOutputPeak=peak,error=error?.ToString()},Formatting.Indented));
        if(error!=null)Debug.LogException(error);
    }
    static IEnumerator Run()
    {
        var old=JObject.FromObject(new SnowProfile());old.Remove("volume");string file=Folder+"/old-save.json";File.WriteAllText(file,old.ToString());
        var store=new ProfileStore(file);Check(store.Data.volume==.75f,"Old saves must migrate to 75 percent");
        foreach(float input in new[]{-1f,0f,.25f,1f,2f,float.NaN})
        {string e;Check(store.Commit(p=>p.volume=input,out e),"Volume normalization failed");var loaded=new ProfileStore(file);Check(loaded.Data.volume>=0&&loaded.Data.volume<=1&&!float.IsNaN(loaded.Data.volume),"Volume outside safe range");}
        game.PreviewLevel(1);game.EditorRunningChecks=true;game.ShowScreen("home");game.Profile.volume=.75f;game.Profile.music=true;game.Profile.sound=true;
        game.Open("settingsOverlay");yield return null;
        var slider=UnityEngine.Object.FindObjectsOfType<Slider>().Single(s=>s.name=="Volume slider");Check(slider.value==75&&slider.minValue==0&&slider.maxValue==100&&slider.wholeNumbers,"Wrong volume UI range/default");
        var audio=game.GetComponent<SnowAudio>();var sources=new[]{"music","effects","wallet","result"}.Select(n=>(AudioSource)typeof(SnowAudio).GetField(n,Flags).GetValue(audio)).ToArray();
        slider.value=0;yield return null;Check(game.CurrentVolume==0&&sources.All(s=>s.mute),"Zero must silence every game bus immediately");
        audio.Play("win");audio.PlayWallet(false);Check(!sources[2].isPlaying&&!sources[3].isPlaying,"Muted slider leaked result/reward");
        slider.value=100;yield return new WaitForSecondsRealtime(1.4f);Check(game.Profile.volume==1&&sources[1].volume==1&&sources[2].volume==1,"Maximum not applied/persisted");Check(Mathf.Abs(sources[0].volume-1)<.01f,"Maximum music is not louder than the former mix");
        game.Profile.sound=false;audio.Apply();audio.Play("lose");Check(sources[1].mute&&sources[2].mute&&sources[3].mute&&sources[0].isPlaying,"Music/SFX toggles must remain independent");game.Profile.sound=true;audio.Apply();
        slider.value=25;slider.GetComponent<SnowVolumeControl>().OnPointerUp(null);Check(game.Profile.volume==.25f,"Pointer release did not save");
        var test=new ProfileStore(Path.Combine(Application.temporaryCachePath,"snow-trails-level-preview.json"));Check(test.Data.volume==.25f,"Volume not persisted to disk");
        game.ShowScreen("home");game.Open("settingsOverlay");yield return null;slider=UnityEngine.Object.FindObjectsOfType<Slider>().Single(s=>s.name=="Volume slider");Check(slider.value==25,"Reopening settings lost volume");
        slider.value=100;slider.GetComponent<SnowVolumeControl>().OnPointerUp(null);yield return new WaitForSecondsRealtime(1.4f);
        audio.Play("win");yield return new WaitForSecondsRealtime(.2f);audio.PlayWallet(false);
        var samples=new float[2048];for(int i=0;i<55;i++){AudioListener.GetOutputData(samples,0);peak=Mathf.Max(peak,samples.Max(x=>Mathf.Abs(x)));yield return new WaitForSecondsRealtime(.025f);}
        Check(peak>0&&peak<.95f,"Maximum mixed output is silent or clips");
        yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Folder+"/settings-volume.png");yield return null;
        slider.value=36;game.ShowScreen("home");Check(game.Profile.volume==.36f,"Closing Settings did not flush pending drag");
        game.Open("settingsOverlay");yield return null;slider=UnityEngine.Object.FindObjectsOfType<Slider>().Single(s=>s.name=="Volume slider");slider.value=88;
        game.EndPreview();yield return null;Check(before==JsonConvert.SerializeObject(game.Profile),"Closing a test slider changed the real player profile");
    }
}
