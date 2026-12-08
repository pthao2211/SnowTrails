using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnowTrails
{
    public sealed partial class SnowGame
    {
        readonly Dictionary<string,Dictionary<string,Vector2>> scrollMemory=new Dictionary<string,Dictionary<string,Vector2>>();
        void RememberScroll()
        {
            if(!screen)return;var values=new Dictionary<string,Vector2>();
            foreach(var s in screen.GetComponentsInChildren<ScrollRect>())values[s.name]=s.content.anchoredPosition;
            scrollMemory[screen.key]=values;
        }
        void RestoreScroll()
        {
            Dictionary<string,Vector2> values;if(!screen||!scrollMemory.TryGetValue(screen.key,out values))return;
            foreach(var s in screen.GetComponentsInChildren<ScrollRect>()){Vector2 v;if(values.TryGetValue(s.name,out v))s.content.anchoredPosition=v;}
        }
        bool RefreshCharacterPreview(int index)
        {
            if(!modal||!IsCharacter(modal.key))return false;
            var old=modal;var previous=old.Elements.FirstOrDefault(e=>e.sourceName.Contains("active focus"));
            float from=previous?((RectTransform)previous.transform).anchoredPosition.x:index*122;
            candidate=index;
            string key=index==0?(Profile.selectedCharacter==0?"charactersOverlay":"penguinPreview"):(index==1?"rabbit":"seal")+(Profile.selectedCharacter==index?"Selected":Profile.owned[index]?"Owned":"Preview");
            old.gameObject.SetActive(false);modal=CreateView(key);Destroy(old.gameObject);
            RefreshCards();Refresh();
            var ring=modal.Elements.FirstOrDefault(e=>e.sourceName.Contains("active focus"));
            if(ring)SnowHorizontalMotion.Focus((RectTransform)ring.transform,from,Profile.reducedMotion);
            return true;
        }
        bool RescueAvailable=>Session.Run!=null&&!Session.Won&&Profile.unlocked[1]&&SnowRules.RepairCandidates(Session.Level,Session.Board).Count>0;
        void ConfigureRescue()
        {
            var button=modal.Elements.FirstOrDefault(e=>e.sourceName.StartsWith("Button / Repair rescue"));
            if(button){button.GetComponent<Button>().interactable=RescueAvailable;var g=button.GetComponent<CanvasGroup>();if(!g)g=button.gameObject.AddComponent<CanvasGroup>();g.alpha=RescueAvailable?1:.55f;}
        }
        static bool LogSpend(string item,int coins){SnowAnalytics.Spend(item,coins);return true;}
        public bool PurchaseRescue(out string error)
        {
            error=null;if(!RescueAvailable){error="Repair Ice is not available for this board.";return false;}
            if(Profile.coins<200){error="Not enough coins.";return false;}
            string run=Session.Run.runId;
            return store.Commit(p=>{
                if(p.checkpoint==null||p.checkpoint.runId!=run||p.checkpoint.won||p.coins<200||!p.unlocked[1]||SnowRules.RepairCandidates(Session.Level,p.checkpoint.board).Count==0)throw new InvalidOperationException("The rescue is no longer available.");
                p.coins-=200;p.stock[1]++;
            },out error)&&LogSpend("rescue_repair_ice",200);
        }
        bool UpgradeControl(SnowUiView view,SnowUiElement e)
        {
            string k=view.key,n=e.sourceName;
            if(k=="comingSoon"){Back();return true;}
            if(n.StartsWith("Button / Repair rescue")||n=="Rescue / Repair icon · coin200")
            {
                string error;if(!PurchaseRescue(out error)){if(Profile.coins<200)Open("notEnoughCoins");else Message(error);return true;}
                RemoveModal(false);back.Clear();Refresh();UseBooster(1);return true;
            }
            if(k=="shop")
            {
                if(e.sourceId=="295:146"||e.sourceId=="295:168"||e.sourceId=="295:191"||e.sourceId=="295:320")return false;
                if(n.StartsWith("Button /")||n=="Action / Restore Purchases"){Open("comingSoon");return true;}
            }
            if(k.StartsWith("buyBooster"))
            {
                if(n=="Button / Buy"){int index=int.Parse(k.Substring(k.Length-1));if(BuyBooster(index))Open("addedBooster"+index,false);return true;}
                if(n=="Button / Cancel"||n=="Button / Close"){Back();return true;}
            }
            if(n.StartsWith("Country /")||n.StartsWith("Quốc gia /"))
            {int country=CountryIndex(e);if(country>=3){OpenFutureCountry(country,false);return true;}}
            if(k=="journey"&&n.StartsWith("Reward /")){int country=CountryIndex(e);OpenFutureCountry(country<0?1:country,true);return true;}
            return false;
        }
        static readonly string[] CountryNames={"Japan","France","Switzerland","Norway","Finland","Canada","Iceland"};
        static readonly int[] CountryEnds={15,40,70,100,130,160,190};
        static readonly string[] CountryRewards={"100 coins + Undo ×1","150 coins + Repair Ice ×1","15 minutes of unlimited lives + Hint ×1","200 coins + Undo ×2","30 minutes of unlimited lives + Repair Ice ×2","300 coins + Hint ×2","1 hour of unlimited lives + 250 coins"};
        int CountryIndex(SnowUiElement e)
        {
            string name=e.sourceName;for(int i=0;i<CountryNames.Length;i++)if(name.Contains(CountryNames[i]))return i;
            foreach(var t in e.GetComponentsInChildren<TMP_Text>())for(int i=0;i<CountryNames.Length;i++)if(t.text==CountryNames[i]||t.text=="Lv. "+CountryEnds[i]||t.text=="Lv. "+CountryEnds[i].ToString())return i;
            return -1;
        }
        void OpenFutureCountry(int country,bool reward)
        {
            country=Mathf.Clamp(country,1,6);var name=CountryNames[country];
            Sprite art=null;foreach(var e in screen.Elements)if(e.sourceName.Contains(name))foreach(var i in e.GetComponentsInChildren<Image>())if(i.sprite&&i.sprite.rect.width>i.sprite.rect.height*2)art=i.sprite;
            Open("franceLocked");modal.Text("395:3698",reward?name.ToUpper()+" REWARD":name.ToUpper());
            var title=modal.Find("395:3698").GetComponent<TMP_Text>();title.enableAutoSizing=true;title.fontSizeMin=20;title.fontSizeMax=28;
            modal.Text("395:3704",reward?"Complete Level "+CountryEnds[country]+" to claim.\n"+CountryRewards[country]:"Complete Level "+CountryEnds[country-1]+" to unlock.\nLevels "+(CountryEnds[country-1]+1)+"–"+CountryEnds[country]);
            var body=modal.Find("395:3704").GetComponent<TMP_Text>();body.fontSize=19;body.enableWordWrapping=true;
            if(reward){body.rectTransform.sizeDelta=new Vector2(326,80);((RectTransform)modal.Find("395:3705").transform).anchoredPosition=new Vector2(51,-600);((RectTransform)modal.Find("395:3694").transform).sizeDelta=new Vector2(390,393);}
            if(art){var hero=modal.Elements.FirstOrDefault(e=>e.sourceName.StartsWith("Minh họa /"));if(hero)hero.GetComponent<Image>().sprite=art;}
        }
        void RefreshAddedBooster()
        {
            if(modal&&modal.key.StartsWith("addedBooster"))foreach(var t in modal.GetComponentsInChildren<TMP_Text>())if(t.text.Contains("coins remaining"))t.text=Profile.coins+" coins remaining";
        }
    }
}
