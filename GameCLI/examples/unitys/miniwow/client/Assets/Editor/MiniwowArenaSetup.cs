using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Oathx.Widget.Editor;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Rebuild the supplied trial and arena packages with the product's native prefab pipeline.</summary>
[InitializeOnLoad]
public static partial class MiniwowArenaSetup
{
    /// <summary>Native product widgets.</summary>
    private const string folder = "Assets/Data/Widgets/Arena/";

    /// <summary>Editor evidence and explicit job requests.</summary>
    private const string work = "Library/GameCLI/ArenaSystem/";

    /// <summary>Stage pixels to actual product canvas units.</summary>
    private const float unit = 1.5f;

    /// <summary>Source layout for this run.</summary>
    private static JObject data;

    /// <summary>Objects added in original slot order before serialization.</summary>
    private static readonly Dictionary<string, List<Object>> slots = new Dictionary<string, List<Object>>();

    /// <summary>Source data keyed by authored transform.</summary>
    private static readonly Dictionary<Transform, JToken> controls = new Dictionary<Transform, JToken>();

    /// <summary>Preview validates source files and assembly without writing.</summary>
    private static bool preview;

    /// <summary>Only run on a queued request.</summary>
    static MiniwowArenaSetup()
    {
        EditorApplication.update += Poll;
        EditorApplication.update += PollTower;
    }

    /// <summary>Protect the active player and preserve an independent result.</summary>
    private static void Poll()
    {
        const string request = work + "ui.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        string mode = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            if (mode != "dry-run" && mode != "apply")
                throw new InvalidDataException(mode);

            preview = mode == "dry-run";
            data = JObject.Parse(File.ReadAllText("../tools/arena-system/ui/source.json"));
            Import();
            Crest();
            Build<UIArenaRank>("Rank", RankRow);
            Build<UIArenaRecord>("Record", RecordRow);
            Build<UIArenaHero>("Hero", Card);
            Build<UIArena>("", Screen);
            Home();
            if (!preview)
                AssetDatabase.SaveAssets();

            File.WriteAllText(work + "ui-" + mode + ".json", JsonConvert.SerializeObject(new {
                ok = true, mode, images = data["images"].Count(), pages = slots["pages"].Count,
                bindings = slots.ToDictionary(row => row.Key, row => row.Value.Count)
            }));
        }
        catch (Exception error)
        {
            File.WriteAllText(work + "ui-" + mode + ".json", JsonConvert.SerializeObject(new {
                ok = false, mode, error = error.ToString()
            }));
        }
        finally
        {
            slots.Clear();
            controls.Clear();
            data = null;
        }
    }

    /// <summary>Use the same native particle importer as the original first recharge shine.</summary>
    private static void Crest()
    {
        const string source = "Library/GameCLI/ArenaSource/frame-";
        var imports = JObject.Parse(File.ReadAllText(source + "imports.json"));
        foreach (var row in imports["assets"])
        {
            string path = (string)row["destination"];
            string original = "Library/GameCLI/ArenaSource/staging/client/" + path;
            if (!File.Exists(original))
                throw new FileNotFoundException(original);

            if (!preview)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.Copy(original, path, true);
            }
        }

        if (preview)
            return;

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var node = JArray.Parse(File.ReadAllText(source + "source.json"))[0];
        var effect = MiniwowOpeningEffectsSetup.CreateEffect(node);
        try
        {
            effect.SetActive(false);
            if (!PrefabUtility.SaveAsPrefabAsset(effect, folder + "Effects/Crest.prefab"))
                throw new IOException(effect.name);
        }
        finally
        {
            Object.DestroyImmediate(effect);
        }
    }

    /// <summary>Extract unrotated original regions with authored trimming and nine-slice margins.</summary>
    private static void Import()
    {
        var paths = new List<JToken>();
        foreach (var group in data["images"].Values().GroupBy(row => (string)row["src"]))
        {
            var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!atlas.LoadImage(File.ReadAllBytes("../" + group.Key)))
                    throw new InvalidDataException(group.Key);

                foreach (var row in group)
                {
                    string path = (string)row["destination"];
                    if (File.Exists(path) && AssetDatabase.LoadAssetAtPath<Sprite>(path))
                        continue;

                    paths.Add(row);
                    var rect = row["rect"];
                    if (preview)
                        continue;

                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    if (rect == null)
                    {
                        File.WriteAllBytes(path, atlas.EncodeToPNG());
                        continue;
                    }

                    if ((bool)row["rotated"])
                        throw new InvalidDataException(path);

                    int width = (int)row["original_size"][0];
                    int height = (int)row["original_size"][1];
                    int w = (int)rect[2];
                    int h = (int)rect[3];
                    var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                    try
                    {
                        texture.SetPixels32(new Color32[width * height]);
                        texture.SetPixels((int)row["offset"][0], height - (int)row["offset"][1] - h, w, h,
                            atlas.GetPixels((int)rect[0], atlas.height - (int)rect[1] - h, w, h));
                        texture.Apply();
                        File.WriteAllBytes(path, texture.EncodeToPNG());
                    }
                    finally
                    {
                        Object.DestroyImmediate(texture);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(atlas);
            }
        }

        if (preview)
            return;

        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (var row in paths)
        {
            string path = (string)row["destination"];
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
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
    }

    /// <summary>Serialize one disposable preview and verify both official metadata passes.</summary>
    private static void Build<T>(string suffix, Action<RectTransform> author,
        string system = "Arena", string output = work) where T : Component
    {
        slots.Clear();
        controls.Clear();
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            string name = "UI" + system + suffix;
            string path = "Assets/Data/Widgets/" + system + "/" + name + ".prefab";
            var root = Rect(null, name, 0, 0, 720, 1560);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            var component = root.gameObject.AddComponent<T>();
            author(root);
            var fields = new SerializedObject(component);
            foreach (var entry in slots)
            {
                var field = fields.FindProperty(entry.Key);
                if (field == null)
                    throw new MissingFieldException(entry.Key);

                if (!field.isArray)
                    field.objectReferenceValue = entry.Value.Single();
                else
                {
                    field.arraySize = entry.Value.Count;
                    for (int i = 0; i < entry.Value.Count; i++)
                        field.GetArrayElementAtIndex(i).objectReferenceValue = entry.Value[i];
                }
            }

            fields.ApplyModifiedPropertiesWithoutUndo();
            if (preview)
                return;

            if (!PrefabUtility.SaveAsPrefabAsset(root.gameObject, path))
                throw new IOException(path);

            foreach (bool dry in new[] { true, false })
            {
                var response = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(path, name,
                    "VM" + system + suffix, dry));
                File.WriteAllText(output + name + "-" + dry + ".json", response.ToString());
                if (!(bool)response["ok"])
                    throw new InvalidDataException(response.ToString());
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    /// <summary>Collect matching references in stable order.</summary>
    private static T Add<T>(string field, T value) where T : Object
    {
        if (!slots.TryGetValue(field, out var list))
            slots.Add(field, list = new List<Object>());

        list.Add(value);
        return value;
    }

    /// <summary>Read the exact imported sprite path.</summary>
    private static string PathOf(string name)
    {
        return (string)data["images"][name]["destination"];
    }

    /// <summary>Load authored art for the native reference.</summary>
    private static Sprite Art(string name)
    {
        return preview ? null : Load(PathOf(name));
    }

    /// <summary>Require a valid native sprite.</summary>
    private static Sprite Load(string path)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!sprite && !preview)
            throw new InvalidDataException(path);

        return sprite;
    }

    /// <summary>Apply source-stage coordinates.</summary>
    private static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        r.gameObject.layer = 5;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = Vector2.up;
        r.sizeDelta = new Vector2(width, height) * unit;
        r.anchoredPosition = new Vector2(x + width / 2, -y - height / 2) * unit;

        return r;
    }

    /// <summary>Stretch inside the actual safe area.</summary>
    private static RectTransform Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;

        return r;
    }

    /// <summary>Full-width child.</summary>
    private static RectTransform Layer(Transform parent, string name)
    {
        return Stretch(Rect(parent, name, 0, 0, 0, 0));
    }

    /// <summary>Apply original sprite and nine-slice mode.</summary>
    private static Image Paint(Transform parent, string name = null)
    {
        var image = parent.GetComponent<Image>() ?? parent.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        if (!string.IsNullOrEmpty(name))
        {
            image.sprite = Art(name);
            if (image.sprite && image.sprite.border != Vector4.zero)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1 / unit;
            }
        }

        return image;
    }

    /// <summary>Restore authored font and stroke.</summary>
    private static Text Caption(Transform node, JToken style, string value)
    {
        var label = node.gameObject.AddComponent<Text>();
        string font = (string)style["font"] == "HanYiJingKai" ? "hanyijingkai" : "fangzhenglanting";
        label.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/" + font + ".ttf");
        label.fontSize = Mathf.RoundToInt((float)style["size"] * unit);
        label.color = ColorOf(style["color"]);
        label.alignment = (TextAnchor)(3 + (int)style["align"]);
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        label.text = value;
        if (style["outline"] != null)
        {
            var outline = node.gameObject.AddComponent<Outline>();
            outline.effectColor = ColorOf(style["outline"][0]);
            outline.effectDistance = new Vector2(1, -1) * (float)style["outline"][1] * unit;
        }

        return label;
    }

    /// <summary>Convert the source RGBA bytes.</summary>
    private static Color32 ColorOf(JToken c)
    {
        return new Color32((byte)c[0], (byte)c[1], (byte)c[2], (byte)c[3]);
    }

    /// <summary>Find the authored object at editor time only.</summary>
    private static RectTransform At(Transform root, string key)
    {
        var target = key == "" ? root : root.Find(key);
        if (!target)
            throw new MissingReferenceException(root.name + "/" + key);

        return (RectTransform)target;
    }

    /// <summary>Wire one formal metadata target.</summary>
    private static Text Label(Transform parent, string key, string binding = null)
    {
        var node = At(parent, key);
        if (binding != null)
            node.name = binding;

        return node.GetComponent<Text>() ?? throw new MissingComponentException(key);
    }

    /// <summary>Create a real button above a raycast-transparent illustration.</summary>
    private static Button Click(Transform parent, string key = "", string binding = null)
    {
        var node = At(parent, key);
        if (binding != null)
            node.name = binding;

        var image = node.GetComponent<Image>();
        if (!image)
        {
            image = node.gameObject.AddComponent<Image>();
            image.color = Color.clear;
        }

        image.raycastTarget = true;
        var button = node.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        return button;
    }

    /// <summary>Decode the source child hierarchy into permanent native controls.</summary>
    private static void Draw(RectTransform parent, string key, string title = null, string icon = null, int mode = 0)
    {
        var c = data["components"][key];
        float dy = parent.sizeDelta.y / unit - (float)c["height"];
        foreach (var row in c["children"])
        {
            string id = (string)row["name"];
            int kind = (int)row["kind"];
            string child = (string)row["sourceName"];
            if (key == "PlayerHead" && id != "head" && id != "border" || key == "CommonItem" && id != "border" && id != "icon"
                || key == "PvPArenaShopItem" && id == "btn" || key == "HeroGraph" && id == "n1"
                || kind == 5 || key == "RankPlayer" && (id == "n32" || id == "titleCom")
                || key == "RankItem" && id == "n21" || key == "RecordItem" && (id == "revengeBtn" || id == "n13")
                || key == "CommonButtonBig" && (id == "num" || id == "numRed" || id == "icon")
                || key == "CommonWindowTabButton" && (id == "n10" || id == "n8")
                || key == "HeroMainCom" && new[] { "n43", "n41", "pieceBar", "red", "n3" }.Contains(id)
                || key == "TradeSelectButton" && id == "n3" || child == "RedDot" || key == "CommonRes" && id == "plus" && data["flame"] == null)
                continue;

            if (key == "PlayBanner" && row["gears"].Any(g => (int)g["kind"] == 0
                && !g["pages"].Values<string>().Contains((string)c["controllers"][0]["pages"][mode][0])))
                continue;

            var size = row["size"] ?? row["sourceSize"];
            if (size == null)
                continue;

            float y = (float)row["y"];
            float height = (float)size[1];
            if (key.StartsWith("CommonPopup"))
            {
                if (id == "n0")
                    height += dy;
                if (id == "closeBtn")
                    y += dy;
            }

            var node = Rect(parent, id, (float)row["x"], y, (float)size[0], height);
            if (key == "HeroMainCom" && id == "heroLv")
                node.anchoredPosition = new Vector2(26, -40) * unit;
            controls[node] = row;
            if (row["scale"] != null)
            {
                var pivot = row["pivot"];
                node.pivot = pivot == null ? Vector2.up : new Vector2((float)pivot[0], 1 - (float)pivot[1]);
                node.anchoredPosition = new Vector2((float)row["x"], -y) * unit
                    + Vector2.Scale(node.pivot - Vector2.up, node.sizeDelta);
                node.localScale = new Vector3((float)row["scale"][0], (float)row["scale"][1], 1);
            }

            if ((bool?)row["pivot"]?[2] == true)
                node.anchoredPosition += Vector2.Scale(node.sizeDelta,
                    new Vector2(-(float)row["pivot"][0], (float)row["pivot"][1]));

            int flip = (int?)row["flip"] ?? 0;
            if (flip != 0)
                node.localScale = new Vector3((flip & 1) == 0 ? 1 : -1, (flip & 2) == 0 ? 1 : -1, 1);

            if (kind == 0)
            {
                var image = Paint(node, child);
                if (row["imageColor"] != null)
                    image.color = ColorOf(row["imageColor"]);
                if (key == "CloseButton" || key == "BackButton" || key == "CommonSlider" && id == "n0")
                    Stretch(node);
            }
            else if (kind == 4)
            {
                string url = id == "icon" && icon != null ? icon : (string)row["loader"]["url"];
                if (key == "TradeSelectButton")
                {
                    var gear = row["gears"].First(g => (int)g["kind"] == 7);
                    string page = (string)c["controllers"][1]["pages"][mode][0];
                    url = (string)gear["values"][page] ?? (string)gear["default"];
                }

                string image = url == null ? null : (string)data["urls"][url];
                Paint(node, image);
                if (key == "CommonButton" || key == "CommonButton2")
                    Stretch(node);
            }
            else if (kind == 6 || kind == 7)
                Caption(node, row["textFormat"], id == "title" && title != null ? title : (string)row["text"]);
            else if (kind == 9 && child != null && data["components"][child] != null)
            {
                var values = row["override"];
                string text = values == null ? null : (string)values[0];
                string art = values == null ? null : (string)values[values.Count() == 2 ? 1 : 2];
                if (child == "CommonPopupBig" && data["flame"] == null)
                    text = key == "PvPArenaRecordPage" ? "战斗记录" : "选择对手";
                if (child == "CommonPopupMiddle" && data["flame"] == null)
                    text = key == "ShopBuyPage" ? "购买" : "战斗统计";

                Draw(node, child, text, art);
            }
            else if (child == "BlurBlackBG")
                Paint(node).color = new Color(0, 0, 0, .72f);
        }
    }

    /// <summary>Author the original task finger once per clickable target.</summary>
    private static TaskGuideTarget Guide(Button button, string key)
    {
        var marker = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Task/UITaskGuideFinger.prefab");
        var target = button.GetComponent<TaskGuideTarget>();
        if (!target)
            target = button.gameObject.AddComponent<TaskGuideTarget>();

        var fields = new SerializedObject(target);
        var finger = (GameObject)fields.FindProperty("finger").objectReferenceValue;
        if (!finger)
            finger = (GameObject)PrefabUtility.InstantiatePrefab(marker, button.transform);

        Stretch((RectTransform)finger.transform);
        var hand = At(finger.transform, "Finger");
        hand.anchorMin = hand.anchorMax = Vector2.one * .5f;
        hand.pivot = Vector2.up;
        hand.anchoredPosition = Vector2.zero;
        hand.localRotation = Quaternion.Euler(0, 0, 90);
        hand.sizeDelta = Vector2.one * 100;
        foreach (var graphic in finger.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        finger.SetActive(false);
        fields.FindProperty("targetKey").stringValue = key;
        fields.FindProperty("finger").objectReferenceValue = finger;
        fields.ApplyModifiedPropertiesWithoutUndo();

        return target;
    }

    /// <summary>Attach the source tab finger and extend the existing unlock catalog.</summary>
    private static void Home()
    {
        foreach (var name in new[] { "UIHome", "UIFeatureUnlock" })
        {
            string path = "Assets/Data/Widgets/Home/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (name == "UIHome")
                {
                    var entry = root.GetComponentsInChildren<RectTransform>(true).Single(node => node.name == "Entry404");
                    var button = entry.GetComponentsInChildren<Button>(true).Single(value => value.name == "OpenClick");
                    Guide(button, "Main/MainPage/Tabs/2");
                    var fields = new SerializedObject(root.GetComponent<UIHome>());
                    fields.FindProperty("trialNotice").objectReferenceValue = Notice(root.transform);
                    fields.ApplyModifiedPropertiesWithoutUndo();
                }
                else
                {
                    var fields = new SerializedObject(root.GetComponent<UIFeatureUnlock>());
                    var ids = fields.FindProperty("featureIds");
                    var sprites = fields.FindProperty("sprites");
                    foreach (int id in new[] { 1023, 1039 })
                    {
                        int index = 0;
                        while (index < ids.arraySize && ids.GetArrayElementAtIndex(index).intValue != id)
                            index++;

                        if (index == ids.arraySize)
                        {
                            ids.arraySize++;
                            sprites.arraySize++;
                        }

                        ids.GetArrayElementAtIndex(index).intValue = id;
                        sprites.GetArrayElementAtIndex(index).objectReferenceValue = Art(id == 1023 ? "Function_26" : "Function_7");
                    }

                    fields.ApplyModifiedPropertiesWithoutUndo();
                }

                if (!preview && !PrefabUtility.SaveAsPrefabAsset(root, path))
                    throw new IOException(path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }

    /// <summary>Build a source portrait without a stale URL.</summary>
    private static void Portrait(RectTransform node, string icon = null, string frame = null)
    {
        var avatar = Paint(At(node, "head"));
        var border = At(node, "border").GetComponent<Image>();
        var crest = Rect(node, "CrestVisible", -80, -80, 320, 320);
        crest.gameObject.SetActive(false);
        crest.gameObject.AddComponent<RawImage>().raycastTarget = false;
        crest.gameObject.AddComponent<ArenaCrest>();
        if (icon != null)
        {
            Add(icon, avatar);
            Add(frame, border);
            Add(frame + "Crests", crest.gameObject);
        }
        else
        {
            avatar.name = "Avatar";
            border.name = "Frame";
            border.transform.SetParent(Layer(node, "FrameVisible"), false);
        }
    }

    /// <summary>Recyclable ranking row.</summary>
    private static void RankRow(RectTransform root)
    {
        root.sizeDelta = new Vector2(661, 122) * unit;
        Draw(root, "RankItem");
        root.gameObject.AddComponent<FancyViewCell>();
        Click(Layer(root, "Inspect"));
        Portrait(At(root, "head"));
        Label(root, "rank", "Position");
        Label(root, "name", "Player");
        Label(root, "power", "Rating");
    }

    /// <summary>Record template with independent playback and statistics actions.</summary>
    private static void RecordRow(RectTransform root)
    {
        root.sizeDelta = new Vector2(578, 133) * unit;
        Draw(root, "RecordItem");
        Portrait(At(root, "head"));
        Click(root, "playBtn", "Play");
        Click(root, "statisticBtn", "Inspect");
        Label(root, "result", "Outcome");
        Label(root, "name", "Opponent");
        Label(root, "power", "Rating");
        Label(root, "time", "Date");
    }

    /// <summary>Source HeroMainCom with the live team's selection overlay.</summary>
    private static void Card(RectTransform root)
    {
        root.sizeDelta = new Vector2(154, 265) * unit;
        Draw(root, "HeroMainCom");
        Label(root, "nameText", "CardName");
        Label(root, "powerLabel/title", "CardPower");
        Label(root, "heroLv/title", "CardLevel");
        At(root, "bg").name = "CardFrame";
        At(root, "heroIcon").name = "Portrait";
        At(root, "n40").name = "Ribbon";
        Paint(Rect(root, "Profession", 58, 3, 40, 39));
        for (int i = 0; i < 3; i++)
            Paint(Rect(At(root, "starList"), "Star" + i, 17 + 36 * i, -3, 34, 32));

        var selected = Layer(root, "Selected");
        var shade = At(root, "n39").GetComponent<Image>();
        var color = shade.color;
        color.a = (float)controls[shade.transform]["alpha"];
        shade.color = color;
        shade.transform.SetParent(selected, false);
        At(root, "n38").SetParent(selected, false);
        Add("guide", Guide(Click(Layer(root, "Choose")), ""));
    }

    /// <summary>Original bounded list with shared SyncScrollRect template convention.</summary>
    private static ScrollRect Scroll(RectTransform node, string suffix, float w, float h, float x, float y, int columns)
    {
        var scroll = node.gameObject.AddComponent<ScrollRect>();
        var viewport = Layer(node, "Viewport");
        viewport.gameObject.AddComponent<RectMask2D>();
        var hit = Paint(viewport);
        hit.color = Color.clear;
        hit.raycastTarget = true;
        var content = Rect(viewport, "Content", 0, 0, 0, 0);
        content.anchorMin = Vector2.up;
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(.5f, 1);
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        var grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(w, h) * unit;
        grid.spacing = new Vector2(x, y) * unit;
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        if (!preview && suffix != null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "UIArena" + suffix + ".prefab");
            var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, viewport);
            item.SetActive(false);
        }

        return scroll;
    }

    /// <summary>Author static list entries from their referenced package component.</summary>
    private static RectTransform Row(Transform parent, string component, int index, float x, float y, string title = null,
        int mode = 0)
    {
        var c = data["components"][component];
        var row = Rect(parent, component + index, x, y, (float)c["width"], (float)c["height"]);
        Draw(row, component, title, null, mode);

        return row;
    }

    /// <summary>Register a static visual state and its original component.</summary>
    private static RectTransform Page(RectTransform root, string name)
    {
        var layer = Layer(root, name);
        Add("pages", layer.gameObject);
        var block = Paint(layer);
        block.color = Color.clear;
        block.raycastTarget = true;
        var panel = Rect(layer, "Content", 0, 0, 720, 1560);
        panel.anchorMin = panel.anchorMax = Vector2.one * .5f;
        panel.anchoredPosition = Vector2.zero;
        if (name != "PvPArenaPlayerBubble")
            Draw(panel, name);

        if (panel.Find("BlurBG"))
        {
            var blur = At(panel, "BlurBG");
            blur.SetParent(layer, false);
            blur.SetAsFirstSibling();
            Add("backdrops", Stretch(blur));
        }

        if (name == "PlayModePage" || name == "PvPRankPage" || name == "PvPArenaShopPage"
            || name == "PvPArenaAdjustPage" || name == "PvPArenaPreparePage" || name == "PvPArenaBattlePage")
            Adapt(panel, name);
        else
            Add("dialogs", panel);

        layer.gameObject.SetActive(false);
        return panel;
    }

    /// <summary>Preserve top and bottom bands while extending only scrollable fields and their backplates.</summary>
    private static void Adapt(RectTransform panel, string name)
    {
        foreach (RectTransform node in panel)
        {
            var source = controls[node];
            float y = (float)source["y"];
            var relations = source["relations"]?.Where(row => (int)row["target"] == -1)
                .SelectMany(row => row["kinds"]).Select(pair => (int)pair[0]).ToArray() ?? Array.Empty<int>();
            bool stretch = relations.Contains(15);
            bool bottom = relations.Contains(13);
            if (name == "PvPRankPage")
            {
                stretch |= node.name == "n9" || node.name == "playerList";
                bottom |= y >= 1188;
            }

            if (name == "PvPArenaShopPage" && node.name == "bagImg")
                bottom = true;

            if (stretch)
            {
                float size = node.sizeDelta.y;
                float offset = 1560 - y - size / unit;
                node.anchorMin = Vector2.zero;
                node.anchorMax = Vector2.up;
                node.offsetMax = new Vector2(node.offsetMax.x, -y * unit);
                node.offsetMin = new Vector2(node.offsetMin.x, offset * unit);
            }
            else if (bottom)
            {
                node.anchorMin = node.anchorMax = Vector2.zero;
                node.anchoredPosition += Vector2.up * 1560 * unit;
            }
        }

        Stretch(panel);
        if (name == "PvPRankPage" || name == "PvPArenaShopPage")
        {
            Add("headers", At(panel, "n4"));
            Add("footers", At(panel, name == "PvPRankPage" ? "n39" : "n2"));
        }
        else if (name == "PvPArenaAdjustPage" || name == "PvPArenaPreparePage")
        {
            Add("headers", At(panel, name == "PvPArenaAdjustPage" ? "n29" : "n26"));
            Add("footers", At(panel, "n0"));
            if (name == "PvPArenaAdjustPage")
                Add("footers", At(panel, "n30"));
        }
    }

    /// <summary>Read numeric IDs and reference paths as serialized native assets.</summary>
    private static void Catalog(SerializedObject fields, string group, string idField, string spriteField,
        string pathField = null)
    {
        var table = ((JObject)data[group]).Properties().OrderBy(row => int.Parse(row.Name)).ToArray();
        var ids = fields.FindProperty(idField);
        var paths = pathField != null ? fields.FindProperty(pathField) : null;
        ids.arraySize = table.Length;
        if (paths != null)
            paths.arraySize = table.Length;

        for (int i = 0; i < table.Length; i++)
        {
            ids.GetArrayElementAtIndex(i).intValue = int.Parse(table[i].Name);
            string name = (string)table[i].Value;
            Add(spriteField, Art(name));
            if (paths != null)
                paths.GetArrayElementAtIndex(i).stringValue = PathOf(name);
        }
    }

    /// <summary>Read the same generated asset used by the current product loader.</summary>
    private static JObject Table(string name)
    {
        return (JObject)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/" + name + "Config.bytes"))["data"];
    }

    /// <summary>Copy native references from the existing hero and combat authors.</summary>
    private static void Assets(RectTransform root)
    {
        var fields = new SerializedObject(root.GetComponent<UIArena>());
        var hero = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Hero/UIHero.prefab");
        var source = new SerializedObject(hero.GetComponent<UIHero>());
        foreach (string name in new[] { "trades", "cards", "ribbons", "stars" })
            fields.CopyFromSerializedProperty(source.FindProperty(name));

        Catalog(fields, "heads", "avatarIds", "avatars", "avatarPaths");
        Catalog(fields, "frames", "borderIds", "borders", "borderPaths");
        Catalog(fields, "heroHeads", "heroIds", "heroHeads");
        var items = Table("ArenaItem").Properties().ToArray();
        var display = Table("TaskRewardDisplay");
        var keys = fields.FindProperty("itemIds");
        keys.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            string id = items[i].Name;
            keys.GetArrayElementAtIndex(i).intValue = int.Parse(id);
            Add("itemIcons", Load((string)items[i].Value["IconPath"]));
            Add("itemBorders", Load((string)display[id]["QualityFramePath"]));
        }

        if (!preview)
        {
            var battle = new SerializedObject(slots["playback"].Single());
            var ids = battle.FindProperty("heroIds");
            var catalog = fields.FindProperty("modelIds");
            catalog.arraySize = ids.arraySize;
            for (int i = 0; i < catalog.arraySize; i++)
            {
                catalog.GetArrayElementAtIndex(i).intValue = ids.GetArrayElementAtIndex(i).intValue;
                Add("models", battle.FindProperty("heroes").GetArrayElementAtIndex(i).objectReferenceValue);
            }
        }

        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Build screens in source modal order, leaving one full-viewport input owner.</summary>
    private static void Screen(RectTransform root)
    {
        Stretch(root);
        var block = Paint(root);
        block.color = Color.clear;
        block.raycastTarget = true;
        var mount = Rect(root, "Commander", 0, 0, 320, 320);
        mount.gameObject.SetActive(false);
        var image = Add("projection", mount.gameObject.AddComponent<RawImage>());
        image.raycastTarget = false;
        image.enabled = false;
        var projection = new SerializedObject(mount.gameObject.AddComponent<BuildingUpgradeEffect>());
        if (!preview)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Effects/Crest.prefab");
            if (!prefab)
                throw new InvalidDataException("Missing original commander's crest.");

            projection.FindProperty("effectPrefab").objectReferenceValue = prefab;
        }

        projection.FindProperty("pixelsPerUnit").floatValue = 2 * 156 * unit;
        projection.FindProperty("stagePosition").vector3Value = new Vector3(19000, 11000, 0);
        projection.ApplyModifiedPropertiesWithoutUndo();
        var safe = Add("safeArea", Layer(root, "SafeArea"));
        safe.gameObject.AddComponent<ViewportSafeArea>();
        Trial(Page(safe, "PlayModePage"));
        Rank(Page(safe, "PvPRankPage"));
        var bubble = Page(safe, "PvPArenaPlayerBubble");
        Click(Layer(bubble, "BubbleExit"));
        var card = Row(bubble, "PvPArenaPlayerBubble", 0, 22, 680);
        Defenders(At(card, "list"), "bubble");
        Rewards(Page(safe, "PvPArenaRewardPage"));
        Shop(Page(safe, "PvPArenaShopPage"), Page(safe, "ShopBuyPage"));
        var records = Page(safe, "PvPArenaRecordPage");
        Click(records, "panel/closeBtn", "RecordsExit");
        var list = At(records, "list");
        list.name = "Records";
        Scroll(list, "Record", 578, 133, 0, 8, 1);
        Challenge(Page(safe, "PvPArenaChallengePage"), Page(safe, "PvPArenaBuyCountPage"));
        Formation(Page(safe, "PvPArenaAdjustPage"), true);
        Formation(Page(safe, "PvPArenaPreparePage"), false);
        Battle(Page(safe, "PvPArenaBattlePage"));
        Result(Page(safe, "PvPArenaResultPage"), Page(safe, "PvPArenaUpRankPage"));
        Stats(Page(safe, "PvPArenaStatisticPage"));
        Add("notice", Notice(safe));
        Assets(root);
    }

    /// <summary>Build the common TipsBar used by both Trial and the arena.</summary>
    private static ArenaNotice Notice(Transform parent)
    {
        var existing = parent.GetComponentInChildren<ArenaNotice>(true);
        if (existing)
            return existing;

        var tip = Rect(parent, "TipsBar", 0, 0, 720, 63);
        tip.anchorMin = tip.anchorMax = Vector2.one * .5f;
        tip.anchoredPosition = Vector2.zero;
        var strip = Paint(tip, "common_title_25_1");
        var label = Caption(Layer(tip, "Caption"), Style("TipsBar", "content"), "");
        var result = tip.gameObject.AddComponent<ArenaNotice>();
        var fields = new SerializedObject(result);
        fields.FindProperty("strip").objectReferenceValue = strip;
        fields.FindProperty("caption").objectReferenceValue = label;
        fields.ApplyModifiedPropertiesWithoutUndo();
        tip.gameObject.SetActive(false);

        return result;
    }

    /// <summary>Use the actual source text style.</summary>
    private static JToken Style(string component, string key)
    {
        return data["components"][component]["children"].Single(row => (string)row["name"] == key)["textFormat"];
    }

    /// <summary>Recover the five trial banners including both tower states.</summary>
    private static void Trial(RectTransform panel)
    {
        Click(panel, "backBtn", "TrialExit");
        var list = Scroll(At(panel, "list"), null, 668, 229, 0, 9, 1);
        foreach (var mode in data["modes"])
        {
            int i = (int)mode["ID"];
            var item = Row(list.content, "PlayBanner", i, 0, 0, (string)mode["Name"], i == 0 ? 0 : i == 1 ? 2 : 1);
            Paint(At(item, "icon"), ((string)mode["Banner"]).Split('/').Last());
            if (i == 0)
            {
                Label(item, "desc", "TrialSummary");
                Guide(Click(item, "enterBtn", "Enter"), "PlayMode/PlayModePage/list/0/enterBtn");
                var icons = At(item, "rewardList");
                for (int j = 0; j < mode["Rewards"].Count(); j++)
                    Add("previewIcons", ItemIcon(icons, j, 170 * j, 0));
            }
            else if (i == 1)
            {
                Label(item, "lockTxt").text = "完成章节任务15-3";
                var original = data;
                data = JObject.Parse(File.ReadAllText(towerSource));
                TowerBanner(item);
                data = original;
            }
            else
                Add("moreButtons", Click(item));
        }
    }

    /// <summary>Original item frame and its overlaid amount.</summary>
    private static Image ItemIcon(Transform parent, int index, float x, float y,
        string amounts = null, string borders = null)
    {
        var cell = Rect(parent, "Item" + index, x, y, 154, 157);
        var frame = Paint(Layer(cell, "Border"), "common_bg_24");
        if (borders != null)
            Add(borders, frame);

        var icon = Paint(Layer(cell, "Icon"));
        if (amounts != null)
        {
            var amount = Add(amounts, Caption(Rect(cell, "Value", 10, 100, 126, 46),
                Style("CommonItem", "title"), ""));
            amount.alignment = TextAnchor.MiddleRight;
        }

        return icon;
    }

    /// <summary>Build five ordered defending portraits.</summary>
    private static void Defenders(RectTransform parent, string prefix)
    {
        for (int i = 0; i < 5; i++)
        {
            var node = Rect(parent, "Hero" + i, 8 + i * 124, 0, 104, 134);
            Add(prefix + "Icons", Paint(Rect(node, "Face", -28, -28, 160, 160)));
            var label = Add(prefix + "Levels", Caption(Rect(node, "Level", 2, 107, 100, 24),
                Style("HeroHead", "title"), ""));
            label.alignment = TextAnchor.MiddleCenter;
        }
    }

    /// <summary>Install FancyView and its original rank row on the scrolling standings.</summary>
    private static void Rank(RectTransform panel)
    {
        Click(panel, "backBtn", "RankExit");
        Guide(Click(panel, "challengeBtn", "Challenge"), "PvPArena/PvPRankPage/challengeBtn");
        Click(panel, "adjustBtn", "Defense");
        Click(panel, "rankBtn", "Reward");
        Click(panel, "recordBtn", "History");
        Guide(Click(panel, "shopBtn", "Shop"), "PvPArena/PvPRankPage/shopBtn");
        Label(panel, "myRank", "PersonalRank");
        Label(panel, "myPower", "PersonalPower");
        Label(panel, "myPoints", "PersonalPoints");
        Defenders(At(panel, "myHeroList"), "defense");
        for (int i = 0; i < 2; i++)
        {
            var res = Row(At(panel, "resList"), "CommonRes", i, i * 156, 0);
            Paint(At(res, "icon"), i == 0 ? "small_gold" : "small_zuanshi");
            Add("resources", Label(res, "title"));
        }

        for (int i = 0; i < 3; i++)
        {
            var player = At(panel, "player_" + i);
            Add("podiumRows", player.gameObject);
            Add("podiumButtons", Click(player));
            Add("podiumNames", Label(player, "title"));
            Add("podiumPower", Label(player, "power/title"));
            Add("podiumPoints", Label(player, "points/title"));
            Portrait(At(player, "headCom"), "podiumIcons", "podiumFrames");
        }

        var viewport = At(panel, "playerList");
        viewport.name = "Standings";
        var receiver = Paint(viewport);
        receiver.color = Color.clear;
        receiver.raycastTarget = true;
        viewport.gameObject.AddComponent<RectMask2D>();
        var scroller = viewport.gameObject.AddComponent<FancyScrollView.Scroller>();
        scroller.SnapEnabled = false;
        var fields = new SerializedObject(scroller);
        fields.FindProperty("viewport").objectReferenceValue = viewport;
        fields.ApplyModifiedPropertiesWithoutUndo();
        var list = viewport.gameObject.AddComponent<FancyView>();
        var config = new SerializedObject(list);
        config.FindProperty("cellSize").floatValue = 122 * unit;
        config.FindProperty("cellContainer").objectReferenceValue = Layer(viewport, "Cells");
        if (!preview)
            config.FindProperty("cellPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(folder + "UIArenaRank.prefab");

        config.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Original selection and buy-count panels.</summary>
    private static void Challenge(RectTransform panel, RectTransform buy)
    {
        Click(panel, "panel/closeBtn", "ChallengeExit");
        Label(panel, "resBtn/title", "TicketCount");
        Click(panel, "resBtn", "BuyOpen");
        Click(panel, "refreshBtn", "Refresh");
        Paint(At(panel, "refreshIcon"), "small_zuanshi");
        Label(panel, "refreshValue", "RefreshCost");
        for (int i = 0; i < 5; i++)
        {
            var item = Row(At(panel, "playerList"), "ChallengePlayer", i, 0, 141 * i);
            Add("offerRows", item.gameObject);
            Add("offerNames", Label(item, "name"));
            Add("offerPower", Label(item, "power"));
            Add("offerPoints", Label(item, "points"));
            Add("offerBonus", Label(item, "add"));
            Portrait(At(item, "head"), "offerIcons", "offerFrames");
            var info = Add("infoButtons", Click(item, "infoBtn"));
            info.targetGraphic.color = Color.clear;
            var button = Add("offerButtons", Click(item, "challengeBtn"));
            Guide(button, "PvPArena/PvPArenaPreparePage/playerList/" + i + "/challengeBtn");
        }

        Click(buy.parent, "BlurBG", "BuyExit");
        Label(buy, "count", "PurchaseLeft");
        Label(buy, "desc", "PurchasePrompt");
        Label(buy, "btn/title", "PurchaseCost");
        Paint(Rect(At(buy, "btn"), "Currency", 50, 31, 38, 38), "small_zuanshi");
        Click(buy, "btn", "BuyConfirm");
    }

    /// <summary>Bind full-size hero cards, profession filters and ordered source pose anchors.</summary>
    private static void Formation(RectTransform panel, bool defense)
    {
        string prefix = defense ? "Defend" : "Attack";
        var scroll = At(panel, "heroList");
        scroll.name = defense ? "DefenseRoster" : "AttackRoster";
        Add("rosters", Scroll(scroll, "Hero", 154, 265, 10, 4, 4));
        Click(panel, "backBtn", prefix + "Exit");
        Click(panel, "downBtn", prefix + "Clear");
        var confirm = Click(panel, defense ? "saveBtn" : "challengeBtn", prefix + "Confirm");
        if (!defense)
        {
            Guide(confirm, "PvPArena/PvPArenaPreparePage/challengeBtn");
            Label(panel, "enemyPlayer/name", "OpponentName");
            Label(panel, "enemyPlayer/power", "OpponentPower");
            Label(panel, "selfPlayer/name").text = "我";
        }

        Label(panel, defense ? "powerLabel/title" : "selfPlayer/power", prefix + "Power");
        for (int i = 0; i < 6; i++)
        {
            var filter = Row(At(panel, "tradeList"), "TradeSelectButton", i, i * 80, 0, null, i);
            Add("filterButtons", Click(filter));
            Add("filtersActive", At(filter, "n1").gameObject);
        }

        var donor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Hero/UIHero.prefab");
        var original = donor.GetComponentsInChildren<SkeletonGraphic>(true).First();
        for (int i = 0; i < (defense ? 5 : 10); i++)
        {
            var slot = At(panel, (i < 5 ? "selfHero_" : "enemyHero_") + i % 5);
            if (i < 5)
                Add("removeButtons", Click(slot));

            var pose = Rect(slot, "Pose", 0, 0, 100, 100);
            pose.anchorMin = pose.anchorMax = new Vector2(.5f, 0);
            pose.anchoredPosition = new Vector2(0, 65);
            var graphic = Add("fighters", pose.gameObject.AddComponent<SkeletonGraphic>());
            graphic.material = original.material;
            graphic.allowMultipleCanvasRenderers = original.allowMultipleCanvasRenderers;
            graphic.raycastTarget = false;
            slot.gameObject.SetActive(false);
        }
    }

    /// <summary>Create the source result and battle portrait pairs.</summary>
    private static void Players(RectTransform panel)
    {
        Label(panel, "selfName").text = "我";
        Portrait(At(panel, "selfHead"), "heads", "frames");
        Portrait(At(panel, "enemyHead"), "heads", "frames");
    }

    /// <summary>Wire the native battle projection and both aggregate bars.</summary>
    private static void Battle(RectTransform panel)
    {
        var ground = Add("backdrops", Layer(panel.parent, "Background"));
        Paint(ground, "jjc_bg_6");
        ground.SetAsFirstSibling();
        var layer = Layer(panel.parent, "Playback");
        layer.SetSiblingIndex(1);
        if (!preview)
            Add("playback", ArenaBattleSetup.Build(layer));

        Players(panel);
        Label(panel, "enemyName", "BattleOpponent");
        Label(panel, "battleLabel/title", "RoundText");
        Click(panel, "jumpBtn", "Skip");
        Add("speedStates", At(panel, "speedBtn/n14").gameObject);
        Add("speedStates", At(panel, "speedBtn/n15").gameObject);
        Click(panel, "speedBtn", "Speed");
        Bar(panel, "selfHpBar/bar", "health");
        Bar(panel, "enemyHpBar/bar", "health").fillOrigin = 1;
    }

    /// <summary>Native fill for a source progress bar.</summary>
    private static Image Bar(Transform parent, string path, string field)
    {
        var image = Add(field, At(parent, path).GetComponent<Image>());
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;

        return image;
    }

    /// <summary>Source settlement and milestone award screens.</summary>
    private static void Result(RectTransform panel, RectTransform history)
    {
        Players(panel);
        foreach (string key in new[] { "n23","selfPoints","n25","enemyPoints","rankTxt","n16","n17","n18","n19","rewardList" })
            Add("replayHidden", At(panel, key).gameObject);

        foreach (string key in new[] { "n0", "n2", "n3", "n4" })
        {
            var node = At(panel, key);
            Add("resultTitles", node.GetComponent<Image>());
            var gear = controls[node]["gears"][0];
            Add("winArt", Art((string)data["urls"][(string)gear["default"]]));
            Add("loseArt", Art((string)data["urls"][(string)gear["values"]["2"]]));
        }

        Add("victoryTitle", At(panel, "n5").gameObject);
        Label(panel, "enemyName", "ResultOpponent");
        Label(panel, "selfPoints", "ResultPoints");
        Label(panel, "enemyPoints", "EnemyPoints");
        Label(panel, "rankTxt", "ResultRank");
        Click(panel, "statisticBtn", "Statistic");
        Click(panel.parent, "BlurBG", "ResultExit");
        Click(history.parent, "BlurBG", "HistoryExit");
        Label(history, "rankTxt", "HistoryRank");
        for (int i = 0; i < 2; i++)
            Add("resultIcons", ItemIcon(At(panel, "rewardList"), i, 282 + i * 169, 5, "resultAmounts"));

        Add("historyIcons", ItemIcon(At(history, "rewardList"), 0, 367, 10, "historyAmounts"));
    }

    /// <summary>Build source tab entries with their individual title overrides.</summary>
    private static void Tabs(RectTransform area, string template, string field, float gap)
    {
        var entries = controls[area]["listItems"];
        float width = (float)data["components"][template]["width"];
        float pad = (area.sizeDelta.x / unit - (width + gap) * entries.Count() + gap) / 2;
        for (int i = 0; i < entries.Count(); i++)
        {
            var item = Row(area, template, i, pad + (width + gap) * i, 0, (string)entries[i]["title"]);
            Add(field, Click(item));
        }
    }

    /// <summary>Daily and weekly tabs use the actual rank table extents.</summary>
    private static void Rewards(RectTransform panel)
    {
        Click(panel, "closeBtn", "RewardsExit");
        Label(panel, "tips", "RewardTime").alignment = TextAnchor.MiddleCenter;
        Tabs(At(panel, "tabList"), "CommonWindowTabButton", "rewardTabs", 6);
        var list = Add("awardScroll", Scroll(At(panel, "rankList"), null, 578, 134, 0, 7, 1));
        var rows = Table("ArenaRankReward").Values().ToArray();
        int count = rows.GroupBy(r => (int)r["RepeatType"]).Max(group => group.Count());
        int max = rows.Max(r => r["ItemIDs"].Count());
        for (int i = 0; i < 3; i++)
            Add("medals", Art("jjc_title_" + (i + 1)));

        for (int i = 0; i < count; i++)
        {
            var row = Row(list.content, "PvPArenaRewardItem", i, 0, 0);
            Add("awardRows", row.gameObject);
            Add("awardTitles", Label(row, "rank/title"));
            Add("medalIcons", At(row, "rank/n10").GetComponent<Image>());
            var mask = At(row, "rank");
            mask.gameObject.AddComponent<RectMask2D>();
            for (int j = 0; j < max; j++)
                Add("awardIcons", ItemIcon(At(row, "list"), j, 90 + j * 169, 0, "awardAmounts", "awardBorders"));
        }
    }

    /// <summary>Author the three-column merchandise, slider and exchange feedback.</summary>
    private static void Shop(RectTransform panel, RectTransform popup)
    {
        Click(panel, "backBtn", "ShopExit");
        var currency = Row(At(panel, "resList"), "CommonRes", 0, 0, 0);
        Paint(At(currency, "icon"), "small_jifen");
        Label(currency, "title", "ShopBalance");
        var bag = Add("bag", At(panel, "bagImg").gameObject.AddComponent<CanvasGroup>());
        bag.alpha = 0;
        bag.blocksRaycasts = false;
        var list = Scroll(At(panel, "goodList"), null, 234, 333, 6, 20, 3);
        for (int i = 0; i < Table("ArenaShop").Count; i++)
        {
            var row = Row(list.content, "PvPArenaShopItem", i, 0, 0);
            Add("shopRows", row.gameObject);
            Add("goodsNames", Label(row, "name"));
            Add("goodsLimits", Label(row, "count"));
            Add("goodsCosts", Label(row, "buyBtn/title"));
            Add("shopIcons", At(row, "good/icon").GetComponent<Image>());
            Add("goodsFrames", At(row, "good/border").GetComponent<Image>());
            Add("packAmounts", Caption(Rect(At(row, "good"), "Pack", 14, 101, 126, 46),
                Style("CommonItem", "title"), ""));
            Paint(At(row, "buyBtn/icon"), "small_jifen");
            Guide(Add("goodsButtons", Click(row, "buyBtn")), "PvPArena/PvPArenaShopPage/goodList/" + i + "/buyBtn");
        }

        var flight = Add("flight", Paint(Rect(panel, "Flight", 0, 0, 154, 157)));
        flight.gameObject.SetActive(false);
        Add("movingItem", Paint(Layer(flight.transform, "MovingIcon")));
        var arrival = Rect(panel, "Arrival", 0, 0, 256, 256);
        arrival.gameObject.SetActive(false);
        arrival.gameObject.AddComponent<RawImage>().raycastTarget = false;
        var effect = Add("arrival", arrival.gameObject.AddComponent<BuildingUpgradeEffect>());
        var fields = new SerializedObject(effect);
        const string path = "Assets/Data/Widgets/Shop/Resources/Effects/e_ui_wuping_huode_1.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!prefab)
            throw new FileNotFoundException(path);

        fields.FindProperty("effectPrefab").objectReferenceValue = prefab;
        fields.FindProperty("pixelsPerUnit").floatValue = 156 * unit;
        fields.FindProperty("stagePosition").vector3Value = new Vector3(19050, 11000, 0);
        fields.FindProperty("oneShot").boolValue = true;
        fields.ApplyModifiedPropertiesWithoutUndo();
        Add("previewItem", At(popup, "itemCom/icon").GetComponent<Image>());
        Add("previewFrame", At(popup, "itemCom/border").GetComponent<Image>());
        Add("previewAmount", Caption(Rect(At(popup, "itemCom"), "Pack", 14, 101, 126, 46),
            Style("CommonItem", "title"), ""));
        Label(popup, "nameTxt", "GoodsName");
        Label(popup, "descTxt", "GoodsDesc").horizontalOverflow = HorizontalWrapMode.Wrap;
        Label(popup, "numTxt", "GoodsAmount");
        Click(popup, "subBtn", "Minus");
        Click(popup, "addBtn", "Plus");
        var buy = Click(popup, "buyBtn", "ExchangeConfirm").transform;
        At(buy, "title").anchoredPosition = new Vector2(140, -27) * unit;
        Paint(Rect(buy, "Currency", 48, 54, 38, 38), "small_jifen").preserveAspect = true;
        Caption(Rect(buy, "GoodsPrice", 89, 53, 150, 42), Style("CommonButtonBig", "num"), "");
        Click(popup, "closeBtn", "ExchangeExit");
        var donor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Shop/UIShopPurchase.prefab");
        var source = donor.GetComponentsInChildren<RectTransform>(true).Single(node => node.name == "QuickPanel");
        var quick = Stretch(Object.Instantiate(source, At(popup, "numList"), false));
        quick.name = source.name;
        foreach (RectTransform button in quick)
        {
            Add("shortcuts", button.GetComponent<Button>());
            Add("shortcutLabels", button.GetComponentInChildren<Text>(true));
        }
        var slider = At(popup, "numSlider");
        var quantity = Add("quantity", slider.gameObject.AddComponent<Slider>());
        quantity.wholeNumbers = true;
        quantity.minValue = 1;
        quantity.maxValue = 10;
        quantity.fillRect = Stretch(At(slider, "bar"));
        quantity.handleRect = At(slider, "grip");
        quantity.handleRect.anchoredPosition = Vector2.zero;
        quantity.targetGraphic = Paint(quantity.handleRect);
        quantity.targetGraphic.color = Color.clear;
        quantity.targetGraphic.raycastTarget = true;
        var receiver = Paint(slider);
        receiver.color = Color.clear;
        receiver.raycastTarget = true;
    }

    /// <summary>Source total charts and both sides of detailed statistics.</summary>
    private static void Stats(RectTransform panel)
    {
        Players(panel);
        Click(panel, "closeBtn", "StatsExit");
        Tabs(At(panel, "n25"), "CommonWindowTabButton", "statTabs", 5);
        Tabs(At(panel, "typeList"), "StatisticButton", "metricButtons", 25);
        Add("sideButtons", Click(panel, "selfBtn"));
        Add("sideButtons", Click(panel, "enemyBtn"));
        foreach (string key in new[] { "selfPower", "enemyName", "enemyPower", "selfPoint", "enemyPoint" })
            Add("statPlayers", Label(panel, key));

        Add("statBackgrounds", At(panel, "n3").gameObject);
        Add("statBackgrounds", At(panel, "n4").gameObject);
        var badge = At(panel, "n5");
        Add("statBadges", badge.GetComponent<Image>());
        Add("statBadges", At(panel, "n13").GetComponent<Image>());
        var gear = controls[badge]["gears"][0];
        Add("statBadgeArt", Art((string)data["urls"][(string)gear["default"]]));
        Add("statBadgeArt", Art((string)data["urls"][(string)gear["values"]["1"]]));

        foreach (string key in new[] { "selfHead","n5","selfName","n7","selfPower","n9","selfPoint",
            "enemyHead","n13","enemyName","n15","enemyPower","n17","enemyPoint","totalList" })
            Add("totals", At(panel, key).gameObject);

        foreach (string key in new[] { "n27", "n28", "typeList", "heroList", "n39", "selfBtn", "enemyBtn" })
            Add("details", At(panel, key).gameObject);

        var total = At(panel, "totalList");
        for (int i = 0; i < 3; i++)
        {
            string label = (string)controls[total]["listItems"][i]["title"];
            var row = Row(total, "StatisticTotalCom", i, 0, i * 119, label);
            foreach (string key in new[] { "bar1", "bar2" })
            {
                Add("statTotals", Label(row, key + "/num"));
                var fill = Bar(row, key + "/bar", "totalBars");
                if (i == 0 && key == "bar1")
                {
                    var color = controls[fill.transform]["gears"][0];
                    Add("statFillArt", Art((string)data["urls"][(string)color["values"]["0"]]));
                    Add("statFillArt", Art((string)data["urls"][(string)color["default"]]));
                }
            }
        }

        var grid = Scroll(At(panel, "heroList"), null, 446, 105, 0, -5, 1);
        for (int i = 0; i < 5; i++)
        {
            var row = Row(grid.content, "StatisticHeroCom", i, 0, 0);
            Add("statRows", row.gameObject);
            Add("statNames", Label(row, "name"));
            Add("statNumbers", Label(row, "number"));
            Add("statIcons", Paint(At(row, "head")));
            Bar(row, "bar/bar", "statBars");
        }
    }
}
