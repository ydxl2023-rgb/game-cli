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

    /// <summary>Binds the three original world counters without replacing the shared presentation.</summary>
    /// <param name="dryRun">Validate all configured mounts and images without writing the scene.</param>
    /// <returns>Shop, scene and configured equipment evidence.</returns>
    public static string BindCounters(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating)
            throw new InvalidOperationException("Counter binding requires the stopped editor.");

        var scenes = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"));
        string path = (string)scenes["data"]["10002"]["Path"];
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        try
        {
            if (scene.isDirty)
                throw new InvalidOperationException("Home has unsaved edits.");

            var nodes = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var home = nodes.Select(node => node.GetComponent<HomeScene>()).Single(item => item);
            var fields = new SerializedObject(home);
            var view = (HomeEquipmentPurchaseView)fields.FindProperty("purchaseView").objectReferenceValue;
            var evidence = ConfigureCounters(fields, view, nodes, dryRun);
            if (!dryRun)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not persist Home purchase bindings.");

                AssetDatabase.SaveAssets();
            }

            return evidence.ToString();
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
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
                throw new FileNotFoundException("A reviewed original purchase sprite is missing.",
                    (string)input["input"]);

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
            foreach (string field in new[] { "purchaseView", "equipmentCounters" })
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
            MiniwowInnSystemSetup.ConfigureWorldLayer(view, canvas);
            var bubbleSource = Component(source, "GotoBuyEquipmentBubble");
            var bubble = Template("OriginalGotoBuyEquipmentBubble", root, bubbleSource);
            MiniwowInnSystemSetup.ConfigureMount(bubble);
            Picture(bubble, Child(bubbleSource, "n0"), outputPath + "Images/shop_bg_8.png");
            Picture(bubble, Child(bubbleSource, "n2"), outputPath + "Images/shop_icon_10.png");

            var coinSource = Component(source, "BuyAnimIcon");
            var coin = Template("OriginalBuyAnimIcon", root, coinSource);
            Picture(coin, Child(coinSource, "icon"), "Assets/Data/Widgets/Common/Icons/big_gold.png");

            var money = Template("OriginalMoneyFloatCom", root, moneySource);
            MiniwowInnSystemSetup.ConfigureMount(money);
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
            fields.FindProperty("sceneCamera").objectReferenceValue =
                homeFields.FindProperty("sceneCamera").objectReferenceValue;
            fields.FindProperty("coinTemplate").objectReferenceValue = coin;
            fields.FindProperty("moneyTemplate").objectReferenceValue = moneyCaption;
            fields.FindProperty("moneyAnimation").objectReferenceValue = clip;
            fields.FindProperty("attributesTemplate").objectReferenceValue = attributeCaption;
            fields.FindProperty("resultTemplate").objectReferenceValue = result;
            fields.FindProperty("attributesSeconds").floatValue = 2f;
            fields.FindProperty("resultSeconds").floatValue = 4f;
            BindResultHeroes(fields, homeFields);
            fields.FindProperty("coinCount").intValue = 10;
            fields.FindProperty("coinInterval").floatValue = .1f;
            fields.FindProperty("coinDuration").floatValue = .25f;
            fields.FindProperty("bubbleSeconds").floatValue = commitSeconds;
            fields.FindProperty("moneyDelay").floatValue = commitSeconds + .1f;
            fields.ApplyModifiedPropertiesWithoutUndo();
            homeFields.FindProperty("purchaseView").objectReferenceValue = view;
            ConfigureCounters(homeFields, view, nodes, false);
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
            string operation = (string)input["operation"];
            string result = operation != null && operation.StartsWith("world-layer-", StringComparison.Ordinal)
                ? MiniwowInnSystemSetup.InspectWorldLayer<HomeEquipmentPurchaseView>(
                    operation, (string)input["planSha256"])
                : Install((bool)input["dryRun"]);
            File.WriteAllText(output, result);
        }
        catch (Exception error)
        {
            File.WriteAllText(output, new JObject { ["ok"] = false, ["error"] = error.ToString() }.ToString());
            Debug.LogException(error);
        }
    }

    /// <summary>Applies native mounts and the source Type controller to the retained transaction feedback.</summary>
    /// <param name="home">Scene owner.</param>
    /// <param name="view">Existing purchase presentation.</param>
    /// <param name="nodes">Recovered scene nodes.</param>
    /// <param name="dryRun">Whether to validate only.</param>
    /// <returns>Checked recipe and mount identities.</returns>
    private static JObject ConfigureCounters(SerializedObject home, HomeEquipmentPurchaseView view,
        Transform[] nodes, bool dryRun)
    {
        var source = JObject.Parse(File.ReadAllText("../tools/equipment-system/resources/manifest.json"));
        var images = source["images"].ToDictionary(row => (string)row["destination"]);
        var shops = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/BlacksmithShopConfig.bytes"))["data"];
        var recipes = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/BlacksmithRecipeConfig.bytes"))
            ["data"].Children<JProperty>().Select(pair => pair.Value).OrderBy(row => (int)row["ID"]).ToArray();
        var fields = new SerializedObject(view);
        var result = new SerializedObject(fields.FindProperty("resultTemplate").objectReferenceValue);
        var entries = fields.FindProperty("equipment");
        var geometry = result.FindProperty("iconGeometry");
        entries.arraySize = recipes.Length;
        geometry.arraySize = recipes.Length;
        var packed = JArray.Parse(File.ReadAllText("../tools/growth-capability-batch/b/sprite-layout.json"));
        for (int index = 0; index < recipes.Length; index++)
        {
            var recipe = recipes[index];
            string path = (string)recipe["IconPath"];
            var icon = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            var frame = AssetDatabase.LoadAssetAtPath<Sprite>((string)recipe["QualityFramePath"]);
            if (!icon || !frame || (int)shops[(string)recipe["BuildingID"]]["Slot"] != (int)recipe["Slot"])
                throw new InvalidDataException("Missing equipment art or inconsistent shop for " + recipe["ID"]);

            var entry = entries.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("recipeId").intValue = (int)recipe["ID"];
            entry.FindPropertyRelative("tier").intValue = (int)recipe["Tier"];
            entry.FindPropertyRelative("stars").intValue = (int)recipe["Stars"];
            entry.FindPropertyRelative("icon").objectReferenceValue = icon;
            entry.FindPropertyRelative("qualityFrame").objectReferenceValue = frame;
            var shape = geometry.GetArrayElementAtIndex(index);
            shape.FindPropertyRelative("sprite").objectReferenceValue = icon;
            if (images.TryGetValue(path, out var full))
            {
                if (icon.rect.width != (int)full["width"] || icon.rect.height != (int)full["height"])
                    throw new InvalidDataException("Equipment canvas changed: " + path);

                shape.FindPropertyRelative("originalSize").vector2Value = icon.rect.size;
                shape.FindPropertyRelative("offset").vector2Value = Vector2.zero;
            }
            else
            {
                var old = packed.Single(item => (string)item["path"] == path);
                shape.FindPropertyRelative("originalSize").vector2Value =
                    new Vector2((float)old["originalSize"][0], (float)old["originalSize"][1]);
                shape.FindPropertyRelative("offset").vector2Value =
                    new Vector2((float)old["offset"][0], (float)old["offset"][1]);
            }
        }

        var pages = fields.FindProperty("bubbleTemplates");
        var points = home.FindProperty("equipmentCounters");
        var residents = home.FindProperty("npcSelections");
        var original = (RectTransform)view.transform.Find("OriginalGotoBuyEquipmentBubble");
        var evidence = new JArray();
        points.arraySize = shops.Count();
        pages.arraySize = points.arraySize;
        foreach (var pair in shops.Children<JProperty>())
        {
            int id = (int)pair.Value["ID"];
            int slot = (int)pair.Value["Slot"];
            var point = nodes.Single(node => node.name == "Point_" + id);
            var resident = Enumerable.Range(0, residents.arraySize).Select(residents.GetArrayElementAtIndex)
                .Single(item => item.FindPropertyRelative("buildingId").intValue == id);
            var title = (Transform)resident.FindPropertyRelative("titleAnchor").objectReferenceValue;
            var npc = (GameObject)resident.FindPropertyRelative("occupant").objectReferenceValue;
            string resource = npc.name.ToLowerInvariant();
            string directory = "Assets/Data/Scenes/Town/Spine/" + resource + "/";
            if (!File.Exists(directory + resource + ".skel.bytes") || !title || !original)
                throw new InvalidDataException("Missing original NPC or mount for " + id);

            string pageId = slot == 1 ? "8vydbk3406" : slot == 0 ? "ichkbk340n" : "ichkbk340o";
            var image = images.Values.Single(row => (string)row["itemId"] == pageId
                && (string)row["packageId"] == "vl61mvdh");
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>((string)image["destination"]);
            if (!sprite)
                throw new InvalidDataException("Missing original purchase bubble for " + id);

            evidence.Add(new JObject
            {
                ["building"] = id, ["slot"] = slot, ["point"] = point.name, ["npc"] = npc.name,
                ["tips"] = GlobalObjectId.GetGlobalObjectIdSlow(title).ToString(), ["bubble"] = sprite.name
            });

            if (dryRun)
                continue;

            if (!npc.GetComponent<Spine.Unity.SkeletonAnimation>())
            {
                var data = MiniwowTownSetup.ImportSkeleton(resource);
                var animation = Spine.Unity.SkeletonAnimation.AddToGameObject(npc, data);
                animation.Initialize(true);
                animation.loop = true;
                animation.AnimationName = ActorAnimationNames.idle;
                EditorUtility.SetDirty(animation);
            }

            string name = slot == 1 ? original.name : "OriginalGotoBuyEquipmentBubble" + id;
            var page = (RectTransform)view.transform.Find(name);
            if (!page)
            {
                page = Object.Instantiate(original, original.parent, false);
                page.name = name;
            }

            var glyph = (RectTransform)page.Find("n2/OriginalPixels");
            MiniwowInnSystemSetup.ConfigureMount(page);
            glyph.GetComponent<Image>().sprite = sprite;
            glyph.anchorMin = Vector2.zero;
            glyph.anchorMax = Vector2.one;
            glyph.offsetMin = Vector2.zero;
            glyph.offsetMax = Vector2.zero;
            points.GetArrayElementAtIndex(slot).objectReferenceValue = point;
            pages.GetArrayElementAtIndex(slot).objectReferenceValue = page;
        }

        if (!dryRun)
        {
            var stars = result.FindProperty("stars");
            var first = (Image)stars.GetArrayElementAtIndex(0).objectReferenceValue;
            int count = recipes.Max(row => (int)row["Stars"]);
            while (stars.arraySize < count)
            {
                var copy = Object.Instantiate(first.transform.parent, first.transform.parent.parent, false);
                int index = stars.arraySize;
                stars.arraySize = index + 1;
                stars.GetArrayElementAtIndex(index).objectReferenceValue = copy.GetComponentInChildren<Image>(true);
            }

            result.ApplyModifiedPropertiesWithoutUndo();
            fields.ApplyModifiedPropertiesWithoutUndo();
            home.ApplyModifiedPropertiesWithoutUndo();
        }

        return new JObject { ["dryRun"] = dryRun, ["shops"] = evidence, ["equipment"] = recipes.Length };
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

    /// <summary>Checks the original template image geometry and fonts before native assembly.</summary>
    private static void ValidatePixelGeometry()
    {
        var layout = JArray.Parse(File.ReadAllText(inputPath + "sprite-layout.json"));
        foreach (var source in layout)
        {
            string path = (string)source["path"];
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite || sprite.rect.width != (float)source["packedSize"][0]
                || sprite.rect.height != (float)source["packedSize"][1])
                throw new InvalidDataException("Native sprite rectangle differs: " + path);
        }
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
        MiniwowInnSystemSetup.ConfigureMount(bubble);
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
        fields.FindProperty("qualityFrame").objectReferenceValue = equipment.Find("n1").GetComponentInChildren<Image>();
        fields.FindProperty("tier").objectReferenceValue = tierText;
        var stars = fields.FindProperty("stars");
        stars.arraySize = 1;
        stars.GetArrayElementAtIndex(0).objectReferenceValue = star.GetComponentInChildren<Image>();
        fields.FindProperty("equipmentGap").floatValue = -117 * units;
        fields.FindProperty("backgroundPadding").floatValue = 95 * units;
        fields.ApplyModifiedPropertiesWithoutUndo();

        return view;
    }

    /// <summary>Binds existing hero shape transforms through the already configured hero-to-actor mapping.</summary>
    /// <param name="fields">Purchase view authoring fields.</param>
    /// <param name="home">Existing HomeScene authoring fields.</param>
    private static void BindResultHeroes(SerializedObject fields, SerializedObject home)
    {
        var village = JObject.Parse(File.ReadAllText(
            "Assets/Data/Jsons/Excels/VillageSettingConfig.bytes"))["data"]["1"];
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
