using UnityEngine;

namespace SnowTrails
{
    public sealed partial class SnowGame
    {
        float? volumeDraft;
        SnowProfile volumeOwner;
        public float CurrentVolume => volumeDraft.HasValue&&volumeOwner==Profile?volumeDraft.Value:Profile.volume;
        public void PreviewVolume(float value)
        {
            volumeOwner=Profile;volumeDraft=Mathf.Clamp01(value);
            if(gameAudio)gameAudio.Apply();
        }
        public bool SaveVolume()
        {
            if(!volumeDraft.HasValue)return true;
            float value=volumeDraft.Value;bool same=volumeOwner==Profile;
            volumeDraft=null;volumeOwner=null;
            if(!same)return false; // Never write a closing test profile into the real save.
            bool saved=Commit(p=>p.volume=value);
            if(gameAudio)gameAudio.Apply();
            return saved;
        }
    }
}
