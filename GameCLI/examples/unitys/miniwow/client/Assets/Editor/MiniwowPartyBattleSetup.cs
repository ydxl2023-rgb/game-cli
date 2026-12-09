using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Applies explicit native asset bindings for the source-backed party battle delivery.</summary>
[InitializeOnLoad]
public static class MiniwowPartyBattleSetup
{
    /// <summary>Single integration-owned request directory, outside runtime assets.</summary>
    private const string directory = "../tools/multi-party-battle/";

    /// <summary>Registers edit-mode requests without changing assets implicitly.</summary>
    static MiniwowPartyBattleSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Consumes one request only after compilation and imports have settled.</summary>
    private static void OnUpdate()
    {
        string request = directory + "setup.request";
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || !File.Exists(request))
            return;

        var input = JObject.Parse(File.ReadAllText(request));
        File.Delete(request);
        try
        {
            string operation = (string)input["operation"];
            if (operation == "equipment-confirm-inspect")
            {
                MiniwowAndroidBuildSetup.RequireIdentity();
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Data/Widgets/Blacksmith/UIBlacksmithConfirm.prefab");
                Selection.activeGameObject = asset;
                EditorGUIUtility.PingObject(asset);
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();

                File.WriteAllText(directory + "setup-result.json", new JObject {
                    ["ok"] = true,
                    ["operation"] = operation,
                    ["selectedPath"] = AssetDatabase.GetAssetPath(Selection.activeObject),
                    ["report"] = JObject.Parse(MiniwowBlacksmithConfirmationSetup.Preview())
                }.ToString());

                return;
            }
            if (operation == "equipment-confirm-preview" || operation == "equipment-confirm-repair"
                || operation == "equipment-catalog-preview" || operation == "equipment-catalog-repair")
            {
                string report = operation == "equipment-confirm-preview"
                    ? MiniwowBlacksmithConfirmationSetup.Preview()
                    : operation == "equipment-confirm-repair"
                        ? MiniwowBlacksmithConfirmationSetup.Apply((string)input["expectedPageSha256"])
                        : operation == "equipment-catalog-preview"
                            ? MiniwowBlacksmithCatalogSetup.Preview()
                            : MiniwowBlacksmithCatalogSetup.Apply((string)input["expectedPageSha256"],
                                (string)input["expectedRowSha256"]);
                string output = "Library/GameCLI/MultiPartyBattle/" + operation + ".json";
                File.WriteAllText(output, report);
                File.WriteAllText(directory + "setup-result.json", new JObject {
                    ["ok"] = true,
                    ["operation"] = operation,
                    ["report"] = output
                }.ToString());

                return;
            }
            if ((string)input["operation"] == "recruit")
                ConfigureRecruit(input);
            else if ((string)input["operation"] == "equipment")
            {
                MiniwowUiAdaptationSetup.ApplyEquipmentLayouts(true);
                MiniwowUiAdaptationSetup.ApplyEquipmentLayouts(false);
                var preview = JObject.Parse(MiniwowEquipmentSetup.Install(true));
                if (!(bool)preview["ok"])
                    throw new InvalidOperationException("Native equipment validation did not pass.");

                var applied = JObject.Parse(MiniwowEquipmentSetup.Install(false));
                if (!(bool)applied["ok"])
                    throw new InvalidOperationException("Native equipment installation did not pass.");
            }
            else if ((string)input["operation"] == "deployment")
            {
                var preview = JObject.Parse(MiniwowBattleDeploymentSetup.Install(true));
                if (!(bool)preview["ok"])
                    throw new InvalidOperationException("Native deployment validation did not pass.");

                var applied = JObject.Parse(MiniwowBattleDeploymentSetup.Install(false));
                if (!(bool)applied["ok"])
                    throw new InvalidOperationException("Native deployment installation did not pass.");

                File.WriteAllText("Library/GameCLI/MultiPartyBattle/native-deployment-install.json",
                    new JObject { ["preview"] = preview, ["applied"] = applied }.ToString());
            }
            else if ((string)input["operation"] == "member-mask-preview"
                || (string)input["operation"] == "member-mask-repair")
                ConfigureMemberMaskRenderers(input, (string)input["operation"] == "member-mask-preview");
            else if ((string)input["operation"] == "member-hud-preview")
            {
                File.WriteAllText("Library/GameCLI/MultiPartyBattle/native-member-hud-preview.json",
                    MiniwowBattleMemberHudSetup.Preview());
                File.WriteAllText("Library/GameCLI/MultiPartyBattle/native-member-hud-inspect-before.json",
                    MiniwowBattleMemberHudSetup.Inspect());
            }
            else if ((string)input["operation"] == "member-hud-repair")
            {
                File.WriteAllText("Library/GameCLI/MultiPartyBattle/native-member-hud-repair.json",
                    MiniwowBattleMemberHudSetup.Apply((string)input["expectedPageSha256"]));
                File.WriteAllText("Library/GameCLI/MultiPartyBattle/native-member-hud-inspect-after.json",
                    MiniwowBattleMemberHudSetup.Inspect());
            }
            else if ((string)input["operation"] == "grid-preview"
                || (string)input["operation"] == "grid-repair")
            {
                bool dryRun = (string)input["operation"] == "grid-preview";
                var report = JObject.Parse(MiniwowBattleDeploymentGridSetup.Install(dryRun));
                File.WriteAllText("Library/GameCLI/MultiPartyBattle/native-grid-"
                    + (dryRun ? "preview" : "repair") + ".json", report.ToString());
            }
            else if ((string)input["operation"] == "construction-rewards")
                ConfigureConstructionRewards();
            else if ((string)input["operation"] == "reward-preview"
                || (string)input["operation"] == "reward-repair")
            {
                bool dryRun = (string)input["operation"] == "reward-preview";
                var report = JObject.Parse(MiniwowBattlePartyPresentationSetup.RepairRewards(dryRun));
                File.WriteAllText("Library/GameCLI/MultiPartyBattle/native-reward-"
                    + (dryRun ? "preview" : "repair") + ".json", report.ToString());
            }
            else if ((string)input["operation"] == "reward-audit")
            {
                var audit = JObject.Parse(MiniwowBattlePartyAudit.AuditRewards());
                File.WriteAllText("Library/GameCLI/MultiPartyBattle/native-reward-audit.json", audit.ToString());
                if (!(bool)audit["ok"])
                    throw new InvalidOperationException("Reward card ownership did not pass the read-only audit.");
            }
            else if ((string)input["operation"] == "battle-audit")
            {
                var audit = JObject.Parse(MiniwowBattlePartyAudit.Audit());
                File.WriteAllText("Library/GameCLI/MultiPartyBattle/native-battle-audit.json", audit.ToString());
                if (!(bool)audit["ok"])
                    throw new InvalidOperationException("Installed battle resources did not pass the read-only audit.");
            }
            else if ((string)input["operation"] == "battle")
            {
                var preview = JObject.Parse(MiniwowBattlePartyPresentationSetup.Install(true));
                if (!(bool)preview["ok"])
                    throw new InvalidOperationException("Native battle validation did not pass.");

                var applied = JObject.Parse(MiniwowBattlePartyPresentationSetup.Install(false));
                if (!(bool)applied["ok"])
                    throw new InvalidOperationException("Native battle installation did not pass.");

                File.WriteAllText("Library/GameCLI/MultiPartyBattle/native-battle-install.json",
                    new JObject { ["preview"] = preview, ["applied"] = applied }.ToString());
            }
            else
                throw new InvalidOperationException("Unsupported party battle setup operation.");

            AssetDatabase.SaveAssets();
            File.WriteAllText(directory + "setup-result.json", new JObject { ["ok"] = true }.ToString());
        }
        catch (Exception error)
        {
            File.WriteAllText(directory + "setup-result.json",
                new JObject { ["ok"] = false, ["error"] = error.ToString() }.ToString());
            Debug.LogException(error);
        }
    }

    /// <summary>Inspects or repairs only the fifteen new member portrait stencil renderer dependencies.</summary>
    /// <param name="input">Explicit operation and, for mutation, the inspected page hash.</param>
    /// <param name="dryRun">Whether to inspect persistent identities without loading editable contents.</param>
    private static void ConfigureMemberMaskRenderers(JObject input, bool dryRun)
    {
        var inspected = JObject.Parse(MiniwowBattleMemberHudSetup.Inspect());
        string path = (string)inspected["path"];
        if (!dryRun && (string)input["expectedPageSha256"] != (string)inspected["sha256"])
            throw new InvalidOperationException("Member mask page changed after inspection.");

        var root = dryRun ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : PrefabUtility.LoadPrefabContents(path);
        try
        {
            var masks = root.GetComponentsInChildren<BattleMemberMask>(true);
            if (masks.Length != 15 || masks.Any(mask => mask.name != "mask"))
                throw new InvalidOperationException("Expected exactly fifteen authored member portrait masks.");

            var rows = new JArray();
            foreach (var mask in masks)
            {
                bool existed = mask.GetComponent<CanvasRenderer>();
                if (!dryRun && !existed)
                    mask.gameObject.AddComponent<CanvasRenderer>();

                rows.Add(new JObject { ["identity"] = GlobalObjectId.GetGlobalObjectIdSlow(mask.gameObject).ToString(),
                    ["existingRenderer"] = existed, ["hasRenderer"] = (bool)mask.GetComponent<CanvasRenderer>() });
            }

            if (!dryRun)
                PrefabUtility.SaveAsPrefabAsset(root, path);
            inspected["dryRun"] = dryRun;
            inspected["masks"] = rows;
            File.WriteAllText("Library/GameCLI/MultiPartyBattle/native-member-mask-"
                + (dryRun ? "preview" : "repair") + ".json", inspected.ToString());
        }
        finally
        {
            if (!dryRun)
                PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Installs the exact additional reward sprite and refreshes only the existing task reward bindings.</summary>
    private static void ConfigureConstructionRewards()
    {
        var source = (TextureImporter)AssetImporter.GetAtPath(
            "Assets/Data/Widgets/Common/Icons/material_76002.png");
        var destination = (TextureImporter)AssetImporter.GetAtPath("Assets/Data/Widgets/Common/Icons/big_exp.png");
        if (!source || !destination)
            throw new InvalidOperationException("Exact original construction reward textures are unavailable.");

        var settings = new TextureImporterSettings();
        source.ReadTextureSettings(settings);
        destination.SetTextureSettings(settings);
        destination.SaveAndReimport();
        MiniwowStoryDetailsSetup.RefreshRewardItems();

        const string path = "Assets/Data/Widgets/Opening/UIHomeOpening.prefab";
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var data = new SerializedObject(root.GetComponent<UIHomeOpening>());
        var ids = data.FindProperty("rewardItemIds");
        var sprites = data.FindProperty("rewardSprites");
        var forge = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/BlacksmithSettingConfig.bytes"));
        var tasks = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/TaskConfig.bytes"));
        var items = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/HomeBuildingItemConfig.bytes"));
        var rows = new JArray();
        foreach (var setting in forge["data"].Children<JProperty>())
        {
            foreach (string field in new[] { "RequiredTaskID", "ConstructionTaskID" })
            {
                int taskId = (int)setting.Value[field];
                foreach (var reward in tasks["data"][taskId.ToString()]["Rewards"])
                {
                    int itemId = (int)reward["Id"];
                    int index = Enumerable.Range(0, ids.arraySize)
                        .Single(value => ids.GetArrayElementAtIndex(value).intValue == itemId);
                    string iconPath = (string)items["data"][itemId.ToString()]["IconPath"];
                    var expected = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
                    if (!expected || sprites.GetArrayElementAtIndex(index).objectReferenceValue != expected)
                        throw new InvalidOperationException("Task reward has no exact sprite binding: " + itemId);

                    rows.Add(new JObject { ["taskId"] = taskId, ["itemId"] = itemId,
                        ["amount"] = reward["Num"], ["index"] = index, ["iconPath"] = iconPath,
                        ["spriteGuid"] = AssetDatabase.AssetPathToGUID(iconPath) });
                }
            }
        }

        File.WriteAllText("Library/GameCLI/MultiPartyBattle/native-construction-rewards.json",
            new JObject { ["ok"] = true, ["prefab"] = path,
                ["prefabGuid"] = AssetDatabase.AssetPathToGUID(path), ["rewards"] = rows }.ToString());
    }

    /// <summary>Configures original independent fragment sprites and binding aliases on the existing result page.</summary>
    /// <param name="input">Explicit sprite paths already imported through UnityCLI.</param>
    private static void ConfigureRecruit(JObject input)
    {
        foreach (string path in input["sprites"].Values<string>())
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        string prefab = "Assets/Data/Widgets/Recruit/UIRecruitCall.prefab";
        var root = PrefabUtility.LoadPrefabContents(prefab);
        try
        {
            var nodes = root.GetComponentsInChildren<Transform>(true);
            var fragments = nodes.Single(node => node.name == "Result_pieceTxt"
                || node.name == "ResultFragmentText");
            fragments.name = "ResultFragmentText";
            var trade = nodes.Single(node => node.name == "Result_trade_tradeIcon"
                || node.name == "ResultTradeIcon");
            trade.name = "ResultTradeIcon";
            PrefabUtility.SaveAsPrefabAsset(root, prefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
