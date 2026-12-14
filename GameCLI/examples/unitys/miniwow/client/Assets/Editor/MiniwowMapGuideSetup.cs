using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Mounts guide fingers on existing exploration buttons without changing their business listeners.</summary>
[InitializeOnLoad]
public static class MiniwowMapGuideSetup
{
    /// <summary>Explicit command issued by the editor operator.</summary>
    private const string request = "Library/MW076-MapGuide.request";

    /// <summary>Existing native widget location.</summary>
    private const string folder = "Assets/Data/Widgets/";

    /// <summary>Registers the edit-mode command.</summary>
    static MiniwowMapGuideSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Previews or applies the native bindings only on explicit request.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        const string report = "Library/MW076-MapGuide.json";
        string mode = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            if (mode != "dry-run" && mode != "apply")
                throw new InvalidOperationException("Expected dry-run or apply.");

            File.WriteAllText(report, Install(mode == "dry-run"));
        }
        catch (Exception error)
        {
            File.WriteAllText(report, new JObject { ["ok"] = false, ["error"] = error.ToString() }.ToString());
        }
    }

    /// <summary>Updates only the four source prefabs used for map and stage targets.</summary>
    /// <param name="dryRun">Whether to unload the changed previews without saving.</param>
    /// <returns>Counts of static targets and reusable mounts, per original widget.</returns>
    public static string Install(bool dryRun)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Map authoring requires edit mode.");

        MiniwowAndroidBuildSetup.RequireIdentity();
        var counts = new JObject();
        var marker = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Task/UITaskGuideFinger.prefab");
        if (!marker || !marker.GetComponent<Animator>().runtimeAnimatorController)
            throw new InvalidOperationException("Missing original guide animation.");

        Edit("Battle/UIBattleStage", dryRun, counts, root =>
        {
            var target = Attach(Find(root, "SelectClick"), marker);
            Reference(root.GetComponent<UIBattleStage>(), "selectGuide", target);
        });

        Edit("Battle/UIBattleEntry", dryRun, counts, root =>
        {
            var target = Attach(Find(root, "StageClick"), marker);
            Reference(root.GetComponent<UIBattleEntry>(), "fixedGuide", target);
            foreach (var cell in root.GetComponentsInChildren<BattleRandomMapCellView>(true))
                Reference(cell, "eventGuide", Attach(Find(cell.gameObject, "RandomEventClick"), marker));

            Attach(Find(root, "RegionLabel"), marker, "Level/ExploreMapPage/SwitchMapBtn");
            Attach(Find(root, "ExploreLevelClick"), marker, "Level/ExploreMapPage/ExploreLevelBtn");
            Attach(Find(root, "MapMotion_SearchBtn"), marker, "Level/ExploreMapPage/SearchBtn");
            Attach(Find(root, "SearchBtn"), marker, "Level/BattleSearchPage/SearchBtn");
        });

        Edit("Explore/UIExploreBigMap", dryRun, counts, root =>
        {
            var areas = root.GetComponentsInChildren<ExploreBigMapAreaView>(true);
            foreach (var area in areas)
            {
                if (!area.name.StartsWith("Area", StringComparison.Ordinal)
                    || !int.TryParse(area.name.Substring(4), out int id) || id <= 0)
                    throw new InvalidOperationException(area.name);

                Attach(area.GetComponent<Button>(), marker, "Level/ExploreBigMapPage/" + id);
            }
        });

        Edit("Explore/UIExploreLevel", dryRun, counts, root =>
        {
            Attach(Find(root, "UpgradeClick"), marker, "Level/ExploreUpgradeLevelPage/UpgradeBtn");
        });

        return new JObject { ["ok"] = true, ["dryRun"] = dryRun, ["targets"] = counts }.ToString();
    }

    /// <summary>Owns the isolated prefab edit scope and releases it after every outcome.</summary>
    /// <param name="name">Relative widget path.</param>
    /// <param name="dryRun">Whether to discard the preview.</param>
    /// <param name="counts">Per-widget mount evidence.</param>
    /// <param name="edit">The component changes to apply.</param>
    private static void Edit(string name, bool dryRun, JObject counts, Action<GameObject> edit)
    {
        string path = folder + name + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root);
            counts[path] = root.GetComponentsInChildren<TaskGuideTarget>(true).Length;
            if (!dryRun && !PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new InvalidOperationException(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Checks that the existing button is unique in its owning subtree.</summary>
    /// <param name="root">Native widget or individual map cell.</param>
    /// <param name="name">Button authored by the original setup.</param>
    /// <returns>The button that still owns its business intention.</returns>
    private static Button Find(GameObject root, string name)
    {
        return root.GetComponentsInChildren<Button>(true).Single(item => item.name == name);
    }

    /// <summary>Persists the reference used by a dynamic projection.</summary>
    /// <param name="owner">The native view.</param>
    /// <param name="field">Serialized reference field.</param>
    /// <param name="target">Button-mounted target.</param>
    private static void Reference(Component owner, string field, TaskGuideTarget target)
    {
        var data = new SerializedObject(owner);
        data.FindProperty(field).objectReferenceValue = target;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Reuses the source guide animation and keeps dynamic mounts disabled until projection.</summary>
    /// <param name="button">Actual user-facing button.</param>
    /// <param name="marker">Original nested guide prefab.</param>
    /// <param name="key">Fixed guide path or empty for an instance-bound target.</param>
    /// <returns>Mounted target.</returns>
    private static TaskGuideTarget Attach(Button button, GameObject marker, string key = "")
    {
        var target = button.GetComponent<TaskGuideTarget>();
        if (!target)
            target = button.gameObject.AddComponent<TaskGuideTarget>();

        var existing = button.transform.Find(marker.name);
        var finger = existing ? existing.gameObject :
            (GameObject)PrefabUtility.InstantiatePrefab(marker, button.transform);
        var rect = (RectTransform)finger.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        var icon = (RectTransform)rect.Find("Finger");
        icon.anchorMin = icon.anchorMax = Vector2.one * .5f;
        icon.pivot = Vector2.up;
        icon.anchoredPosition = Vector2.zero;
        icon.localRotation = Quaternion.Euler(0f, 0f, 90f);
        icon.sizeDelta = Vector2.one * 100f;
        foreach (var graphic in finger.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        finger.SetActive(false);
        target.enabled = key.Length > 0;
        var data = new SerializedObject(target);
        data.FindProperty("targetKey").stringValue = key;
        data.FindProperty("finger").objectReferenceValue = finger;
        data.ApplyModifiedPropertiesWithoutUndo();

        return target;
    }
}
