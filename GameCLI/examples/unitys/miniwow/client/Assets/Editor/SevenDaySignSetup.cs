using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors the original activity in a disposable scene using the product asset pipeline.</summary>
[InitializeOnLoad]
public static class SevenDaySignSetup
{
    /// <summary>Recovered evidence and imports.</summary>
    private const string input = "../tools/seven-day-sign/art/";

    /// <summary>Native popup directory.</summary>
    private const string folder = "Assets/Data/Widgets/SevenDaySign/";

    /// <summary>Popup target.</summary>
    private const string page = folder + "UISevenDaySign.prefab";

    /// <summary>Canvas units per original stage pixel.</summary>
    private const float unit = 1.5f;

    /// <summary>Decoded controls for the current build only.</summary>
    private static JObject source;

    /// <summary>Validation mode skips all project writes.</summary>
    private static bool preview;

    /// <summary>Listen only for an explicit authoring request.</summary>
    static SevenDaySignSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Run the product editor job while the player is stopped.</summary>
    private static void Poll()
    {
        const string request = "Library/SevenDaySign.request";
        const string result = "Library/SevenDaySign.json";
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode
            || BuildPipeline.isBuildingPlayer || !File.Exists(request))
            return;

        string mode = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            if (mode == "trial-dry-run" || mode == "trial")
            {
                preview = mode == "trial-dry-run";
                source = JObject.Parse(File.ReadAllText(input + "original.json"));
                Edit("Assets/Data/Widgets/Home/UIHome.prefab", root => Activity(root, HomeEntryRoute.GrowthTrial));
                Edit("Assets/Data/Widgets/Home/UIFeatureUnlock.prefab", Unlock);
                File.WriteAllText(result, JsonConvert.SerializeObject(new { ok = true, mode }));
                return;
            }

            if (mode == "details-dry-run" || mode == "details")
            {
                preview = mode == "details-dry-run";
                Edit(page, BindDetails);
                File.WriteAllText(result, JsonConvert.SerializeObject(new { ok = true, mode, page, branches = 3 }));
                return;
            }

            if (mode == "materials")
            {
                var shaders = Materials();
                AssetDatabase.SaveAssets();
                File.WriteAllText(result, JsonConvert.SerializeObject(new { ok = true, mode, shaders }));
                return;
            }

            if (mode != "dry-run" && mode != "apply")
                throw new InvalidDataException(mode);

            preview = mode == "dry-run";
            source = JObject.Parse(File.ReadAllText(input + "original.json"));
            Import();
            var compiled = preview ? null : Materials();
            Build();
            Edit("Assets/Data/Widgets/Home/UIHome.prefab", Entry);
            Edit("Assets/Data/Widgets/Home/UIFeatureUnlock.prefab", Unlock);
            if (!preview)
                AssetDatabase.SaveAssets();

            File.WriteAllText(result, JsonConvert.SerializeObject(new { ok = true, mode, page,
                sprites = source["images"].Count(), slots = 7, metadata = !preview, shaders = compiled }));
        }
        catch (Exception error)
        {
            File.WriteAllText(result, JsonConvert.SerializeObject(new { ok = false, mode, error = error.ToString() }));
        }
        finally
        {
            source = null;
        }
    }

    /// <summary>Validate exact inputs before restoring trimmed sprites and native emitters.</summary>
    private static void Import()
    {
        var effects = JObject.Parse(File.ReadAllText(input + "effects-imports.json"));
        foreach (var row in source["images"].Children<JProperty>().Select(item => item.Value))
        {
            string path = (string)row["destination"];
            var data = Read("../" + (string)row["source"], row);
            if (row["existingSha"].Type != JTokenType.Null)
            {
                if (!AssetDatabase.LoadAssetAtPath<Sprite>(path))
                    throw new InvalidDataException(path);

                continue;
            }

            if (!preview)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, Restore(data, row["sprite"]));
            }
        }

        foreach (var row in effects["assets"])
        {
            string path = (string)row["destination"];
            var data = Read(input + "client/" + path, row);
            if (preview)
                continue;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, data);
        }

        var emitters = JArray.Parse(File.ReadAllText(input + "effects-source.json"));
        if (emitters.Count != 4)
            throw new InvalidDataException("Expected all four sign-in effects.");

        if (preview)
            return;

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (var row in source["images"].Children<JProperty>().Select(item => item.Value))
        {
            if (row["existingSha"].Type != JTokenType.Null)
                continue;

            var importer = (TextureImporter)AssetImporter.GetAtPath((string)row["destination"]);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            var border = row["border"].Values<float>().ToArray();
            importer.spriteBorder = new Vector4(border[0], border[1], border[2], border[3]);
            importer.SaveAndReimport();
        }

        foreach (var row in emitters)
        {
            var effect = MiniwowOpeningEffectsSetup.CreateEffect(row);
            try
            {
                effect.SetActive(false);
                string path = folder + "Effects/" + (string)row["name"] + ".prefab";
                if (!PrefabUtility.SaveAsPrefabAsset(effect, path))
                    throw new IOException(path);
            }
            finally
            {
                Object.DestroyImmediate(effect);
            }
        }
    }

    /// <summary>Restore the custom UV sweep and compile the actual activity and bag material passes.</summary>
    private static JArray Materials()
    {
        var emitters = JArray.Parse(File.ReadAllText(input + "effects-source.json"));
        var rows = emitters.SelectTokens("$..material").Where(token => token.Type == JTokenType.Object)
            .GroupBy(token => (string)token["m_Name"]);
        var results = new JArray();
        bool asynchronous = ShaderUtil.allowAsyncCompilation;
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            foreach (var group in rows)
            {
                string path = folder + "Effects/" + group.Key + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material)
                    throw new InvalidDataException(path);

                var row = group.First();
                var keywords = row["m_ValidKeywords"].Values<string>().ToArray();
                if (keywords.Contains("MAINUVCUSTOM"))
                {
                    var shader = AssetDatabase.LoadAssetAtPath<Shader>(
                        "Assets/Data/Scenes/Home/BuildingGrowth/SourceBuildingParticle.shader");
                    if (!shader)
                        throw new InvalidDataException("Missing custom UV shader.");

                    material.shader = shader;
                    foreach (var pair in row["m_SavedProperties"]["m_Floats"])
                    {
                        string key = (string)pair[0];
                        if (material.HasProperty(key))
                            material.SetFloat(key, (float)pair[1]);
                    }

                    material.shaderKeywords = keywords;
                    material.renderQueue = (int)row["m_CustomRenderQueue"];
                    EditorUtility.SetDirty(material);
                }

                if (!material.mainTexture || material.passCount < 1 ||
                    keywords.Contains("_MASKCOUNT_ONE") && !material.GetTexture("_Tex2"))
                    throw new InvalidDataException(path);

                for (int pass = 0; pass < material.passCount; pass++)
                {
                    ShaderUtil.CompilePass(material, pass, true);
                    if (!ShaderUtil.IsPassCompiled(material, pass) || ShaderUtil.ShaderHasError(material.shader))
                        throw new InvalidDataException(path + " shader pass " + pass);

                    results.Add(JObject.FromObject(new { path, shader = material.shader.name, pass, keywords }));
                }
            }
        }
        finally
        {
            ShaderUtil.allowAsyncCompilation = asynchronous;
        }

        return results;
    }

    /// <summary>Reject changed source files before native import.</summary>
    private static byte[] Read(string path, JToken row)
    {
        byte[] data = File.ReadAllBytes(path);
        using var hash = SHA256.Create();
        string actual = BitConverter.ToString(hash.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        if (actual != (string)row["sha256"])
            throw new InvalidDataException(path);

        return data;
    }

    /// <summary>Restore original transparent margins using the package offset.</summary>
    private static byte[] Restore(byte[] data, JToken sprite)
    {
        int width = (int)sprite["original_size"][0];
        int height = (int)sprite["original_size"][1];
        if (width == (int)sprite["rect"][2] && height == (int)sprite["rect"][3])
            return data;

        var packed = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        var original = new Texture2D(width, height, TextureFormat.RGBA32, false);
        try
        {
            if (!packed.LoadImage(data))
                throw new InvalidDataException((string)sprite["item_id"]);

            original.SetPixels32(new Color32[width * height]);
            original.SetPixels((int)sprite["offset"][0], height - (int)sprite["offset"][1] - packed.height,
                packed.width, packed.height, packed.GetPixels());
            original.Apply();
            return original.EncodeToPNG();
        }
        finally
        {
            Object.DestroyImmediate(original);
            Object.DestroyImmediate(packed);
        }
    }

    /// <summary>Build the page first, then generate metadata for each isolated scope.</summary>
    private static void Build()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(nameof(UISevenDaySign), typeof(RectTransform));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            root.layer = 5;
            Stretch((RectTransform)root.transform);
            Page(root.AddComponent<UISevenDaySign>());
            if (!preview && !PrefabUtility.SaveAsPrefabAsset(root, page))
                throw new IOException(page);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }

        if (preview)
            return;

        foreach (bool dry in new[] { true, false })
        {
            for (int i = 0; i <= 7; i++)
            {
                string suffix = i == 0 ? "" : "Day";
                string target = i == 0 ? null : "Presentation/SafeArea/SignSevenDayPage/Days/Day" + i;
                var result = JObject.FromObject(WidgetMetadataPrefabGenerator.GenerateAt(page,
                    "UISevenDaySign" + suffix, "VMSevenDaySign" + suffix, dry, target));
                File.WriteAllText("Library/SevenDaySignMetadata-" + i + "-" + dry + ".json", result.ToString());
                if (!(bool)result["ok"])
                    throw new InvalidDataException(result.ToString());
            }
        }
    }

    /// <summary>Place a source rectangle in its original parent.</summary>
    private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.gameObject.layer = 5;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = Vector2.up;
        rect.sizeDelta = new Vector2(w, h) * unit;
        rect.anchoredPosition = new Vector2(x + w * .5f, -y - h * .5f) * unit;
        return rect;
    }

    /// <summary>Fill the current parent without a fixed screen height.</summary>
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    /// <summary>Create a full-size layer.</summary>
    private static RectTransform Layer(Transform parent, string name)
    {
        var rect = Rect(parent, name, 0, 0, 0, 0);
        Stretch(rect);
        return rect;
    }

    /// <summary>Bind scalar references and ordered arrays through the native serializer.</summary>
    private static void Set(Component owner, string field, params Object[] values)
    {
        var data = new SerializedObject(owner);
        var property = data.FindProperty(field) ?? throw new MissingFieldException(owner.GetType().Name, field);
        if (property.isArray)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        else
            property.objectReferenceValue = values.Single();

        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Apply only the selected source image and its own scale-nine grid.</summary>
    private static Image Paint(RectTransform rect, string key = null)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        if (key == null)
            return image;

        string path = (string)source["images"][key]["destination"];
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!preview && !image.sprite)
            throw new InvalidDataException(path);

        if (image.sprite && image.sprite.border != Vector4.zero)
        {
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1 / unit;
        }

        return image;
    }

    /// <summary>Build a hit surface independently of the decorative artwork.</summary>
    private static Button Hit(RectTransform rect, string sprite = null)
    {
        var image = Paint(rect, sprite);
        image.raycastTarget = true;
        if (sprite == null)
            image.color = Color.clear;

        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        if (sprite == null)
            button.transition = Selectable.Transition.None;

        return button;
    }

    /// <summary>Read a decoded source component child.</summary>
    private static JToken Child(string component, string key)
    {
        return source["components"][component]["children"].Single(row => (string)row["name"] == key);
    }

    /// <summary>Place one original page element with its authored scale.</summary>
    private static RectTransform Node(Transform owner, string key, string name = null)
    {
        var row = Child("SignSevenDayPage", key);
        var size = row["size"] ?? row["sourceSize"];
        var rect = Rect(owner, name ?? key, (float)row["x"], (float)row["y"],
            (float)size[0] * ((float?)row["scale"]?[0] ?? 1), (float)size[1] * ((float?)row["scale"]?[1] ?? 1));
        if ((int)row["kind"] == 0)
            Paint(rect, (string)row["sourceName"]);

        return rect;
    }

    /// <summary>Restore the original font, color and controller-specific outline.</summary>
    private static void Caption(RectTransform rect, string component, string key)
    {
        var style = Child(component, key)["textFormat"];
        string font = (string)style["font"] == "HanYiJingKai" ? "hanyijingkai" : "fangzhenglanting";
        var label = rect.gameObject.AddComponent<Text>();
        label.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/" + font + ".ttf");
        label.fontSize = Mathf.RoundToInt((float)style["size"] * unit);
        label.color = ColorOf(style["color"]);
        label.alignment = key == "HeroName" ? TextAnchor.MiddleLeft :
            component == "CommonItem" ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        if (style["outline"] == null)
            return;

        var outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = component == "CommonButtonBig" ? new Color32(77, 108, 8, 255) : ColorOf(style["outline"][0]);
        outline.effectDistance = new Vector2(1, -1) * (float)style["outline"][1] * unit;
    }

    /// <summary>Convert the source RGBA record.</summary>
    private static Color32 ColorOf(JToken value)
    {
        return new Color32((byte)value[0], (byte)value[1], (byte)value[2], (byte)value[3]);
    }

    /// <summary>Keep the screenshot and outer dismissal full screen while centering the original art.</summary>
    private static void Page(UISevenDaySign widget)
    {
        var root = widget.gameObject;
        root.AddComponent<Canvas>();
        root.AddComponent<GraphicRaycaster>();
        Set(widget, "input", root.AddComponent<CanvasGroup>());
        var display = Layer(root.transform, "Presentation");
        var capture = Layer(display, "Snapshot").gameObject.AddComponent<RawImage>();
        capture.raycastTarget = false;
        var blur = Hit(Layer(display, "BlurClick"));
        blur.image.color = new Color(0, 0, 0, .8f);
        var backdrop = root.AddComponent<GrowthPopupBackdrop>();
        Set(backdrop, "snapshot", capture);
        Set(backdrop, "presentation", display.gameObject.AddComponent<CanvasGroup>());
        Set(backdrop, "shade", blur.transform);
        Set(widget, "backdrop", backdrop);

        var safe = Layer(display, "SafeArea");
        var layout = new SerializedObject(display.gameObject.AddComponent<SafeAreaLayout>());
        var regions = layout.FindProperty("regions");
        regions.arraySize = 1;
        var region = regions.GetArrayElementAtIndex(0);
        region.FindPropertyRelative("target").objectReferenceValue = safe;
        region.FindPropertyRelative("minimum").vector2Value = Vector2.zero;
        region.FindPropertyRelative("maximum").vector2Value = Vector2.one;
        layout.ApplyModifiedPropertiesWithoutUndo();

        var design = Rect(safe, "SignSevenDayPage", 0, 0, 720, 1560);
        design.anchorMin = design.anchorMax = Vector2.one * .5f;
        design.anchoredPosition = Vector2.zero;
        var block = Paint(Node(design, "Block"));
        block.color = Color.clear;
        block.raycastTarget = true;
        foreach (string key in new[] { "n1", "n3", "n2", "n4", "n6" })
            Node(design, key);

        Paint(Node(design, "TradeIcon"));
        Hit(Node(design, "TipsBtn", "TipsClick"), "common_button_10");
        Caption(Node(design, "HeroName", "FeaturedName"), "SignSevenDayPage", "HeroName");
        Set(widget, "heroDetail", Hit(Node(design, "HeroDetailBtn", "HeroDetailClick")));
        var days = Node(design, "DayComs", "Days");
        var slots = new UISevenDaySignDay[7];
        var icons = new Image[7];
        for (int i = 0; i < slots.Length; i++)
        {
            bool big = i == 6;
            var cell = Rect(days, "Day" + (i + 1), big ? 428 : i % 3 * 143, big ? -9 : i / 3 * 194,
                big ? 153 : 139, big ? 391 : 189);
            slots[i] = cell.gameObject.AddComponent<UISevenDaySignDay>();
            icons[i] = Slot(slots[i], i);
        }

        Set(widget, "slots", slots);
        Set(widget, "items", icons);
        Set(widget, "frames", icons.Select(icon => icon.transform.parent.GetComponent<Image>()).ToArray());
        var available = Node(design, "GetBtn", "Available");
        var claim = Hit(Layer(available, "GetClick"), "common_button_5");
        Caption(Rect(claim.transform, "GetLabel", 34, 19, 210, 62), "CommonButtonBig", "title");
        Guide(claim, "Activity/SignSevenDayPage/GetBtn");
        var waiting = Layer(design, "Waiting");
        Caption(Node(waiting, "n20", "WaitingLabel"), "SignSevenDayPage", "n20");
        Caption(Node(waiting, "Time"), "SignSevenDayPage", "Time");
        Caption(Layer(Node(design, "n24", "Complete"), "CompleteLabel"), "SignSevenDayPage", "n24");

        Hit(Node(design, "CloseBtn", "CloseClick"), "common_button_1_0");
        Effect(design, "Idle", "e_ui_qiri_daiji_1", 360, 780, 720, 1170, 7);

        var bag = Rect(display, "BagImgCom", -110, -400, 82, 80);
        bag.anchorMin = bag.anchorMax = Vector2.right;
        bag.pivot = Vector2.up;
        bag.anchoredPosition = new Vector2(-110, 400) * unit;
        Paint(bag, "expl_button_6");
        Set(widget, "bag", bag.gameObject.AddComponent<CanvasGroup>());
        bag.gameObject.SetActive(false);
        var impact = Effect(display, "BagEffect", "e_ui_wuping_huode_1", 0, 0, 320, 320, 8);
        impact.anchorMin = impact.anchorMax = Vector2.right;
        impact.anchoredPosition = bag.anchoredPosition;
        impact.gameObject.SetActive(false);
        Set(widget, "bagEffect", impact.gameObject);
        Details(widget, safe);
        BindDetails(root);
    }

    /// <summary>Keep the existing bound bubbles together when loaned to the sign result popup.</summary>
    private static void BindDetails(GameObject root)
    {
        var safe = root.transform.Find("Presentation/SafeArea");
        var layer = (RectTransform)safe.Find("DetailLayer");
        if (!layer)
            layer = Layer(safe, "DetailLayer");

        foreach (string name in new[] { "PreviewVisible", "BubbleVisible", "LinkVisible" })
        {
            var branch = safe.Find(name) ?? layer.Find(name);
            if (!branch)
                throw new InvalidDataException(name);

            if (branch.parent != layer)
                branch.SetParent(layer, false);
        }

        Set(root.GetComponent<UISevenDaySign>(), "detailLayer", layer);
    }

    /// <summary>Separate the small and large presentations without rebuilding the group at runtime.</summary>
    private static Image Slot(UISevenDaySignDay widget, int index)
    {
        bool big = index == 6;
        var frame = (RectTransform)widget.transform;
        var surface = Layer(frame, "Surface");
        Set(widget, "surface", surface.gameObject.AddComponent<CanvasGroup>());
        Paint(Layer(surface, "Background"), big ? "sevenday_bg_6" : index == 1 ? "sevenday_bg_5" : "sevenday_bg_4");

        var item = Rect(surface, "DayItemVisible", big ? 23 : 22, big ? 128 : 32, 154, 157);
        Scale(item, big ? .7f : .6f);
        var plate = Layer(item, "Frame");
        Paint(plate);
        var icon = Paint(Layer(plate, "Icon"));
        icon.preserveAspect = true;
        Paint(Rect(plate, "AmountBack", 79, 107, 62, 35), "common_bg_20");
        Caption(Rect(plate, "Amount", 14, 101, 126, 46), "CommonItem", "title");

        var hero = Rect(surface, "DayHeroVisible", big ? 12 : 16, big ? 119 : 27, 160, 160);
        Scale(hero, big ? .8f : .65f);
        Paint(Layer(hero, "DayHeroFrame"));
        var mask = Rect(hero, "HeroHeadMask", -33, -34, 226, 226);
        Paint(mask, "hero_head_01");
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Paint(Layer(mask, "Hero"));
        Caption(Rect(surface, "DayTime", big ? 50 : 41, big ? 349 : 146, big ? 57 : 54, 29),
            big ? "SevenDayBigCom" : "SevenDayMiddleCom", "Time");
        Hit(Rect(surface, "InspectClick", big ? 12 : 16, big ? 119 : 27, big ? 128 : 104, big ? 128 : 104));
        Hit(Layer(Layer(frame, "Claimable"), "DayGetClick"));
        var claimed = Layer(frame, "Claimed");
        Paint(Rect(claimed, "Shade", 0, big ? 10 : 0, big ? 153 : 139, big ? 381 : 189), "sevenday_bg_7");
        Paint(Rect(claimed, "Check", big ? 56 : 45, big ? 163 : 59, 47, 39), "common_icon_4_0");
        Effect(frame, "Effect", big ? "e_ui_qiri_kelingqu_2" : "e_ui_qiri_kelingqu_1",
            big ? 75 : 68, big ? 184 : 93, 244, big ? 488 : 280, index);
        return icon;
    }

    /// <summary>Preserve the original top-left pivot during icon scaling.</summary>
    private static void Scale(RectTransform rect, float factor)
    {
        rect.anchoredPosition += Vector2.Scale(rect.sizeDelta, new Vector2(-1, 1)) * ((1 - factor) / 2);
        rect.localScale = Vector3.one * factor;
    }

    /// <summary>Attach each original particle stage to its source GGraph origin.</summary>
    private static RectTransform Effect(Transform parent, string name, string prefab, float x, float y, float w, float h, int index)
    {
        var rect = Rect(parent, name, x - w / 2, y - h / 2, w, h);
        rect.gameObject.AddComponent<RawImage>().raycastTarget = false;
        var fields = new SerializedObject(rect.gameObject.AddComponent<BuildingUpgradeEffect>());
        if (!preview)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Effects/" + prefab + ".prefab");
            if (!asset)
                throw new InvalidDataException(prefab);

            fields.FindProperty("effectPrefab").objectReferenceValue = asset;
        }

        fields.FindProperty("pixelsPerUnit").floatValue = 156 * unit;
        fields.FindProperty("stagePosition").vector3Value = new Vector3(19200 + index * 50, 11000, 0);
        fields.FindProperty("oneShot").boolValue = index == 8;
        fields.ApplyModifiedPropertiesWithoutUndo();
        return rect;
    }

    /// <summary>Copy only the existing original item, hero, skill and glossary presentation branches.</summary>
    private static void Details(UISevenDaySign widget, RectTransform safe)
    {
        var donor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/FirstRecharge/UIFirstRecharge.prefab");
        foreach (string name in new[] { "PreviewVisible", "BubbleVisible", "LinkVisible" })
        {
            var original = donor.GetComponentsInChildren<RectTransform>(true).Single(node => node.name == name);
            var copy = Object.Instantiate(original, safe, false);
            copy.name = name;
            copy.gameObject.SetActive(false);
        }

        var nodes = safe.GetComponentsInChildren<RectTransform>(true);
        foreach (var node in nodes.Where(node => node.name == "EggStar"))
            node.gameObject.SetActive(false);

        foreach (var pair in new[] { ("heroTip", "HeroVisible"), ("itemTip", "ItemVisible"), ("heroArrow", "heroArrow"),
            ("itemArrow", "itemArrow"), ("skillBubble", "SkillBubbleVisible"), ("skillArrow", "skillArrow"),
            ("linkBubble", "LanguageExplanation"), ("linkArrow", "linkArrow") })
            Set(widget, pair.Item1, nodes.Single(node => node.name == pair.Item2));

        var titleFields = new SerializedObject(widget);
        MiniwowHeroPageSetup.BindSkillTitle(titleFields, nodes.Single(node => node.name == "SkillBubbleVisible"), true);
        titleFields.ApplyModifiedPropertiesWithoutUndo();
        var skills = safe.Find("BubbleVisible");
        Set(widget, "descriptions", skills.GetComponentsInChildren<ScrollRect>(true));
        Set(widget, "links", skills.GetComponentsInChildren<HeroDescriptionText>(true));
    }

    /// <summary>Bind a non-intercepting guide to the real receiving control.</summary>
    private static TaskGuideTarget Guide(Button button, string key)
    {
        var marker = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Task/UITaskGuideFinger.prefab");
        var existing = button.transform.Find(marker.name);
        var finger = existing ? existing.gameObject : (GameObject)PrefabUtility.InstantiatePrefab(marker, button.transform);
        Stretch((RectTransform)finger.transform);
        var hand = (RectTransform)finger.transform.Find("Finger");
        hand.anchorMin = hand.anchorMax = Vector2.one * .5f;
        hand.pivot = Vector2.up;
        hand.anchoredPosition = Vector2.zero;
        hand.localRotation = Quaternion.Euler(0, 0, 90);
        hand.sizeDelta = Vector2.one * 100;
        foreach (var graphic in finger.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        finger.SetActive(false);
        var target = button.GetComponent<TaskGuideTarget>();
        if (!target)
            target = button.gameObject.AddComponent<TaskGuideTarget>();

        var properties = new SerializedObject(target);
        properties.FindProperty("targetKey").stringValue = key;
        properties.FindProperty("finger").objectReferenceValue = finger;
        properties.ApplyModifiedPropertiesWithoutUndo();
        return target;
    }

    /// <summary>Apply a scoped update without changing the prefab identity.</summary>
    private static void Edit(string path, Action<GameObject> change)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            change(root);
            if (!preview && !PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new IOException(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Bind the live identity rather than a fixed sibling index.</summary>
    private static void Entry(GameObject root)
    {
        Activity(root, HomeEntryRoute.SevenDayLogin);
    }

    /// <summary>Both source activities use the same marker, layout and guide control.</summary>
    private static void Activity(GameObject root, HomeEntryRoute route)
    {
        bool trial = route == HomeEntryRoute.GrowthTrial;
        string prefix = trial ? "growthTrial" : "sevenDaySign";
        string name = trial ? "TrialRedDot" : "SignRedDot";
        var home = root.GetComponent<UIHome>();
        var entries = root.transform.Find("SafeArea/CampVisible/Entries");
        var snapshot = JsonConvert.DeserializeObject<HomeSnapshot>(File.ReadAllText("Assets/Data/Config/Home.json"));
        int id = snapshot.entries.Single(row => row.route == route).id;
        var owner = entries.Find("Entry" + id);
        var fields = owner.GetComponent<Metadata>().metadatas;
        var button = (Button)fields.Single(field => field.name == "openClick").components.Single();
        if (!button.targetGraphic.raycastTarget || !button.interactable)
            throw new InvalidDataException("The activity entry must be a live button.");

        var target = Guide(button, "Main/MainPage/ActivityButtonListCom/Activities/" + (trial ? 3 : 2));
        target.enabled = false;
        Set(home, prefix + "Target", target);
        var icon = button.transform.Find(owner.name + "Icon");
        var dot = icon.Find(name);
        if (!dot)
        {
            dot = Rect(icon, name, 0, 0, 0, 0);
            Paint((RectTransform)dot, "common_icon_12");
        }

        var dotRect = (RectTransform)dot;
        dotRect.anchorMin = new Vector2(57f / 84, 1f - 30f / 84);
        dotRect.anchorMax = new Vector2(1, 1f - 2f / 84);
        dotRect.offsetMin = dotRect.offsetMax = Vector2.zero;
        dot.gameObject.SetActive(false);
        Set(home, prefix + "RedDot", dot.gameObject);
    }

    /// <summary>Update both feature catalog arrays together after the official table export.</summary>
    private static void Unlock(GameObject root)
    {
        var fields = new SerializedObject(root.GetComponent<UIFeatureUnlock>());
        var features = (JObject)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/HomeFeatureConfig.bytes"))["data"];
        MiniwowFeatureUnlockSetup.BindFeatureCatalog(fields, features, preview);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }
}

