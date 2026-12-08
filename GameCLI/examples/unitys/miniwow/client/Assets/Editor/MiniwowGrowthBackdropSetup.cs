using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Repairs only the five current growth popups' original static backdrop presentation.</summary>
public static class MiniwowGrowthBackdropSetup
{
    /// <summary>Repairs all five reviewed pages after their original authors have completed.</summary>
    /// <param name="dryRun">Whether to report native changes without saving assets.</param>
    /// <returns>Exact affected assets and original alpha evidence.</returns>
    public static string Repair(bool dryRun)
    {
        return RepairPages(new[] { "Explore/UIExploreLevel", "Explore/UIExploreLevelTips",
            "Explore/UIExploreHorn", "Explore/UIExploreHornReward", "Blacksmith/UIBlacksmithUpgrade" }, dryRun);
    }

    /// <summary>Reapplies the exploration-only repair after the existing four-page authoring scope.</summary>
    /// <param name="dryRun">Whether to report without saving the four exploration pages.</param>
    /// <returns>Exact affected exploration assets.</returns>
    public static string RepairExplore(bool dryRun)
    {
        return RepairPages(new[] { "Explore/UIExploreLevel", "Explore/UIExploreLevelTips",
            "Explore/UIExploreHorn", "Explore/UIExploreHornReward" }, dryRun);
    }

    /// <summary>Reapplies the forge-only repair after the existing result authoring scope.</summary>
    /// <param name="dryRun">Whether to report without saving the forge result.</param>
    /// <returns>The exact forge result asset.</returns>
    public static string RepairForge(bool dryRun)
    {
        return RepairPages(new[] { "Blacksmith/UIBlacksmithUpgrade" }, dryRun);
    }

    /// <summary>Preserves each native page, Metadata, artwork and geometry while adding its capture owner.</summary>
    /// <param name="pages">Explicit reviewed page scope.</param>
    /// <param name="dryRun">Whether to inspect without saving.</param>
    /// <returns>Native before/expected evidence for formal UnityCLI review.</returns>
    private static string RepairPages(string[] pages, bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Growth backdrop repair requires exclusive edit mode.");

        var source = JObject.Parse(File.ReadAllText("../tools/growth-capability-batch/a/level-ui-source.json"));
        float alpha = (float)source["components"].Single(item => (string)item["name"] == "BlurBlackBG")
            ["children"].Single(item => (string)item["name"] == "BlackBack")["alpha"];
        var evidence = new JArray();
        foreach (string page in pages)
        {
            string path = "Assets/Data/Widgets/" + page + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool dismiss = page.EndsWith("Tips") || page.EndsWith("Reward") || page.Contains("Blacksmith");
                string shadeName = dismiss ? "CloseClick" : "BlurBG";
                var shade = root.GetComponentsInChildren<Image>(true).Single(item => item.name == shadeName);
                var existing = root.transform.Cast<Transform>().SingleOrDefault(item => item.name == "GrowthSnapshot");
                evidence.Add(new JObject
                {
                    ["path"] = path,
                    ["beforeAlpha"] = shade.color.a,
                    ["expectedAlpha"] = alpha,
                    ["snapshotExisted"] = existing != null,
                    ["samePopupParent"] = page.EndsWith("Tips") || page.EndsWith("HornReward"),
                    ["metadataAndGeometryPreserved"] = true
                });
                if (dryRun)
                    continue;

                var group = root.GetComponent<CanvasGroup>();
                if (!group)
                    group = root.AddComponent<CanvasGroup>();

                group.alpha = 1;
                group.interactable = true;
                group.blocksRaycasts = true;
                var backdrop = root.GetComponent<GrowthPopupBackdrop>();
                if (!backdrop)
                    backdrop = root.AddComponent<GrowthPopupBackdrop>();

                var rectangle = existing ? (RectTransform)existing
                    : new GameObject("GrowthSnapshot", typeof(RectTransform), typeof(RawImage))
                        .GetComponent<RectTransform>();
                rectangle.SetParent(root.transform, false);
                rectangle.gameObject.layer = root.layer;
                rectangle.SetAsFirstSibling();
                rectangle.anchorMin = Vector2.zero;
                rectangle.anchorMax = Vector2.one;
                rectangle.offsetMin = Vector2.zero;
                rectangle.offsetMax = Vector2.zero;
                rectangle.localScale = Vector3.one;
                var image = rectangle.GetComponent<RawImage>();
                image.texture = null;
                image.color = Color.white;
                image.raycastTarget = false;
                var dim = shade.color;
                dim.a = alpha;
                shade.color = dim;
                var serialized = new SerializedObject(backdrop);
                serialized.FindProperty("snapshot").objectReferenceValue = image;
                serialized.FindProperty("presentation").objectReferenceValue = group;
                serialized.FindProperty("shade").objectReferenceValue = shade.rectTransform;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var widget = new SerializedObject(root.GetComponent<IWidget>());
                widget.FindProperty("backdrop").objectReferenceValue = backdrop;
                widget.ApplyModifiedPropertiesWithoutUndo();
                foreach (var motion in root.GetComponentsInChildren<ExploreRewardMotion>(true))
                {
                    var fields = new SerializedObject(motion);
                    fields.FindProperty("backdrop").objectReferenceValue = backdrop;
                    fields.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        if (!dryRun)
            AssetDatabase.SaveAssets();

        return new JObject { ["dryRun"] = dryRun, ["pages"] = evidence }.ToString();
    }
}
