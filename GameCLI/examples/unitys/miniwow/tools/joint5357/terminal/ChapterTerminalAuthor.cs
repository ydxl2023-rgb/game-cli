using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Authors and verifies the original final task caption in the existing Home prefab.</summary>
public static class ChapterTerminalAuthor
{
    /// <summary>Native Home widget with the independent chapter and task hit regions.</summary>
    private const string path = "Assets/Data/Widgets/Home/UIHome.prefab";

    /// <summary>Original package dimensions to the 1080-wide portrait canvas.</summary>
    private const float unit = 1.5f;

    /// <summary>Converts the chapter plate bounds to the original 86 by 86 icon hit region.</summary>
    private static readonly Vector4 chapterPadding = new Vector4(3, 1, 3, -60) * unit;

    /// <summary>Checks the exported caption against the original status-three text.</summary>
    /// <returns>Localized text to bake into the fixed native label.</returns>
    private static string Caption()
    {
        var source = JObject.Parse(File.ReadAllText("../tools/joint5357/terminal/caption.json"));
        var language = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes"))["data"];
        string key = (string)source["language"];
        string caption = (string)language[key];
        if (string.IsNullOrEmpty(caption) || caption != (string)source["label"]["text"])
            throw new InvalidDataException(key);

        return caption;
    }

    /// <summary>Creates one noninteractive caption, preserving the original hit targets and font.</summary>
    /// <returns>Persisted caption geometry and verified dependency count.</returns>
    public static string Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            throw new InvalidOperationException("Wait for an idle editor.");

        var dependencies = AssetDatabase.GetDependencies(path, true);
        string caption = Caption();
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var binding = new SerializedObject(root.GetComponent<UIHome>());
            var field = binding.FindProperty("taskTerminal");
            if (field == null)
                throw new InvalidOperationException("Compile UIHome before authoring the terminal caption.");

            var bar = (GameObject)binding.FindProperty("taskControl").objectReferenceValue;
            var plate = bar.transform.Find("TaskChapterPlate").GetComponent<Image>();
            plate.raycastPadding = chapterPadding;
            var progress = bar.transform.Find("TaskProgress").GetComponent<Text>();
            var node = bar.transform.Find("TaskTerminal") as RectTransform;
            if (!node)
            {
                var label = new GameObject("TaskTerminal", typeof(RectTransform), typeof(Text));
                label.layer = progress.gameObject.layer;
                node = (RectTransform)label.transform;
                node.SetParent(bar.transform, false);
            }

            node.SetSiblingIndex(progress.transform.GetSiblingIndex() + 1);
            node.anchorMin = Vector2.up;
            node.anchorMax = Vector2.up;
            node.pivot = Vector2.up;
            node.anchoredPosition = new Vector2(58 + 104, -12 - 11) * unit;
            node.sizeDelta = new Vector2(116, 39) * unit;
            var text = node.GetComponent<Text>();
            text.font = progress.font;
            text.fontSize = Mathf.RoundToInt(28 * unit);
            text.fontStyle = FontStyle.Normal;
            text.alignment = TextAnchor.UpperLeft;
            text.color = Color.white;
            text.raycastTarget = false;
            text.resizeTextForBestFit = false;
            text.text = caption;
            node.gameObject.SetActive(false);
            field.objectReferenceValue = node.gameObject;
            binding.ApplyModifiedPropertiesWithoutUndo();
            if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new InvalidOperationException(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        var current = AssetDatabase.GetDependencies(path, true);
        if (!dependencies.OrderBy(item => item).SequenceEqual(current.OrderBy(item => item)))
            throw new InvalidDataException("Home dependencies changed.");

        return Verify();
    }

    /// <summary>Rechecks the persisted widget reference, geometry and the independent chapter button.</summary>
    /// <returns>Verification summary suitable for recording with the export evidence.</returns>
    public static string Verify()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var binding = new SerializedObject(prefab.GetComponent<UIHome>());
        var bar = (GameObject)binding.FindProperty("taskControl").objectReferenceValue;
        var target = (GameObject)binding.FindProperty("taskTerminal").objectReferenceValue;
        var text = target.GetComponent<Text>();
        var rect = text.rectTransform;
        var plate = bar.transform.Find("TaskChapterPlate").GetComponent<Image>();
        if (target.activeSelf || rect.parent != bar.transform || text.raycastTarget || text.text != Caption()
            || text.font != bar.transform.Find("TaskProgress").GetComponent<Text>().font || !text.font
            || text.fontSize != 42 || text.fontStyle != FontStyle.Normal || text.alignment != TextAnchor.UpperLeft
            || rect.anchoredPosition != new Vector2(243f, -34.5f) || rect.sizeDelta != new Vector2(174f, 58.5f)
            || !plate.raycastTarget || plate.raycastPadding != chapterPadding
            || !plate.GetComponent<Button>().interactable || !bar.GetComponent<Button>().interactable)
            throw new InvalidDataException("Terminal caption or chapter input mismatch.");

        return text.text + " " + rect.anchoredPosition + " " + rect.sizeDelta + " plate=" + plate.raycastPadding
            + " dependencies=" + AssetDatabase.GetDependencies(path, true).Length;
    }
}
