using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Attaches original task fingers only to the existing matching gameplay buttons.</summary>
[InitializeOnLoad]
public static partial class MiniwowPageGuideTargetsSetup
{
    /// <summary>Explicit stopped-Editor native authoring request.</summary>
    private const string request = "Library/GameCLI/MW076/page-targets.request";

    /// <summary>Installed widget folder.</summary>
    private const string folder = "Assets/Data/Widgets/";

    /// <summary>Installs the existing explicit preview and apply queue pattern.</summary>
    static MiniwowPageGuideTargetsSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Processes one request while Play and script compilation are stopped.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        var input = JObject.Parse(File.ReadAllText(request));
        File.Delete(request);
        string output = (string)input["resultPath"];
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            bool preview = (bool)input["dryRun"];
            var pages = new JArray();
            if (input.Value<bool>("sideEffects"))
                SideEffects(preview, pages);
            else if (input.Value<bool>("sideTasks"))
                SideTargets(preview, pages);
            else if (input.Value<bool>("statueOnly"))
                Edit("Statue/UIStatue", preview, pages, MiniwowArenaSetup.StatuePromotionTargets);
            else if (input.Value<bool>("activityTargets"))
                ActivityTargets(preview, pages);
            else
                ChapterTargets(preview, pages);

            var result = new JObject
            {
                ["ok"] = true,
                ["dryRun"] = preview,
                ["pages"] = pages
            };

            File.WriteAllText(output, result.ToString());
        }
        catch (Exception exception)
        {
            var result = new JObject
            {
                ["ok"] = false,
                ["error"] = exception.ToString()
            };

            File.WriteAllText(output, result.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Binds source activity paths to their actual selected controls and worker template.</summary>
    /// <param name="preview">Discard prefab changes when true.</param>
    /// <param name="pages">Collected native references for review.</param>
    private static void ActivityTargets(bool preview, JArray pages)
    {
        Edit("ManorDungeon/UIManorDungeonStart", preview, pages, root =>
            Attach(root, "sweepBtn", "ManorDungeon/ManorDungeonStartPage/sweepBtn"));
        Edit("ManorDungeon/UIManorDungeonDialogs", preview, pages, root =>
            Attach(root, "sweepBtn", "ManorDungeon/ManorDungeonSweepPage/sweepBtn"));
        Edit("Statue/UIStatue", preview, pages, MiniwowArenaSetup.StatuePromotionTargets);
        Edit("Hero/UIHero", preview, pages, root =>
        {
            // The source roster tab is already selected. Clicking it only acknowledges the finger.
            var deploy = root.GetComponentsInChildren<Button>(true).Single(item => item.name == "DeployClick");
            var icon = deploy.transform.parent.Find("Selected/TabIcon").GetComponent<Image>();
            var button = icon.GetComponent<Button>();
            if (!button)
                button = icon.gameObject.AddComponent<Button>();

            icon.raycastTarget = true;
            button.targetGraphic = icon;
            Attach(icon.gameObject, icon.name, "Hero/HeroMainPage/pageList/1");
        });
        Edit("Manor/UIManorWorker", preview, pages, root =>
            Attach(root, "ChooseClick", string.Empty, root.GetComponent<UIManorWorker>()));
        Edit("Manor/UIManor", preview, pages, root =>
        {
            Attach(root, "bagBtn", "Manor/ManorMainPage/rightFuncList/2");
            Attach(root, "upgradeBtn", "Manor/ManorWorkerInfoPage/upgradeBtn");
        });
    }

    /// <summary>Preserves the original chapter-only authoring request.</summary>
    /// <param name="preview">Discard prefab changes when true.</param>
    /// <param name="pages">Collected native references for review.</param>
    private static void ChapterTargets(bool preview, JArray pages)
    {
        Edit("Home/UIHome", preview, pages, root =>
        {
            var entry = root.GetComponentsInChildren<RectTransform>(true).Single(node => node.name == "Entry402");
            Attach(entry.gameObject, "OpenClick", "Main/MainPage/Tabs/0");
        });
        Edit("Hero/UIHero", preview, pages, root =>
            Attach(root, "DeployClick", "Hero/DeployHeroPage/deployBtn"));
        Edit("Recruit/UIRecruitCall", preview, pages, root =>
        {
            Attach(root, "DrawClick", "Hero/HeroCallMainPage/firstCallBtn");
            Attach(root, "AgainClick", "Hero/HeroCallMainPage/againCallBtn");
        });
        Edit("Inn/UIInn", preview, pages, root =>
            Attach(root, "UpgradeClick", "Consumable/ConsumableShopPage/panel/upgradeBtn"));
        Edit("Hospital/UIHospital", preview, pages, root =>
            Attach(root, "UpgradeClick", "Consumable/ConsumableShopPage/panel/upgradeBtn"));
        Edit("Common/Micros/UIShopOffer", preview, pages, root =>
            Attach(root, "SelectClick", "Shop/TradeMarketPage/SellItems/0/BuyBtn", root.GetComponent<UIShopOffer>()));
        Edit("Common/Micros/UIBlacksmithEntry", preview, pages, root =>
            Attach(root, "SelectClick", string.Empty, root.GetComponent<UIBlacksmithEntry>()));
        Edit("Common/Micros/UIBlacksmithHero", preview, pages, root =>
            Attach(root, "DealClick", string.Empty, root.GetComponent<UIBlacksmithHero>()));
        Edit("Blacksmith/UIBlacksmithConfirm", preview, pages, root =>
            Attach(root, "ConfirmClick", "Forge/ForgePage/forgeBtn", root.GetComponent<UIBlacksmithConfirm>()));
        Edit("Blacksmith/UIBlacksmith", preview, pages, root =>
        {
            Attach(root, "UpgradeClick", "Forge/EquipmentShopPage/panel/upgradeBtn");
            Attach(root, "RecommendClick", "Forge/EquipmentShopPage/recommendCom");
            Attach(root, "DetailTrade", "Forge/ForgeFinishPage/com/dealBtn",
                root.GetComponent<UIBlacksmith>(), "resultGuide");
            var row = root.GetComponentsInChildren<UIDealItem>(true).Single();
            Attach(row.gameObject, "DealButton", string.Empty, row);
        });
    }

    /// <summary>Edits an isolated native prefab and preserves its existing asset identity.</summary>
    /// <param name="name">Widget address relative to the installed folder.</param>
    /// <param name="preview">Whether to discard the prepared changes.</param>
    /// <param name="pages">Accumulated target evidence.</param>
    /// <param name="configure">Exact source-backed button bindings for this widget.</param>
    private static void Edit(string name, bool preview, JArray pages, Action<GameObject> configure)
    {
        string path = folder + name + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            configure(root);
            var targets = new JArray();
            foreach (var target in root.GetComponentsInChildren<TaskGuideTarget>(true))
            {
                var fields = new SerializedObject(target);
                var finger = (GameObject)fields.FindProperty("finger").objectReferenceValue;
                if (!target.GetComponent<Button>() || !finger || finger.activeSelf)
                    throw new InvalidDataException(path + " " + target.name);

                targets.Add(new JObject {
                    ["button"] = target.name,
                    ["key"] = fields.FindProperty("targetKey").stringValue,
                    ["enabled"] = target.enabled
                });
            }

            if (!preview && !PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new InvalidOperationException(path);

            pages.Add(new JObject {
                ["path"] = path,
                ["targets"] = targets
            });
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Restores the same noninteractive stretched finger used by other product guides.</summary>
    /// <param name="scope">Exact existing widget or list row.</param>
    /// <param name="name">Unique actual button within that scope.</param>
    /// <param name="key">Original static token, or an empty initial key for indexed rows.</param>
    /// <param name="owner">Runtime row or contextual owner that enables the button.</param>
    /// <param name="field">Serialized guide reference owned by that widget.</param>
    private static void Attach(GameObject scope, string name, string key, Component owner = null,
        string field = "guideTarget")
    {
        var button = scope.GetComponentsInChildren<Button>(true).Single(value => value.name == name);
        var target = button.GetComponent<TaskGuideTarget>();
        if (!target)
            target = button.gameObject.AddComponent<TaskGuideTarget>();

        target.enabled = !owner;
        var fields = new SerializedObject(target);
        var finger = (GameObject)fields.FindProperty("finger").objectReferenceValue;
        if (!finger)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Task/UITaskGuideFinger.prefab");
            finger = (GameObject)PrefabUtility.InstantiatePrefab(asset, button.transform);
        }

        var rect = (RectTransform)finger.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        foreach (var graphic in finger.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        finger.SetActive(false);
        fields.FindProperty("targetKey").stringValue = key;
        fields.FindProperty("finger").objectReferenceValue = finger;
        fields.ApplyModifiedPropertiesWithoutUndo();
        if (owner)
        {
            var binding = new SerializedObject(owner);
            binding.FindProperty(field).objectReferenceValue = target;
            binding.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
