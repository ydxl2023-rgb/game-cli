using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Applies the verified canvas and slicing settings to newly supplied sprites.</summary>
[InitializeOnLoad]
public static class MiniwowForgeResourcesSetup
{
    /// <summary>Registers stopped-mode authoring alongside the existing shop setup.</summary>
    static MiniwowForgeResourcesSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Preserves existing shared imports and checks every manifest sprite.</summary>
    /// <param name="dryRun">Check source availability only.</param>
    /// <returns>Verified image count.</returns>
    public static int Build(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop gameplay before authoring.");

        var manifest = JObject.Parse(File.ReadAllText("../tools/equipment-system/resources/manifest.json"));
        foreach (var row in manifest["images"])
            if (!File.Exists((string)row["destination"]))
                throw new FileNotFoundException((string)row["destination"]);

        if (dryRun)
            return manifest["images"].Count();

        foreach (var group in manifest["images"].GroupBy(row => (string)row["destination"]))
        {
            var row = group.First();
            if ((string)row["action"] != "staged-not-imported")
                continue;

            string path = (string)row["destination"];
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.wrapMode = TextureWrapMode.Clamp;
            var border = row["border"];
            importer.spriteBorder = new Vector4((float)border[0], (float)border[1],
                (float)border[2], (float)border[3]);
            importer.SaveAndReimport();
        }

        foreach (var row in manifest["images"])
        {
            string path = (string)row["destination"];
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite || sprite.rect.width != (int)row["width"] || sprite.rect.height != (int)row["height"])
                throw new InvalidDataException(path);
        }

        return manifest["images"].Count();
    }

    /// <summary>Consumes one explicit resource or binding request in Edit Mode.</summary>
    private static void Poll()
    {
        const string folder = "Library/GameCLI/EquipmentSystem/working/";
        const string request = folder + "native.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        string action = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            bool preview = action.EndsWith("-preview", StringComparison.Ordinal);
            string result;
            switch (action)
            {
                case "catalog-preview":
                case "catalog-apply":
                    result = MiniwowForgeCatalogSetup.Build(preview);
                    break;
                case "sprites-preview":
                case "sprites-apply":
                    result = Build(preview).ToString();
                    break;
                case "counters-preview":
                case "counters-apply":
                    result = MiniwowEquipmentPurchaseSetup.BindCounters(preview);
                    break;
                default:
                    throw new InvalidDataException("Unknown equipment operation.");
            }

            File.WriteAllText(folder + action + ".result", result);
        }
        catch (Exception exception)
        {
            File.WriteAllText(folder + action + ".result", exception.ToString());
            Debug.LogException(exception);
        }
    }
}
