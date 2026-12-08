using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using SnowTrails;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class SnowTrailsUiChecks
{
    static int count;
    static void Check(bool value,string reason){count++;if(!value)throw new Exception("Life UI check failed: "+reason);}
    static void Set(SnowGame game,string name,object value){typeof(SnowGame).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(game,value);}
    static SnowUiView Modal(SnowGame game){return (SnowUiView)typeof(SnowGame).GetField("modal",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(game);}
    static string Text(SnowUiView view,string id){return view.Find(id).GetComponent<TMP_Text>().text;}
    public static object Run()
    {
        count=0;string file=Path.Combine(Application.temporaryCachePath,"snow-ui-check-"+Guid.NewGuid().ToString("N")+".json");
        var root=new GameObject("Snow Trails isolated UI checks");var game=root.AddComponent<SnowGame>();game.enabled=false;
        try
        {
            var store=new ProfileStore(file);var session=new SnowSession(store);Set(game,"store",store);game.GetType().GetProperty("Session").GetSetMethod(true).Invoke(game,new object[]{session});
            var models=JsonConvert.DeserializeObject<List<UiModel>>(Resources.Load<TextAsset>("SnowTrails/ui-scenes").text).ToDictionary(m=>m.key);Set(game,"models",models);
            var holder=SnowUiView.Rect(root.transform,"Test canvas",0,0,430,932);Set(game,"canvasRoot",holder);game.ShowScreen("home");string error;
            for(int hearts=0;hearts<=5;hearts++)
            {
                int expected=hearts;store.Commit(p=>{p.hearts=expected;p.nextHeartTicks=expected==5?0:DateTime.UtcNow.AddMinutes(30).Ticks;},out error);
                game.Open("livesInfo",false);var modal=Modal(game);
                Check(game.ModalKey==(expected==0?"livesEmpty":"livesInfo"),"Popup matches full/refill state "+expected);
                string timer=Text(modal,expected==0?"395:2951":"395:3004");Check(expected==5?timer=="Lives are full":timer.Contains("29:"),"Timer/full status matches real hearts "+expected);
                var icons=modal.Elements.Where(e=>e.sourceName=="Icon / Heart · shared").Select(e=>e.GetComponent<Image>()).ToArray();Check(icons.Length==5,"Five life slots");Check(icons.Count(i=>i.enabled&&i.sprite.name=="figma-96a6ef4c")==expected,"Filled hearts match count "+expected);
                Check(store.Data.hearts==expected,"Opening or refreshing a popup never consumes a life");
            }
            foreach(int before in new[]{5,4,1})
            {
                store.Commit(p=>{p.hearts=before;p.nextHeartTicks=before==5?0:DateTime.UtcNow.AddMinutes(30).Ticks;},out error);Check(session.Start(1,out error),"Start new loss test");
                MoveResult move;foreach(var d in new[]{Direction.Down,Direction.Down,Direction.Right,Direction.Right,Direction.Up,Direction.Up,Direction.Left})session.Move(d,out move,out error);
                Check(store.Data.hearts==before-1,"Loss is exactly "+before+" to "+(before-1));game.ShowScreen("game");game.Open(store.Data.hearts==0?"livesEmpty":"stuck",false);
                Check(game.ModalKey==(before==1?"livesEmpty":"stuck"),"Refill appears only at zero");if(before>1)Check(Modal(game).GetComponentsInChildren<TMP_Text>().Any(t=>t.text=="No safe moves left."),"Lose shows approved no-moves message");
                for(int i=0;i<3;i++)game.Refresh();Check(store.Data.hearts==before-1,"Repeated UI refresh cannot charge another life");
            }
            return new {passed=true,assertions=count,covered="all heart values 0–5; timer/full; 5→4, 4→3, 1→0; zero-life routing; no repeated charge",isolatedSave=true};
        }
        finally{UnityEngine.Object.DestroyImmediate(root);foreach(var path in new[]{file,file+".bak",file+".tmp"})if(File.Exists(path))File.Delete(path);}
    }
    [MenuItem("Snow Trails/Run life UI checks")]
    static void Menu(){Debug.Log(JsonConvert.SerializeObject(Run()));}
}
