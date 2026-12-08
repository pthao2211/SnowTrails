using SnowTrails;
using UnityEditor;

/// <summary>Turns the DEBUG button on or off in the Editor only. APK builds are not affected.</summary>
public static class SnowTrailsDebugToggle
{
    const string MenuPath="Snow Trails/Show Debug Button in Editor";
    [MenuItem(MenuPath)]
    static void Toggle()
    {
        bool show=!EditorPrefs.GetBool(SnowGame.ShowDebugInEditorKey,false);
        EditorPrefs.SetBool(SnowGame.ShowDebugInEditorKey,show);
        var game=UnityEngine.Object.FindObjectOfType<SnowGame>();
        if(EditorApplication.isPlaying&&game&&game.Ready&&game.ScreenKey!="game")game.ShowScreen(game.ScreenKey);
    }
    [MenuItem(MenuPath,true)]
    static bool Validate(){UnityEditor.Menu.SetChecked(MenuPath,EditorPrefs.GetBool(SnowGame.ShowDebugInEditorKey,false));return true;}
}
