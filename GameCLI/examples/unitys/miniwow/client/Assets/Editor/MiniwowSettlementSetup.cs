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

        File.Delete(request);
        try
        {
            Install();
            File.WriteAllText("../tools/ui-polish/settlement-bind-result.json", "{\"ok\":true}");
        }
        catch (System.Exception exception)
        {
            File.WriteAllText("../tools/ui-polish/settlement-bind-result.json",
                new JObject { ["ok"] = false, ["error"] = exception.ToString() }.ToString());
            Debug.LogException(exception);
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
