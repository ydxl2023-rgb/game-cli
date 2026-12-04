using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Authors the recovered ScreenFocus pixel conversion and original loading-page reveal.</summary>
public static class MiniwowBattleTransitionSetup
{
    /// <summary>Existing complete battle page, including its passage overlay.</summary>
    private const string page = "Assets/Data/Widgets/BattleEntry/UIFight.prefab";

    /// <summary>Plans or authors calibrated source-pixel and loading presentation values.</summary>
    /// <param name="dryRun">Whether to inspect without modifying assets.</param>
    /// <returns>The source mechanism and disclosed recording-based latency adaptation.</returns>
    public static string Install(bool dryRun)
    {
        var plan = new JObject
        {
            ["dryRun"] = dryRun,
            ["source"] = "BuildingGameMode.EnterGroupBattle / SceneManager.EnterSingleScene / UILoadingFadeOutView",
            ["sourcePixelWidth"] = 1080,
            ["sourceRenderResolutionInferred"] = true,
            ["recordedLoadingHoldSeconds"] = 1.34,
            ["nativeFadeSeconds"] = 1,
            ["offlineDifference"] = "Recorded latency hold replaces unavailable original network/asset loading time"
        };
        if (dryRun)
            return plan.ToString();

        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            Apply(root);
            PrefabUtility.SaveAsPrefabAsset(root, page);
            AssetDatabase.SaveAssets();
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        return plan.ToString();
    }

    /// <summary>Restores the native full-screen loading layer and serialized references.</summary>
    /// <param name="root">Loaded battle-page contents.</param>
    public static void Apply(GameObject root)
    {
        var view = root.GetComponentInChildren<BattlePassageView>(true);
        var existing = view.GetComponentsInChildren<RectTransform>(true)
            .SingleOrDefault(rect => rect.name == "BattleLoadingFade");
        var fade = existing ? existing : (RectTransform)new GameObject("BattleLoadingFade",
            typeof(RectTransform), typeof(Image)).transform;
        fade.SetParent(view.transform, false);
        fade.anchorMin = Vector2.zero;
        fade.anchorMax = Vector2.one;
        fade.offsetMin = Vector2.zero;
        fade.offsetMax = Vector2.zero;
        fade.localScale = Vector3.one;
        fade.SetAsLastSibling();
        var image = fade.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = true;
        fade.gameObject.SetActive(false);
        var data = new SerializedObject(view);
        data.FindProperty("entryLoadingFade").objectReferenceValue = image;
        data.FindProperty("entryLoadingHold").floatValue = 1.34f;
        var material = (Material)data.FindProperty("irisTemplate").objectReferenceValue;
        material.SetFloat("sourcePixelWidth", 1080);
        EditorUtility.SetDirty(material);
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}
