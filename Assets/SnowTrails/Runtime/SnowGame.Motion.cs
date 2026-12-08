using UnityEngine;

namespace SnowTrails
{
    public sealed partial class SnowGame
    {
        float retiringUntil;
        bool AnimateUi => Application.isPlaying && isActiveAndEnabled && !EditorRunningChecks;
        public bool UiInputBlocked => rewardTransition || (screen&&screen.GetComponent<SnowHorizontalMotion>()&&screen.GetComponent<SnowHorizontalMotion>().Busy) || (rewardedAds && rewardedAds.Showing) || AnimateUi && (Time.unscaledTime < retiringUntil ||
            (modal && modal.GetComponent<SnowUiMotion>() && modal.GetComponent<SnowUiMotion>().Entering) ||
            (screen && screen.GetComponent<SnowUiMotion>() && screen.GetComponent<SnowUiMotion>().Entering));

        SnowUiMotion BeginViewMotion(SnowUiView view, bool isModal)
        {
            if (!view) return null;
            var motion = view.GetComponent<SnowUiMotion>();
            if (!motion) motion = view.gameObject.AddComponent<SnowUiMotion>();
            motion.Play(isModal, Profile.reducedMotion, view.key, AnimateUi);
            return motion;
        }
        void RetireModal(SnowUiView view, bool animate)
        {
            if (!view) return;
            if (!animate || !AnimateUi) { view.gameObject.SetActive(false); Destroy(view.gameObject); return; }
            var motion = view.GetComponent<SnowUiMotion>();
            if (!motion) motion = view.gameObject.AddComponent<SnowUiMotion>();
            motion.Retire(Profile.reducedMotion);
            retiringUntil = Mathf.Max(retiringUntil, Time.unscaledTime + (Profile.reducedMotion ? .06f : SnowUiMotion.ExitDuration));
        }
    }
}
