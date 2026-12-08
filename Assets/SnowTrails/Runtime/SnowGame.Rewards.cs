using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnowTrails
{
    public sealed partial class SnowGame
    {
        bool rewardTransition;
        int winBonus;
        int? coinPresentation;
        public bool PresentingCoins=>coinPresentation.HasValue;
        static void ButtonLabel(SnowUiElement element,string label)
        {if(element)foreach(var text in element.GetComponentsInChildren<TMP_Text>(true)){text.text=label;text.enableAutoSizing=false;text.fontSize=20;text.lineSpacing=0;text.enableWordWrapping=true;}}
        void ConfigureSettings()
        {
            var done=modal.Elements.FirstOrDefault(e=>e.sourceName=="Button / Save");ButtonLabel(done,"DONE");
            foreach(var e in modal.Elements)
            {
                var r=(RectTransform)e.transform;
                if(e.sourceName=="Panel / nền kem · viền băng")r.sizeDelta+=new Vector2(0,74);
                if(e.sourceName=="Options / bốn cài đặt"||e.sourceName=="Divider"||e.sourceName=="Button / Save")r.anchoredPosition+=Vector2.down*74;
            }
            SnowVolumeControl.Create(this,done.transform.parent);
            var credit=SnowUiView.Label(done.transform.parent,
                "Music: Snowy Village - Louswan  |  CC BY 3.0\nopengameart.org/content/snowy-village\ncreativecommons.org/licenses/by/3.0/",
                48,691,334,36,9,new Color(.18f,.35f,.48f));
            credit.name="Music credit - Louswan";credit.enableWordWrapping=false;credit.raycastTarget=false;
            if(rewardedAds&&rewardedAds.PrivacyOptionsRequired)
            {
                foreach(var e in modal.Elements)if(e.sourceName=="Panel / nền kem · viền băng")((RectTransform)e.transform).sizeDelta+=new Vector2(0,44);
                var privacy=SnowRoundedGraphic.Make(done.transform.parent,"Ad privacy choices",90,734,250,30,new Color(.87f,.97f,1),new Color(.70f,.90f,.97f),12);
                privacy.raycastTarget=true;var button=privacy.gameObject.AddComponent<Button>();button.targetGraphic=privacy;
                button.onClick.AddListener(()=>rewardedAds.OpenPrivacyOptions());
                SnowUiView.Label(privacy.transform,"Ad privacy choices",0,0,250,30,15,new Color(.05f,.20f,.39f));
            }
        }
        void ConfigureWin()
        {
            winBonus=0;bool replay=!firstClear;
            foreach(var e in modal.Elements)if(e.sourceName=="Next feature progress")e.gameObject.SetActive(false);
            ButtonLabel(modal.Find("395:2867"),replay?"HOME":"CLAIM");
            var doubled=modal.Find("395:2868");ButtonLabel(doubled,SnowTuning.LevelClearCoins*2+" COINS\nAD ×2");
            if(doubled)doubled.gameObject.SetActive(!replay);
            modal.Text("395:2866",replay?"+0":"+"+SnowTuning.LevelClearCoins);
            if(replay)modal.Text("395:2854","Level replay · reward already collected");
            if(Session.Run!=null)
            {
                int level=Session.Run.levelId;int[] milestones={2,4,6,7,9,15};string[] features={"UNDO","REPAIR ICE","HINT","ARROW TILE","SNOWBALL","JAPAN COMPLETE"};
                int index=Array.FindIndex(milestones,n=>n>level);
                if(index>=0)
                {
                    var dialog=modal.Find("395:2843").transform;int previous=index==0?0:milestones[index-1];float fraction=(float)(level-previous)/(milestones[index]-previous);
                    SnowUiView.Label(dialog,"NEXT · "+features[index]+" AT LEVEL "+milestones[index].ToString("00"),65,534,300,13,11,new Color(.18f,.38f,.55f));
                    SnowRoundedGraphic.Make(dialog,"Next feature progress track",91,550,248,4,new Color(.78f,.87f,.92f),new Color(.78f,.87f,.92f),2);
                    var fill=SnowRoundedGraphic.Make(dialog,"Next feature progress fill",91,550,248*Mathf.Clamp01(fraction),4,new Color(.08f,.87f,.66f),new Color(.08f,.87f,.66f),2);fill.weight=0;
                }
            }
        }
        void ConfigureRefill()
        {
            if(modal.key=="livesInfo")
            {
                foreach(string id in new[]{"582:47","582:62","724:6056","724:6062"}){var e=modal.Find(id);if(e)e.gameObject.SetActive(false);}
                var panel=modal.Find("395:2974");if(panel)((RectTransform)panel.transform).sizeDelta=new Vector2(390,420);
                var gotIt=modal.Find("395:3006");if(gotIt)
                {
                    gotIt.gameObject.SetActive(true);
                    var baseShape=SnowRoundedGraphic.Make(gotIt.transform,"Got It / base",0,8,328,56,new Color(.07f,.87f,.70f),new Color(.07f,.56f,.57f),28);baseShape.raycastTarget=false;
                    var face=SnowRoundedGraphic.Make(gotIt.transform,"Got It / face",2,2,324,56,new Color(.41f,1,.74f),new Color(.07f,.87f,.70f),28);face.stroke=Color.white;face.weight=1.5f;face.raycastTarget=false;
                    SnowUiView.Label(gotIt.transform,"Got It",4,0,320,64,20,new Color(.06f,.15f,.36f));
                }
            }
            else
            {
                var parent=modal.Find("395:2953").transform.parent;
                var label=SnowUiView.Label(parent,"",52,510,326,22,13,new Color(.18f,.35f,.48f));label.name="Life ad allowance";
            }
            RefreshRefill();
        }
        void RefreshRefill()
        {
            bool empty=Profile.hearts==0;int remaining=Profile.LifeAdsRemaining(DateTime.Now);
            foreach(var e in modal.Elements)
            {
                if(e.sourceName=="Button / Buy 5 lives")
                {ButtonLabel(e,SnowLifeEconomy.FullRefillCost+" COINS");e.gameObject.SetActive(empty);var b=e.GetComponent<Button>();if(b)b.interactable=empty;}
                if(e.sourceName=="Button / Watch ad")
                {ButtonLabel(e,remaining>0?"Watch Ad":"Tomorrow");e.gameObject.SetActive(empty);var b=e.GetComponent<Button>();if(b)b.interactable=empty&&remaining>0;var g=e.GetComponent<CanvasGroup>();if(!g)g=e.gameObject.AddComponent<CanvasGroup>();g.alpha=remaining>0?1:.5f;}
            }
            foreach(var e in modal.Elements)if(e.sourceName.StartsWith("Lives / reward badge"))
            {
                bool paid=e.sourceName.Contains("+5")||((RectTransform)e.transform).anchoredPosition.x<150;
                foreach(var text in e.GetComponentsInChildren<TMP_Text>())text.text=paid?"+5":"+1";
                e.gameObject.SetActive(empty);
                if(!paid){var g=e.GetComponent<CanvasGroup>();if(!g)g=e.gameObject.AddComponent<CanvasGroup>();g.alpha=remaining>0?1:.5f;}
            }
            modal.Text("395:3003",Profile.hearts+" / 5 lives");
            modal.Text("395:3005",Profile.hearts==5?"You're ready for an adventure.":"1 life every "+SnowTuning.HeartRefillMinutes+" minutes");
            foreach(var text in modal.GetComponentsInChildren<TMP_Text>(true))if(text.name=="Life ad allowance")text.text="Life ads left today: "+remaining+" / "+SnowLifeEconomy.DailyLifeAdLimit;
        }
        void ClaimWin(bool doubled)
        {
            if(rewardTransition||ModalKey!="win"||Session.Run==null||!Session.Won)return;
            if(doubled&&firstClear&&winBonus==0)
            {
                if(!rewardedAds){Message("Ads are not available yet. You can still claim "+SnowTuning.LevelClearCoins+" coins.");return;}
                var requestedStore=store;string run=Session.Run.runId;int level=Session.Run.levelId;bool granted=false;
                bool opened=rewardedAds.Show(receipt=>{
                    string error;
                    if(!requestedStore.Commit(p=>{
                        string key="win-bonus:"+level;
                        if(p.receipts.Contains(key)||p.receipts.Contains(receipt))return;
                        if(!p.completed.Contains(level))throw new InvalidOperationException("Complete the level before claiming.");
                        p.receipts.Add(key);p.receipts.Add(receipt);p.coins+=SnowTuning.LevelClearCoins;granted=true;
                    },out error)){granted=false;Message("Could not save the reward. "+error);}
                },()=>{
                    if(store!=requestedStore||Session.Run==null||Session.Run.runId!=run)return;
                    if(granted){winBonus=SnowTuning.LevelClearCoins;ClaimWin(false);}else Message("No bonus received. You can still claim "+SnowTuning.LevelClearCoins+" coins.");
                },SnowAdPlacement.WinCoins,UseSampleAds);
                if(!opened)Message(rewardedAds.Status+" You can still claim "+SnowTuning.LevelClearCoins+" coins.");return;
            }
            int amount=firstClear?SnowTuning.LevelClearCoins+winBonus:0;
            Vector2 from=new Vector2(215,-466);var icon=modal.Find("395:2855");
            if(icon)from=(Vector2)canvasRoot.InverseTransformPoint(icon.transform.TransformPoint(((RectTransform)icon.transform).rect.center))-new Vector2(canvasRoot.rect.xMin,canvasRoot.rect.yMax);
            string errorMessage;if(!Session.Abandon(out errorMessage)){Message(errorMessage);return;}
            leaveDestination="home";
            if(AnimateUi&&!Profile.reducedMotion)StartCoroutine(WinReturn(amount,from));
            else {RemoveModal(false);back.Clear();ShowScreen("home");if(amount>0&&AnimateUi)StartCoroutine(CoinsToHud(amount,from));}
        }
        IEnumerator WinReturn(int amount,Vector2 from)
        {
            rewardTransition=true;
            var layer=SnowUiView.Rect(canvasRoot.parent,"Snow Trails · reward transition",0,0,0,0);
            layer.anchorMin=Vector2.zero;layer.anchorMax=Vector2.one;layer.pivot=new Vector2(.5f,.5f);layer.anchoredPosition=Vector2.zero;layer.sizeDelta=Vector2.zero;
            var curtain=layer.gameObject.AddComponent<SnowSceneCurtain>();curtain.color=new Color(.06f,.57f,.94f);curtain.raycastTarget=true;
            Canvas.ForceUpdateCanvases();float radius=layer.rect.size.magnitude*.55f;
            var logo=SnowUiView.Image(layer,"Snow Trails penguin",SnowArt.Get("avatar-penguin"),0,0,116,116,true);var lr=logo.rectTransform;lr.anchorMin=lr.anchorMax=new Vector2(.5f,.5f);lr.pivot=new Vector2(.5f,.5f);lr.anchoredPosition=Vector2.zero;
            try{
                for(float t=0;t<1;t+=Time.unscaledDeltaTime/.16f){curtain.aperture=Mathf.Lerp(radius,0,SnowUiMotion.Ease(t));curtain.SetVerticesDirty();logo.color=new Color(1,1,1,t);yield return null;}
                curtain.aperture=0;curtain.SetVerticesDirty();RemoveModal(false);back.Clear();ShowScreen("home");
                yield return new WaitForSecondsRealtime(.08f);
                for(float t=0;t<1;t+=Time.unscaledDeltaTime/.26f){curtain.aperture=Mathf.Lerp(0,radius,SnowUiMotion.Ease(t));curtain.SetVerticesDirty();logo.color=new Color(1,1,1,1-t);yield return null;}
            }finally{if(layer)Destroy(layer.gameObject);rewardTransition=false;}
            if(amount>0)yield return CoinsToHud(amount,from);
        }
        IEnumerator CoinsToHud(int amount,Vector2 from)
        {
            rewardTransition=true;var requestedStore=store;var view=screen;
            var hud=view.Elements.FirstOrDefault(e=>e.sourceName=="Resource / Xu");
            if(!hud){rewardTransition=false;yield break;}
            var target=(RectTransform)hud.transform;Vector2 end=(Vector2)canvasRoot.InverseTransformPoint(target.TransformPoint(new Vector3(20,-20,0)))-new Vector2(canvasRoot.rect.xMin,canvasRoot.rect.yMax);
            int final=Profile.coins;coinPresentation=final-amount;SetTextByName(view,"Nombre de pièces",(final-amount).ToString());
            var layer=SnowUiView.Rect(canvasRoot,"Reward coins · presentation only",0,0,430,canvasRoot.rect.height);
            int count=Profile.reducedMotion?0:9;var coins=new Image[count];
            for(int i=0;i<count;i++){coins[i]=SnowUiView.Image(layer,"Flying coin",SnowArt.Get("figma-9301b4a5"),0,0,30,30,true);coins[i].rectTransform.pivot=new Vector2(.5f,.5f);}
            float duration=gameAudio?gameAudio.WalletDuration(Profile.reducedMotion):1f;
            try{
                if(gameAudio)gameAudio.PlayWallet(Profile.reducedMotion);
                for(float time=0;time<duration;time+=Time.unscaledDeltaTime)
                {
                    if(screen!=view||store!=requestedStore)yield break;
                    for(int i=0;i<count;i++)
                    {
                        float t=Mathf.Clamp01((time-.06f-i*.035f)/.40f),e=SnowUiMotion.Ease(t);
                        var start=from+new Vector2((i%3-1)*25,(i/3-1)*20);
                        var bend=(start+end)/2+new Vector2(80+(i%3)*12,100);
                        coins[i].rectTransform.anchoredPosition=(1-e)*(1-e)*start+2*(1-e)*e*bend+e*e*end;
                        coins[i].rectTransform.localScale=Vector3.one*Mathf.Lerp(1.1f,.6f,e);
                        coins[i].color=new Color(1,1,1,time<.1f?0:t>=1?0:1);
                    }
                    float progress=Profile.reducedMotion?Mathf.Clamp01(time/.18f):Mathf.Clamp01((time-.46f)/.28f);
                    coinPresentation=final-amount+Mathf.RoundToInt(amount*progress);SetTextByName(view,"Nombre de pièces",coinPresentation.Value.ToString());
                    yield return null;
                }
            }finally{if(gameAudio)gameAudio.StopWallet();if(layer)Destroy(layer.gameObject);rewardTransition=false;coinPresentation=null;if(screen==view&&store==requestedStore)Refresh();}
        }
    }
}
