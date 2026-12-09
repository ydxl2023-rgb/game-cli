using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors original equipment purchase effects and binds existing Home world mounts.</summary>
[InitializeOnLoad]
public static class MiniwowEquipmentPurchaseSetup
{
    /// <summary>Existing edit-mode queue pattern, explicitly owned by the integrating agent.</summary>
    private const string requestPath = "Library/GameCLI/EquipmentPurchase/setup.request";

    /// <summary>Reviewed original package inputs kept outside the Unity assets.</summary>
    private const string inputPath = "../tools/equipment-purchase/a/";

    /// <summary>Native product presentation assets owned by the existing Blacksmith feature.</summary>
    private const string outputPath = "Assets/Data/Widgets/Blacksmith/Purchase/";

    /// <summary>Source720-wide UI units mapped onto the existing1080-wide Home canvas.</summary>
    private const float units = 1.5f;

    /// <summary>Stable native animation identity consumed by the purchase view.</summary>
    private const string moneyAnimationName = "EquipmentPurchaseMoneyIn";

    /// <summary>Registers the explicit authoring queue without automatically changing native assets.</summary>
    static MiniwowEquipmentPurchaseSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Consumes a queued JSON authoring request only while the shared Editor is stopped.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(requestPath) || EditorApplication.isPlayingOrWillChangePlaymode
            || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        string request;
        try
        {
            request = File.ReadAllText(requestPath);
        }
        catch (IOException error) when ((error.HResult & 0xffff) == 32)
        {
            return;
        }
        File.Delete(requestPath);
        var input = JObject.Parse(request);
        string output = (string)input["resultPath"];
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        try
        {
            File.WriteAllText(output, Install((bool)input["dryRun"]));
        }
        catch (Exception error)
        {
            File.WriteAllText(output, new JObject { ["ok"] = false, ["error"] = error.ToString() }.ToString());
            Debug.LogException(error);
        }
    }

    /// <summary>Validates or writes only the native purchase presentation and three HomeScene bindings.</summary>
    /// <param name="dryRun">Whether to report existing inputs without changing an asset or scene.</param>
    /// <returns>Native binding identities and preserved source animation duration.</returns>
    public static string Install(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating)
            throw new InvalidOperationException("Equipment purchase authoring requires the exclusive stopped Editor.");

        var source = JObject.Parse(File.ReadAllText(inputPath + "source-ui.json"));
        ValidateTransitions(source);
        ValidateResultSprites();
        ValidatePixelGeometry();
        var inputs = JArray.Parse(File.ReadAllText(inputPath + "imports.json"));
        foreach (var input in inputs)
            if (!File.Exists((string)input["input"]))
                throw new FileNotFoundException("A reviewed original purchase sprite is missing.", (string)input["input"]);

        var config = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"));
        var purchaseSetting = JObject.Parse(File.ReadAllText(
            "Assets/Data/Jsons/Excels/BlacksmithSettingConfig.bytes"))["data"]["60002"];
        float commitSeconds = (float)purchaseSetting["PurchaseCommitSeconds"];
        string path = (string)config["data"]["10002"]["Path"];
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var nodes = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var home = nodes.Select(node => node.GetComponent<HomeScene>()).Single(item => item);
            var counter = nodes.Single(node => node.name == "Point_60002");
            var title = nodes.Single(node => node.name == "WeaponStore_60002").Find("Bubble");
            var canvas = nodes.Select(node => node.GetComponent<Canvas>())
                .Single(item => item && item.name == "PlayerInputCanvas");
            var homeFields = new SerializedObject(home);
            foreach (string field in new[] { "purchaseView", "equipmentCounter", "blacksmithTitlePoint" })
                if (homeFields.FindProperty(field) == null)
                    throw new InvalidOperationException("M must add the reviewed HomeScene binding first: " + field);

            var moneySource = Component(source, "MoneyFloatCom");
            var transition = moneySource["transitions"].Single(item => (string)item["name"] == "in");
            float duration = transition["items"].Max(item => (float)item["time"] + ((float?)item["duration"] ?? 0));
            var evidence = new JObject
            {
                ["ok"] = true,
                ["dryRun"] = dryRun,
                ["scene"] = path,
                ["sceneGuid"] = AssetDatabase.AssetPathToGUID(path),
                ["counter"] = GlobalObjectId.GetGlobalObjectIdSlow(counter).ToString(),
                ["title"] = GlobalObjectId.GetGlobalObjectIdSlow(title).ToString(),
                ["counterPosition"] = new JArray(counter.position.x, counter.position.y, counter.position.z),
                ["canvas"] = canvas.name,
                ["moneySeconds"] = duration,
                ["moneyStartAfterArrival"] = commitSeconds + .1f,
                ["sprites"] = inputs.DeepClone()
            };
            if (dryRun)
                return evidence.ToString();

            Import(inputs);
            var existing = canvas.GetComponentsInChildren<HomeEquipmentPurchaseView>(true).SingleOrDefault();
            if (existing)
                Object.DestroyImmediate(existing.gameObject);

            var root = Rect("EquipmentPurchasePresentation", canvas.transform);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.pivot = new Vector2(.5f, .5f);
            var view = root.gameObject.AddComponent<HomeEquipmentPurchaseView>();
            var bubbleSource = Component(source, "GotoBuyEquipmentBubble");
            var bubble = Template("OriginalGotoBuyEquipmentBubble", root, bubbleSource);
            Picture(bubble, Child(bubbleSource, "n0"), outputPath + "Images/shop_bg_8.png");
            Picture(bubble, Child(bubbleSource, "n2"), outputPath + "Images/shop_icon_10.png");

            var coinSource = Component(source, "BuyAnimIcon");
            var coin = Template("OriginalBuyAnimIcon", root, coinSource);
            Picture(coin, Child(coinSource, "icon"), "Assets/Data/Widgets/Common/Icons/big_gold.png");

            var money = Template("OriginalMoneyFloatCom", root, moneySource);
            var targets = new Dictionary<string, RectTransform>();
            foreach (string name in new[] { "n8", "n0", "n9", "n10" })
                targets.Add(name, Picture(money, Child(moneySource, name),
                    "Assets/Data/Widgets/Common/Icons/small_gold.png"));

            var label = Caption(money, Child(moneySource, "gold"));
            var moneyCaption = money.gameObject.AddComponent<HomeEquipmentPurchaseCaption>();
            var moneyFields = new SerializedObject(moneyCaption);
            moneyFields.FindProperty("label").objectReferenceValue = label;
            moneyFields.ApplyModifiedPropertiesWithoutUndo();
            targets.Add("gold", label.rectTransform);
            var attributeSource = Component(source, "HeroPowerUpBubble");
            var attributes = Template("OriginalPowerFeedbackAttributes", root, attributeSource);
            attributes.sizeDelta = new Vector2(305, 160) * units;
            var attributeBacking = Picture(attributes, Child(attributeSource, "n9"),
                outputPath + "Images/common_title_22_0.png");
            attributeBacking.sizeDelta = new Vector2(240, 120) * units;
            Picture(attributes, Child(attributeSource, "n2"), outputPath + "Images/common_title_23.png");
            var attributeText = Caption(attributes, Child(attributeSource, "Power"));
            var attributeFitter = attributeText.GetComponent<ContentSizeFitter>();
            Object.DestroyImmediate(attributeFitter);
            attributeText.rectTransform.anchoredPosition = new Vector2(84, -38) * units;
            attributeText.rectTransform.sizeDelta = new Vector2(210, 112) * units;
            attributeText.horizontalOverflow = HorizontalWrapMode.Wrap;
            var attributeCaption = attributes.gameObject.AddComponent<HomeEquipmentPurchaseCaption>();
            var attributeFields = new SerializedObject(attributeCaption);
            attributeFields.FindProperty("label").objectReferenceValue = attributeText;
            attributeFields.ApplyModifiedPropertiesWithoutUndo();
            var result = BuildResult(root, source);
            var clip = MiniwowBattleMapCellSetup.BuildClip(moneyAnimationName, transition, targets, money, moneySource);
            string clipPath = outputPath + moneyAnimationName + ".anim";
            var installed = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (installed)
            {
                EditorUtility.CopySerialized(clip, installed);
                Object.DestroyImmediate(clip);
                clip = installed;
            }
            else
                AssetDatabase.CreateAsset(clip, clipPath);

            bubble.gameObject.SetActive(false);
            coin.gameObject.SetActive(false);
            money.gameObject.SetActive(false);
            attributes.gameObject.SetActive(false);
            result.gameObject.SetActive(false);
            var fields = new SerializedObject(view);
            fields.FindProperty("sceneCamera").objectReferenceValue = homeFields.FindProperty("sceneCamera").objectReferenceValue;
            fields.FindProperty("blacksmithTitlePoint").objectReferenceValue = title;
            fields.FindProperty("bubbleTemplate").objectReferenceValue = bubble;
            fields.FindProperty("coinTemplate").objectReferenceValue = coin;
            fields.FindProperty("moneyTemplate").objectReferenceValue = moneyCaption;
            fields.FindProperty("moneyAnimation").objectReferenceValue = clip;
            fields.FindProperty("attributesTemplate").objectReferenceValue = attributeCaption;
            fields.FindProperty("resultTemplate").objectReferenceValue = result;
            fields.FindProperty("attributesSeconds").floatValue = 2f;
            fields.FindProperty("resultSeconds").floatValue = 4f;
            BindResultHeroes(fields, homeFields);
            var equipmentSource = JObject.Parse(File.ReadAllText(
                "Assets/Data/Jsons/Excels/BlacksmithRecipeConfig.bytes"))["data"].Children<JProperty>()
                .Select(item => item.Value).ToArray();
            var equipment = fields.FindProperty("equipment");
            equipment.arraySize = equipmentSource.Length;
            for (int index = 0; index < equipmentSource.Length; index++)
            {
                var original = equipmentSource[index];
                if ((int)original["Quality"] != 0 || (int)original["Stars"] != 1)
                    throw new InvalidDataException("The reviewed native template requires the current ordinary one-star equipment.");

                var entry = equipment.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("recipeId").intValue = (int)original["ID"];
                entry.FindPropertyRelative("tier").intValue = (int)original["Tier"];
                entry.FindPropertyRelative("stars").intValue = (int)original["Stars"];
                entry.FindPropertyRelative("icon").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>((string)original["IconPath"]);
                if (!entry.FindPropertyRelative("icon").objectReferenceValue)
                    throw new InvalidDataException("An actual equipped item's native icon is missing: " + original["ID"]);
            }
            fields.FindProperty("coinCount").intValue = 10;
            fields.FindProperty("coinInterval").floatValue = .1f;
            fields.FindProperty("coinDuration").floatValue = .25f;
            fields.FindProperty("bubbleSeconds").floatValue = commitSeconds;
            fields.FindProperty("moneyDelay").floatValue = commitSeconds + .1f;
            fields.ApplyModifiedPropertiesWithoutUndo();
            homeFields.FindProperty("purchaseView").objectReferenceValue = view;
            homeFields.FindProperty("equipmentCounter").objectReferenceValue = counter;
            homeFields.FindProperty("blacksmithTitlePoint").objectReferenceValue = title;
            homeFields.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            return evidence.ToString();
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Imports only selected recovered PNGs while preserving existing native asset GUIDs.</summary>
    /// <param name="inputs">Exact padded original files selected for this purchase presentation.</param>
    private static void Import(JArray inputs)
    {
        foreach (var input in inputs)
        {
            string path = (string)input["destination"];
            string original = (string)input["input"];
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (!File.Exists(path))
                File.Copy(original, path);
            if (!File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(original)))
                throw new InvalidDataException("Existing purchase art differs from its reviewed original: " + path);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    /// <summary>Exercises the actual native curve evaluator for every original tween before authoring begins.</summary>
    /// <param name="source">Complete reviewed source components and transitions.</param>
    private static void ValidateTransitions(JToken source)
    {
        foreach (var component in source["components"])
            foreach (var transition in component["transitions"])
                foreach (var track in transition["items"].Where(item => item["duration"] != null))
                    foreach (float progress in new[] { 0f, .25f, .5f, .75f, 1f })
                    {
                        float value = MiniwowBattleMapSetup.Ease(track, progress);
                        if (float.IsNaN(value) || float.IsInfinity(value))
                            throw new InvalidDataException("Original purchase tween produced a nonfinite value: "
                                + component["name"] + "/" + transition["name"] + "/" + track["name"]);
                    }
    }

    /// <summary>Requires native shared sprites used by the original result bubble before returning a dry-run success.</summary>
    private static void ValidateResultSprites()
    {
        foreach (string path in new[]
        {
            "Assets/Data/Widgets/Common/Icons/big_gold.png",
            "Assets/Data/Widgets/Common/Icons/small_gold.png",
            "Assets/Data/Widgets/Opening/Story/common_bg_13.png",
            "Assets/Data/Widgets/Common/Icons/common_bg_21.png",
            "Assets/Data/Widgets/Common/Icons/Equipment_110001.png",
            "Assets/Data/Widgets/Common/Icons/shop_title_1.png",
            "Assets/Data/Widgets/Common/Icons/HeroStarTier1.png"
        })
            if (!AssetDatabase.LoadAssetAtPath<Sprite>(path))
                throw new InvalidDataException("A shared original purchase Sprite is missing: " + path);
    }

    /// <summary>Requires exact packed-image inputs and every current recipe's source rectangle before dry-run succeeds.</summary>
    private static void ValidatePixelGeometry()
    {
        var layout = JArray.Parse(File.ReadAllText(inputPath + "sprite-layout.json"));
        foreach (var source in layout)
        {
            string path = (string)source["path"];
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite || sprite.rect.width != (float)source["packedSize"][0]
                || sprite.rect.height != (float)source["packedSize"][1])
                throw new InvalidDataException("The native packed Sprite differs from its reviewed original rectangle: " + path);
        }
        var recipes = JObject.Parse(File.ReadAllText(
            "Assets/Data/Jsons/Excels/BlacksmithRecipeConfig.bytes"))["data"].Children<JProperty>();
        foreach (var recipe in recipes)
            layout.Single(item => (string)item["path"] == (string)recipe.Value["IconPath"]);

        foreach (string name in new[] { "fangzhenglanting", "hanyijingkai" })
            if (!AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/" + name + ".ttf"))
                throw new InvalidDataException("An original purchase font is missing: " + name);
    }

    /// <summary>Reads one original decoded component without inventing alternate geometry.</summary>
    /// <param name="source">Reviewed package component input.</param>
    /// <param name="name">Exact original component identity.</param>
    /// <returns>The selected component.</returns>
    private static JToken Component(JToken source, string name)
    {
        return source["components"].Single(item => (string)item["name"] == name);
    }

    /// <summary>Reads an original child by its authored identity.</summary>
    /// <param name="source">Original component.</param>
    /// <param name="name">Exact original child name.</param>
    /// <returns>The selected child geometry and formatting.</returns>
    private static JToken Child(JToken source, string name)
    {
        return source["children"].Single(item => (string)item["name"] == name);
    }

    /// <summary>Creates a native rectangle without touching a serialized Unity file directly.</summary>
    /// <param name="name">Stable authoring identity.</param>
    /// <param name="parent">Owning native presentation.</param>
    /// <returns>A new rectangle.</returns>
    private static RectTransform Rect(string name, Transform parent)
    {
        var node = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)node.transform;
        rect.SetParent(parent, false);

        return rect;
    }

    /// <summary>Creates an original top-left-origin component mounted at a world projection.</summary>
    /// <param name="name">Native template identity.</param>
    /// <param name="parent">Shared existing Home canvas root.</param>
    /// <param name="source">Decoded original component dimensions.</param>
    /// <returns>The native component root.</returns>
    private static RectTransform Template(string name, Transform parent, JToken source)
    {
        var rect = Rect(name, parent);
        rect.anchorMin = new Vector2(.5f, .5f);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = Vector2.up;
        rect.sizeDelta = new Vector2((float)source["width"], (float)source["height"]) * units;

        return rect;
    }

    /// <summary>Preserves the original source pivot and rectangle after the approved UI scale conversion.</summary>
    /// <param name="rect">Native child being authored.</param>
    /// <param name="source">Original authored geometry.</param>
    private static void Place(RectTransform rect, JToken source)
    {
        var size = source["size"] ?? source["sourceSize"];
        float width = (float)size[0];
        float height = (float)size[1];
        float x = (float?)source["pivot"]?[0] ?? 0;
        float y = (float?)source["pivot"]?[1] ?? 0;
        bool anchored = (bool?)source["pivot"]?[2] ?? false;
        rect.anchorMin = Vector2.up;
        rect.anchorMax = rect.anchorMin;
        rect.pivot = new Vector2(x, 1 - y);
        rect.sizeDelta = new Vector2(width, height) * units;
        rect.anchoredPosition = new Vector2((float)source["x"] + (anchored ? 0 : x * width),
            -(float)source["y"] - (anchored ? 0 : y * height)) * units;
        if (source["scale"] != null)
            rect.localScale = new Vector3((float)source["scale"][0], (float)source["scale"][1], 1);
    }

    /// <summary>Creates one original native image with straight-alpha UGUI rendering.</summary>
    /// <param name="parent">Original component root.</param>
    /// <param name="source">Decoded original geometry.</param>
    /// <param name="path">Verified existing or newly imported Sprite path.</param>
    /// <returns>The authored image rectangle.</returns>
    private static RectTransform Picture(Transform parent, JToken source, string path)
    {
        var rect = Rect((string)source["name"], parent);
        Place(rect, source);
        var pixels = Rect("OriginalPixels", rect);
        pixels.anchorMin = Vector2.zero;
        pixels.anchorMax = Vector2.one;
        pixels.offsetMin = Vector2.zero;
        pixels.offsetMax = Vector2.zero;
        var image = pixels.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!image.sprite)
            throw new InvalidDataException("A verified purchase Sprite is unavailable: " + path);

        image.raycastTarget = false;
        image.preserveAspect = false;
        image.type = image.sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1 / units;
        var original = JArray.Parse(File.ReadAllText(inputPath + "sprite-layout.json"))
            .SingleOrDefault(item => (string)item["path"] == path);
        if (original != null)
        {
            float width = (float)original["originalSize"][0];
            float height = (float)original["originalSize"][1];
            float x = (float)original["offset"][0];
            float y = (float)original["offset"][1];
            pixels.anchorMin = new Vector2(x / width, 1 - (y + image.sprite.rect.height) / height);
            pixels.anchorMax = new Vector2((x + image.sprite.rect.width) / width, 1 - y / height);
        }

        return rect;
    }

    /// <summary>Creates the original gold text with its real font, auto-size pivot and outline.</summary>
    /// <param name="parent">Original MoneyFloatCom root.</param>
    /// <param name="source">Decoded gold caption.</param>
    /// <returns>The sole native amount Text in the gold-only template.</returns>
    private static Text Caption(Transform parent, JToken source)
    {
        var rect = Rect((string)source["name"], parent);
        Place(rect, source);
        var format = source["textFormat"];
        var text = rect.gameObject.AddComponent<Text>();
        string font = (string)format["font"] == "HanYiJingKai" ? "hanyijingkai" : "fangzhenglanting";
        text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/" + font + ".ttf");
        text.fontSize = Mathf.RoundToInt((float)format["size"] * units);
        var color = format["color"];
        text.color = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
        text.alignment = (TextAnchor)((int)format["vertical"] * 3 + (int)format["align"]);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.fontStyle = (bool)format["bold"] ? FontStyle.Bold : FontStyle.Normal;
        if (format["outline"] != null)
        {
            var outline = rect.gameObject.AddComponent<Outline>();
            var stroke = format["outline"][0];
            outline.effectColor = new Color32((byte)stroke[0], (byte)stroke[1], (byte)stroke[2], (byte)stroke[3]);
            float thickness = (float)format["outline"][1] * units;
            outline.effectDistance = new Vector2(thickness, -thickness);
        }
        if ((int)format["auto"] == 1)
        {
            var fitter = rect.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        return text;
    }

    /// <summary>Authors the original successful bubble with the supported item's actual frame, tier and star.</summary>
    /// <param name="root">Shared existing Home overlay mount.</param>
    /// <param name="source">Reviewed original component definitions.</param>
    /// <returns>The original result bubble with explicit native bindings.</returns>
    private static HomeEquipmentPurchaseResult BuildResult(Transform root, JToken source)
    {
        var original = Component(source, "BuyEquipmentBubble");
        var bubble = Template("OriginalBuyEquipmentBubble", root, original);
        var backdrop = Picture(bubble, Child(original, "n1"),
            "Assets/Data/Widgets/Opening/Story/common_bg_13.png");
        Picture(bubble, Child(original, "n2"), outputPath + "Images/common_bg_13_1_flipped.png");
        var content = Caption(bubble, Child(original, "Content"));
        var equipment = Rect("Equipment", bubble);
        Place(equipment, Child(original, "Equipment"));
        var equipmentSource = Component(source, "CommonEquipment");
        Picture(equipment, Child(equipmentSource, "n1"),
            "Assets/Data/Widgets/Common/Icons/common_bg_21.png");
        var iconRect = Picture(equipment, Child(equipmentSource, "icon"),
            "Assets/Data/Widgets/Common/Icons/Equipment_110001.png");
        var tier = Rect("tierLabel", equipment);
        Place(tier, Child(equipmentSource, "tierLabel"));
        var tierSource = Component(source, "ItemTier");
        Picture(tier, Child(tierSource, "n29"), "Assets/Data/Widgets/Common/Icons/shop_title_1.png");
        var tierText = Caption(tier, Child(tierSource, "title"));
        var starSource = Child(equipmentSource, "starList");
        var starRow = new JObject
        {
            ["name"] = "OriginalEquipmentStar",
            ["x"] = (float)starSource["x"] + ((float)starSource["size"][0] - 40) / 2,
            ["y"] = (float)starSource["y"] + ((float)starSource["size"][1] - 40) / 2,
            ["size"] = new JArray(40, 40)
        };
        var star = Picture(equipment, starRow, "Assets/Data/Widgets/Common/Icons/HeroStarTier1.png");
        var view = bubble.gameObject.AddComponent<HomeEquipmentPurchaseResult>();
        var fields = new SerializedObject(view);
        fields.FindProperty("content").objectReferenceValue = content;
        fields.FindProperty("backdrop").objectReferenceValue = backdrop;
        fields.FindProperty("equipment").objectReferenceValue = equipment;
        fields.FindProperty("icon").objectReferenceValue = iconRect.GetComponentInChildren<Image>();
        BindEquipmentPixelGeometry(fields);
        fields.FindProperty("tier").objectReferenceValue = tierText;
        var stars = fields.FindProperty("stars");
        stars.arraySize = 1;
        stars.GetArrayElementAtIndex(0).objectReferenceValue = star.GetComponentInChildren<Image>();
        fields.FindProperty("equipmentGap").floatValue = -117 * units;
        fields.FindProperty("backgroundPadding").floatValue = 95 * units;
        fields.ApplyModifiedPropertiesWithoutUndo();

        return view;
    }

    /// <summary>Copies original packed-icon geometry for each actual product recipe into native result bindings.</summary>
    /// <param name="fields">Native successful-bubble authoring fields.</param>
    private static void BindEquipmentPixelGeometry(SerializedObject fields)
    {
        var recipes = JObject.Parse(File.ReadAllText(
            "Assets/Data/Jsons/Excels/BlacksmithRecipeConfig.bytes"))["data"].Children<JProperty>().ToArray();
        var layout = JArray.Parse(File.ReadAllText(inputPath + "sprite-layout.json"));
        var geometry = fields.FindProperty("iconGeometry");
        geometry.arraySize = recipes.Length;
        for (int index = 0; index < recipes.Length; index++)
        {
            string path = (string)recipes[index].Value["IconPath"];
            var source = layout.Single(item => (string)item["path"] == path);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite)
                throw new InvalidDataException("An actual recipe's packed Sprite is missing: " + path);

            var entry = geometry.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("sprite").objectReferenceValue = sprite;
            entry.FindPropertyRelative("originalSize").vector2Value =
                new Vector2((float)source["originalSize"][0], (float)source["originalSize"][1]);
            entry.FindPropertyRelative("offset").vector2Value =
                new Vector2((float)source["offset"][0], (float)source["offset"][1]);
        }
    }

    /// <summary>Binds existing hero shape transforms through the already configured hero-to-actor mapping.</summary>
    /// <param name="fields">Purchase view authoring fields.</param>
    /// <param name="home">Existing HomeScene authoring fields.</param>
    private static void BindResultHeroes(SerializedObject fields, SerializedObject home)
    {
        var village = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/VillageSettingConfig.bytes"))["data"]["1"];
        var heroes = new Dictionary<int, int> { [(int)village["HeroID"]] = (int)village["ActorID"] };
        var recruit = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/RecruitHeroConfig.bytes"))["data"];
        foreach (var entry in recruit.Children<JProperty>())
            heroes[(int)entry.Value["ID"]] = (int)entry.Value["ActorID"];

        var ids = fields.FindProperty("resultHeroIds");
        var points = fields.FindProperty("resultHeroPoints");
        var actors = home.FindProperty("actors");
        ids.arraySize = heroes.Count;
        points.arraySize = heroes.Count;
        int slot = 0;
        foreach (var hero in heroes)
        {
            Component shape = null;
            for (int index = 0; index < actors.arraySize; index++)
            {
                var actor = actors.GetArrayElementAtIndex(index);
                if (actor.FindPropertyRelative("actorId").intValue == hero.Value)
                    shape = (Component)actor.FindPropertyRelative("shape").objectReferenceValue;
            }
            if (!shape)
                throw new InvalidDataException("An existing owned-hero shape is missing: " + hero.Key);

            ids.GetArrayElementAtIndex(slot).intValue = hero.Key;
            points.GetArrayElementAtIndex(slot).objectReferenceValue = shape.transform;
            slot++;
        }
    }
}
