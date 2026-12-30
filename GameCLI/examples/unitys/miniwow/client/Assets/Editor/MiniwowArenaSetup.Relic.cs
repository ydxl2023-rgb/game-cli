using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Author the supplied collection package with the native widget pipeline.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Explicit requests and binding reports.</summary>
    private const string relicWork = "Library/GameCLI/RelicSystem/";

    /// <summary>Install the editor-only request consumer.</summary>
    [InitializeOnLoadMethod]
    private static void RegisterRelic()
    {
        EditorApplication.update += PollRelic;
    }

    /// <summary>Run outside the player and preserve the original mansion layout.</summary>
    private static void PollRelic()
    {
        const string request = relicWork + "ui.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        string mode = File.ReadAllText(request).Trim();
        File.Delete(request);
        string report = relicWork + "ui-" + mode + ".json";
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            if (mode != "dry-run" && mode != "apply")
                throw new InvalidDataException(mode);

            preview = mode == "dry-run";
            data = JObject.Parse(File.ReadAllText("../tools/relic-system/art/source.json"));
            data["flame"] = false;
            data["texts"] = Table("CommonText");
            data["language"] = Table("Language");
            ImportRelicImages();
            ImportRelicEffects();
            BuildRelicAlbum();
            BuildRelicDraw();
            int images = data["images"].Count();
            data = JObject.Parse(File.ReadAllText("../tools/statue-system/ui/source.json"));
            data["effects"] = JArray.Parse(File.ReadAllText("Library/GameCLI/StatueSource/fx-source.json"));
            Build<UIStatue>("", StatueScreen, "Statue", relicWork);
            MiniwowFirstRechargeEntrySetup.BindUnlocks(preview);
            if (!preview)
                AssetDatabase.SaveAssets();

            File.WriteAllText(report, JsonConvert.SerializeObject(new { ok = true, mode, images }));
        }
        catch (Exception error)
        {
            File.WriteAllText(report, JsonConvert.SerializeObject(new { ok = false, mode, error = error.ToString() }));
        }
        finally
        {
            slots.Clear();
            controls.Clear();
            data = null;
        }
    }

    /// <summary>Import only the collection sprites. Leave shared sprite import settings untouched.</summary>
    private static void ImportRelicImages()
    {
        foreach (var row in data["images"].Values())
        {
            string path = (string)row["destination"];
            if (!File.Exists(path))
                throw new FileNotFoundException(path);

            if (preview)
                continue;

            if (path.StartsWith("Assets/Data/Widgets/Relic/Images/", StringComparison.Ordinal))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                var border = row["border"].Values<float>().ToArray();
                var edges = new Vector4(border[0], border[1], border[2], border[3]);
                if (importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != edges
                    || importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled
                    || !importer.alphaIsTransparency || importer.npotScale != TextureImporterNPOTScale.None
                    || importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = false;
                    importer.alphaIsTransparency = true;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.spriteBorder = edges;
                    importer.SaveAndReimport();
                }
            }

            if (!AssetDatabase.LoadAssetAtPath<Sprite>(path))
                throw new InvalidDataException(path);
        }
    }
}
