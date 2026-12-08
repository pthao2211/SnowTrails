using System.Linq;
using SnowTrails;
using UnityEditor;
using UnityEngine;

public sealed class SnowTrailsPlaytestWindow:EditorWindow
{
    int selected=1,character;
    Vector2 scroll;
    [MenuItem("Snow Trails/15 Level Playtest")]
    public static void ShowWindow(){var w=GetWindow<SnowTrailsPlaytestWindow>("Snow Trails · Playtest");w.minSize=new Vector2(330,420);w.Show();}
    [InitializeOnLoadMethod]
    static void Install(){EditorApplication.playModeStateChanged-=OnPlayChanged;EditorApplication.playModeStateChanged+=OnPlayChanged;}
    static void OnPlayChanged(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetInt("SnowTrails.PendingPreview",0)>0){EditorApplication.update-=WaitForGame;EditorApplication.update+=WaitForGame;}}
    static void WaitForGame()
    {
        if(!EditorApplication.isPlaying){EditorApplication.update-=WaitForGame;return;}var game=Object.FindObjectOfType<SnowGame>();if(!game||!game.Ready)return;
        int level=SessionState.GetInt("SnowTrails.PendingPreview",0);SessionState.SetInt("SnowTrails.PendingPreview",0);EditorApplication.update-=WaitForGame;if(level>0)game.PreviewLevel(level,SessionState.GetInt("SnowTrails.PreviewCharacter",0));
    }
    void Preview(int level)
    {
        selected=level;if(EditorApplication.isPlaying){var game=Object.FindObjectOfType<SnowGame>();if(game&&game.Ready&&!game.EditorRunningChecks)game.PreviewLevel(level,character);return;}
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!="Assets/SnowTrails/Scenes/SnowTrails.unity"){if(scene.isDirty)UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,"Assets/SnowTrails/Scenes/Scene-before-playtest.unity",true);UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/SnowTrails/Scenes/SnowTrails.unity");}
        SessionState.SetInt("SnowTrails.PendingPreview",level);SessionState.SetInt("SnowTrails.PreviewCharacter",character);EditorApplication.EnterPlaymode();
    }
    void OnGUI()
    {
        EditorGUILayout.LabelField("Japan · 15 level playtest",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Preview any level using a separate test save (5 lives, test coins). Your real progress is preserved. Difficulty is still a draft.",MessageType.Info);
        character=EditorGUILayout.Popup("Character",character,new[]{"Penguin","Snow Rabbit","Seal"});
        var levels=LevelCatalog.All;selected=EditorGUILayout.IntSlider("Selected level",selected,1,levels.Count);
        using(new EditorGUI.DisabledScope(EditorApplication.isCompiling))if(GUILayout.Button("Preview Level "+selected.ToString("00"),GUILayout.Height(34)))Preview(selected);
        if(EditorApplication.isPlaying){var game=Object.FindObjectOfType<SnowGame>();if(game&&game.IsEditorPreview&&GUILayout.Button("Return to player save"))game.EndPreview();}
        scroll=EditorGUILayout.BeginScrollView(scroll);
        foreach(var level in levels)
        {
            EditorGUILayout.BeginHorizontal();GUILayout.Label(level.id.ToString("00"),GUILayout.Width(24));
            if(GUILayout.Button(level.name,GUILayout.Height(27)))Preview(level.id);
            GUILayout.Label(level.width+"×"+level.height+" · "+level.TotalFood+" food",GUILayout.Width(85));GUILayout.Label(level.difficulty,GUILayout.Width(50));EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
        if(GUILayout.Button("Validate all 15 levels"))Debug.Log(Newtonsoft.Json.JsonConvert.SerializeObject(SnowTrailsCatalogChecks.Run()));
        EditorGUILayout.LabelField("Edit maps: Resources/SnowTrails/levels.json",EditorStyles.miniLabel);
    }
}
