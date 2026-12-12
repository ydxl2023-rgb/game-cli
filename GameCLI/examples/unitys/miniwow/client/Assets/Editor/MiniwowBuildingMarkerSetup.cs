using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Authors decoded passive building markers without rebuilding the existing page.</summary>
[InitializeOnLoad]
public static class MiniwowBuildingMarkerSetup
{
    /// <summary>Explicit edit-mode authoring request, never consumed in Play Mode.</summary>
    private const string requestPath = "Library/GameCLI/ChapterOneCloseout/markers.request";

    /// <summary>Existing page whose GUID and metadata contract are retained.</summary>
    private const string prefabPath = "Assets/Data/Widgets/Home/UIHomeBuildingEntries.prefab";

    /// <summary>Installs the explicit native authoring request listener.</summary>
    static MiniwowBuildingMarkerSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Preserves the original title root pivot and child geometry.</summary>
    /// <param name="title">Existing bound title text, retained by Metadata.</param>
    /// <returns>The independently projected title root.</returns>
    public static RectTransform ConfigureTitle(Text title)
    {
        string name = title.name + "Mount";
        var parent = title.transform.parent;
        var mount = parent.name == name ? (RectTransform)parent : Rect(parent, name);
        mount.anchorMin = new Vector2(0.5f, 0.5f);
        mount.anchorMax = mount.anchorMin;
        mount.pivot = new Vector2(0.5f, 0f);
        mount.sizeDelta = new Vector2(100f, 29f);
        mount.localScale = Vector3.one * 1.5f;
        title.transform.SetParent(mount, false);
        Layout(title.rectTransform, new Vector2(4f, -2f), new Vector2(92f, 32f));
        Style(title, 22, new Color32(83, 228, 37, 255), new Color32(33, 53, 27, 255));

        return mount;
    }

    /// <summary>Applies only the source-backed passive-marker patch to the current page and scene.</summary>
    public static void Apply()
    {
        ValidateIdentity();
        var definition = JObject.Parse(File.ReadAllText(
            "../tools/first-battle/fidelity/goal-progress19/original-world-markers.json"));
        foreach (string name in new[] { "hub_bg_4", "hub_bg_26", "hub_icon_14" })
        {
            string path = "Assets/Data/Widgets/Hospital/Resources/" + name + ".png";
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var titles = root.GetComponentsInChildren<Text>(true).Where(item =>
                item.name == "BuildingName" || item.name.EndsWith("Title", StringComparison.Ordinal)).ToArray();
            var binding = new SerializedObject(root.GetComponent<UIHomeBuildingEntries>());
            var residentTitles = binding.FindProperty("residentTitles");
            for (int index = 0; index < residentTitles.arraySize; index++)
            {
                var current = (RectTransform)residentTitles.GetArrayElementAtIndex(index).objectReferenceValue;
                var text = current.GetComponent<Text>() ?? current.GetComponentInChildren<Text>(true);
                residentTitles.GetArrayElementAtIndex(index).objectReferenceValue = ConfigureTitle(text);
            }

            var title = titles.Single(item => item.name == "BuildingName");
            binding.FindProperty("buildingTitle").objectReferenceValue = ConfigureTitle(title);
            var people = BuildMarker(root.transform, definition, "BuildingPeopleBubble", "HospitalPeople");
            var revenue = BuildMarker(root.transform, definition, "BuildingResTipsBubble", "HospitalRevenue");
            binding.FindProperty("hospitalPeople").objectReferenceValue = people;
            binding.FindProperty("hospitalRevenue").objectReferenceValue = revenue;
            binding.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        string homePath = (string)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"))["data"]["10002"]["Path"];
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(homePath);
        bool opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(homePath, OpenSceneMode.Additive);
        try
        {
            var nodes = scene.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<Transform>(true)).ToArray();
            var home = nodes.Select(item => item.GetComponent<HomeScene>()).Single(item => item);
            var hospital = nodes.Single(item => item.name == "Hospital_60018");
            var anchor = hospital.Find("PeopleBubble");
            if (!anchor)
                throw new InvalidOperationException("Original hospital PeopleBubble mount is absent.");

            var binding = new SerializedObject(home);
            binding.FindProperty("hospitalPeopleAnchor").objectReferenceValue = anchor;
            binding.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Processes a validated dry-run or explicit apply request.</summary>
    private static void Poll()
    {
        if (!File.Exists(requestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        string action = File.ReadAllText(requestPath).Trim();
        File.Delete(requestPath);
        var result = new JObject { ["action"] = action };
        try
        {
            ValidateIdentity();
            if (action == "apply")
                Apply();
            else if (action != "dry-run")
                throw new InvalidOperationException("Unknown marker authoring action.");

            result["passed"] = true;
            result["prefab"] = prefabPath;
        }
        catch (Exception exception)
        {
            result["passed"] = false;
            result["error"] = exception.ToString();
            Debug.LogException(exception);
        }

        File.WriteAllText("Library/GameCLI/ChapterOneCloseout/markers-" + action + ".json", result.ToString());
    }

    /// <summary>Rejects authoring outside the explicitly bound product.</summary>
    private static void ValidateIdentity()
    {
        var identity = JObject.Parse(File.ReadAllText("ProjectSettings/GameCLIProject.json"));
        if ((string)identity["projectId"] != "p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3"
            || (string)identity["unityProjectId"] != "83c29c9f-21c1-4597-9691-6707ca146fa7")
            throw new InvalidOperationException("Marker authoring product identity mismatch.");

        if (!AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath))
            throw new InvalidOperationException("Existing hospital entry prefab is absent.");
    }

    /// <summary>Creates original geometry and individual sprites from retained decoded component data.</summary>
    /// <param name="parent">Existing full-stretch page.</param>
    /// <param name="definition">Decoded original component metadata.</param>
    /// <param name="componentName">Original component identity.</param>
    /// <param name="name">Stable authored target node name.</param>
    /// <returns>The marker root with its original pivot.</returns>
    private static RectTransform BuildMarker(Transform parent, JObject definition, string componentName, string name)
    {
        var component = definition["components"].Single(item => (string)item["name"] == componentName);
        var root = Rect(parent, name);
        root.anchorMin = new Vector2(0.5f, 0.5f);
        root.anchorMax = root.anchorMin;
        root.sizeDelta = new Vector2((float)component["width"], (float)component["height"]);
        var pivot = component["rootGeometry"]["pivot"];
        root.pivot = new Vector2((float)pivot[0], 1f - (float)pivot[1]);
        root.localScale = Vector3.one * 1.5f;
        foreach (var child in component["children"])
        {
            string sourceName = (string)child["name"];
            if (sourceName == "Button")
                continue;

            bool textNode = (int)child["kind"] == 6;
            string childName = textNode ? name + "Count" : name + sourceName;
            var rect = Rect(root, childName);
            var size = child["size"] ?? child["sourceSize"];
            Layout(rect, new Vector2((float)child["x"], (float)child["y"]), new Vector2((float)size[0], (float)size[1]));
            var scale = child["scale"];
            rect.localScale = scale == null ? Vector3.one : new Vector3((float)scale[0], (float)scale[1], 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, -(float)child["rotation"]);
            if (textNode)
            {
                var text = rect.GetComponent<Text>() ?? rect.gameObject.AddComponent<Text>();
                var format = child["textFormat"];
                Style(text, (int)format["size"], Color(format["color"]), Color(format["outline"][0]));
                text.text = string.Empty;
            }
            else
            {
                string assetName = (string)child["sourceName"] ?? (name == "HospitalPeople" ? "hub_icon_14" : "big_gold");
                string path = assetName == "big_gold" ? "Assets/Data/Widgets/Common/Icons/big_gold.png"
                    : "Assets/Data/Widgets/Hospital/Resources/" + assetName + ".png";
                var image = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                image.preserveAspect = (int)child["kind"] == 4 && (int)child["loader"]["fill"] != 4;
                image.raycastTarget = false;
                if (child["pivot"] != null)
                {
                    var imagePivot = child["pivot"];
                    rect.pivot = new Vector2((float)imagePivot[0], 1f - (float)imagePivot[1]);
                    rect.anchoredPosition += new Vector2(rect.sizeDelta.x * rect.pivot.x, -rect.sizeDelta.y * (1f - rect.pivot.y));
                }
            }
        }

        return root;
    }

    /// <summary>Finds or creates a deterministic authoring node, never a runtime binding fallback.</summary>
    /// <param name="parent">Authored parent.</param>
    /// <param name="name">Unique direct-child name.</param>
    /// <returns>The retained or newly authored rectangle.</returns>
    private static RectTransform Rect(Transform parent, string name)
    {
        var current = parent.Find(name);
        if (current)
            return (RectTransform)current;

        var node = new GameObject(name, typeof(RectTransform));
        node.transform.SetParent(parent, false);

        return (RectTransform)node.transform;
    }

    /// <summary>Converts original top-left component coordinates into native UGUI coordinates.</summary>
    /// <param name="rect">Authored rectangle.</param>
    /// <param name="position">Original top-left position.</param>
    /// <param name="size">Original unscaled size.</param>
    private static void Layout(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(position.x, -position.y);
    }

    /// <summary>Applies decoded original font and outline data to an untouchable text child.</summary>
    /// <param name="text">Retained text component.</param>
    /// <param name="size">Original font size.</param>
    /// <param name="color">Original foreground color.</param>
    /// <param name="outlineColor">Original outline color.</param>
    private static void Style(Text text, int size, UnityEngine.Color color, UnityEngine.Color outlineColor)
    {
        text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        var outline = text.GetComponent<Outline>();
        if (!outline)
            outline = text.gameObject.AddComponent<Outline>();

        outline.effectColor = outlineColor;
        outline.effectDistance = new Vector2(2f, -2f);
    }

    /// <summary>Reads an original byte RGBA tuple.</summary>
    /// <param name="value">Decoded four-channel tuple.</param>
    /// <returns>The exact source color.</returns>
    private static UnityEngine.Color Color(JToken value)
    {
        return new Color32((byte)value[0], (byte)value[1], (byte)value[2], (byte)value[3]);
    }
}
