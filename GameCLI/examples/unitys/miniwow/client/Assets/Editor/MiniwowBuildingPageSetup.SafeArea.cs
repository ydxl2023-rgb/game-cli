using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Repairs only the generic building page's explicit safe regions after source-only controls are removed.</summary>
public static partial class MiniwowBuildingPageSetup
{
    /// <summary>Original safe-area owners retained by the actual nonweapon building hierarchy.</summary>
    private static readonly string[] buildingSafePaths =
    {
        "Background", "CatalogVisible", "Footer", "Footer/BackdropViewport", "Gold", "GoldIcon", "Header"
    };

    /// <summary>Source-only controls deliberately removed by AuthorPage, never valid generic-page safe owners.</summary>
    private static readonly string[] removedSafePaths =
    {
        "Feedback", "HeroClick", "HeroVisible", "RecipesClick", "Recommendation", "RepairVisible", "ShelfClick"
    };

    /// <summary>Previews exact inputs and the current invalid references without applying any runtime layout.</summary>
    /// <returns>Immutable plan identity, source region contract and negative-before state.</returns>
    public static string PreviewSafeArea()
    {
        RequireSafeAreaAuthoring();
        var inputs = new JObject();
        foreach (string path in new[] { pagePath, pagePath + ".meta", sourcePage, sourcePage + ".meta",
            "Assets/Scripts/Common/SafeAreaLayout.cs", "Assets/Editor/MiniwowBuildingPageSetup.cs",
            "Assets/Editor/MiniwowBuildingPageSetup.SafeArea.cs", "../tools/ui-adaptation/layout-rules.json" })
            inputs[path] = Hash(path);

        string plan;
        using (var digest = SHA256.Create())
        {
            plan = BitConverter.ToString(digest.ComputeHash(Encoding.UTF8.GetBytes(inputs.ToString())))
                .Replace("-", string.Empty).ToLowerInvariant();
        }

        var root = PrefabUtility.LoadPrefabContents(pagePath);
        try
        {
            return new JObject
            {
                ["planSha256"] = plan,
                ["inputs"] = inputs,
                ["prefabGUID"] = AssetDatabase.AssetPathToGUID(pagePath),
                ["before"] = BuildingSafeAreaState(root),
                ["source"] = SourceBuildingSafeRegions(),
                ["removedSourceRegions"] = new JArray(removedSafePaths),
                ["scope"] = "Only UIBuilding safe regions; no runtime guard or other page reconstruction"
            }.ToString();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Rebinds only retained source safe owners, preserving exact base anchors and bottom-bleed policy.</summary>
    /// <param name="expectedPlanSha256">Exact immediately preceding preview identity.</param>
    /// <returns>Saved/reloaded references and five actual isolated native geometry cases.</returns>
    public static string ApplySafeArea(string expectedPlanSha256)
    {
        RequireSafeAreaAuthoring();
        var preview = JObject.Parse(PreviewSafeArea());
        if ((string)preview["planSha256"] != expectedPlanSha256)
            throw new InvalidOperationException("A generic building safe-area input changed after preview.");

        var root = PrefabUtility.LoadPrefabContents(pagePath);
        try
        {
            BindBuildingSafeArea(root);
            PrefabUtility.SaveAsPrefabAsset(root, pagePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        if (AssetDatabase.AssetPathToGUID(pagePath) != (string)preview["prefabGUID"])
            throw new InvalidDataException("Building safe-area authoring changed the existing prefab GUID.");

        var result = JObject.Parse(VerifySafeArea());
        result["before"] = preview["before"].DeepClone();

        return result.ToString();
    }

    /// <summary>Reloads the saved prefab and runs the real safe-area method on five isolated viewport cases.</summary>
    /// <returns>Exact saved references and actual target rectangle geometry, separate from Play/media acceptance.</returns>
    public static string VerifySafeArea()
    {
        RequireSafeAreaAuthoring();
        var root = PrefabUtility.LoadPrefabContents(pagePath);
        JObject state;
        try
        {
            state = BuildingSafeAreaState(root);
            var source = SourceBuildingSafeRegions();
            if ((int)state["invalidRegions"] != 0 || !JToken.DeepEquals(state["regions"], source["regions"])
                || !JToken.DeepEquals(state["fullScreenRegions"], source["fullScreenRegions"]))
                throw new InvalidDataException("Saved building safe regions differ from the retained source contract.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        var cases = new JArray();
        int[] heights = { 1920, 2400, 2160, 2340, 1920 };
        for (int index = 0; index < heights.Length; index++)
        {
            root = PrefabUtility.LoadPrefabContents(pagePath);
            try
            {
                var viewport = (RectTransform)root.transform;
                viewport.anchorMin = Vector2.zero;
                viewport.anchorMax = Vector2.zero;
                viewport.sizeDelta = new Vector2(1080, heights[index]);
                viewport.localScale = Vector3.one;
                viewport.ForceUpdateRectTransforms();
                LayoutRebuilder.ForceRebuildLayoutImmediate(viewport);
                Rect area = index == 4 ? new Rect(0, 80f / 1920, 1, 1740f / 1920) : new Rect(0, 0, 1, 1);
                root.GetComponent<SafeAreaLayout>().Apply(area);
                LayoutRebuilder.ForceRebuildLayoutImmediate(viewport);
                var geometry = new JObject();
                foreach (string path in buildingSafePaths)
                {
                    var target = (RectTransform)root.transform.Find(path);
                    var corners = new Vector3[4];
                    target.GetWorldCorners(corners);
                    var bounds = new Bounds(viewport.InverseTransformPoint(corners[0]), Vector3.zero);
                    foreach (var corner in corners)
                        bounds.Encapsulate(viewport.InverseTransformPoint(corner));

                    if (!FiniteSafeBounds(bounds) || target.rect.width <= 0 || target.rect.height <= 0)
                        throw new InvalidDataException("Invalid retained safe-area geometry: " + path);

                    geometry[path] = new JObject
                    {
                        ["min"] = new JArray(bounds.min.x - viewport.rect.xMin, bounds.min.y - viewport.rect.yMin),
                        ["max"] = new JArray(bounds.max.x - viewport.rect.xMin, bounds.max.y - viewport.rect.yMin),
                        ["anchorMin"] = new JArray(target.anchorMin.x, target.anchorMin.y),
                        ["anchorMax"] = new JArray(target.anchorMax.x, target.anchorMax.y)
                    };
                }

                cases.Add(new JObject
                {
                    ["width"] = 1080,
                    ["height"] = heights[index],
                    ["normalizedSafeArea"] = new JArray(area.x, area.y, area.width, area.height),
                    ["geometry"] = geometry
                });
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        return new JObject
        {
            ["prefabGUID"] = AssetDatabase.AssetPathToGUID(pagePath),
            ["prefabSHA256"] = Hash(pagePath),
            ["afterReload"] = state,
            ["nativeGeometryCases"] = cases,
            ["geometryContext"] = "Real isolated RectTransforms and SafeAreaLayout.Apply; "
                + "not active device/media acceptance"
        }.ToString();
    }

    /// <summary>Copies explicit source safe metadata onto the seven actual surviving target rectangles.</summary>
    /// <param name="root">Loaded generic building prefab contents.</param>
    private static void BindBuildingSafeArea(GameObject root)
    {
        var source = SourceBuildingSafeRegions();
        foreach (var row in source["regions"])
        {
            var target = root.transform.Find((string)row["path"]) as RectTransform;
            if (!target || !target.parent)
                throw new InvalidDataException("A required retained building safe owner is missing: " + row["path"]);
        }

        foreach (string path in source["fullScreenRegions"].Values<string>())
        {
            var target = root.transform.Find(path) as RectTransform;
            if (!target || !target.parent)
                throw new InvalidDataException("A required source full-screen background is missing: " + path);
        }

        var fields = new SerializedObject(root.GetComponent<SafeAreaLayout>());
        var entries = fields.FindProperty("regions");
        entries.arraySize = buildingSafePaths.Length;
        for (int index = 0; index < entries.arraySize; index++)
        {
            var row = source["regions"][index];
            var entry = entries.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("target").objectReferenceValue = root.transform.Find((string)row["path"]);
            entry.FindPropertyRelative("minimum").vector2Value = Pair(row["minimum"]);
            entry.FindPropertyRelative("maximum").vector2Value = Pair(row["maximum"]);
            entry.FindPropertyRelative("includeBottomInset").boolValue = (bool)row["includeBottomInset"];
        }

        var backgrounds = fields.FindProperty("fullScreenRegions");
        backgrounds.arraySize = source["fullScreenRegions"].Count();
        for (int index = 0; index < backgrounds.arraySize; index++)
            backgrounds.GetArrayElementAtIndex(index).objectReferenceValue =
                root.transform.Find((string)source["fullScreenRegions"][index]);

        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Reads actual original forge safe metadata and identifies every deliberately removed old owner.</summary>
    /// <returns>The exact retained seven rows plus the original full-screen background contract.</returns>
    private static JObject SourceBuildingSafeRegions()
    {
        var root = PrefabUtility.LoadPrefabContents(sourcePage);
        try
        {
            var state = BuildingSafeAreaState(root);
            var paths = state["regions"].Select(row => (string)row["path"]).ToArray();
            if ((int)state["invalidRegions"] != 0 || paths.Length != buildingSafePaths.Length + removedSafePaths.Length
                || paths.Distinct().Count() != paths.Length
                || paths.Except(buildingSafePaths.Concat(removedSafePaths)).Any())
                throw new InvalidDataException("The reviewed original forge safe-area ownership changed.");

            return new JObject
            {
                ["regions"] = new JArray(buildingSafePaths.Select(path =>
                    state["regions"].Single(row => (string)row["path"] == path).DeepClone())),
                ["fullScreenRegions"] = state["fullScreenRegions"].DeepClone()
            };
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Reports required reference validity and authored base anchors without changing or skipping invalid rows.</summary>
    /// <param name="root">Actual loaded page prefab.</param>
    /// <returns>All original or repaired region rows, including explicit negative-before nulls.</returns>
    private static JObject BuildingSafeAreaState(GameObject root)
    {
        var fields = new SerializedObject(root.GetComponent<SafeAreaLayout>());
        var regions = fields.FindProperty("regions");
        var rows = new JArray();
        int invalid = 0;
        for (int index = 0; index < regions.arraySize; index++)
        {
            var region = regions.GetArrayElementAtIndex(index);
            var target = region.FindPropertyRelative("target").objectReferenceValue as RectTransform;
            if (!target || !target.parent || !target.IsChildOf(root.transform))
                invalid++;

            var minimum = region.FindPropertyRelative("minimum").vector2Value;
            var maximum = region.FindPropertyRelative("maximum").vector2Value;
            rows.Add(new JObject
            {
                ["path"] = target ? AnimationUtility.CalculateTransformPath(target, root.transform) : null,
                ["minimum"] = new JArray(minimum.x, minimum.y),
                ["maximum"] = new JArray(maximum.x, maximum.y),
                ["includeBottomInset"] = region.FindPropertyRelative("includeBottomInset").boolValue
            });
        }

        var full = fields.FindProperty("fullScreenRegions");
        var backgrounds = new JArray();
        for (int index = 0; index < full.arraySize; index++)
        {
            var target = full.GetArrayElementAtIndex(index).objectReferenceValue as RectTransform;
            if (!target || !target.parent || !target.IsChildOf(root.transform))
                invalid++;

            backgrounds.Add(target ? AnimationUtility.CalculateTransformPath(target, root.transform) : null);
        }

        return new JObject { ["regions"] = rows, ["fullScreenRegions"] = backgrounds, ["invalidRegions"] = invalid };
    }

    /// <summary>Rejects nonfinite actual native geometry rather than reporting it as successful adaptation.</summary>
    /// <param name="bounds">Actual bounds returned by the existing RectTransform utility.</param>
    /// <returns>Whether all planar bounds are finite.</returns>
    private static bool FiniteSafeBounds(Bounds bounds)
    {
        return !float.IsNaN(bounds.min.x) && !float.IsInfinity(bounds.min.x)
            && !float.IsNaN(bounds.min.y) && !float.IsInfinity(bounds.min.y)
            && !float.IsNaN(bounds.max.x) && !float.IsInfinity(bounds.max.x)
            && !float.IsNaN(bounds.max.y) && !float.IsInfinity(bounds.max.y);
    }

    /// <summary>Requires the exact product and stopped idle Editor before any native page operation.</summary>
    private static void RequireSafeAreaAuthoring()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("Building safe-area authoring requires stopped idle edit mode.");
    }
}
