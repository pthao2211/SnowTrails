using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnowTrails
{
    public sealed partial class SnowGame
    {
        static readonly int[] BoosterPrices={10,25,40};
        static readonly string[] BoosterNames={"Undo","Repair Ice","Hint"};
        public bool CatalogComplete=>LevelCatalog.All.Count>0&&LevelCatalog.All.All(l=>Profile.completed.Contains(l.id));

        void RefreshHomeFlow()
        {
            bool complete=CatalogComplete;
            screen.Text("330:39",complete?"JOURNEY":"PLAY");
            screen.Text("330:40",complete?(LevelCatalog.All.Max(l=>l.id)<=15?"JAPAN COMPLETE":"ALL LEVELS COMPLETE"):"LEVEL "+LevelCatalog.AvailableAtOrBefore(Profile.currentLevel).ToString("00"));
            FitFlowText(screen,"330:39",24,39);
            FitFlowText(screen,"330:40",12,17);
        }
        static void FitFlowText(SnowUiView view,string id,float minimum,float maximum)
        {
            var element=view.Find(id);if(!element)return;var text=element.GetComponent<TMP_Text>();if(!text)return;
            text.enableAutoSizing=true;text.fontSizeMin=minimum;text.fontSizeMax=maximum;text.enableWordWrapping=false;
        }
        void RefreshJourneyFlow()
        {
            int count=Profile.completed.Distinct().Count(i=>i>=1&&i<=15);
            screen.Text("295:409",count+"/15");screen.Text("295:410",count==15?"Completed":"Exploring");
            var progress=screen.Find("295:408");var image=progress.GetComponent<Image>();
            if(image){image.type=Image.Type.Filled;image.fillMethod=Image.FillMethod.Horizontal;image.fillAmount=count/15f;}
            ((RectTransform)progress.transform).sizeDelta=new Vector2(image?191:191*count/15f,16);
            SetCountryStatus("295:423","295:418",15,16,"Unlock after Level 15");
            SetCountryStatus("295:436","295:431",40,41,"Unlock after Level 40");
            bool ready=Profile.completed.Contains(15),claimed=Profile.japanReward;
            screen.Text("295:439",claimed?"CLAIMED":ready?"CLAIM":"Lv. 15");
            FitFlowText(screen,"295:439",11,18);
            var label=screen.Find("295:439").GetComponent<TMP_Text>();label.color=claimed?new Color(.25f,.46f,.48f):new Color(.04f,.13f,.34f);
            var locked=screen.Find("295:459");if(locked)locked.gameObject.SetActive(!ready&&!claimed);
        }
        void SetCountryStatus(string textId,string lockId,int prerequisite,int firstLevel,string lockedText)
        {
            bool unlocked=Profile.completed.Contains(prerequisite);
            screen.Text(textId,!unlocked?lockedText:LevelCatalog.Contains(firstLevel)?"Ready to explore":"Coming soon");
            var icon=screen.Find(lockId);if(icon)icon.gameObject.SetActive(!unlocked);
        }
        void OpenJourneyCountry(string name)
        {
            if(name.Contains("Nhật")){Message(Profile.completed.Count(i=>i>=1&&i<=15)==15?"Japan complete! Your next adventure is coming soon.":"Japan · "+Profile.completed.Count(i=>i>=1&&i<=15)+"/15 levels complete.");return;}
            bool france=name.Contains("Pháp");int prerequisite=france?15:40,firstLevel=france?16:41;
            string key=france?"franceLocked":"swissLocked";
            if(!Profile.completed.Contains(prerequisite)){Open(key);return;}
            if(LevelCatalog.Contains(firstLevel)){StartLevel(firstLevel);return;}
            Open(key);
            modal.Text(france?"395:3698":"395:3720",france?"FRANCE · COMING SOON":"SWITZERLAND · COMING SOON");
            FitFlowText(modal,france?"395:3698":"395:3720",18,28);
            modal.Text(france?"395:3704":"395:3726","You've unlocked this destination.\nNew levels are coming soon!");
            if(france)modal.ReplaceText("Keep Exploring","Back to Journey");
        }
        void ConfirmBoosterPurchase(int index,bool empty=false)
        {
            if(ScreenKey=="shop"){Message("Boosters are available in bundles.");return;}
            if(!Profile.unlocked[index]){Message(BoosterNames[index]+" unlocks at Level "+new[]{2,4,6}[index]+".");return;}
            Open("buyBooster"+index);

        }
    }
}
