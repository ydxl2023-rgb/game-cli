using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Binds formally authored village UI to original art and contextual guide targets.</summary>
[InitializeOnLoad]
public static class MiniwowSettlementSetup
{
    /// <summary>Existing native objects whose presentation depends on the current village row.</summary>
    private static readonly string[] configuredContentNames = new[] {
        "CurrentRank", "CurrentLevel", "CurrentName", "CurrentNameBack", "Arrow",
        "Benefit1Back", "Benefit1Decor", "Benefit1Icon", "Benefit1Text",
        "Benefit2Back", "Benefit2Decor", "Benefit2Icon", "Benefit2Text"
    };

    /// <summary>Registers the explicit edit-mode binding request processor.</summary>
    static MiniwowSettlementSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Imports original sprites and binds the village popup and leader plate.</summary>
    public static void Install()
    {
        var borders = JArray.Parse(File.ReadAllText("../tools/ui-polish/slice-borders.json"));
        foreach (string file in Directory.GetFiles("Assets/Data/Widgets/Home/Settlement", "*.png"))
        {
            string asset = file.Replace('\\', '/');
            var importer = (TextureImporter)AssetImporter.GetAtPath(asset);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            var original = borders.FirstOrDefault(row =>
                Path.GetFileName((string)row["path"]) == Path.GetFileName(file));
            if (original != null)
            {
                var border = original["border"];
                importer.spriteBorder = new Vector4((float)border[0], (float)border[1],
                    (float)border[2], (float)border[3]);
            }

            importer.SaveAndReimport();
        }

        BindPopup();
        BindLeader();
        AssetDatabase.SaveAssets();
    }

    /// <summary>Processes a binding request only outside Play Mode and compilation.</summary>
    private static void Poll()
    {
        const string request = "../tools/ui-polish/settlement-bind.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        string operation = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            var result = new JObject { ["ok"] = true };
            if (operation == "growth-feedback-preview")
                result["result"] = JObject.Parse(MiniwowGrowthFeedbackSetup.PreviewSettlement());
            else if (operation.StartsWith("growth-feedback-apply ", System.StringComparison.Ordinal))
                result["result"] = JObject.Parse(MiniwowGrowthFeedbackSetup.ApplySettlement(
                    operation.Substring("growth-feedback-apply ".Length).Trim()));
            else if (operation == "growth-feedback-inspect")
                result["result"] = JObject.Parse(MiniwowGrowthFeedbackSetup.InspectSettlement());
            else if (operation == "growth-feedback-validate")
                result["result"] = JObject.Parse(MiniwowGrowthFeedbackSetup.ValidateSettlement());
            else if (operation == "configuration-content-preview")
                result["result"] = BindConfigurationContent(false);
            else if (operation == "configuration-content-apply")
                result["result"] = BindConfigurationContent(true);
            else if (operation == "growth-upgrade-button")
                BindGrowthUpgradeButton();
            else
                Install();

            File.WriteAllText("../tools/ui-polish/settlement-bind-result.json", result.ToString());
        }
        catch (System.Exception exception)
        {
            File.WriteAllText("../tools/ui-polish/settlement-bind-result.json",
                new JObject { ["ok"] = false, ["error"] = exception.ToString() }.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Previews or binds existing configuration-dependent objects without rebuilding the popup.</summary>
    /// <param name="apply">Whether to save the thirteen verified object references.</param>
    /// <returns>The exact object names and saved binding status.</returns>
    private static JObject BindConfigurationContent(bool apply)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        const string path = "Assets/Data/Widgets/Home/UIHomeSettlement.prefab";
        string[] names = configuredContentNames;

        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var nodes = root.GetComponentsInChildren<Transform>(true);
            var content = names.Select(name => nodes.Single(node => node.name == name).gameObject).ToArray();
            var binding = new SerializedObject(root.GetComponent<UIHomeSettlement>());
            if (apply)
            {
                AssignConfigurationContent(binding, root);
                binding.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var savedBinding = new SerializedObject(saved.GetComponent<UIHomeSettlement>());
                var savedField = savedBinding.FindProperty("configuredContent");
                if (savedField.arraySize != names.Length)
                    throw new System.InvalidOperationException("Settlement content binding count changed.");

                for (int index = 0; index < names.Length; index++)
                {
                    var node = (GameObject)savedField.GetArrayElementAtIndex(index).objectReferenceValue;
                    if (!node || node.name != names[index] || !node.transform.IsChildOf(saved.transform))
                        throw new System.InvalidOperationException("Settlement content binding owner changed.");
                }
            }

            return new JObject { ["applied"] = apply, ["objects"] = new JArray(names),
                ["count"] = content.Length, ["savedReferencesVerified"] = apply };
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Binds the same required objects for narrow repair and complete native authoring.</summary>
    /// <param name="binding">The actual popup component's serialized fields.</param>
    /// <param name="root">The owned native popup root.</param>
    private static void AssignConfigurationContent(SerializedObject binding, GameObject root)
    {
        var nodes = root.GetComponentsInChildren<Transform>(true);
        var field = binding.FindProperty("configuredContent");
        field.arraySize = configuredContentNames.Length;
        for (int index = 0; index < configuredContentNames.Length; index++)
            field.GetArrayElementAtIndex(index).objectReferenceValue =
                nodes.Single(node => node.name == configuredContentNames[index]).gameObject;
    }

    /// <summary>Binds only the new promotion input gate on the existing native popup.</summary>
    private static void BindGrowthUpgradeButton()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        const string path = "Assets/Data/Widgets/Home/UIHomeSettlement.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var button = root.GetComponentsInChildren<Button>(true).Single(node => node.name == "UpgradeClick");
            var binding = new SerializedObject(root.GetComponent<UIHomeSettlement>());
            binding.FindProperty("upgradeButton").objectReferenceValue = button;
            binding.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            AssetDatabase.SaveAssets();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Applies original fonts, tint and responsive popup ownership.</summary>
    private static void BindPopup()
    {
        const string path = "Assets/Data/Widgets/Home/UIHomeSettlement.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var nodes = root.GetComponentsInChildren<Transform>(true).ToDictionary(node => node.name);
            var content = (RectTransform)nodes["PopupContent"];
            content.anchorMin = Vector2.one * 0.5f;
            content.anchorMax = content.anchorMin;
            content.pivot = Vector2.one * 0.5f;
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(1080f, 1920f);
            var fit = root.GetComponent<HomePopupFit>();
            if (!fit)
                fit = root.AddComponent<HomePopupFit>();

            var fitSettings = new SerializedObject(fit);
            fitSettings.FindProperty("content").objectReferenceValue = content;
            fitSettings.FindProperty("designBounds").vector2Value = new Vector2(1080f, 2120f);
            fitSettings.ApplyModifiedPropertiesWithoutUndo();
            var shade = nodes["Shade"].GetComponent<Image>();
            shade.color = new Color(0f, 0f, 0f, 0.65f);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.offsetMin = Vector2.zero;
            shade.rectTransform.offsetMax = Vector2.zero;
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = graphic.name == "Shade" || graphic.GetComponent<Button>();

            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.sprite && image.sprite.border != Vector4.zero)
                {
                    image.type = Image.Type.Sliced;
                    image.pixelsPerUnitMultiplier = 2f / 3f;
                }
            }

            foreach (var text in root.GetComponentsInChildren<Text>(true))
            {
                bool regular = text.name == "Requirement" || text.name == "Cost" || text.name == "Feedback";
                string font = regular ? "fangzhenglanting" : "hanyijingkai";
                text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/" + font + ".ttf");
                text.supportRichText = true;
                if (text.name.StartsWith("Benefit"))
                    text.color = new Color32(39, 19, 12, 255);
            }

            nodes["Title"].GetComponent<Text>().color = new Color32(255, 220, 0, 255);
            nodes["DetailsBack"].GetComponent<Image>().color = Color.white;
            var binding = new SerializedObject(root.GetComponent<UIHomeSettlement>());
            binding.FindProperty("upgradeButton").objectReferenceValue = nodes["UpgradeClick"].GetComponent<Button>();
            AssignConfigurationContent(binding, root);
            binding.ApplyModifiedPropertiesWithoutUndo();

            nodes["Requirement"].GetComponent<Text>().alignment = TextAnchor.MiddleLeft;
            foreach (string name in new[] { "PreviewBack", "RequirementsBack" })
                nodes[name].GetComponent<Image>().color = new Color32(140, 116, 88, 255);

            foreach (string name in new[] { "Benefit1Decor", "Benefit2Decor", "Benefit3Decor" })
                nodes[name].GetComponent<Image>().color = new Color32(169, 142, 94, 255);

            foreach (string name in new[] { "CurrentRank", "CurrentLevel", "NextRank", "NextLevel" })
                nodes[name].GetComponent<Image>().preserveAspect = true;
            BindGuide(nodes["UpgradeClick"].GetComponent<Button>(), "Main/GuildMainPage/UpgradeBtn");
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Binds the existing authored leader plate without rebuilding the Home page.</summary>
    private static void BindLeader()
    {
        const string path = "Assets/Data/Widgets/Home/UIHome.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var plate = root.GetComponentsInChildren<Transform>(true).Single(node => node.name == "LeaderPlate");
            var button = plate.GetComponent<Button>();
            if (!button)
                button = plate.gameObject.AddComponent<Button>();

            button.targetGraphic = plate.GetComponent<Image>();
            button.targetGraphic.raycastTarget = true;
            var fields = new SerializedObject(root.GetComponent<UIHome>());
            fields.FindProperty("settlementButton").objectReferenceValue = button;
            fields.ApplyModifiedPropertiesWithoutUndo();
            BindGuide(button, "Main/MainPage/LeaderCom");
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Reuses the authored guide finger and exact original target identity.</summary>
    /// <param name="button">The actual business button.</param>
    /// <param name="key">Original guide target.</param>
    private static void BindGuide(Button button, string key)
    {
        var marker = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Task/UITaskGuideFinger.prefab");
        var existing = button.transform.Find(marker.name);
        var finger = existing ? existing.gameObject
            : (GameObject)PrefabUtility.InstantiatePrefab(marker, button.transform);
        var rect = (RectTransform)finger.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        foreach (var graphic in finger.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        finger.SetActive(false);
        var target = button.GetComponent<TaskGuideTarget>();
        if (!target)
            target = button.gameObject.AddComponent<TaskGuideTarget>();

        var fields = new SerializedObject(target);
        fields.FindProperty("targetKey").stringValue = key;
        fields.FindProperty("finger").objectReferenceValue = finger;
        fields.ApplyModifiedPropertiesWithoutUndo();
    }
}
