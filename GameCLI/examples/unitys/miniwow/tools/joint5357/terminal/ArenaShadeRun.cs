using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Reapply the source selection shade to the existing native arena card.</summary>
public static class ArenaShadeRun
{
    /// <summary>Only author on a single explicit request in an idle editor.</summary>
    [InitializeOnLoadMethod]
    private static void Install()
    {
        EditorApplication.update += Apply;
    }

    /// <summary>Verify the persisted shade and unchanged resource dependencies.</summary>
    private static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        EditorApplication.update -= Apply;
        const string area = "Library/GameCLI/Joint5357/";
        const string path = "Assets/Data/Widgets/Arena/UIArenaHero.prefab";
        if (!File.Exists(area + "shade.request") || File.Exists(area + "shade.txt"))
            return;

        var data = JObject.Parse(File.ReadAllText("../tools/arena-system/ui/source.json"));
        float alpha = (float)data["components"]["HeroMainCom"]["children"].Single(n => (string)n["name"] == "n39")["alpha"];
        var dependencies = AssetDatabase.GetDependencies(path, true);
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var shade = root.transform.Find("Selected/n39").GetComponent<Image>();
            var color = shade.color;
            color.a = alpha;
            shade.color = color;
            if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new InvalidDataException(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab.transform.Find("Selected/n39").GetComponent<Image>().color.a != alpha
            || !dependencies.SequenceEqual(AssetDatabase.GetDependencies(path, true)))
            throw new InvalidDataException(path);

        File.WriteAllText(area + "shade.txt", $"alpha={alpha} dependencies={dependencies.Length}");
    }
}

