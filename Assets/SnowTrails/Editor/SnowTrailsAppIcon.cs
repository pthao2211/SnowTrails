using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>Applies the approved launcher artwork without altering gameplay assets.</summary>
public static class SnowTrailsAppIcon
{
    public const string ArtworkPath = "Assets/SnowTrails/Branding/SnowTrails-AppIcon.png";
    const string ClearPath = "Assets/SnowTrails/Branding/Adaptive-Clear-Foreground.png";

    [MenuItem("Snow Trails/Apply Approved App Icon")]
    public static void Configure()
    {
        AssetDatabase.ImportAsset(ArtworkPath, ImportAssetOptions.ForceSynchronousImport);
        ConfigureImporter(ArtworkPath);
        var artwork = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtworkPath);
        if (!artwork) throw new InvalidOperationException("Approved Snow Trails icon is missing.");

        if (!File.Exists(ClearPath))
        {
            var clear = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            clear.SetPixels(new Color[32 * 32]);
            clear.Apply();
            File.WriteAllBytes(ClearPath, clear.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(clear);
        }
        AssetDatabase.ImportAsset(ClearPath, ImportAssetOptions.ForceSynchronousImport);
        ConfigureImporter(ClearPath);
        var foreground = AssetDatabase.LoadAssetAtPath<Texture2D>(ClearPath);

        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { artwork });
        var target = NamedBuildTarget.Android;
        foreach (var kind in PlayerSettings.GetSupportedIconKinds(target))
        {
            var slots = PlayerSettings.GetPlatformIcons(target, kind);
            foreach (var slot in slots)
            {
                // Unity 2022.3 Android adaptive layers are Background, Foreground.
                // Keep the approved opaque illustration on the background; the OS
                // supplies its launcher mask. No extra baked frame or Unity logo.
                if (slot.minLayerCount == 2) slot.SetTextures(new[] { artwork, foreground });
                else slot.SetTexture(artwork);
            }
            PlayerSettings.SetPlatformIcons(target, kind, slots);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Snow Trails approved icon applied to default and all Android icon slots.");
    }

    static void ConfigureImporter(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) throw new InvalidOperationException("Icon texture importer missing: " + path);
        importer.textureType = TextureImporterType.Default;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        importer.alphaIsTransparency = true;
        importer.isReadable = false;
        importer.SaveAndReimport();
    }
}
