using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SnowTrails
{
    public sealed partial class SnowGame:MonoBehaviour
    {
        public SnowSession Session {get;private set;}
        public SnowProfile Profile => store.Data;
        public string ScreenKey => screen?screen.key:null;
        public string ModalKey => modal?modal.key:null;
        public bool IsMoving => board&&board.Busy;
        ProfileStore store;
        Dictionary<string,UiModel> models;
        RectTransform canvasRoot;
        SnowUiView screen,modal;
        SnowBoardView board;
        readonly Stack<string> back=new Stack<string>();
        int candidate,purchaseCharacter;
        string purchase;
        string leaveDestination="home";
        bool[] settingsDraft;
        bool firstClear;
        float nextTick;
        SnowAudio gameAudio;
        SnowRewardedAds rewardedAds;
        GameObject tutorial;
        Coroutine toastRoutine;
        GameObject toast;

        IEnumerator Start()
        {
            Application.targetFrameRate=60;Application.runInBackground=true;
            var canvas=new GameObject("Snow Trails · Figma 430×932",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform,false);canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(430,932);scaler.matchWidthOrHeight=.5f;
            canvasRoot=SnowUiView.Rect(canvas.transform,"Views",0,0,430,932);
            canvasRoot.anchorMin=canvasRoot.anchorMax=new Vector2(.5f,.5f);canvasRoot.pivot=new Vector2(.5f,.5f);canvasRoot.anchoredPosition=Vector2.zero;
            canvasRoot.gameObject.AddComponent<SnowSafeAreaLayout>();
            if(!FindObjectOfType<EventSystem>())new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            try
            {
                string path=null;
                #if UNITY_EDITOR
                path=System.IO.Path.Combine(Application.persistentDataPath,"snow-trails-editor-v1.json");
                #endif
                store=new ProfileStore(path);Session=new SnowSession(store);
                models=JsonConvert.DeserializeObject<List<UiModel>>(Resources.Load<TextAsset>("SnowTrails/ui-scenes").text).ToDictionary(m=>m.key);
                rewardedAds=gameObject.AddComponent<SnowRewardedAds>();
                var playerSave=store;gameObject.AddComponent<SnowCloudSave>().Attach(playerSave,()=>playerStore==null&&store==playerSave&&Session.Run==null&&!modal&&!IsMoving,Refresh);
                gameAudio=gameObject.AddComponent<SnowAudio>();gameAudio.Setup(this,rewardedAds);
                ShowScreen("loading");
            }
            catch(Exception ex){Debug.LogException(ex);SnowUiView.Label(canvasRoot,"Unable to load the game.\nYour save was kept.\n"+ex.Message,20,250,390,240,20,Color.white);yield break;}
            var warmup=new[]{"tile-ice","tile-empty","board-depth","board-rim","board-well","avatar-penguin","avatar-rabbit","avatar-seal"};
            var fill=screen.Find("338:58");var marker=screen.Find("338:61");var centre=screen.Find("338:62");
            int batch=0;foreach(var key in warmup){SnowArt.Get(key);batch++;float progress=(float)batch/warmup.Length;if(fill)((RectTransform)fill.transform).sizeDelta=new Vector2(299.8f*progress,12);if(marker)((RectTransform)marker.transform).anchoredPosition=new Vector2(5+299.8f*progress-10,-14);if(centre)((RectTransform)centre.transform).anchoredPosition=new Vector2(5+299.8f*progress-7.5f,-16.5f);yield return null;}
            yield return null;ShowScreen("home");
        }
        void ClickSound(bool food=false){if(gameAudio)gameAudio.Play(food?"collect":"tap");}
        SnowUiView CreateView(string key)
        {
            var prefab=Resources.Load<GameObject>("SnowTrails/Views/"+key);
            SnowUiView view=prefab?Instantiate(prefab,canvasRoot,false).GetComponent<SnowUiView>():SnowUiView.Build(models[key],canvasRoot);
            view.gameObject.SetActive(true);SnowShopLayout.Apply(view);SnowResponsiveView.Attach(view,canvasRoot.rect.height);view.Bind(this);return view;
        }
        void RemoveModal(bool animate=true){if(modal){var closing=modal;modal=null;RetireModal(closing,animate);}}
        public void ShowScreen(string key)
        {
            var oldTab=ScreenKey;var horizontal=SnowHorizontalMotion.Capture(screen);RememberScroll();
            CancelBoardActions();RemoveModal(false);back.Clear();if(screen){screen.gameObject.SetActive(false);Destroy(screen.gameObject);}board=null;tutorial=null;
            screen=CreateView(key);
            if(key=="shop"&&oldTab!="shop")SnowAnalytics.ShopView();
            if(key=="game")
            {
                screen.Text("338:35","LEVEL "+Session.Level.id.ToString("00"));
                var el=screen.Find("285:71");board=el.gameObject.AddComponent<SnowBoardView>();board.Setup(this);
                int ch=Session.Run.character;
                var avatar=screen.Find("338:47");if(avatar)avatar.GetComponent<Image>().sprite=SnowArt.Get(ch==0?"avatar-penguin":ch==1?"avatar-rabbit":"avatar-seal");
                var food=screen.Find("338:48");if(food)food.GetComponent<Image>().sprite=SnowArt.Icon(ch==1?"Carrot":"Fish");
                string[] ids={"285:121","285:123","285:125"};int[] levels={2,4,6};string[] counts={"303:223","303:231","303:239"};
                for(int i=0;i<3;i++){var b=screen.Find(ids[i]);if(!b)continue;screen.Text(counts[i],Profile.unlocked[i]?Profile.stock[i].ToString():"–");if(!Profile.unlocked[i]){var cg=b.GetComponent<CanvasGroup>();if(!cg)cg=b.gameObject.AddComponent<CanvasGroup>();cg.alpha=.60f;SnowUiView.Label(b.transform,"LV "+levels[i],16,72,62,18,12,new Color(.05f,.16f,.38f));}}
                BeginLevelTutorial();if(Session.Level.difficulty=="Hard"){var badge=SnowRoundedGraphic.Make(screen.transform,"Hard level",174,211,82,24,new Color(1,.98f,.94f),new Color(1,.91f,.89f),10);badge.stroke=new Color(.9f,.6f,.65f);badge.weight=1;SnowUiView.Label(badge.transform,"HARD",0,0,82,24,13,new Color(.7f,.15f,.3f));}
            }
            SnowResponsiveView.Apply(screen,canvasRoot.rect.height);RestoreScroll();Refresh();InstallDebugButton();
            if(key=="home"||key=="shop"||key=="journey")
            {
                BeginViewMotion(screen,false);
                if(oldTab=="home"||oldTab=="shop"||oldTab=="journey")screen.gameObject.AddComponent<SnowHorizontalMotion>().Play(screen,horizontal,Profile.reducedMotion||!AnimateUi);
            }
        }
        public void StartLevel(int level=1)
        {
            Profile.SyncHearts(DateTime.UtcNow);
            if(Profile.hearts==0){Open("livesEmpty");return;}
            string error;firstClear=!Profile.completed.Contains(level);
            int booster=UnlockBoosterAt(level);bool firstUnlock=booster>=0&&!Profile.unlocked[booster];
            if(!Session.Start(level,out error)){Message(error);return;}ShowScreen("game");
            if(booster>=0)ShowBoosterUnlock(booster,firstUnlock);else if(level==7||level==9)ShowMechanicIntro(level==7?3:4);
        }
        public void Open(string key,bool remember=true)
        {
            if(key=="livesInfo"||key=="livesEmpty"){Profile.SyncHearts(DateTime.UtcNow);key=Profile.hearts==0?"livesEmpty":"livesInfo";}
            CancelBoardActions();if(remember&&modal)back.Push(modal.key);RemoveModal();modal=CreateView(key);
            if(key=="win")ConfigureWin();
            if(key=="livesInfo"||key=="livesEmpty")ConfigureRefill();
            if(key=="leave")
            {
                bool costsLife=Session.Run!=null&&!Session.Won&&!Session.Run.lifeSpent&&!Session.Run.stuckCharged;
                modal.Text("395:2824",costsLife?"Leave this attempt?\nYou will lose 1 life.":"Leave this attempt?\nNo extra life will be used.");
            }
            if(key=="stuck")
            {
                ConfigureRescue();
            }
            if(key=="settingsOverlay"){ConfigureSettings();RefreshSwitches();}
            if(key=="adReward"&&ScreenKey=="game"&&Session.Run!=null)
            {
                var claim=modal.Elements.FirstOrDefault(e=>e.sourceName=="Button / Claim");
                if(claim)foreach(var label in claim.GetComponentsInChildren<TMP_Text>())label.text=Session.Stuck?"Play again":"Continue";
            }
            if(IsCharacter(key))RefreshCards();
            if(key=="coins300"||key=="coins1000"||key=="bundle")SnowUiView.Label(modal.transform,"TEST BUILD · no real payment",20,805,390,25,13,new Color(.8f,.9f,1));
            Refresh();StartCoroutine(FadeModal(modal));
        }
        IEnumerator FadeModal(SnowUiView view)
        {
            var motion=BeginViewMotion(view,true);
            while(motion&&motion.Entering)yield return null;
        }
        void Back()
        {
            string closing=ModalKey;
            if(closing=="leave")leaveDestination="home";
            if(closing=="custom")customAction=null;
            if(closing=="win")
            {
                // Leaving a completed result preserves its reward and costs no life.
                ClaimWin(false);return;
            }
            if(closing=="adReward")
            {
                RemoveModal();back.Clear();ResumeAfterLifeRefill();return;
            }
            if((closing=="livesEmpty"||closing=="livesInfo")&&ScreenKey=="game"&&Session.Run!=null)
            {
                // Do not return to Restart and immediately ask for lives again.
                // Zero lives can still rescue the current board with boosters.
                RemoveModal();back.Clear();if(Session.Won)AfterLevelWon();return;
            }
            RemoveModal();if(back.Count>0)Open(back.Pop(),false);
        }
        static bool IsCharacter(string key){return key.Contains("Preview")||key.Contains("Selected")||key.Contains("Owned")||key=="charactersOverlay";}
        void OpenCharacter(int index)
        {
            if(RefreshCharacterPreview(index))return;
            candidate=index;back.Clear();string key;
            if(index==0)key=Profile.selectedCharacter==0?"charactersOverlay":"penguinPreview";
            else {string prefix=index==1?"rabbit":"seal";key=prefix+(Profile.selectedCharacter==index?"Selected":Profile.owned[index]?"Owned":"Preview");}
            Open(key,false);
        }
        int Card(SnowUiElement e)
        {
            for(Transform p=e.transform;p&&p!=modal?.transform;p=p.parent){var a=p.GetComponent<SnowUiElement>();if(a&&a.sourceName.StartsWith("Thẻ nhân vật /"))return int.Parse(a.sourceName.Substring(a.sourceName.Length-1));}return -1;
        }
        void RefreshCards()
        {
            foreach(var e in modal.Elements)
            {
                int i=Card(e);if(i<0)continue;
                if(e.sourceName.StartsWith("Selection /")||e.sourceName=="Badge / sélection"||e.sourceName=="Check")e.gameObject.SetActive(i==Profile.selectedCharacter);
                if(e.sourceName=="Prix / fond"||e.sourceName=="Icon / verrou"||e.sourceName=="Icon / xu · vector"||e.sourceName=="Coût")e.gameObject.SetActive(!Profile.owned[i]);
            }
        }
        void RefreshSwitches()
        {
            var switches=modal.Elements.Where(e=>e.sourceName.StartsWith("Toggle /")).ToArray();
            bool[] states={Profile.music,Profile.sound,Profile.vibration,Profile.reducedMotion};
            for(int i=0;i<switches.Length;i++){var toggle=switches[i].GetComponent<SnowSwitch>();if(!toggle)toggle=switches[i].gameObject.AddComponent<SnowSwitch>();toggle.Set(states[i],Profile.reducedMotion);}
        }
        void SetTextByName(SnowUiView view,string name,string value){if(!view)return;foreach(var e in view.Elements)if(e.sourceName==name){var t=e.GetComponent<TMP_Text>();if(t){t.text=value;if(!t.enableAutoSizing){t.fontSizeMax=t.fontSize;t.fontSizeMin=t.fontSize*.8f;t.enableAutoSizing=true;}}}}
        public void Refresh()
        {
            if(store==null)return;
            RefreshBoosterHud();
            foreach(var v in new[]{screen,modal})if(v){SetTextByName(v,"Nombre de vies",Profile.hearts.ToString());SetTextByName(v,"Temps de recharge",Profile.Timer(DateTime.UtcNow));SetTextByName(v,"Nombre de pièces",(coinPresentation??Profile.coins).ToString());}
            if(screen&&ScreenKey=="home"){RefreshHomeFlow();var a=screen.Find("282:36");a.GetComponent<Image>().sprite=SnowArt.Get(Profile.selectedCharacter==0?"avatar-penguin":Profile.selectedCharacter==1?"avatar-rabbit":"avatar-seal");}
            if(screen&&ScreenKey=="game"&&Session.Run!=null)screen.Text("338:49",(Session.Run.character==1?"Carrots ":"Fish ")+(Session.Level.TotalFood-Bits.Count(Session.Board.food))+"/"+Session.Level.TotalFood);
            if(screen&&ScreenKey=="journey")RefreshJourneyFlow();
            if(screen&&ScreenKey=="shop")
            {
                screen.Text("295:333",SnowLifeEconomy.FullRefillCost.ToString());
                screen.Text("295:319",Profile.hearts==5?"MAX":"+"+(5-Profile.hearts));
            }
            if(modal)
            {
                modal.Text("395:2899",Profile.hearts+" / 5");
                modal.Text("395:3003",Profile.hearts+" / 5 lives");
                modal.Text("395:3004",Profile.hearts>=5?"Lives are full":"Next life in "+Profile.Timer(DateTime.UtcNow));
                modal.Text("395:3005",Profile.hearts>=5?"You're ready for an adventure.":"1 life every "+SnowTuning.HeartRefillMinutes+" minutes");
                modal.Text("395:2951",Profile.Timer(DateTime.UtcNow));
                if(modal.key=="stuck")ConfigureRescue();
                RefreshAddedBooster();
                if(modal.key=="livesInfo"||modal.key=="livesEmpty")
                {
                    RefreshRefill();
                    int i=0;foreach(var e in modal.Elements)if(e.sourceName=="Icon / Heart · shared")
                    {
                        var heart=e.GetComponent<Image>();if(!heart)continue;bool full=i++<Profile.hearts;
                        heart.sprite=SnowArt.Get(full?"figma-96a6ef4c":"figma-e9481fb8");heart.enabled=full;
                        var empty=heart.transform.Find("Empty life · native gray");
                        if(!full&&!empty)
                        {
                            var size=((RectTransform)heart.transform).rect.size;
                            var native=SnowUiView.Rect(heart.transform,"Empty life · native gray",0,0,size.x,size.y);
                            native.gameObject.AddComponent<SnowEmptyHeart>().raycastTarget=false;empty=native;
                        }
                        if(empty)empty.gameObject.SetActive(!full);
                    }
                    
                }
            }
        }
        void Update()
        {
            if(store==null)return;
            if(Time.unscaledTime>=nextTick){int old=Profile.hearts;long oldTicks=Profile.nextHeartTicks;Profile.SyncHearts(DateTime.UtcNow);if(old!=Profile.hearts||oldTicks!=Profile.nextHeartTicks){TrySave();if(old!=Profile.hearts&&modal&&(modal.key=="livesEmpty"||modal.key=="livesInfo"))Open(Profile.hearts==0?"livesEmpty":"livesInfo",false);}Refresh();nextTick=Time.unscaledTime+1;}
            if(ScreenKey=="game"&&!modal&&!IsMoving&&!EditorRunningChecks){if(Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.W))Attempt(Direction.Up);else if(Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.S))Attempt(Direction.Down);else if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A))Attempt(Direction.Left);else if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D))Attempt(Direction.Right);}
            if(!UiInputBlocked&&Input.GetKeyDown(KeyCode.Escape)){if(RepairMode){CancelBoardActions();}else if(modal)Back();else if(ScreenKey=="game")Open("pause");else ShowScreen("home");}
        }
        public void Attempt(Direction direction)
        {
            if(UiInputBlocked||ScreenKey!="game"||modal||IsMoving||Session.Won||RepairMode||hintComputing)return;
            MoveResult move;string error;
            if(!Session.Move(direction,out move,out error)){if(error!=null)Message(error);else {StartCoroutine(board.Blocked());if(move.reason=="Collect all food first")Message(move.reason);}return;}
            OnLevelMove(move);
            if(gameAudio){gameAudio.Play(move.collected?"collect":"move");if(move.collected)gameAudio.Haptic();}Refresh();StartCoroutine(AfterMove(move));
        }
        IEnumerator AfterMove(MoveResult move){yield return board.Move(move);if(move.won){if(gameAudio)gameAudio.Play("win");AfterLevelWon();}else if(Session.Stuck){if(gameAudio)gameAudio.Play("lose");Open(Profile.hearts==0?"livesEmpty":"stuck");}}
        bool Commit(Action<SnowProfile> edit){string error;bool ok=store.Commit(edit,out error);if(!ok)Message("Could not save: "+error);Refresh();return ok;}
        void TrySave(){try{store.Save();}catch(Exception e){Message("Could not save: "+e.Message);}}
        void OnApplicationPause(bool pause){if(pause&&store!=null)TrySave();}
        void OnApplicationQuit(){if(store!=null)TrySave();}
        void RequestLeave(string destination){leaveDestination=destination;Open("leave");}
        void Leave(){bool unfinished=Session.Run!=null&&!Session.Won;string error;if(!Session.Abandon(out error)){Message(error);return;}string destination=leaveDestination;leaveDestination="home";ShowScreen(destination);if(unfinished&&Profile.hearts==0)Open("livesEmpty",false);}
        bool BuyBooster(int i)
        {
            if(ScreenKey=="shop"){Message("Boosters are available in bundles.");return false;}
            if(!Profile.unlocked[i]){Message(BoosterNames[i]+" is not unlocked yet.");return false;}
            int cost=BoosterPrices[i];if(Profile.coins<cost){Open("notEnoughCoins");return false;}
            if(!Commit(p=>{if(p.coins<cost)throw new InvalidOperationException("Not enough coins.");p.coins-=cost;p.stock[i]++;}))return false;
            SnowAnalytics.Spend("booster_"+SnowAnalytics.BoosterIds[i],cost);return true;
        }
        void Refill()
        {
            string error;if(!SnowLifeEconomy.BuyFull(store,DateTime.UtcNow,out error))
            {if(Profile.hearts==0&&Profile.coins<SnowLifeEconomy.FullRefillCost)Open("notEnoughCoins");else{Open("livesInfo",false);Message(error);}return;}
            SnowAnalytics.Spend("life_refill",SnowLifeEconomy.FullRefillCost);
            RemoveModal();back.Clear();ResumeAfterLifeRefill();Message("Lives refilled.");
        }
        void GrantPurchase()
        {
            string product=purchase;string receipt="editor:"+Guid.NewGuid().ToString("N");
            if(!Commit(p=>{if(p.receipts.Contains(receipt))return;p.receipts.Add(receipt);if(product=="coins300")p.coins+=300;else if(product=="coins1000")p.coins+=1000;else{p.coins+=500;p.stock[0]+=3;p.stock[1]+=2;p.stock[2]++;}}))return;
            back.Clear();Open("purchaseAdded",false);modal.Text("395:3439",product=="coins300"?"+300":product=="coins1000"?"+1,000":"+500");if(product=="bundle")modal.Text("395:3440","Coins and boosters added.");
        }
        public void OnControl(SnowUiView view,SnowUiElement e)
        {
            if(EditorRunningChecks||UiInputBlocked||IsMoving||!e.gameObject.activeInHierarchy)return;ClickSound();if(UpgradeControl(view,e))return;string n=e.sourceName;string k=view.key;
            if(k=="debugLevels"){DebugControl(n);return;}
            if(k=="win"&&(n=="Button / Next Level"||n=="Button / Home")){ClaimWin(n=="Button / Home");return;}
            if(k=="boosterUnlock"){DismissBoosterUnlock();return;}
            if(k=="custom"){if(n=="Button / Restart"){var action=customAction;customAction=null;RemoveModal();action?.Invoke();}else{customAction=null;Back();}return;}
            if(n.StartsWith("Tab /")){string destination=n.Contains("Cửa")?"shop":n.Contains("Hành")?"journey":"home";if(destination!=ScreenKey)ShowScreen(destination);return;}
            if(n=="Resource / Tim"){Open(Profile.hearts==0?"livesEmpty":"livesInfo");return;}
            if(n=="Resource / Xu"){ShowScreen("shop");return;}
            if(n.StartsWith("Thẻ nhân vật /")){OpenCharacter(int.Parse(n.Substring(n.Length-1)));return;}
            if(n.StartsWith("Quốc gia /")){OpenJourneyCountry(n);return;}
            if(n.StartsWith("Récompense /")){ShowJapanReward();return;}
            if(n=="Button / Chọn nhân vật"){OpenCharacter(Profile.selectedCharacter);return;}
            if(n=="Button / Cài đặt"){settingsDraft=new[]{Profile.music,Profile.sound,Profile.vibration,Profile.reducedMotion};Open("settingsOverlay");return;}
            if(n.StartsWith("Toggle /")){int i=Array.IndexOf(modal.Elements.Where(a=>a.sourceName.StartsWith("Toggle /")).ToArray(),e);
                if(Commit(p=>{if(i==0)p.music=!p.music;else if(i==1)p.sound=!p.sound;else if(i==2)p.vibration=!p.vibration;else if(i==3)p.reducedMotion=!p.reducedMotion;}))RefreshSwitches();return;}
            if(n=="Button / Save"){Back();return;}
            if(n.StartsWith("Button / Chơi")){if(CatalogComplete)ShowScreen("journey");else StartLevel(LevelCatalog.AvailableAtOrBefore(Profile.currentLevel));return;}
            if(k=="game")
            {
                if(e.sourceId=="285:65")RequestLeave("home");else if(e.sourceId=="285:67")Open("pause");else if(e.sourceId=="285:121")UseBooster(0);else if(e.sourceId=="285:123")UseBooster(1);else if(e.sourceId=="285:125")UseBooster(2);return;
            }
            if(k=="shop")
            {
                if(e.sourceId=="295:146")ConfirmBoosterPurchase(0);else if(e.sourceId=="295:168")ConfirmBoosterPurchase(1);else if(e.sourceId=="295:191")ConfirmBoosterPurchase(2);
                else if(e.sourceId=="295:320"){if(Profile.hearts==0)Open("livesEmpty");else Open("livesInfo");}
                else {purchase=e.sourceId=="295:133"?"bundle":e.sourceId=="295:256"?"coins300":"coins1000";Open(purchase);}return;
            }
            if(n=="Button / Đang chọn")
            {
                if(Profile.selectedCharacter==candidate)return;
                if(Profile.owned[candidate]){Commit(p=>p.selectedCharacter=candidate);OpenCharacter(candidate);Refresh();}
                else{purchaseCharacter=candidate;Open(candidate==1?"unlockRabbit":"unlockSeal");}return;
            }
            if(n=="Button / Close"||n=="Button / Cancel"||n=="Button / Resume"||n=="Button / Got It"||n=="Button / Continue"||n=="Button / Later"){Back();return;}
            if(n=="Button / Home"){if(k=="pause")RequestLeave("home");else Leave();return;}
            if(n=="Button / Leave"){Leave();return;}
            if(n=="Button / Restart"){if(k=="restart"){if(Profile.hearts==0)Open("livesEmpty");else StartLevel(Session.Run.levelId);}else Open("restart");return;}
            if(n=="Button / Next Level"){NextLevel();return;}
            if(n=="Button / Use Booster"){if(!Profile.unlocked.Any(x=>x))Leave();else Back();return;}
            if(n=="Button / Buy 5 lives"){Refill();return;}
            if(n=="Button / Watch ad"){WatchRewardedAd();return;}
            if(n=="Button / Claim")
            {
                RemoveModal();back.Clear();
                if(k=="adReward"&&ScreenKey=="game"&&Session.Run!=null){if(Session.Stuck)StartLevel(Session.Run.levelId);else if(Session.Won)NextLevel();}
                return;
            }
            if(n.StartsWith("Button / Confirm")){Simple("COMING SOON","Real-money purchases are not enabled yet.\nEarn coins by completing levels.","Back to shop",()=>ShowScreen("shop"));return;}
            if(n=="Button / Unlock")
            {
                int cost=purchaseCharacter==1?100:140;if(Profile.coins<cost){Open("notEnoughCoins");return;}
                if(!Profile.owned[purchaseCharacter]){if(!Commit(p=>{p.coins-=cost;p.owned[purchaseCharacter]=true;}))return;SnowAnalytics.Spend(purchaseCharacter==1?"character_rabbit":"character_seal",cost);}back.Clear();Open(purchaseCharacter==1?"rabbitUnlocked":"sealUnlocked",false);return;
            }
            if(n=="Button / Select Now"){if(!Commit(p=>p.selectedCharacter=purchaseCharacter))return;RemoveModal();back.Clear();Refresh();return;}
            if(n.Contains("Shop")||n.Contains("Get Coins")){if(ScreenKey=="game"&&Session.Run!=null&&!Session.Won)RequestLeave("shop");else ShowScreen("shop");return;}
            Back();
        }
        Action customAction;
        void Simple(string title,string body,string action,Action callback)
        {
            CancelBoardActions();RemoveModal();back.Clear();modal=CreateView("restart");modal.key="custom";customAction=callback;LayoutRuntimeDialog(300,360);
            PlaceRuntimeElement("395:2793",176,360,78,72);PlaceRuntimeElement("395:2794",52,444,326,84);PlaceRuntimeElement("395:2795",51,550,157,64);PlaceRuntimeElement("395:2796",222,550,157,64);
            modal.Find("395:2794").GetComponent<TMP_Text>().enableWordWrapping=true;
            modal.Text("395:2788",title);modal.Text("395:2794",body);modal.ReplaceText("Restart",action);
            var text=modal.Find("395:2788");if(text){var t=text.GetComponent<TMP_Text>();t.enableAutoSizing=true;t.fontSizeMin=19;t.fontSizeMax=32;}
            Refresh();StartCoroutine(FadeModal(modal));
        }
        static void SmallButton(Transform parent,string text,float x,float y,float w,float h,Action action)
        {
            var im=SnowRoundedGraphic.Make(parent,text,x,y,w,h,new Color(.87f,.98f,1),new Color(.56f,.85f,.96f),18);im.raycastTarget=true;var b=im.gameObject.AddComponent<Button>();b.targetGraphic=im;b.onClick.AddListener(()=>action());SnowUiView.Label(im.transform,text,4,0,w-8,h,19,new Color(.06f,.15f,.36f));
        }
        public void Message(string message)
        {
            if(string.IsNullOrWhiteSpace(message))return;if(toastRoutine!=null)StopCoroutine(toastRoutine);if(toast)Destroy(toast);toastRoutine=StartCoroutine(Toast(message));
        }
        IEnumerator Toast(string message)
        {
            float y=canvasRoot.rect.height-(ScreenKey=="game"?190:204);float h=ScreenKey=="game"?48:65;var im=SnowRoundedGraphic.Make(canvasRoot,"Message",20,y,390,h,new Color(1,.99f,.95f),new Color(.95f,.98f,1),18);im.stroke=new Color(.65f,.92f,1);im.weight=1.5f;toast=im.gameObject;var t=SnowUiView.Label(im.transform,message,15,3,360,h-6,16,new Color(.06f,.15f,.36f));t.enableWordWrapping=true;yield return new WaitForSecondsRealtime(2.7f);if(toast)Destroy(toast);toast=null;
        }
    }
}
