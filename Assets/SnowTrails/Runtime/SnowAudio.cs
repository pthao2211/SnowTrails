using System.Collections.Generic;
using UnityEngine;

namespace SnowTrails
{
    public sealed class SnowAudio:MonoBehaviour
    {
        AudioSource music,effects,wallet,result;SnowGame game;SnowRewardedAds ads;bool suspended,musicStarted,musicPaused;
        // Gains are relative to this original recording, not a device volume setting.
        public const float MenuMusicVolume=.50f,GameplayMusicVolume=.42f;
        public const string MusicResource="SnowTrails/Audio/snowy-village";
        public const float MaximumGain=2f;
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        public void Setup(SnowGame owner,SnowRewardedAds rewarded)
        {
            game=owner;ads=rewarded;music=gameObject.AddComponent<AudioSource>();effects=gameObject.AddComponent<AudioSource>();
            music.playOnAwake=false;music.loop=true;music.spatialBlend=0;music.pitch=1;music.volume=0;
            effects.playOnAwake=false;effects.spatialBlend=0;effects.volume=1;effects.pitch=1;
            wallet=gameObject.AddComponent<AudioSource>();wallet.playOnAwake=false;wallet.spatialBlend=0;wallet.volume=1;wallet.pitch=1;
            result=gameObject.AddComponent<AudioSource>();result.playOnAwake=false;result.spatialBlend=0;result.volume=1;result.pitch=1;
            // Decode short effects during loading instead of the first win/claim frame.
            foreach(var key in new[]{"tap","move","collect","repair","win","lose","wallet","wallet-short"})
            {var clip=Load(key);if(clip)clip.LoadAudioData();}
            music.clip=Resources.Load<AudioClip>(MusicResource);Apply();
        }
        public void Apply()
        {
            if(!game||!game.Ready||!music||!effects||!wallet)return;bool play=game.Profile.music&&!suspended&&!(ads&&ads.Showing);
            music.mute=game.CurrentVolume<=0;
            if(!play)
            {
                if(musicStarted&&!musicPaused){music.Pause();musicPaused=true;}
                music.volume=0;
            }
            else if(music.clip)
            {
                if(!musicStarted){music.Play();musicStarted=true;}
                else if(musicPaused){music.UnPause();musicPaused=false;}
                float target=(game.ScreenKey=="game"?GameplayMusicVolume:MenuMusicVolume)*MaximumGain*game.CurrentVolume;
                if(game.ModalKey=="win"||game.ModalKey=="stuck"||game.ModalKey=="boosterUnlock"||game.ModalKey=="mechanicIntro"||game.PresentingCoins)target*=.55f;
                music.volume=Mathf.MoveTowards(music.volume,target,Time.unscaledDeltaTime*.85f);
            }
            effects.volume=wallet.volume=game.CurrentVolume;
            effects.mute=!game.Profile.sound||game.CurrentVolume<=0||suspended||(ads&&ads.Showing);
            wallet.mute=effects.mute;
            result.mute=effects.mute;
            // A fast Claim must not stack the remaining victory jingle over the wallet.
            result.volume=Mathf.MoveTowards(result.volume,wallet.isPlaying?0:game.CurrentVolume,Time.unscaledDeltaTime*12);
            if(wallet.isPlaying&&result.volume<=0)result.Stop();
            // Never replay a stale result or reward sound after a toggle, ad, or app resume.
            if(effects.mute){effects.Stop();wallet.Stop();result.Stop();}
        }
        void Update(){Apply();}
        public void Play(string name)
        {
            if(!game||!game.Ready||!game.Profile.sound||game.CurrentVolume<=0||suspended||(ads&&ads.Showing))return;
            AudioClip clip=Load(name);
            if(!clip)return;
            if(name=="win"||name=="lose")
            {effects.Stop();result.Stop();result.volume=game.CurrentVolume;result.clip=clip;result.PlayOneShot(clip,MaximumGain);}
            else effects.PlayOneShot(clip,MaximumGain);
        }
        AudioClip Load(string name)
        {
            AudioClip clip;if(!clips.TryGetValue(name,out clip)){clip=Resources.Load<AudioClip>("SnowTrails/Audio/"+name);clips[name]=clip;}return clip;
        }
        public float WalletDuration(bool reducedMotion)
        {
            var clip=Load(reducedMotion?"wallet-short":"wallet");return clip?clip.length:1f;
        }
        public void PlayWallet(bool reducedMotion)
        {
            StopWallet();
            if(!game||!game.Ready||!game.Profile.sound||game.CurrentVolume<=0||suspended||(ads&&ads.Showing))return;
            wallet.clip=Load(reducedMotion?"wallet-short":"wallet");
            if(wallet.clip)wallet.PlayOneShot(wallet.clip,MaximumGain);
        }
        public void StopWallet(){if(wallet)wallet.Stop();}
        public void Haptic()
        {
            if(!game||!game.Ready||!game.Profile.vibration)return;
            #if UNITY_ANDROID && !UNITY_EDITOR
            try{
                using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
                using(var vibrator=activity.Call<AndroidJavaObject>("getSystemService","vibrator"))
                using(var version=new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    if(version.GetStatic<int>("SDK_INT")<26)vibrator.Call("vibrate",18L);
                    else using(var effect=new AndroidJavaClass("android.os.VibrationEffect"))
                    using(var pulse=effect.CallStatic<AndroidJavaObject>("createOneShot",18L,-1))vibrator.Call("vibrate",pulse);
                }
            }catch(System.Exception){/* Some emulators have no vibration service. */}
            #endif
        }
        void OnApplicationPause(bool pause){suspended=pause;Apply();}
    }
}
