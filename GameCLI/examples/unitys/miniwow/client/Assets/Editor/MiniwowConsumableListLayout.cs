using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Authors the original shared inn and hospital recipe-list alignment with native layout groups.</summary>
public static class MiniwowConsumableListLayout
{
    /// <summary>Converts the original 720-wide component geometry to the current 1080-wide canvas.</summary>
    private const float units = 1.5f;

    /// <summary>Updates only the four existing recipe lists while preserving page bindings and native assets.</summary>
    /// <param name="dryRun">Whether to inspect the existing targets without saving changes.</param>
    /// <returns>The actual target paths, identities and configured list policies.</returns>
    public static string Install(bool dryRun)
    {
        string[] paths =
        {
            "Assets/Data/Widgets/Inn/UIInn.prefab",
            "Assets/Data/Widgets/Hospital/UIHospital.prefab"
        };

        var pages = new JArray();
        foreach (string path in paths)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var lists = root.GetComponentsInChildren<ScrollRect>(true)
                    .Where(list => list.name == "Products" || list.name == "Materials").ToArray();
                if (lists.Length != 2)
                    throw new InvalidDataException("Expected the existing product and material lists: " + path);

                var targets = new JArray();
                foreach (var list in lists)
                {
                    if (!dryRun)
                        Configure(list);

                    var layout = list.content.GetComponent<HorizontalLayoutGroup>();

                    var target = new JObject
                    {
                        ["name"] = list.name,
                        ["alignment"] = layout.childAlignment.ToString(),
                        ["spacing"] = layout.spacing,
                        ["viewportControlsContent"] = list.viewport.GetComponent<HorizontalLayoutGroup>() != null,
                        ["contentSizeFitter"] = list.content.GetComponent<ContentSizeFitter>() != null
                    };

                    targets.Add(target);
                }

                if (!dryRun)
                    PrefabUtility.SaveAsPrefabAsset(root, path);

                var page = new JObject
                {
                    ["path"] = path,
                    ["guid"] = AssetDatabase.AssetPathToGUID(path),
                    ["lists"] = targets
                };

                pages.Add(page);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        var result = new JObject
        {
            ["ok"] = true,
            ["dryRun"] = dryRun,
            ["pages"] = pages
        };

        return result.ToString();
    }

    /// <summary>Centers fixed-size cards when they fit and retains left-origin scrolling when they overflow.</summary>
    /// <param name="scroll">The existing product or material list with its original inactive template.</param>
    public static void Configure(ScrollRect scroll)
    {
        var fitter = scroll.content.GetComponent<ContentSizeFitter>();
        if (fitter)
            Object.DestroyImmediate(fitter);

        var viewport = scroll.viewport.GetComponent<HorizontalLayoutGroup>();
        if (!viewport)
            viewport = scroll.viewport.gameObject.AddComponent<HorizontalLayoutGroup>();

        viewport.padding = new RectOffset();
        viewport.spacing = 0;
        viewport.childAlignment = TextAnchor.UpperLeft;
        viewport.childControlWidth = true;
        viewport.childControlHeight = true;
        viewport.childForceExpandWidth = true;
        viewport.childForceExpandHeight = true;
        bool material = scroll.name == "Materials";
        var layout = scroll.content.GetComponent<HorizontalLayoutGroup>();
        if (!layout)
            layout = scroll.content.gameObject.AddComponent<HorizontalLayoutGroup>();

        layout.padding = new RectOffset();
        layout.spacing = (material ? 10 : 5) * units;
        layout.childAlignment = material ? TextAnchor.MiddleCenter : TextAnchor.UpperCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
    }
}
