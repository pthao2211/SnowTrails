using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace SnowTrails
{
    [Serializable] public sealed class SnowProfile
    {
        public int schema=1, coins, hearts=5, currentLevel=1, selectedCharacter;
        public int[] stock={0,0,0};
        public bool[] owned={true,false,false}, unlocked={false,false,false};
        public List<int> completed=new List<int>();
        public List<string> tutorials=new List<string>();
        public List<string> receipts=new List<string>();
        public bool music=true,sound=true,vibration=true,reducedMotion;
        public float volume=.75f;
        public int lifeAdDay,lifeAdsUsed;
        // UTC ticks of the last local save; used to pick the newer wallet when merging with the cloud copy.
        public long savedTicks;
        public void SyncLifeAdDay(DateTime localNow)
        {
            int day=localNow.Year*10000+localNow.Month*100+localNow.Day;
            if(day>lifeAdDay){lifeAdDay=day;lifeAdsUsed=0;}
            lifeAdsUsed=Mathf.Clamp(lifeAdsUsed,0,SnowLifeEconomy.DailyLifeAdLimit);
        }
        public int LifeAdsRemaining(DateTime localNow){SyncLifeAdDay(localNow);return SnowLifeEconomy.DailyLifeAdLimit-lifeAdsUsed;}
        public long nextHeartTicks;
        public RunSave checkpoint;
        public bool japanReward, tutorialSeen;
        public void SyncHearts(DateTime utc)
        {
            hearts=Mathf.Clamp(hearts,0,5);
            if(hearts>=5){nextHeartTicks=0;return;}
            if(nextHeartTicks==0){nextHeartTicks=utc.AddMinutes(SnowTuning.HeartRefillMinutes).Ticks;return;}
            if(utc.Ticks<nextHeartTicks)return;
            long period=TimeSpan.FromMinutes(SnowTuning.HeartRefillMinutes).Ticks,periods=1+(utc.Ticks-nextHeartTicks)/period;
            hearts=Math.Min(5,hearts+(int)Math.Min(5,periods));
            nextHeartTicks=hearts==5?0:nextHeartTicks+periods*period;
        }
        public string Timer(DateTime now)
        {SyncHearts(now);if(hearts==5)return "5/5";var t=TimeSpan.FromTicks(Math.Max(0,nextHeartTicks-now.Ticks));return ((int)t.TotalMinutes).ToString("00")+":"+t.Seconds.ToString("00");}
        public void LoseHeart(DateTime now)
        {SyncHearts(now);bool full=hearts==5;if(hearts>0)hearts--;if(full)nextHeartTicks=now.AddMinutes(SnowTuning.HeartRefillMinutes).Ticks;}
    }
    [Serializable] public sealed class RunSave
    {
        public string runId;
        public int levelId,character;
        public BoardState board;
        public List<BoardState> history=new List<BoardState>();
        public bool stuckCharged,won,lifeSpent;
        public List<Direction> hint;
        public int hintCursor;
    }
    public sealed class ProfileStore
    {
        public SnowProfile Data {get;private set;}
        public string Path {get;}
        public bool RecoveredBackup {get;private set;}
        public event Action Saved;
        public ProfileStore(string path=null)
        {
            Path=path??System.IO.Path.Combine(Application.persistentDataPath,"snow-trails-v1.json");
            if(File.Exists(Path)) {try{Data=Read(Path);}catch{if(File.Exists(Path+".bak")){Data=Read(Path+".bak");RecoveredBackup=true;}else throw new IOException("Snow Trails save could not be read. The original save was kept.");}}
            else Data=new SnowProfile();
            Validate(Data);if(Data.tutorials==null)Data.tutorials=new List<string>();Data.SyncHearts(DateTime.UtcNow);
        }
        static SnowProfile Read(string path){var p=JsonConvert.DeserializeObject<SnowProfile>(File.ReadAllText(path));Validate(p);return p;}
        static void Validate(SnowProfile p)
        {
            if(p!=null)p.volume=float.IsNaN(p.volume)||float.IsInfinity(p.volume)?.75f:Mathf.Clamp01(p.volume);
            if(p==null||p.schema!=1||p.coins<0||p.hearts<0||p.hearts>5||p.stock==null||p.stock.Length!=3||p.owned==null||p.owned.Length!=3||p.unlocked==null||p.unlocked.Length!=3||p.selectedCharacter<0||p.selectedCharacter>2||!p.owned[p.selectedCharacter]||p.currentLevel<1||p.completed==null||p.receipts==null)throw new InvalidDataException("Invalid Snow Trails profile");
            foreach(int n in p.stock)if(n<0)throw new InvalidDataException("Invalid stock");
        }
        public void Save()
        {
            Validate(Data);Data.savedTicks=DateTime.UtcNow.Ticks;Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            string temp=Path+".tmp";File.WriteAllText(temp,JsonConvert.SerializeObject(Data,Formatting.Indented));
            if(File.Exists(Path))File.Replace(temp,Path,Path+".bak");else File.Move(temp,Path);
            try{Saved?.Invoke();}catch(Exception e){Debug.LogException(e);}
        }
        public bool Commit(Action<SnowProfile> edit,out string error)
        {
            string before=JsonConvert.SerializeObject(Data);try{edit(Data);Save();error=null;return true;}catch(Exception e){Data=JsonConvert.DeserializeObject<SnowProfile>(before);error=e.Message;return false;}
        }
    }
    public sealed class SnowSession
    {
        readonly ProfileStore store;
        public RunSave Run {get;private set;}
        LevelData activeLevel;
        public LevelData Level=>activeLevel??LevelCatalog.Get(Run.levelId);
        public BoardState Board=>Run.board;
        public bool Won=>Run!=null&&Run.won;
        public bool Stuck=>Run!=null&&!Run.won&&!SnowRules.CanMove(Level,Board);
        public SnowSession(ProfileStore store){this.store=store;Run=null;if(store.Data.checkpoint!=null){string error;if(!store.Commit(p=>p.checkpoint=null,out error))throw new IOException(error);}}
        bool Commit(Action<SnowProfile> action,out string error)
        {bool ok=store.Commit(action,out error);Run=store.Data.checkpoint;return ok;}
        public bool Start(int level,out string error)
        {
            if(!LevelCatalog.Contains(level)||level>store.Data.currentLevel){error="More adventures are coming soon.";return false;}
            var definition=LevelCatalog.Get(level);
            bool ok=Commit(p=>{p.SyncHearts(DateTime.UtcNow);if(p.hearts==0)throw new InvalidOperationException("No lives for a new attempt.");
                int[] thresholds={2,4,6},grants={3,2,1};for(int i=0;i<3;i++)if(level>=thresholds[i]&&!p.unlocked[i]){p.unlocked[i]=true;p.stock[i]+=grants[i];}
                p.checkpoint=new RunSave{runId=Guid.NewGuid().ToString("N"),levelId=level,character=p.selectedCharacter,board=definition.Initial()};},out error);
            if(ok){activeLevel=definition;SnowAnalytics.LevelStart(level,store.Data.hearts);}return ok;
        }
        static void UpdateStuck(SnowProfile p,RunSave run,LevelData level)
        {bool stuck=!run.won&&!SnowRules.CanMove(level,run.board);if(stuck&&!run.stuckCharged){var now=DateTime.UtcNow;p.SyncHearts(now);int before=p.hearts;p.LoseHeart(now);if(p.hearts<before)run.lifeSpent=true;run.stuckCharged=true;}else if(!stuck)run.stuckCharged=false;}
        public bool Move(Direction direction,out MoveResult result,out string error)
        {
            result=default(MoveResult);error=null;if(Run==null||Won)return false;
            result=SnowRules.TryMove(Level,Board,direction);if(!result.valid)return false;
            var next=result;int levelId=Run.levelId;bool firstClear=next.won&&!store.Data.completed.Contains(levelId),wasCharged=Run.stuckCharged;
            bool ok=Commit(p=>{var r=p.checkpoint;r.history.Add(r.board);
                if(r.hint!=null && r.hintCursor<r.hint.Count && r.hint[r.hintCursor]==direction)r.hintCursor++;else r.hint=null;
                r.board=next.next;
                if(next.won){r.won=true;r.hint=null;if(!p.completed.Contains(r.levelId)){p.completed.Add(r.levelId);p.coins+=SnowTuning.LevelClearCoins;}string key="win:"+r.runId;if(!p.receipts.Contains(key))p.receipts.Add(key);p.currentLevel=Math.Max(p.currentLevel,r.levelId+1);}
                UpdateStuck(p,r,Level);},out error);
            if(ok&&next.won){SnowAnalytics.LevelWin(levelId,Run.history.Count,firstClear);if(firstClear)SnowAnalytics.Earn("level_clear",SnowTuning.LevelClearCoins);}else LogStuck(ok,levelId,wasCharged);
            return ok;
        }
        void LogStuck(bool ok,int levelId,bool wasCharged){if(ok&&Run!=null&&Run.stuckCharged&&!wasCharged)SnowAnalytics.LevelLose(levelId,Run.history.Count,"stuck");}
        bool AfterBooster(bool ok,int booster,int levelId,bool wasCharged){if(ok){SnowAnalytics.BoosterUse(booster,levelId);LogStuck(ok,levelId,wasCharged);}return ok;}
        public bool Undo(out string error)
        {
            error=null;if(Run==null||Won||Run.history.Count==0){error="There is no move to undo.";return false;}
            int levelId=Run.levelId;bool wasCharged=Run.stuckCharged;
            return AfterBooster(Commit(p=>{if(!p.unlocked[0]||p.stock[0]<=0)throw new InvalidOperationException("No Undo available.");p.stock[0]--;var r=p.checkpoint;r.board=r.history[r.history.Count-1];r.history.RemoveAt(r.history.Count-1);r.hint=null;UpdateStuck(p,r,Level);},out error),0,levelId,wasCharged);
        }
        public bool Repair(int cell,out string error)
        {
            error=null;BoardState repaired;
            if(Run==null||Won||!SnowRules.TryRepair(Level,Board,cell,out repaired)){error="Choose an adjacent empty tile.";return false;}
            int levelId=Run.levelId;bool wasCharged=Run.stuckCharged;
            return AfterBooster(Commit(p=>{if(!p.unlocked[1]||p.stock[1]<=0)throw new InvalidOperationException("No Repair Ice available.");p.stock[1]--;p.checkpoint.board=repaired;p.checkpoint.hint=null;UpdateStuck(p,p.checkpoint,Level);},out error),1,levelId,wasCharged);
        }
        public bool ApplyHint(List<Direction> path,BoardState requested,out string error)
        {
            error=null;if(Run==null||Won||path==null||!Same(Board,requested)){error="The board changed. Please try again.";return false;}
            var state=Board;foreach(var d in path){var move=SnowRules.TryMove(Level,state,d);if(!move.valid){error="This route is no longer valid.";return false;}state=move.next;}
            if(state.player!=Level.goal||state.food!=0){error="No complete route was found.";return false;}
            int levelId=Run.levelId;
            return AfterBooster(Commit(p=>{if(!p.unlocked[2]||p.stock[2]<=0)throw new InvalidOperationException("No Hint available.");p.stock[2]--;p.checkpoint.hint=new List<Direction>(path);p.checkpoint.hintCursor=0;},out error),2,levelId,true);
        }
        public static bool Same(BoardState a,BoardState b)=>a.player==b.player&&a.melted==b.melted&&a.food==b.food&&a.balls==b.balls;
        // Confirming Home forfeits an unfinished attempt. A previously charged loss is not charged again.
        public bool Abandon(out string error)
        {
            var before=Run;bool quit=before!=null&&!before.won&&!before.stuckCharged;int levelId=quit?before.levelId:0,moves=quit?before.history.Count:0;
            bool ok=Commit(p=>{
                var run=p.checkpoint;
                if(run!=null&&!run.won&&!run.lifeSpent&&!run.stuckCharged)p.LoseHeart(DateTime.UtcNow);
                p.checkpoint=null;
            },out error);
            if(ok&&quit)SnowAnalytics.LevelLose(levelId,moves,"quit");
            return ok;
        }
    }
}
