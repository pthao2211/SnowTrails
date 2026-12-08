using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using SnowTrails;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

public static class SnowTrailsSetup
{
    [MenuItem("Snow Trails/Prepare UI assets and scene")]
    public static void Prepare()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before preparing assets.");
        foreach(string path in Directory.GetFiles("Assets/SnowTrails/Resources/SnowTrails","*.png",SearchOption.AllDirectories))
        {
            var importer=AssetImporter.GetAtPath(path.Replace('\\','/')) as TextureImporter;if(!importer)continue;
            if(importer.textureType==TextureImporterType.Sprite && !importer.mipmapEnabled && importer.textureCompression==TextureImporterCompression.Uncompressed && importer.maxTextureSize==4096)continue;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=4096;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.sRGBTexture=true;importer.SaveAndReimport();
        }
        string essentials="Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage";
        if(!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))AssetDatabase.ImportPackage(essentials,false);
        string fontPath="Assets/SnowTrails/Resources/SnowTrails/NunitoBlack.asset";
        if(!AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath))
        {
            var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/SnowTrails/Fonts/Nunito-Black.ttf");
            var asset=TMP_FontAsset.CreateFontAsset(font,90,9,GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);
            asset.name="Nunito Black · Snow Trails";asset.atlasTextures[0].name="NunitoBlack Atlas";asset.material.name="NunitoBlack Material";
            asset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 ·!?+–—/.,:'₫→↑↓←");
            AssetDatabase.CreateAsset(asset,fontPath);AssetDatabase.AddObjectToAsset(asset.atlasTextures[0],asset);AssetDatabase.AddObjectToAsset(asset.material,asset);
        }
        AssetDatabase.SaveAssets();
        PlayerSettings.companyName="Snow Trails Student Project";PlayerSettings.productName="Snow Trails";
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;PlayerSettings.allowedAutorotateToLandscapeLeft=false;PlayerSettings.allowedAutorotateToLandscapeRight=false;
        PlayerSettings.colorSpace=ColorSpace.Gamma;PlayerSettings.defaultScreenWidth=430;PlayerSettings.defaultScreenHeight=932;
        CreateMainScene();ConfigureGameView();Debug.Log("Snow Trails is ready. Open Assets/SnowTrails/Scenes/SnowTrails.unity and press Play.");
    }
    public static void CreateMainScene()
    {
        var old=SceneManager.GetActiveScene();if(old.isDirty)throw new InvalidOperationException("The active scene has unsaved work. Save it before preparing the game.");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));camera.tag="MainCamera";var cam=camera.GetComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.03f,.64f,1);cam.orthographic=true;
        new GameObject("Snow Trails",typeof(SnowGame));Directory.CreateDirectory("Assets/SnowTrails/Scenes");
        EditorSceneManager.SaveScene(scene,"Assets/SnowTrails/Scenes/SnowTrails.unity");EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scene.path,true)};
    }
    [MenuItem("Snow Trails/Portrait Game view")]
    public static void ConfigureGameView()
    {
        var assembly=typeof(Editor).Assembly;var sizesType=assembly.GetType("UnityEditor.GameViewSizes");var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var sizes=singleton.GetProperty("instance",BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null,null);
        var group=sizesType.GetMethod("GetGroup").Invoke(sizes,new object[]{GameViewSizeGroupType.Standalone});
        var groupType=group.GetType();int builtin=(int)groupType.GetMethod("GetBuiltinCount").Invoke(group,null);int custom=(int)groupType.GetMethod("GetCustomCount").Invoke(group,null);int selected=-1;
        var get=groupType.GetMethod("GetGameViewSize");
        for(int i=0;i<builtin+custom;i++){var size=get.Invoke(group,new object[]{i});var type=size.GetType();if((int)type.GetProperty("width").GetValue(size,null)==430&&(int)type.GetProperty("height").GetValue(size,null)==932){selected=i;break;}}
        if(selected<0){var sizeType=assembly.GetType("UnityEditor.GameViewSize");var enumType=assembly.GetType("UnityEditor.GameViewSizeType");var ctor=sizeType.GetConstructor(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new[]{enumType,typeof(int),typeof(int),typeof(string)},null);var size=ctor.Invoke(new object[]{Enum.Parse(enumType,"FixedResolution"),430,932,"Snow Trails · iPhone 14 Pro Max"});groupType.GetMethod("AddCustomSize").Invoke(group,new[]{size});selected=builtin+custom;}
        var gameType=assembly.GetType("UnityEditor.GameView");var window=EditorWindow.GetWindow(gameType);gameType.GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(window,selected,null);window.Repaint();
    }
    [MenuItem("Snow Trails/Validate level catalog")]
    public static void ValidateCatalog()
    {
        foreach(var level in LevelCatalog.All){level.Validate();var path=HintSolver.Solve(level,level.Initial());if(path==null)throw new InvalidOperationException("Level "+level.id+" has no solution.");Debug.Log("Level "+level.id+": "+path.Count+" moves, no boosters.");}
    }
}
