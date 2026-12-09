using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Replaces only the live member drawers with exact original heroInfoCom items.</summary>
public static class MiniwowBattleMemberHudSetup
{
    /// <summary>Source-identified components and exact native image input map.</summary>
    private const string inputsPath = "../tools/multi-party-battle/b/member-hud-v1/inputs.json";

    /// <summary>The actual page owning the active passage consumer.</summary>
    private const string pagePath = "Assets/Data/Widgets/Battle/UIFight.prefab";

    /// <summary>Original source pixel to current canvas-unit ratio.</summary>
    private const float units = 1.5f;

    /// <summary>Returns the proposed local change and the current native identities without writing assets.</summary>
    /// <returns>Current page, exact source input and reviewed drawer ownership.</returns>
    public static string Preview()
    {
        var inputs = Inputs();
        var report = JObject.Parse(Inspect());
        report["mode"] = "preview";
        report["original"] = inputs["components"].DeepClone();
        report["images"] = inputs["images"].DeepClone();
        report["scope"] = "Only three existing route drawers, fifteen original member items and their bindings";

        return report.ToString();
    }

    /// <summary>Inspects the actual UIFight passage reference and each existing drawer without loading another owner.</summary>
    /// <returns>The page hash, actual component owner and existing or repaired member bindings.</returns>
    public static string Inspect()
    {
        var asset = Required<GameObject>(pagePath);
        var passage = Passage(asset);
        var data = new MiniwowBattleAuthoring(passage);
        var drawers = data.FindProperty("routeDetails");
        var nodes = new JArray();
        for (int lane = 0; lane < drawers.arraySize; lane++)
        {
            var drawer = (GameObject)drawers.GetArrayElementAtIndex(lane).objectReferenceValue;
            nodes.Add(new JObject { ["lane"] = lane, ["drawer"] = drawer.name,
                ["children"] = new JArray(drawer.transform.Cast<Transform>().Select(child => child.name)),
                ["memberItems"] = drawer.GetComponentsInChildren<BattleMemberHud>(true).Length });
        }
        var members = data.FindProperty("routeMembers");

        return new JObject { ["mode"] = "inspect", ["path"] = pagePath,
            ["guid"] = AssetDatabase.AssetPathToGUID(pagePath), ["sha256"] = Hash(pagePath),
            ["passageOwner"] = passage.name, ["drawers"] = nodes,
            ["memberBindings"] = members.arraySize }.ToString();
    }

    /// <summary>Applies the reviewed native local migration only if the inspected page has not changed.</summary>
    /// <param name="expectedPageSha256">Page hash returned by the immediately preceding preview and inspection.</param>
    /// <returns>The persisted exact member bindings and resource identities.</returns>
    public static string Apply(string expectedPageSha256)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Member HUD migration requires exclusive edit mode.");
        if (Hash(pagePath) != expectedPageSha256)
            throw new InvalidOperationException("The inspected battle page changed; preview and inspect again.");

        var inputs = Inputs();
        ImportMissingImages(inputs);
        var root = PrefabUtility.LoadPrefabContents(pagePath);
        try
        {
            ApplyPage(root);
            PrefabUtility.SaveAsPrefabAsset(root, pagePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();

        return Inspect();
    }

    /// <summary>Validates frozen source and image bytes before a native migration.</summary>
    /// <returns>The exact reviewed original inputs.</returns>
    private static JObject Inputs()
    {
        var inputs = (JObject)MiniwowBattleAuthoring.ReadSource(inputsPath);
        if (Hash("../" + (string)inputs["source"]) != (string)inputs["sourceSha256"])
            throw new InvalidOperationException("Original member HUD source changed.");
        foreach (var image in inputs["images"])
        {
            if (Hash("../" + (string)image["nativeSource"]) != (string)image["nativeSha256"])
                throw new InvalidOperationException("Original member HUD image changed: " + image["name"]);
            if (image["guid"].Type != JTokenType.Null
                && AssetDatabase.AssetPathToGUID((string)image["destination"]) != (string)image["guid"])
                throw new InvalidOperationException("Reused member HUD image identity changed.");
            if (image["guid"].Type == JTokenType.Null && File.Exists((string)image["destination"])
                && Hash((string)image["destination"]) != (string)image["nativeSha256"])
                throw new InvalidOperationException("The new member HUD asset path contains different artwork.");
        }

        return inputs;
    }

    /// <summary>Imports only exact images absent from the installed full-canvas resource map.</summary>
    /// <param name="inputs">Verified source and destination identities.</param>
    private static void ImportMissingImages(JObject inputs)
    {
        foreach (var image in inputs["images"])
        {
            if (image["guid"].Type != JTokenType.Null)
                continue;

            string destination = (string)image["destination"];
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            File.Copy("../" + (string)image["nativeSource"], destination, true);
            AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }
    }

    /// <summary>Builds one original component recursively without rebuilding any surrounding page.</summary>
    /// <param name="name">Native component label.</param>
    /// <param name="source">Decoded original component.</param>
    /// <param name="parent">Existing native drawer or original component.</param>
    /// <param name="components">Exact original component dependency map.</param>
    /// <param name="images">Verified original image map.</param>
    /// <param name="font">Original default dynamic font.</param>
    /// <param name="nodes">Native bindings indexed by original child path.</param>
    /// <param name="prefix">Original component path.</param>
    /// <returns>The constructed component rectangle.</returns>
    private static RectTransform Build(string name, JToken source, RectTransform parent,
        Dictionary<string, JToken> components, Dictionary<string, JToken> images, Font font,
        Dictionary<string, GameObject> nodes, string prefix)
    {
        var root = Rectangle(name, parent, 0, 0, (float)source["width"], (float)source["height"]);
        nodes[prefix] = root.gameObject;
        foreach (var child in source["children"])
        {
            string label = (string)child["name"];
            string path = prefix.Length == 0 ? label : prefix + "/" + label;
            Vector2 size = ReadVector(child["size"] ?? child["sourceSize"]);
            RectTransform node;
            if ((int)child["kind"] == 9)
                node = Build(label, components[(string)child["sourceName"]], root,
                    components, images, font, nodes, path);
            else
                node = Rectangle(label, root, 0, 0, size.x, size.y);
            nodes[path] = node.gameObject;
            node.anchoredPosition = new Vector2((float)child["x"], -(float)child["y"]) * units;
            if (child["scale"] != null)
            {
                Vector2 scale = ReadVector(child["scale"]);
                node.localScale = new Vector3(scale.x, scale.y, 1);
            }
            if (child["pivot"] != null && (bool)child["pivot"][2])
                node.pivot = new Vector2((float)child["pivot"][0], 1 - (float)child["pivot"][1]);
            int kind = (int)child["kind"];
            if (kind == 0)
                ImageContent(node, images[(string)child["package"] + "/" + (string)child["source"]]);
            else if (kind == 6)
                AddText(node, child, font);
            else if (kind == 4)
            {
                string url = (string)child["loader"]["url"];
                if (url != null)
                    ImageContent(node, images["p5rgfp2d/" + url.Substring("ui://p5rgfp2d".Length)]);
                else
                {
                    var content = Rectangle("Content", node, 0, 0, 1, 1);
                    content.anchorMin = content.anchorMax = new Vector2(.5f, 0);
                    content.pivot = new Vector2(.5f, 0);
                    content.gameObject.AddComponent<Image>().raycastTarget = false;
                }
            }
            else if (kind == 3)
            {
                if ((int)child["graph"]["type"] != 2)
                    throw new InvalidOperationException("Original member mask is not an ellipse.");
                node.gameObject.AddComponent<BattleMemberMask>().raycastTarget = false;
                node.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            }
        }
        if ((string)source["name"] == "hero")
        {
            var mask = (RectTransform)nodes[prefix + "/mask"].transform;
            var loader = (RectTransform)nodes[prefix + "/icon"].transform;
            Vector2 position = loader.anchoredPosition - mask.anchoredPosition;
            loader.SetParent(mask, false);
            loader.anchoredPosition = position;
        }

        return root;
    }

    /// <summary>Binds the authored original item to one typed member projection.</summary>
    /// <param name="view">Native item component.</param>
    /// <param name="nodes">Original path to native object map.</param>
    /// <param name="inputs">Original source and level settings.</param>
    /// <param name="images">Verified resource map.</param>
    private static void Bind(BattleMemberHud view, Dictionary<string, GameObject> nodes,
        JObject inputs, Dictionary<string, JToken> images)
    {
        var data = new SerializedObject(view);
        Set("portrait", nodes["heroIcon/icon"].GetComponentInChildren<Image>(true));
        Set("portraitLoader", nodes["heroIcon/icon"].transform);
        Set("memberName", nodes["heroName"].GetComponent<Text>());
        Set("level", nodes["heroLevel/title"].GetComponent<Text>());
        Set("levelStyle", nodes["heroLevel/icon"].GetComponentInChildren<Image>(true));
        Set("captain", nodes["captain"]);
        Set("healthRoot", nodes["hpBar"].transform);
        Set("health", nodes["hpBar/bar"].GetComponentInChildren<Image>(true));
        Set("healthTitle", nodes["hpBar/title"].GetComponent<Text>());
        Set("dead", nodes["n143"]);
        Set("visibility", view.gameObject.AddComponent<CanvasGroup>());
        Set("nameOpacity", nodes["heroName"].AddComponent<CanvasGroup>());
        Set("healthOpacity", nodes["hpBar"].AddComponent<CanvasGroup>());
        Set("captainOpacity", nodes["captain"].AddComponent<CanvasGroup>());
        Set("levelOpacity", nodes["heroLevel"].AddComponent<CanvasGroup>());
        data.FindProperty("units").floatValue = units;
        data.FindProperty("levelStep").intValue = (int)inputs["levelStep"];
        data.FindProperty("levelStyles").arraySize = data.FindProperty("levelStyleBounds").arraySize = 6;
        for (int index = 0; index < 6; index++)
        {
            var image = images[(string)inputs["levelImageKeys"][index]];
            data.FindProperty("levelStyles").GetArrayElementAtIndex(index).objectReferenceValue =
                Required<Sprite>((string)image["destination"]);
            Vector2 offset = ReadVector(image["nativeContentOffset"]);
            Vector2 size = ReadVector(image["nativeContentSize"]);
            data.FindProperty("levelStyleBounds").GetArrayElementAtIndex(index).vector4Value =
                new Vector4(offset.x, offset.y, size.x, size.y);
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        nodes["moraleBar"].SetActive(false);
        nodes["n143"].SetActive(false);

        void Set(string field, Object value)
        {
            data.FindProperty(field).objectReferenceValue = value;
        }
    }

    /// <summary>Creates exact trimmed content inside its original untrimmed source rectangle.</summary>
    /// <param name="parent">Original full-canvas rectangle.</param>
    /// <param name="source">Exact original source and current native sprite identity.</param>
    private static void ImageContent(RectTransform parent, JToken source)
    {
        Vector2 offset = ReadVector(source["nativeContentOffset"]);
        Vector2 size = ReadVector(source["nativeContentSize"]);
        var content = Rectangle("Content", parent, offset.x, offset.y, size.x, size.y);
        var image = content.gameObject.AddComponent<Image>();
        image.sprite = Required<Sprite>((string)source["destination"]);
        image.raycastTarget = false;
    }

    /// <summary>Applies the original default font, source format and outline to a native label.</summary>
    /// <param name="node">Original label rectangle.</param>
    /// <param name="source">Original text and format.</param>
    /// <param name="font">Exact original default font.</param>
    private static void AddText(RectTransform node, JToken source, Font font)
    {
        var format = source["textFormat"];
        var label = node.gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = Mathf.RoundToInt((float)format["size"] * units);
        label.color = ReadColor(format["color"]);
        label.text = (string)source["text"] ?? string.Empty;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.alignment = (TextAnchor)((int)format["vertical"] * 3 + (int)format["align"]);
        var outline = node.gameObject.AddComponent<Outline>();
        outline.effectColor = ReadColor(format["outline"][0]);
        float width = (float)format["outline"][1] * units;
        outline.effectDistance = new Vector2(width, -width);
    }

    /// <summary>Creates one source top-left rectangle in the existing native hierarchy.</summary>
    /// <param name="name">Original object label.</param>
    /// <param name="parent">Original component parent.</param>
    /// <param name="x">Source horizontal position.</param>
    /// <param name="y">Source vertical position.</param>
    /// <param name="width">Source width.</param>
    /// <param name="height">Source height.</param>
    /// <returns>The native top-left rectangle.</returns>
    private static RectTransform Rectangle(string name, RectTransform parent, float x, float y,
        float width, float height)
    {
        var node = new GameObject(name, typeof(RectTransform));
        node.layer = parent.gameObject.layer;
        var rectangle = (RectTransform)node.transform;
        rectangle.SetParent(parent, false);
        rectangle.anchorMin = rectangle.anchorMax = new Vector2(0, 1);
        rectangle.pivot = new Vector2(0, 1);
        rectangle.anchoredPosition = new Vector2(x, -y) * units;
        rectangle.sizeDelta = new Vector2(width, height) * units;

        return rectangle;
    }

    /// <summary>Reads the page's actual serialized passage consumer.</summary>
    /// <param name="root">The current battle page asset or loaded contents.</param>
    /// <returns>The active page-owned passage.</returns>
    private static BattlePassageView Passage(GameObject root)
    {
        var screen = root.GetComponent<UIFight>();
        var passage = (BattlePassageView)new SerializedObject(screen).FindProperty("passage").objectReferenceValue;
        if (!passage || !passage.transform.IsChildOf(root.transform))
            throw new InvalidOperationException("The battle page has no owned passage consumer.");

        return passage;
    }

    /// <summary>Loads a required native asset without substituting another object.</summary>
    /// <typeparam name="T">Native asset type.</typeparam>
    /// <param name="path">Exact verified native asset path.</param>
    /// <returns>The required native asset.</returns>
    private static T Required<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset)
            throw new InvalidOperationException("Missing original member HUD asset: " + path);

        return asset;
    }

    /// <summary>Reads a source coordinate pair.</summary>
    /// <param name="value">Original pair.</param>
    /// <returns>The source coordinate vector.</returns>
    private static Vector2 ReadVector(JToken value)
    {
        return new Vector2((float)value[0], (float)value[1]);
    }

    /// <summary>Reads a source byte color.</summary>
    /// <param name="value">Original RGBA bytes.</param>
    /// <returns>The original color.</returns>
    private static Color32 ReadColor(JToken value)
    {
        return new Color32((byte)value[0], (byte)value[1], (byte)value[2], (byte)value[3]);
    }

    /// <summary>Hashes exact current source or native bytes.</summary>
    /// <param name="path">Actual file path.</param>
    /// <returns>The lowercase SHA256 digest.</returns>
    private static string Hash(string path)
    {
        using (var sha = SHA256.Create())
        {
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
        }
    }

    /// <summary>Rebuilds the source member HUD on an explicit native page without changing another asset.</summary>
    /// <param name="root">Native page hierarchy owned by the caller.</param>
    public static void ApplyPage(GameObject root)
    {
        var inputs = Inputs();
        var passage = Passage(root);
        var data = new MiniwowBattleAuthoring(passage);
        var members = data.FindProperty("routeMembers");
        var headings = data.FindProperty("routeHeadings");
        members.arraySize = 15;
        headings.arraySize = 9;
        var components = inputs["components"].ToDictionary(row => (string)row["name"], row => row);
        var images = inputs["images"].ToDictionary(row => (string)row["key"], row => row);
        var font = Required<Font>((string)inputs["font"]);
        for (int lane = 0; lane < 3; lane++)
        {
            var drawer = (GameObject)data.FindProperty("routeDetails")
                .GetArrayElementAtIndex(lane).objectReferenceValue;
            foreach (Transform child in drawer.transform.Cast<Transform>().ToArray())
                Object.DestroyImmediate(child.gameObject);
            var rectangle = (RectTransform)drawer.transform;
            rectangle.pivot = new Vector2(0, 1);
            rectangle.sizeDelta = new Vector2(283.5f, 487.5f);
            for (int slot = 0; slot < 5; slot++)
            {
                var nodes = new Dictionary<string, GameObject>();
                var member = Build("Member" + slot, components["heroInfoCom"], rectangle,
                    components, images, font, nodes, string.Empty);
                member.anchoredPosition = new Vector2(0, -slot * 93);
                member.sizeDelta = new Vector2(283.5f, 102);
                Bind(member.gameObject.AddComponent<BattleMemberHud>(), nodes, inputs, images);
                members.GetArrayElementAtIndex(lane * 5 + slot).objectReferenceValue =
                    member.GetComponent<BattleMemberHud>();
                member.gameObject.SetActive(false);
            }
            int heading = 0;
            foreach (string prefix in new[] { "TeamPlate", "Team", "CombatPower" })
            {
                var node = root.GetComponentsInChildren<Transform>(true)
                    .Single(item => item.name == prefix + (lane + 1));
                headings.GetArrayElementAtIndex(lane * 3 + heading).objectReferenceValue = node.gameObject;
                heading++;
            }
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}
