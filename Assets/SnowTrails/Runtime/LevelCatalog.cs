using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace SnowTrails
{
    [Serializable] public sealed class LevelRecord
    {
        public int id;
        public string name,lesson,tutorial,difficulty,solution;
        public string[] rows;
    }
    public static class LevelCatalog
    {
        static List<LevelData> all;
        public static IReadOnlyList<LevelData> All => all ?? (all=Create());
        #if UNITY_EDITOR
        public static string CheckPackPath;
        public static void ResetForChecks(){all=null;}
        #endif
        public static string LocalPackPath{get{
            #if UNITY_EDITOR
            if(CheckPackPath!=null)return CheckPackPath;
            #endif
            return Path.Combine(Application.persistentDataPath,"Levels","levels.json");
        }}
        public static LevelData Get(int id)
        {var level=All.FirstOrDefault(l=>l.id==id);if(level==null)throw new ArgumentOutOfRangeException(nameof(id),"Level data is not available.");return level;}
        public static bool Contains(int id){return id>0&&All.Any(l=>l.id==id);}
        public static int AvailableAtOrBefore(int id){return All.Where(l=>l.id<=id).Select(l=>l.id).DefaultIfEmpty(All[0].id).Max();}
        public static LevelData FromRecord(LevelRecord record)
        {
            if(record==null||record.id<1||record.id==int.MaxValue||string.IsNullOrWhiteSpace(record.name))throw new InvalidOperationException("Each level needs a positive ID and a name.");
            var rows=record.rows;if(rows==null||rows.Length<2||rows.Length>6||rows[0]==null||rows[0].Length<2||rows[0].Length>6)throw new InvalidOperationException("Grid must be between 2x2 and 6x6 in level "+record.id);
            var l=new LevelData{id=record.id,width=rows[0].Length,height=rows.Length,lesson=record.lesson,chapter="japan",name=record.name,tutorial=record.tutorial,difficulty=record.difficulty,solution=record.solution};
            l.cells=new Terrain[l.Count];l.arrows=new int[l.Count];int starts=0,homes=0;
            for(int y=0;y<l.height;y++)
            {
                if(rows[y]==null||rows[y].Length!=l.width)throw new InvalidOperationException("Unequal rows in level "+l.id);
                for(int x=0;x<l.width;x++)
                {
                    int i=y*l.width+x;char c=rows[y][x];if("SFH.#~O^v<>".IndexOf(c)<0)throw new InvalidOperationException("Unknown tile "+c);
                    l.arrows[i]=-1;l.cells[i]=c=='#'?Terrain.Rock:c=='~'?Terrain.Void:c=='H'?Terrain.Home:Terrain.Ice;
                    if(c=='S'){l.start=i;starts++;}if(c=='H'){l.goal=i;homes++;}if(c=='F')l.food|=Bits.At(i);if(c=='O')l.balls|=Bits.At(i);
                    if(c=='^')l.arrows[i]=(int)Direction.Up;if(c=='v')l.arrows[i]=(int)Direction.Down;if(c=='<')l.arrows[i]=(int)Direction.Left;if(c=='>')l.arrows[i]=(int)Direction.Right;
                }
            }
            if(starts!=1||homes!=1)throw new InvalidOperationException("Each level needs one start and one home.");l.Validate();return l;
        }
        static List<LevelData> Create()
        {
            var file=Resources.Load<TextAsset>("SnowTrails/levels");if(!file)throw new InvalidOperationException("Missing level catalog.");
            var records=JsonConvert.DeserializeObject<List<LevelRecord>>(file.text);var result=new List<LevelData>();
            foreach(var record in records){if(record.id!=result.Count+1)throw new InvalidOperationException("Level IDs must be sequential.");result.Add(FromRecord(record));}
            if(File.Exists(LocalPackPath))try{result=Merge(result,File.ReadAllText(LocalPackPath));}catch(Exception e){Debug.LogWarning("Local level pack ignored: "+e.Message);}
            return result;
        }
        static List<LevelData> Merge(IEnumerable<LevelData> baseLevels,string json)
        {
            if(json!=null)json=json.TrimStart('\uFEFF');
            if(string.IsNullOrWhiteSpace(json)||json.Length>8*1024*1024)throw new InvalidDataException("Empty or oversized level pack.");
            var token=JToken.Parse(json);if(token.Type!=JTokenType.Array){if((int?)token["schema"]!=1)throw new InvalidDataException("Unsupported level pack schema.");token=token["levels"];}
            if(token==null||token.Type!=JTokenType.Array||!token.Any())throw new InvalidDataException("The pack contains no levels.");
            var records=token.ToObject<List<LevelRecord>>();var map=baseLevels.ToDictionary(l=>l.id);var seen=new HashSet<int>();
            foreach(var record in records)
            {
                var level=FromRecord(record);if(!seen.Add(level.id))throw new InvalidDataException("Duplicate level ID: "+level.id);
                if(!string.IsNullOrEmpty(level.solution))
                {
                    var state=level.Initial();foreach(char step in level.solution){int direction="UDLR".IndexOf(step);if(direction<0)throw new InvalidDataException("Invalid solution in "+level.name);var move=SnowRules.TryMove(level,state,(Direction)direction);if(!move.valid)throw new InvalidDataException("Blocked solution in "+level.name);state=move.next;}
                    if(state.food!=0||state.player!=level.goal)throw new InvalidDataException("Incomplete solution in "+level.name);
                }
                map[level.id]=level;
            }
            return map.Values.OrderBy(l=>l.id).ToList();
        }
        public static bool RefreshForId(int id,out string error)
        {
            try{var next=File.Exists(LocalPackPath)?Merge(All,File.ReadAllText(LocalPackPath)):All.ToList();if(!next.Any(l=>l.id==id)){error="Level not found: Lv"+id;return false;}all=next;error=null;return true;}catch(Exception e){error="Cannot load level pack: "+e.Message;return false;}
        }
        public static bool ImportPack(string json,out string error)
        {
            try
            {
                if(json!=null)json=json.TrimStart('\uFEFF');
                var merged=Merge(All,json);var folder=Path.GetDirectoryName(LocalPackPath);Directory.CreateDirectory(folder);
                // Save a self-contained snapshot, so later imports do not drop earlier custom IDs.
                var previous=File.Exists(LocalPackPath)?File.ReadAllText(LocalPackPath):null;
                JArray incoming=JToken.Parse(json) as JArray??(JArray)JToken.Parse(json)["levels"];
                var records=new Dictionary<int,JToken>();if(previous!=null){var old=JToken.Parse(previous);var entries=old as JArray??(JArray)old["levels"];foreach(var row in entries)records[(int)row["id"]]=row;}
                foreach(var row in incoming)records[(int)row["id"]]=row;
                var pack=new JObject(new JProperty("schema",1),new JProperty("levels",new JArray(records.OrderBy(p=>p.Key).Select(p=>p.Value))));
                string temp=LocalPackPath+".tmp";File.WriteAllText(temp,pack.ToString());if(File.Exists(LocalPackPath))File.Replace(temp,LocalPackPath,LocalPackPath+".bak");else File.Move(temp,LocalPackPath);
                all=merged;error=null;return true;
            }catch(Exception e){error="Import failed: "+e.Message;return false;}
        }
    }
}
