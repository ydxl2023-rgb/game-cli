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
public static class GrowthTrialSetup
{
    /// <summary>Recovered evidence and imports.</summary>
    private const string input = "../tools/growth-trial/ui/";

    /// <summary>Native popup directory.</summary>
    private const string folder = "Assets/Data/Widgets/GrowthTrial/";

    /// <summary>Popup target.</summary>
    private const string page = folder + "UIGrowthTrial.prefab";

    /// <summary>Canvas units per original stage pixel.</summary>
    private const float unit = 1.5f;

    /// <summary>Decoded controls for the current build only.</summary>
    private static JObject source;

    /// <summary>Validation mode skips all project writes.</summary>
    private static bool preview;

    /// <summary>Listen only for an explicit authoring request.</summary>
    static GrowthTrialSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Run the product editor job while the player is stopped.</summary>
    private static void Poll()
    {
        const string request = "Library/GrowthTrial.request";
        const string result = "Library/GrowthTrial.json";
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode
            || BuildPipeline.isBuildingPlayer || !File.Exists(request))
            return;

        string mode = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            if (mode == "header-dry-run" || mode == "header-apply")
            {
                source = JObject.Parse(File.ReadAllText(input + "original.json"));
                UpdateHeader(mode == "header-apply");
                File.WriteAllText(result, JsonConvert.SerializeObject(new { ok = true, mode, page, images = 4 }));

                return;
            }

            if (mode != "dry-run" && mode != "apply")
                throw new InvalidDataException(mode);

            preview = mode == "dry-run";
            source = JObject.Parse(File.ReadAllText(input + "original.json"));
            Import();
            var compiled = preview ? null : Materials();
            Build();
            if (!preview)
                AssetDatabase.SaveAssets();

            File.WriteAllText(result, JsonConvert.SerializeObject(new { ok = true, mode, page,
                sprites = source["images"].Count(), days = 5, metadata = !preview, shaders = compiled }));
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
                File.WriteAllBytes(path, row["sprite"].Type == JTokenType.Null ? data : Restore(data, row["sprite"]));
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
            throw new InvalidDataException("Expected all four trial effects.");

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

        var icons = JArray.Parse(File.ReadAllText("../tools/growth-trial/icons.json"));
        var targets = icons.Select(row => (string)row["target"]);
        foreach (var path in targets.Append((string)Data("GrowthTrialSetting", 5)["HeadIconPath"]).Distinct())
        {
            if (AssetDatabase.LoadAssetAtPath<Sprite>(path))
                continue;

            var icon = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!icon)
                throw new InvalidDataException(path);

            icon.textureType = TextureImporterType.Sprite;
            icon.spriteImportMode = SpriteImportMode.Single;
            icon.mipmapEnabled = false;
            icon.alphaIsTransparency = true;
            icon.textureCompression = TextureImporterCompression.Uncompressed;
            icon.npotScale = TextureImporterNPOTScale.None;
            icon.SaveAndReimport();
            if (!AssetDatabase.LoadAssetAtPath<Sprite>(path))
                throw new InvalidDataException(path);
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

                if ((!material.mainTexture && !UsesSheet(row, material)) || material.passCount < 1 ||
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

    /// <summary>Validate the original sprite-backed particle instead of requiring a material texture.</summary>
    private static bool UsesSheet(JToken row, Material material)
    {
        var node = row.Parent.Parent;
        if (node["sprites"] == null || !node["sprites"].Any() || (bool?)node["particles"]?["UVModule"]?["enabled"] != true)
            return false;

        var effect = node.Ancestors().OfType<JObject>().Last();
        string path = folder + "Effects/" + (string)effect["name"] + ".prefab";
        var owner = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var emitter = owner.GetComponentsInChildren<ParticleSystem>(true)
            .Single(part => part.name == (string)node["name"] &&
                part.GetComponent<ParticleSystemRenderer>().sharedMaterial == material);
        var sheet = emitter.textureSheetAnimation;
        if (!sheet.enabled || sheet.mode != ParticleSystemAnimationMode.Sprites ||
            sheet.spriteCount != node["sprites"].Count())
            return false;

        for (int i = 0; i < sheet.spriteCount; i++)
        {
            if (!sheet.GetSprite(i) || AssetDatabase.GetAssetPath(sheet.GetSprite(i)) != (string)node["sprites"][i]["path"])
                return false;
        }

        return true;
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

    /// <summary>Update only the four source graphics on the existing trial page, retaining bindings and assets.</summary>
    /// <param name="save">Save the page after all graphics have been resolved.</param>
    private static void UpdateHeader(bool save)
    {
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var header = root.transform.Find("SafeArea/TaskActivityPage");
            var box = header.Find("ActivityScoreCom/ScoreClick");
            ApplyHeaderImage(header.Find("n7").GetComponent<Image>(), Child("TaskActivityPage", "n7"));
            ApplyHeaderImage(box.Find("n16").GetComponent<Image>(), Child("ScoreBox", "n16"));
            ApplyHeaderImage(box.Find("n22").GetComponent<Image>(), Child("ScoreBox", "n22"));
            ApplyHeaderImage(box.Find("Ready/n15").GetComponent<Image>(), Child("ScoreBox", "n15"));

            if (save && !PrefabUtility.SaveAsPrefabAsset(root, page))
                throw new IOException(page);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Preserve the original tint and mirror scaled chest art inside its own bounds.</summary>
    /// <param name="image">Trial timer backing, score backing or chest sprite.</param>
    /// <param name="row">Decoded FairyGUI image record.</param>
    private static void ApplyHeaderImage(Image image, JToken row)
    {
        if (row["imageColor"] != null)
        {
            Color tint = ColorOf(row["imageColor"]);
            tint.a *= (float)row["alpha"];
            image.color = tint;
        }

        if ((int)row["flip"] == 1)
        {
            var rect = image.rectTransform;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2((float)row["x"], -(float)row["y"]) * unit;
            rect.localScale = new Vector3(-(float)row["scale"][0], (float)row["scale"][1], 1);
        }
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

    /// <summary>Keep the existing bound bubbles together when loaned to the trial result popup.</summary>
    private static void BindDetails(GameObject root)
    {
        var safe = root.transform.Find("SafeArea");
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

        Set(root.GetComponent<UIGrowthTrial>(), "detailLayer", layer);
    }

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

        fields.FindProperty("pixelsPerUnit").floatValue = 156 * unit * (prefab == "e_ui_daoju_saoguang_1" ? 2 : 1);
        fields.FindProperty("stagePosition").vector3Value = new Vector3(21100 + index * 50, 11000, 0);
        fields.FindProperty("oneShot").boolValue = index == 20;
        fields.ApplyModifiedPropertiesWithoutUndo();
        return rect;
    }

    /// <summary>Copy only the existing original item, hero, skill and glossary presentation branches.</summary>
    private static void Details(UIGrowthTrial widget, RectTransform safe)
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

        var item = nodes.Single(node => node.name == "ItemVisible");
        const string component = "CommonItemBubble";
        var hero = Node(item, component, "heroInfoBtn", "FragmentVisible");
        Hit(Layer(hero, "FragmentClick"), "Common_act_button_1");
        hero.gameObject.SetActive(false);
        var jump = Layer(item, "SourcesVisible");
        Node(jump, component, "n14");
        Label(jump, component, "n15", 18400057);
        var row = Node(jump, component, "jumpList", "SourceClick");
        Hit(row);
        Label(row, "CommonItemJump", "title", 0, "SourceTitle").alignment = TextAnchor.MiddleLeft;
        var action = Rect(row, "Action", 396, 0, 48, 32);
        Caption(action, "CommonItemJump", "jumpBtn");
        action.GetComponent<Text>().text = Local(18400027);
        jump.gameObject.SetActive(false);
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

    /// <summary>Build source controls in a temporary scene and run the official metadata generator.</summary>
    private static void Build()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            foreach (string suffix in new[] { "Row", "" })
            {
                string name = "UIGrowthTrial" + suffix;
                string path = folder + name + ".prefab";
                var root = new GameObject(name, typeof(RectTransform));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                root.layer = 5;
                if (suffix == "Row")
                    Row(root.AddComponent<UIGrowthTrialRow>());
                else
                    Page(root.AddComponent<UIGrowthTrial>());

                if (preview)
                    continue;

                if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                    throw new IOException(path);

                foreach (bool dry in new[] { true, false })
                {
                    var report = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(path, name,
                        "VMGrowthTrial" + suffix, dry));
                    File.WriteAllText("Library/" + name + "-" + dry + ".json", report.ToString());
                    if (!(bool)report["ok"])
                        throw new InvalidDataException(report.ToString());
                }
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    /// <summary>Look up the current exported table without creating a runtime configuration.</summary>
    private static JToken Data(string table, int id)
    {
        string path = "Assets/Data/Jsons/Excels/" + table + "Config.bytes";
        return JObject.Parse(File.ReadAllText(path))["data"][id.ToString()];
    }

    /// <summary>Resolve the official language key for authored text.</summary>
    private static string Local(int id)
    {
        return (string)Data("Language", (int)Data("CommonText", id)["Context"]);
    }

    /// <summary>Convert the exact FairyGUI position, scale and flip into stage coordinates.</summary>
    private static RectTransform Node(Transform parent, string component, string key, string name = null)
    {
        var row = Child(component, key);
        var size = row["size"] ?? row["sourceSize"];
        var rect = Rect(parent, name ?? key, (float)row["x"], (float)row["y"], (float)size[0], (float)size[1]);
        if (row["scale"] != null)
        {
            rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2((float)row["x"], -(float)row["y"]) * unit;
            rect.localScale = new Vector3((float)row["scale"][0], (float)row["scale"][1], 1);
        }

        if ((string)row["sourceName"] == "small_time")
        {
            rect.anchoredPosition += Vector2.right * (2 * .8f * unit);
            rect.sizeDelta = new Vector2(44, 48) * unit;
        }

        int flip = (int?)row["flip"] ?? 0;
        if (flip != 0)
            rect.localScale = new Vector3((flip & 1) == 0 ? 1 : -1, (flip & 2) == 0 ? 1 : -1, 1);

        if ((int)row["kind"] == 0)
        {
            var image = Paint(rect, (string)row["sourceName"]);
            if (component == "TaskActivityPage" && key == "n7" ||
                component == "ScoreBox" && (key == "n16" || key == "n22" || key == "n15"))
                ApplyHeaderImage(image, row);
        }

        if ((int)row["kind"] == 6)
            Caption(rect, component, key);

        return rect;
    }

    /// <summary>Use the actual source text style on an auto-sized caption.</summary>
    private static Text Label(Transform parent, string component, string key, int id = 0, string name = null)
    {
        var text = Node(parent, component, key, name).GetComponent<Text>();
        if (id != 0)
            text.text = Local(id);

        return text;
    }

    /// <summary>Stretch a vertical scrolling region between the fixed header and footer.</summary>
    private static void Span(RectTransform rect, float top, float bottom)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(0, bottom * unit);
        rect.offsetMax = new Vector2(0, -top * unit);
    }

    /// <summary>Use the product's nested drag routing and SyncScrollRect prototype convention.</summary>
    private static ScrollRect Scroll(RectTransform owner, Vector2 cell, Vector2 gap, string prototype = null,
        bool horizontal = false, int columns = 1)
    {
        var scroll = horizontal ? owner.gameObject.AddComponent<UIChapterTaskScroll>()
            : owner.gameObject.AddComponent<ScrollRect>();
        var viewport = Layer(owner, "Viewport");
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Rect(viewport, "Content", 0, 0, 0, 0);
        content.anchorMin = horizontal ? Vector2.zero : Vector2.up;
        content.anchorMax = horizontal ? Vector2.up : Vector2.one;
        content.pivot = horizontal ? new Vector2(0, .5f) : new Vector2(.5f, 1);
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = horizontal;
        scroll.vertical = !horizontal;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        var grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = cell * unit;
        grid.spacing = gap * unit;
        grid.childAlignment = horizontal ? TextAnchor.MiddleLeft : TextAnchor.UpperCenter;
        grid.constraint = horizontal ? GridLayoutGroup.Constraint.FixedRowCount : GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        var fit = content.gameObject.AddComponent<ContentSizeFitter>();
        if (horizontal)
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        else
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        if (prototype != null && !preview)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prototype);
            var item = (GameObject)PrefabUtility.InstantiatePrefab(asset, viewport);
            item.SetActive(false);
        }

        return scroll;
    }

    /// <summary>Matches the original gray gear without disabling the explanation click.</summary>
    /// <param name="button">Locked variant only.</param>
    /// <param name="apply">Update an isolated prefab or a newly built control.</param>
    /// <returns>Whether the artwork, outline and click surface match.</returns>
    internal static bool LockAppearance(Button button, bool apply)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Widgets/Explore/ExploreLevelGrayscale.mat");
        if (!material || !material.shader || !material.HasProperty("_GrayPhase") || material.GetFloat("_GrayPhase") != 1)
            throw new InvalidOperationException("Missing full grayscale UI material.");

        var outline = button.GetComponentInChildren<Outline>(true);
        if (apply)
        {
            button.image.color = Color.white;
            button.image.material = material;
            var stroke = outline.effectColor;
            outline.effectColor = new Color(stroke.grayscale, stroke.grayscale, stroke.grayscale, stroke.a);
        }

        var color = outline.effectColor;
        return button.image.material == material && button.image.color == Color.white
            && color.r == color.g && color.g == color.b && button.image.raycastTarget && button.interactable;
    }

    /// <summary>Build one reusable activity task and nested reward list.</summary>
    private static void Row(UIGrowthTrialRow widget)
    {
        const string component = "TaskCom";
        var root = (RectTransform)widget.transform;
        root.sizeDelta = new Vector2(680, 173) * unit;
        Node(root, component, "n40");
        Node(root, component, "n41");
        var title = Label(root, component, "Title", 0, "Description");
        title.alignment = TextAnchor.MiddleLeft;
        var progress = Label(root, component, "FinishCount", 0, "Progress");
        progress.alignment = TextAnchor.MiddleCenter;
        var list = Scroll(Node(root, component, "Rewards"), new Vector2(154, 157), new Vector2(26, 0),
            "Assets/Data/Widgets/Task/UIChapterTaskReward.prefab", true);
        Set(widget, "content", list.content);
        foreach (string key in new[] { "GoBtn", "LockBtn", "GetBtn" })
        {
            string name = key == "GoBtn" ? "JumpVisible" : key == "LockBtn" ? "Locked" : "ReceiveVisible";
            var panel = Node(root, component, key, name);
            var button = Hit(Layer(panel, key), key == "GoBtn" ? "common_button_2" : "common_button_5");
            var caption = Layer(button.transform, "ButtonTitle");
            Caption(caption, "CommonButtonBig", "title");
            caption.GetComponent<Text>().text = Local(key == "GoBtn" ? 18400027 : 18400026);
            if (key == "LockBtn" && !LockAppearance(button, true))
                throw new InvalidOperationException("Invalid growth trial lock button.");
            if (key == "GoBtn")
                caption.GetComponent<Outline>().effectColor = new Color32(10, 74, 124, 255);

            if (key == "GetBtn")
                Set(widget, "guide", Guide(button, string.Empty));
        }

        var claimed = Layer(root, "Claimed");
        Node(claimed, component, "n49");
        Label(claimed, component, "n50", 18400025);
    }

    /// <summary>Build the non-template activity page from the original component.</summary>
    private static void Page(UIGrowthTrial widget)
    {
        const string component = "TaskActivityPage";
        var root = (RectTransform)widget.transform;
        Stretch(root);
        root.gameObject.AddComponent<Canvas>();
        root.gameObject.AddComponent<GraphicRaycaster>();
        Set(widget, "input", root.gameObject.AddComponent<CanvasGroup>());
        var block = Paint(Layer(root, "InputShield"));
        block.color = Color.clear;
        block.raycastTarget = true;
        var background = Paint(Layer(root, "Backdrop"), "common_bg_18");
        background.raycastTarget = false;
        var safe = Layer(root, "SafeArea");
        safe.gameObject.AddComponent<ViewportSafeArea>();
        var header = Layer(safe, "TaskActivityPage");
        var setting = Data("GrowthTrialSetting", 5);
        var hero = Data("BlacksmithHero", (int)setting["ShowHero"]);
        Paint(Node(header, component, "BG"), Path.GetFileName((string)setting["BG"]));
        Paint(Node(header, component, "TitleBG"), Path.GetFileName((string)setting["TitleBG"]));
        Hit(Node(header, component, "TipsBtn", "TipsClick"), "common_button_10_6");
        var body = Paint(Node(header, component, "HeroIcon"));
        body.sprite = AssetDatabase.LoadAssetAtPath<Sprite>((string)hero["BodyIconPath"]);
        if (!body.sprite)
            throw new InvalidDataException((string)hero["BodyIconPath"]);

        Hit(Node(header, component, "HeroInfoBtn", "HeroDetailClick"), "act_button_1");
        Node(header, component, "n7");
        Node(header, component, "n6");
        Node(header, component, "Time");
        Label(header, component, "n71", 18400020);
        Label(header, component, "RewardName", (int)hero["NameTextID"]);
        Span(Node(header, component, "n31"), 754, 139);
        var area = Layer(safe, "Unlocked");
        Set(widget, "unlocked", area.gameObject);
        Tabs(widget, header, area, setting);
        Score(widget, header, setting);
        var tasks = Node(area, component, "Tasks");
        Span(tasks, 868, 139);
        tasks.offsetMin += Vector2.right * 19 * unit;
        tasks.offsetMax -= Vector2.right * 14 * unit;
        Set(widget, "tasks", Scroll(tasks, new Vector2(687, 173), new Vector2(0, 5),
            folder + "UIGrowthTrialRow.prefab"));
        Preview(widget, safe, setting);
        Node(header, component, "n1");
        Label(header, component, "title", 18400019);
        var bottom = Rect(safe, "Bottom", 0, 0, 720, 1560);
        bottom.anchorMin = bottom.anchorMax = Vector2.right * .5f;
        bottom.pivot = Vector2.right * .5f;
        bottom.anchoredPosition = Vector2.zero;
        Node(bottom, component, "n49");
        Hit(Node(bottom, component, "CloseBtn", "CloseClick"), "common_button_7");
        Bag(widget, safe);
        Popup(widget, safe, setting);
        Details(widget, safe);
        BindDetails(widget.gameObject);
        var building = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Building/UIBuilding.prefab");
        var feedback = Object.Instantiate(building.GetComponentInChildren<GrowthFeedbackMotion>(true), root, false);
        feedback.gameObject.SetActive(false);
        Set(widget, "feedback", feedback);
        Set(widget, "message", feedback.GetComponentInChildren<Text>(true));
    }

    /// <summary>Build the five source days and the three category tabs.</summary>
    private static void Tabs(UIGrowthTrial widget, RectTransform header, RectTransform area, JToken setting)
    {
        var days = Node(header, "TaskActivityPage", "ActivityDaysCom");
        Node(days, "ActivityDaysCom", "n32");
        var dayList = Node(days, "ActivityDaysCom", "DayTabs");
        var groups = Node(area, "TaskActivityPage", "TaskTabs");
        int count = setting["DayIDs"].Count();
        int categories = Data("GrowthTrialTask", (int)setting["DayIDs"][0])["GroupIDs"].Count();
        var tabs = new Button[count + categories];
        var selected = new GameObject[tabs.Length];
        var counts = new Text[tabs.Length];
        var faces = new CanvasGroup[count];
        var locks = new GameObject[count];
        var titles = new Text[categories];
        var ordinary = new GameObject[categories];
        for (int i = 0; i < tabs.Length; i++)
        {
            bool day = i < count;
            int index = day ? i : i - count;
            string component = day ? "DayTab" : "TaskTypeTab";
            var cell = day ? Rect(dayList, "Day" + i, 137 * i, 0, 146, 135)
                : Rect(groups, "Group" + index, 2 + 230 * index, 0, 235, 77);
            tabs[i] = Hit(cell);
            if (day)
            {
                var face = Layer(cell, "Face");
                faces[i] = face.gameObject.AddComponent<CanvasGroup>();
                Node(face, component, "n26");
                var highlight = Layer(face, "Highlight");
                selected[i] = highlight.gameObject;
                Node(highlight, component, "n22");
                Node(highlight, component, "n27");
                Label(face, component, "n23", 18400021);
                Label(face, component, "Day").text = setting["DayIDs"][i].ToString();
                locks[i] = Node(cell, component, "n30").gameObject;
            }
            else
            {
                ordinary[index] = Node(cell, component, "n33").gameObject;
                var highlight = Layer(cell, "Highlight");
                selected[i] = highlight.gameObject;
                Node(highlight, component, "n34");
                Node(highlight, component, "n35");
                titles[index] = Label(cell, component, "title");
            }

            var badge = Layer(cell, "Badge");
            Node(badge, component, day ? "n28" : "n37");
            counts[i] = Label(badge, component, "FinishCount");
        }

        Set(widget, "tabs", tabs);
        Set(widget, "selected", selected);
        Set(widget, "counts", counts);
        Set(widget, "dayFaces", faces);
        Set(widget, "locks", locks);
        Set(widget, "titles", titles);
        Set(widget, "ordinary", ordinary);
    }

    /// <summary>Build the marker positions from the source points instead of equal spacing.</summary>
    private static void Score(UIGrowthTrial widget, RectTransform header, JToken setting)
    {
        var panel = Node(header, "TaskActivityPage", "ActivityScoreCom");
        Node(panel, "ActivityScoreCom", "n12");
        var bar = Node(panel, "ActivityScoreCom", "ScoreProgressBar");
        Node(bar, "ScoreProgressBar", "n13");
        var baseLayer = Node(bar, "ScoreProgressBar", "ScoreSignPanel1");
        var fill = Node(bar, "ScoreProgressBar", "bar").GetComponent<Image>();
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        Set(widget, "fill", fill);
        var front = Node(bar, "ScoreProgressBar", "ScoreSignPanel2");
        var ids = setting["ProgressIDs"].Values<int>().Select(id => Data("GrowthTrialProgress", id)).ToArray();
        float maximum = ids.Max(item => (float)item["ProgressValue"]);
        var marks = new Image[ids.Length];
        var locks = new GameObject[ids.Length];
        for (int i = 0; i < ids.Length; i++)
        {
            int value = (int)ids[i]["ProgressValue"];
            float x = 507 * value / maximum;
            var sign = Rect(baseLayer, "Sign" + i, x - 17.5f, -38, 35, 59);
            Node(sign, "ScoreSign", "n15");
            Label(sign, "ScoreSign", "title").text = value.ToString();
            var state = Rect(front, "State" + i, x - 17, -6.5f, 34, 36);
            marks[i] = Paint(state);
            locks[i] = Node(state, "ScoreSignStateCom", "n21").gameObject;
        }

        Set(widget, "marks", marks);
        Set(widget, "markLocks", locks);
        var signs = new[] { "act_icon_3", "act_icon_2" }
            .Select(key => AssetDatabase.LoadAssetAtPath<Sprite>((string)source["images"][key]["destination"])).ToArray();
        Set(widget, "signs", signs);
        Set(widget, "scoreTarget", Node(panel, "ActivityScoreCom", "ScoreFlyAnimTarget"));
        var box = Node(panel, "ActivityScoreCom", "ScoreBoxBtn", "ScoreClick");
        Hit(box);
        Set(widget, "chest", Node(box, "ScoreBox", "n22").gameObject);
        var ready = Layer(box, "Ready");
        Set(widget, "readyChest", ready.gameObject);
        Node(ready, "ScoreBox", "n15");
        Node(ready, "ScoreBox", "n18");
        Node(ready, "ScoreBox", "n20");
        Effect(ready, "Effect", "e_ui_baoxiang_guangxiao_1", 71, 67, 240, 240, 0);
        ready.gameObject.SetActive(false);
        Node(box, "ScoreBox", "n16");
        Label(box, "ScoreBox", "Score");
        var locked = Layer(box, "Locked");
        Node(locked, "ScoreBox", "n24");
        Node(locked, "ScoreBox", "n25");
        Set(widget, "chestLock", locked.gameObject);
    }

    /// <summary>Keep the source summary centered above the footer with scrolling rewards below.</summary>
    private static void Preview(UIGrowthTrial widget, Transform safe, JToken setting)
    {
        const string pageName = "TaskActivityPage";
        var region = Layer(safe, "Future");
        Span(region, 797, 139);
        var previewArea = Rect(region, "Preview", 0, 0, 720, 608);
        previewArea.anchorMin = previewArea.anchorMax = previewArea.pivot = Vector2.one * .5f;
        previewArea.anchoredPosition = Vector2.zero;
        Fit(region, previewArea, 720, 608);
        var original = Rect(previewArea, "Origin", 0, -797, 720, 1560);
        foreach (string key in new[] { "n53", "n54", "n56", "n60", "n61", "n62" })
            Node(original, pageName, key);

        Set(widget, "preview", region.gameObject);
        Set(widget, "unlockHint", Label(original, pageName, "LockDayTips"));
        Label(original, pageName, "n57", 18400022);
        Label(original, pageName, "n63", 18400023);
        var point = Paint(Node(original, pageName, "PreviewScoreIcon"));
        var row = Data("TaskRewardDisplay", (int)setting["ScoreItemID"]);
        point.sprite = AssetDatabase.LoadAssetAtPath<Sprite>((string)row["IconPath"]);
        if (!preview && !point.sprite)
            throw new InvalidDataException((string)row["IconPath"]);

        Set(widget, "previewScore", Label(original, pageName, "PreviewScore"));
        var items = Node(original, pageName, "PreviewRewards");
        items.anchoredPosition = new Vector2(93.6f, -1177) * unit;
        Scroll(items, new Vector2(154, 157), new Vector2(24, 25),
            "Assets/Data/Widgets/Task/UIChapterTaskReward.prefab", false, 5);
        region.gameObject.SetActive(false);
    }

    /// <summary>Use the existing popup fitting component to respect the available safe bounds.</summary>
    private static void Fit(RectTransform region, RectTransform content, int width, int height)
    {
        var data = new SerializedObject(region.gameObject.AddComponent<HomePopupFit>());
        data.FindProperty("content").objectReferenceValue = content;
        data.FindProperty("designBounds").vector2Value = new Vector2(width, height) * unit;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Author the original bag flight destination.</summary>
    private static void Bag(UIGrowthTrial widget, RectTransform safe)
    {
        var bag = Rect(safe, "BagImgCom", -110, -400, 82, 80);
        bag.anchorMin = bag.anchorMax = Vector2.right;
        bag.pivot = Vector2.one * .5f;
        bag.anchoredPosition = new Vector2(-110, 400) * unit;
        Paint(bag, "expl_button_6");
        Set(widget, "bag", bag.gameObject.AddComponent<CanvasGroup>());
        bag.gameObject.SetActive(false);
        var impact = Effect(safe, "BagEffect", "e_ui_wuping_huode_1", 0, 0, 320, 320, 20);
        impact.anchorMin = impact.anchorMax = Vector2.right;
        impact.anchoredPosition = bag.anchoredPosition;
        impact.gameObject.SetActive(false);
        Set(widget, "bagEffect", impact.gameObject);
    }

    /// <summary>Capture one real frame for the two mutually exclusive popup layers.</summary>
    private static void Popup(UIGrowthTrial widget, RectTransform safe, JToken setting)
    {
        var layer = Layer(safe, "Popup");
        layer.gameObject.SetActive(false);
        var image = Layer(layer, "Snapshot").gameObject.AddComponent<RawImage>();
        image.raycastTarget = false;
        var shade = Paint(Layer(layer, "BlurBG"));
        shade.color = new Color(0, 0, 0, .8f);
        shade.raycastTarget = true;
        var backdrop = layer.gameObject.AddComponent<GrowthPopupBackdrop>();
        Set(backdrop, "snapshot", image);
        Set(backdrop, "presentation", layer.gameObject.AddComponent<CanvasGroup>());
        Set(backdrop, "shade", shade.transform);
        Set(widget, "backdrop", backdrop);
        var help = Layer(layer, "RulesVisible");
        var original = Rect(help, "CommonInfoPage", 0, 0, 720, 1560);
        original.anchorMin = original.anchorMax = Vector2.one * .5f;
        original.anchoredPosition = Vector2.zero;
        Fit(help, original, 720, 950);
        var panel = Node(original, "CommonInfoPage", "panel");
        Paint(Layer(panel, "Panel"), "common_bg_9_1");
        Node(panel, "CommonPopupMiddle", "n2");
        Label(panel, "CommonPopupMiddle", "title", (int)setting["TitleTextID"]);
        Node(original, "CommonInfoPage", "n4");
        var content = Node(original, "CommonInfoPage", "content");
        var scroll = content.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.viewport = Layer(content, "Viewport");
        scroll.viewport.gameObject.AddComponent<Image>().color = Color.clear;
        scroll.viewport.gameObject.AddComponent<RectMask2D>();
        var text = Label(scroll.viewport, "CommonInfoContent", "content", (int)setting["InfoTextID"]);
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.lineSpacing = 1.35f;
        text.alignment = TextAnchor.UpperLeft;
        scroll.content = text.rectTransform;
        scroll.content.pivot = Vector2.up;
        scroll.content.anchoredPosition = Vector2.zero;
        text.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        Set(widget, "rules", scroll);
        Hit(Node(original, "CommonInfoPage", "closeBtn", "RulesClose"), "common_button_1");
        help.gameObject.SetActive(false);
        var window = Layer(layer, "ScoreVisible");
        var board = Rect(window, "ActivityScorePage", 0, 0, 720, 1560);
        board.anchorMin = board.anchorMax = Vector2.one * .5f;
        board.anchoredPosition = Vector2.zero;
        Fit(window, board, 720, 1380);
        var box = Node(board, "ActivityScorePage", "Panel");
        Paint(Rect(box, "PanelArt", 0, 0, 676, 1178), "common_bg_9");
        Label(box, "CommonPopupBig", "title", 18400029);
        Hit(Rect(box, "ScoreClose", 299, 1189, 80, 85), "common_button_1");
        Node(board, "ActivityScorePage", "n2");
        var stages = Scroll(Node(board, "ActivityScorePage", "Rewards"), new Vector2(591, 194), new Vector2(0, 4));
        Set(widget, "stages", stages);
        Set(widget, "amount", Label(board, "ActivityScorePage", "Tips"));
        Milestones(widget, stages.content, setting);
        window.gameObject.SetActive(false);
    }

    /// <summary>Wire original item hit surfaces independently for the two channels.</summary>
    private static void Milestones(UIGrowthTrial widget, Transform content, JToken setting)
    {
        const string component = "ActivityScoreRewardCell";
        var ids = setting["ProgressIDs"].Values<int>().ToArray();
        var thresholds = new Text[ids.Length];
        var locks = new GameObject[ids.Length];
        var slots = new UIChapterTaskReward[ids.Length * 2];
        var actions = new Button[slots.Length];
        var effects = new GameObject[slots.Length];
        var donor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Task/UIChapterTaskReward.prefab");
        for (int i = 0; i < ids.Length; i++)
        {
            var row = Rect(content, "Progress" + ids[i], 0, 0, 585, 194);
            Node(row, component, "n10");
            for (int side = 0; side < 2; side++)
            {
                bool normal = side == 0;
                int index = i * 2 + side;
                var box = Node(row, component, normal ? "NormalItem" : "ExItem");
                var item = (GameObject)PrefabUtility.InstantiatePrefab(donor, box);
                Stretch((RectTransform)item.transform);
                item.AddComponent<CanvasGroup>();
                slots[index] = item.GetComponent<UIChapterTaskReward>();
                string effect = normal ? "e_ui_daoju_saoguang_1" : "e_ui_kelingqu_saoguang_1";
                effects[index] = Effect(box, "Effect", effect, 77, 78, 274, 274, index + 1).gameObject;
                effects[index].SetActive(false);
                actions[index] = Hit(Node(row, component, normal ? "NormalGetBtn" : "ExGetBtn"));
            }

            var tip = Label(row, component, "ExTips");
            tip.text = string.Format(Local(18400031), Data("GrowthTrialProgress", ids[i])["HightConditionValue"]);
            tip.horizontalOverflow = HorizontalWrapMode.Wrap;
            for (int j = 11; j <= 18; j++)
                Node(row, component, "n" + j);

            Node(row, component, "n3");
            thresholds[i] = Label(row, component, "Title");
            thresholds[i].alignment = TextAnchor.MiddleLeft;
            locks[i] = Node(row, component, "n19").gameObject;
        }

        Set(widget, "thresholds", thresholds);
        Set(widget, "highLocks", locks);
        Set(widget, "rewards", slots);
        Set(widget, "claims", actions);
        Set(widget, "effects", effects);
    }
}
