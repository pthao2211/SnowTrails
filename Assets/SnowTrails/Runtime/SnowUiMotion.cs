using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SnowTrails
{
    // Presentation only: never changes rewards, lives, board state or navigation.
    public sealed class SnowUiMotion : MonoBehaviour
    {
        public const float PanelDuration = .48f;
        public const float ExitDuration = .18f;
        public bool Entering { get; private set; }
        public bool Retiring { get; private set; }
        readonly List<Pose> poses = new List<Pose>();
        CanvasGroup root;
        RectTransform panel;
        Pose panelPose;
        bool reduced, isModal; string kind;

        sealed class Pose
        {
            public RectTransform rect;
            public Vector2 position;
            public Vector3 scale;
            public Quaternion rotation;
            public CanvasGroup group;
            public float alpha, delay;
            public string role;
            public void Set(float size, float y, float opacity, float angle = 0, float x = 0)
            {
                if (!rect) return;
                rect.localScale = scale * size;
                rect.anchoredPosition = position + Vector2.Scale(rect.rect.center, (Vector2)scale) * (1 - size) + new Vector2(x, y);
                rect.localRotation = rotation * Quaternion.Euler(0, 0, angle);
                if (group) group.alpha = alpha * opacity;
            }
            public void Reset() { Set(1, 0, 1); }
        }

        static CanvasGroup Group(GameObject target)
        {
            var found = target.GetComponent<CanvasGroup>();
            return found ? found : target.AddComponent<CanvasGroup>();
        }
        Pose Capture(RectTransform rect, string role, float delay)
        {
            var group = Group(rect.gameObject);
            var pose = new Pose { rect = rect, position = rect.anchoredPosition, scale = rect.localScale,
                rotation = rect.localRotation, group = group, alpha = group.alpha, role = role, delay = delay };
            poses.Add(pose); return pose;
        }
        public static float Pop(float t)
        {
            t = Mathf.Clamp01(t);
            if (t < .72f) return Mathf.Lerp(.90f, 1.015f, Ease(t / .72f));
            return Mathf.Lerp(1.015f, 1, Ease((t - .72f) / .28f));
        }
        public static float Ease(float t) { return 1 - Mathf.Pow(1 - Mathf.Clamp01(t), 3); }

        public void Play(bool modal, bool reduce, string viewKind, bool animate)
        {
            StopAllCoroutines(); Restore();
            isModal = modal; reduced = reduce; kind=viewKind;
            root = Group(gameObject); root.blocksRaycasts = true;
            if (!animate) { root.alpha = 1; root.interactable = true; Entering = false; return; }
            Entering = true; root.interactable = false;
            // Leave artwork stationary; modal alpha includes its existing dim layer.
            root.alpha = modal ? 0 : 1;
            if(!modal)
            {
                foreach(Transform child in transform)
                {
                    var rect=child as RectTransform;if(!rect||!child.gameObject.activeSelf)continue;
                    if(child.name=="Responsive content"||child.name.StartsWith("Button / Chơi"))
                    {
                        var pose=Capture(rect,"screen",child.name.StartsWith("Navigation /")?.04f:0);
                        pose.Set(1,reduce?0:-8,0);
                    }
                }
            }
            StartCoroutine(Enter());
        }
        IEnumerator Enter()
        {
            // Safe-area reflow must establish final geometry before poses are captured.
            yield return null;
            if (isModal)
            {
                foreach (Transform child in transform)
                    if (child.name.StartsWith("Dialog /")) { panel = child as RectTransform; break; }
                if (panel)
                {
                    panelPose = Capture(panel, "panel", 0);
                    int confettiIndex = 0;
                    foreach (Transform child in panel)
                    {
                        var rect = child as RectTransform; if (!rect || !child.gameObject.activeSelf) continue;
                        string n = child.name;
                        if (n.StartsWith("Celebration / confetti")) Capture(rect, "confetti", .20f + confettiIndex++ * .018f);
                        else if(kind=="stuck"&&n.StartsWith("Lose / approved"))Capture(rect,"loseHero",.40f);
                        else if(kind=="stuck"&&(n.StartsWith("Button / Repair rescue")||n=="Button / Restart"||n.StartsWith("Rescue /")))Capture(rect,"loseAction",.62f);
                        else if(n.StartsWith("Lives / reward badge"))Capture(rect,"lifeBadge",.42f);
                        // Ordinary contents move as one group. Only celebrations have a second beat.
                        else if ((n.StartsWith("Illustration /") || n.StartsWith("Celebration / achievement")) && (gameObject.name.Contains("win") || gameObject.name.Contains("Unlocked"))) Capture(rect,"hero",.34f);

                    }
                }
            }
            float duration = reduced ? .08f : isModal ? (kind=="stuck"?.84f:kind=="livesEmpty"||kind=="livesInfo"?.72f:.54f) : .22f;
            float elapsed = 0;
            while (elapsed < duration)
            {
                Evaluate(elapsed); elapsed += Time.unscaledDeltaTime; yield return null;
            }
            root.alpha = 1; root.interactable = true; Entering = false;
            if(!reduced&&kind=="stuck")while(elapsed<1.4f){foreach(var p in poses)if(p.role=="loseHero")LoseHero(p,elapsed);elapsed+=Time.unscaledDeltaTime;yield return null;}
            foreach (var p in poses) if (p.role != "confetti") p.Reset();
            if (!reduced && poses.Exists(p => p.role == "confetti"))
            {
                while (elapsed < 1.30f) { EvaluateConfetti(elapsed); elapsed += Time.unscaledDeltaTime; yield return null; }
                foreach (var p in poses) if (p.role == "confetti") p.Set(1, 0, 0);
            }
        }
        void Evaluate(float elapsed)
        {
            root.alpha = isModal ? Ease(elapsed / (reduced ? .08f : .14f)) : 1;
            foreach (var p in poses)
            {
                if (p.role == "confetti") { Confetti(p, elapsed); continue; }
                if (reduced) { p.Set(1, 0, Ease(elapsed / .08f)); continue; }
                float t = Mathf.Clamp01((elapsed - p.delay) / (p.role == "panel" ? PanelDuration : .20f));
                if (p.role == "panel")
                {
                    // Slide from below the viewport, overshoot 12px, then settle without scaling text.
                    float distance=Mathf.Max(720,((RectTransform)transform).rect.height+40);
                    float y=elapsed<.42f?Mathf.Lerp(-distance,6,Ease((elapsed-.05f)/.37f)):Mathf.Lerp(6,0,Ease((elapsed-.42f)/.12f));
                    p.Set(1,y,1);
                }
                else if(p.role=="loseHero")LoseHero(p,elapsed);
                else if(p.role=="loseAction")p.Set(1,0,Ease((elapsed-.62f)/.22f));
                else if(p.role=="lifeBadge")p.Set(Mathf.Lerp(.86f,1,Ease((elapsed-.42f)/.30f)),0,Ease((elapsed-.42f)/.30f));
                else if (p.role == "hero") p.Set(Mathf.Lerp(.78f, 1, Ease(t)) + .06f * Mathf.Sin(t * Mathf.PI), -8 * (1 - Ease(t)), Ease(t));
                else if (p.role == "quiet") p.Set(1, -6 * (1 - Ease(t)), Ease(t), Mathf.Sin(t * Mathf.PI * 2) * 3 * (1 - t));
                else if (p.role == "reward") p.Set(Mathf.Lerp(.85f, 1, Ease(t)) + .04f * Mathf.Sin(t * Mathf.PI), 0, Ease(t));
                else p.Set(1, -8 * (1 - Ease(t)), Ease(t));
            }
        }
        void LoseHero(Pose p,float e)
        {
            float t=Ease((e-.4f)/.38f),y=-12*(1-t);
            if(e>.78f)y=e<1.05f?Mathf.Lerp(0,-3,Ease((e-.78f)/.27f)):Mathf.Lerp(-3,0,Ease((e-1.05f)/.35f));
            p.Set(Mathf.Lerp(.94f,1,t),y,Ease((e-.4f)/.25f));
        }
        void EvaluateConfetti(float elapsed) { foreach (var p in poses) if (p.role == "confetti") Confetti(p, elapsed); }
        void Confetti(Pose p, float elapsed)
        {
            if (reduced) { p.Set(1, 0, 0); return; }
            float t = Mathf.Clamp01((elapsed - p.delay) / .95f);
            float side = p.position.x < 215 ? -1 : 1;
            float opacity = elapsed < p.delay ? 0 : Mathf.Clamp01(t * 12) * Mathf.Clamp01((1 - t) * 4);
            p.Set(1, 12 * Mathf.Sin(t * Mathf.PI) - 68 * t * t, opacity, side * 100 * t, side * 18 * t);
        }
        public void Retire(bool reduce)
        {
            StopAllCoroutines(); Restore(); reduced = reduce;
            if(panel) panelPose=Capture(panel,"panel",0);
            if(panel)foreach(Transform child in panel)if(child.name.StartsWith("Celebration / confetti"))Group(child.gameObject).alpha=0;
            root = Group(gameObject); root.interactable = false; root.blocksRaycasts = true;
            Retiring = true; Entering = false;
            StartCoroutine(Exit());
        }
        IEnumerator Exit()
        {
            float elapsed = 0, duration = reduced ? .06f : ExitDuration;
            while (elapsed < duration)
            {
                float t = Ease(elapsed / duration); root.alpha = 1 - t;
                if (panelPose != null && !reduced) panelPose.Set(1, -100 * t, 1);
                elapsed += Time.unscaledDeltaTime; yield return null;
            }
            gameObject.SetActive(false); Destroy(gameObject);
        }
        void Restore()
        {
            foreach (var p in poses) p.Reset(); poses.Clear(); panelPose = null;
            Entering = false; Retiring = false;
        }
        void OnDisable() { StopAllCoroutines(); Restore(); if (root) { root.alpha = 1; root.interactable = true; } }
    }
}
