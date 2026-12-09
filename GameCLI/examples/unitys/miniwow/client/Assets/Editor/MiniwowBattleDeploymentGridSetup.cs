using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Migrates only the source deployment viewport to its existing-framework resize consumer.</summary>
public static class MiniwowBattleDeploymentGridSetup
{
    /// <summary>The single existing deployment page, without reauthoring its source structure or images.</summary>
    private const string page = "Assets/Data/Widgets/BattleEntry/UIBattleDeployment.prefab";

    /// <summary>The product resize consumer source, validated by its actual MonoScript class.</summary>
    private const string resizeScript = "Assets/Scripts/Systems/BattleEntry/BattleDeploymentGrid.cs";

    /// <summary>Actual inherited serialized grid settings, copied without changing source anchors or dimensions.</summary>
    private static readonly string[] fields = {
        "cellPrefab", "cellContainer", "startAxisCellCount", "cellSize", "startAxisSpacing",
        "reuseCellMarginCount", "paddingHead", "paddingTail", "spacing", "loop", "cellInterval", "scrollOffset"
    };

    /// <summary>Plans or migrates the single viewport and its two current Metadata references in edit mode.</summary>
    /// <param name="dryRun">Whether to report the exact objects and bindings without changing the prefab.</param>
    /// <returns>The actual prefab/script GUIDs, serialized settings and binding targets.</returns>
    public static string Install(bool dryRun)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Deployment grid migration requires exclusive edit mode.");

        var script = AssetDatabase.LoadAssetAtPath<MonoScript>(resizeScript);
        if (!script || script.GetClass() != typeof(BattleDeploymentGrid))
            throw new InvalidOperationException("The exact product deployment grid script is unavailable.");

        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var grids = root.GetComponentsInChildren<FancyGridScrollView>(true)
                .Where(view => view.name == "Heroes").ToArray();
            if (grids.Length != 1)
                throw new InvalidOperationException("Deployment must have exactly one Heroes grid before migration.");

            var previous = grids[0];
            var scroller = RequireScroller(previous.gameObject);
            string scrollerBefore = EditorJsonUtility.ToJson(scroller);
            var references = References(root, previous);
            if (references.Count != 2)
                throw new InvalidOperationException("The deployed-hero list must have two exact Metadata bindings.");

            var result = new JObject {
                ["ok"] = true,
                ["dryRun"] = dryRun,
                ["prefab"] = page,
                ["prefabGuid"] = AssetDatabase.AssetPathToGUID(page),
                ["componentPath"] = Path(previous.transform),
                ["previousType"] = previous.GetType().FullName,
                ["previousScriptGuid"] = AssetDatabase.AssetPathToGUID(
                    AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(previous))),
                ["resizeScriptGuid"] = AssetDatabase.AssetPathToGUID(resizeScript),
                ["bindingsBefore"] = references,
                ["serializedBefore"] = JObject.Parse(EditorJsonUtility.ToJson(previous)),
                ["scrollerPath"] = Path(scroller.transform),
                ["scrollerScriptGuid"] = AssetDatabase.AssetPathToGUID(
                    AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(scroller))),
                ["scrollerBefore"] = JObject.Parse(scrollerBefore),
                ["copiedFieldPaths"] = new JArray(fields)
            };

            if (dryRun)
                return result.ToString();

            var replacement = Bind(root, previous.gameObject);
            var after = References(root, replacement);
            if (after.Count != 2)
                throw new InvalidOperationException("Deployment Metadata references were not preserved.");

            string scrollerAfter = EditorJsonUtility.ToJson(scroller);
            if (scrollerAfter != scrollerBefore)
                throw new InvalidOperationException("Deployment migration must preserve the existing Scroller.");

            result["scrollerUnchanged"] = true;
            result["bindingsAfter"] = after;
            result["serializedAfter"] = JObject.Parse(EditorJsonUtility.ToJson(replacement));
            PrefabUtility.SaveAsPrefabAsset(root, page);

            return result.ToString();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Reuses all authored grid fields and references when installing or migrating this viewport.</summary>
    /// <param name="root">Owned loaded prefab contents.</param>
    /// <param name="viewport">The original Heroes viewport, whose Scroller must already be bound.</param>
    /// <returns>The single product grid using the unchanged framework context and virtual cell implementation.</returns>
    public static BattleDeploymentGrid Bind(GameObject root, GameObject viewport)
    {
        RequireScroller(viewport);
        var current = viewport.GetComponents<FancyGridScrollView>();
        if (current.Length > 1)
            throw new InvalidOperationException("Multiple deployment grids would create competing contexts.");

        if (current.Length == 0)
            return viewport.AddComponent<BattleDeploymentGrid>();
        if (current[0] is BattleDeploymentGrid existing)
            return existing;
        if (current[0].GetType() != typeof(FancyGridScrollView))
            throw new InvalidOperationException("The current deployment grid type is not the reviewed source type.");

        var previous = current[0];
        var replacement = viewport.AddComponent<BattleDeploymentGrid>();
        var source = new SerializedObject(previous);
        var destination = new SerializedObject(replacement);
        foreach (string field in fields)
        {
            var property = source.FindProperty(field);
            if (property == null || destination.FindProperty(field) == null)
                throw new InvalidOperationException("Deployment inherited field is unavailable: " + field);

            destination.CopyFromSerializedProperty(property);
        }
        destination.ApplyModifiedPropertiesWithoutUndo();
        replacement.enabled = previous.enabled;
        foreach (var metadata in root.GetComponentsInChildren<Metadata>(true))
        {
            foreach (var field in metadata.metadatas)
            {
                for (int index = 0; index < field.components.Count; index++)
                {
                    if (field.components[index] == previous)
                        field.components[index] = replacement;
                }
            }
        }
        Object.DestroyImmediate(previous);

        return replacement;
    }

    /// <summary>Checks the actual existing Scroller before adding a component that validates its viewport.</summary>
    /// <param name="viewport">The original source viewport, which must retain its sole route owner.</param>
    /// <returns>The already bound Scroller without changing its native settings.</returns>
    private static FancyScrollView.Scroller RequireScroller(GameObject viewport)
    {
        var scrollers = viewport.GetComponents<FancyScrollView.Scroller>();
        if (scrollers.Length != 1)
            throw new InvalidOperationException("Deployment migration requires exactly one existing Scroller.");

        var data = new SerializedObject(scrollers[0]);
        if (data.FindProperty("viewport").objectReferenceValue != viewport.GetComponent<RectTransform>())
            throw new InvalidOperationException("Deployment Scroller must already own the exact Heroes viewport.");

        return scrollers[0];
    }

    /// <summary>Describes the actual Metadata consumers without re-running full page generation.</summary>
    /// <param name="root">Loaded source page.</param>
    /// <param name="grid">Current sole viewport grid.</param>
    /// <returns>The exact widget paths, field names, synchronization actions and target object paths.</returns>
    private static JArray References(GameObject root, FancyGridScrollView grid)
    {
        var result = new JArray();
        foreach (var metadata in root.GetComponentsInChildren<Metadata>(true))
        {
            foreach (var field in metadata.metadatas)
            {
                foreach (var component in field.components)
                {
                    if (component != grid)
                        continue;

                    result.Add(new JObject {
                        ["widgetPath"] = Path(metadata.transform),
                        ["vm"] = metadata.className,
                        ["field"] = field.name,
                        ["sync"] = field.type,
                        ["targetPath"] = Path(component.transform)
                    });
                }
            }
        }

        return result;
    }

    /// <summary>Records the existing native hierarchy path for reviewable binding evidence.</summary>
    /// <param name="target">Actual loaded native object.</param>
    /// <returns>The full current hierarchy path.</returns>
    private static string Path(Transform target)
    {
        string path = target.name;
        while (target.parent)
        {
            target = target.parent;
            path = target.name + "/" + path;
        }

        return path;
    }
}
