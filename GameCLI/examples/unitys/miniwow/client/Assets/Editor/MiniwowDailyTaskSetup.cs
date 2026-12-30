using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Attaches native controls to the two UnityCLI products.</summary>
[InitializeOnLoad]
public static class MiniwowDailyTaskSetup
{
    private const string folder = "Assets/Data/Widgets/DailyTask/";
    private const string reward = "Assets/Data/Widgets/Task/UIChapterTaskReward.prefab";

    /// <summary>Original CommonShowRewardListCom arrow instance tint.</summary>
    private static readonly Color32 stageTint = new Color32(237, 217, 144, 255);

    static MiniwowDailyTaskSetup()
    {
        EditorApplication.update += Poll;
    }

    private static void Poll()
    {
        const string request = "Library/MW037/request";
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode
            || !File.Exists(request))
            return;

        string mode = File.ReadAllText(request).Trim();
        File.Delete(request);
        bool surface = mode == "surface-preview" || mode == "surface-apply" || mode == "surface-verify";
        bool activity = mode == "activity-preview" || mode == "activity-apply" || mode == "activity-verify";
        bool detail = mode == "detail-preview" || mode == "detail-apply" || mode == "detail-verify";
        string output = surface || activity || detail
            ? "Library/GameCLI/Continuous/daily-surface/" + mode + "-" + Guid.NewGuid().ToString("N") + ".json"
            : "Library/GameCLI/MW037/" + mode + ".json";
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            if (mode == "effects-preview" || mode == "effects-apply" || mode == "effects-verify")
            {
                File.WriteAllText(output, ChestEffects(mode).ToString());
                return;
            }

            if (detail)
            {
                File.WriteAllText(output, RepairDetails(mode).ToString());
                return;
            }

            if (activity)
            {
                File.WriteAllText(output, RepairActivity(mode).ToString());
                return;
            }

            if (surface)
            {
                File.WriteAllText(output, RepairSurface(mode).ToString());
                return;
            }

            bool dry = mode == "dry-run";
            if (!dry && mode != "apply")
                throw new InvalidOperationException(mode);

            Edit(folder + "UIDailyTaskRow.prefab", Row, dry);
            Edit(folder + "UIDailyTask.prefab", Page, dry);
            var home = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Home/UIHome.prefab").GetComponent<UIHome>();
            if (!new SerializedObject(home).FindProperty("dailyTarget").objectReferenceValue)
                Edit("Assets/Data/Widgets/Home/UIHome.prefab", Home, dry);
            File.WriteAllText(output, new JObject { ["ok"] = true }.ToString());
        }
        catch (Exception error)
        {
            File.WriteAllText(output, new JObject { ["ok"] = false, ["error"] = error.ToString() }.ToString());
        }
    }

    /// <summary>Restore the two original emitters without rebuilding the edited daily page.</summary>
    /// <param name="mode">Validate inputs, apply, or read back the serialized result.</param>
    /// <returns>Emitter counts and native material bindings.</returns>
    private static JObject ChestEffects(string mode)
    {
        const string input = "../tools/joint3740/daily/";
        const string daily = folder + "UIDailyTask.prefab";
        var imports = JObject.Parse(File.ReadAllText(input + "effects-imports.json"));
        var sources = JArray.Parse(File.ReadAllText(input + "effects-source.json"));
        if (sources.Count != 2)
            throw new InvalidDataException(input);

        foreach (var row in imports["assets"])
        {
            string path = (string)row["destination"];
            if (!path.StartsWith(folder + "Effects/", StringComparison.Ordinal) || path.Contains(".."))
                throw new InvalidDataException(path);

            var data = File.ReadAllBytes(input + "client/" + path);
            using var hash = System.Security.Cryptography.SHA256.Create();
            string value = BitConverter.ToString(hash.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
            if (value != (string)row["sha256"] || File.Exists(path) && !data.SequenceEqual(File.ReadAllBytes(path)))
                throw new InvalidDataException(path);

            if (mode == "effects-apply")
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, data);
            }
        }

        bool preview = mode == "effects-preview";
        if (mode == "effects-apply")
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var source in sources)
            {
                var effect = MiniwowOpeningEffectsSetup.CreateEffect(source);
                try
                {
                    effect.SetActive(false);
                    string path = folder + "Effects/" + effect.name + ".prefab";
                    if (!PrefabUtility.SaveAsPrefabAsset(effect, path))
                        throw new IOException(path);
                }
                finally
                {
                    Object.DestroyImmediate(effect);
                }
            }

            AssetDatabase.SaveAssets();
        }

        if (mode != "effects-verify")
            Edit(daily, root => BindChestEffects(root, preview), preview, false);

        var report = new JArray();
        if (!preview)
        {
            var page = AssetDatabase.LoadAssetAtPath<GameObject>(daily).GetComponent<UIDailyTask>();
            var layers = new SerializedObject(page).FindProperty("chestEffects");
            if (layers.arraySize != 6)
                throw new InvalidDataException(daily);

            for (int i = 0; i < layers.arraySize; i++)
            {
                var layer = (RectTransform)layers.GetArrayElementAtIndex(i).objectReferenceValue;
                var owner = new SerializedObject(layer.GetComponent<BuildingUpgradeEffect>());
                var asset = (GameObject)owner.FindProperty("effectPrefab").objectReferenceValue;
                var box = layer.parent.Find("Box" + i / 2);
                if (layer.gameObject.activeSelf || layer.GetComponent<RawImage>().raycastTarget
                    || asset.name != (string)sources[i % 2]["name"]
                    || layer.GetSiblingIndex() != box.GetSiblingIndex() + (i % 2 == 0 ? -1 : 1))
                    throw new InvalidDataException(layer.name);

                var particles = asset.GetComponentsInChildren<ParticleSystem>(true);
                if (particles.Length != (i % 2 == 0 ? 2 : 3))
                    throw new InvalidDataException(asset.name);

                foreach (var particle in particles.Skip(1))
                {
                    var material = particle.GetComponent<ParticleSystemRenderer>().sharedMaterial;
                    var sheet = particle.textureSheetAnimation;
                    if (!material || !material.shader || material.passCount < 1
                        || !material.mainTexture && !(sheet.enabled && sheet.spriteCount > 0 && sheet.GetSprite(0)))
                        throw new InvalidDataException(particle.name);

                    ShaderUtil.CompilePass(material, 0, true);
                    if (ShaderUtil.ShaderHasError(material.shader))
                        throw new InvalidDataException(material.name);

                    report.Add(new JObject { ["layer"] = layer.name, ["emitter"] = particle.name,
                        ["material"] = material.name, ["shader"] = material.shader.name });
                }
            }
        }

        return new JObject { ["ok"] = true, ["mode"] = mode, ["bindings"] = report };
    }

    /// <summary>Keep each back and front layer on opposite sides of its button.</summary>
    /// <param name="root">Isolated daily page contents.</param>
    /// <param name="preview">Skip dependencies until they have been imported.</param>
    private static void BindChestEffects(GameObject root, bool preview)
    {
        var widget = root.GetComponent<UIDailyTask>();
        var boxes = new SerializedObject(widget).FindProperty("boxes");
        var layers = new RectTransform[boxes.arraySize * 2];
        for (int i = 0; i < layers.Length; i++)
        {
            var box = (Button)boxes.GetArrayElementAtIndex(i / 2).objectReferenceValue;
            string name = box.name + "Effect" + i % 2;
            var old = box.transform.parent.Find(name);
            if (old)
                Object.DestroyImmediate(old.gameObject);

            var rect = Rect(box.transform.parent, name, 288, 288);
            rect.gameObject.SetActive(false);
            rect.anchorMin = rect.anchorMax = Vector2.up;
            rect.SetSiblingIndex(box.transform.GetSiblingIndex() + i % 2);
            rect.gameObject.AddComponent<RawImage>().raycastTarget = false;
            var fields = new SerializedObject(rect.gameObject.AddComponent<BuildingUpgradeEffect>());
            if (!preview)
            {
                string path = folder + "Effects/ef_baoxiang_kelingqu_" + (i % 2 + 1) + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab)
                    throw new InvalidDataException(path);

                fields.FindProperty("effectPrefab").objectReferenceValue = prefab;
            }

            fields.FindProperty("pixelsPerUnit").floatValue = 156 * 1.5f;
            fields.FindProperty("stagePosition").vector3Value = new Vector3(23400 + i * 50, 11000, 0);
            fields.ApplyModifiedPropertiesWithoutUndo();
            layers[i] = rect;
        }

        Set(widget, "chestEffects", layers);
    }

    /// <summary>Changes only the reward arrow tint and the original bag pivot.</summary>
    /// <param name="mode">Explicit edit-mode preview, apply or verify request.</param>
    /// <returns>Persistent state for the two independent targets.</returns>
    private static JObject RepairDetails(string mode)
    {
        const string daily = folder + "UIDailyTask.prefab";
        const string trial = "Assets/Data/Widgets/GrowthTrial/UIGrowthTrial.prefab";
        bool preview = mode == "detail-preview";
        bool arrowBefore = CheckArrow(AssetDatabase.LoadAssetAtPath<GameObject>(daily), false);
        bool bagBefore = CheckBag(AssetDatabase.LoadAssetAtPath<GameObject>(trial), false);
        if (mode != "detail-verify")
        {
            if (!arrowBefore)
                Edit(daily, root =>
                {
                    if (!CheckArrow(root, true))
                        throw new InvalidOperationException("Invalid daily reward arrow.");
                }, preview, false);
            if (!bagBefore)
                Edit(trial, root =>
                {
                    if (!CheckBag(root, true))
                        throw new InvalidOperationException("Invalid trial bag pivot.");
                }, preview, false);
        }

        bool arrowAfter = CheckArrow(AssetDatabase.LoadAssetAtPath<GameObject>(daily), false);
        bool bagAfter = CheckBag(AssetDatabase.LoadAssetAtPath<GameObject>(trial), false);

        return new JObject {
            ["mode"] = mode, ["arrowBefore"] = arrowBefore, ["bagBefore"] = bagBefore,
            ["arrowAfter"] = arrowAfter, ["bagAfter"] = bagAfter,
            ["ok"] = preview ? arrowBefore == arrowAfter && bagBefore == bagAfter : arrowAfter && bagAfter
        };
    }

    /// <summary>Checks the bound stage arrow and leaves the item bubble unchanged.</summary>
    /// <param name="root">Daily page asset or isolated contents.</param>
    /// <param name="edit">Apply the tint only to the isolated instance.</param>
    /// <returns>Whether the expected instance color was read back.</returns>
    private static bool CheckArrow(GameObject root, bool edit)
    {
        var data = new SerializedObject(root.GetComponent<UIDailyTask>());
        var arrow = (RectTransform)data.FindProperty("arrows").GetArrayElementAtIndex(1).objectReferenceValue;
        var image = arrow.GetComponent<Image>();
        if (arrow.parent.name != "RewardBubble" || image.raycastTarget
            || AssetDatabase.GetAssetPath(image.sprite) != folder + "Images/common_icon_5_8.png")
            throw new InvalidDataException("Unexpected stage arrow binding.");
        if (edit)
            image.color = stageTint;

        return ((Color32)image.color).Equals(stageTint);
    }

    /// <summary>Restores pivot-as-anchor without moving the source impact target.</summary>
    /// <param name="root">Trial page asset or isolated contents.</param>
    /// <param name="edit">Apply the pivot only to isolated contents.</param>
    /// <returns>Whether the bag and effect share their exact center.</returns>
    private static bool CheckBag(GameObject root, bool edit)
    {
        var data = new SerializedObject(root.GetComponent<UIGrowthTrial>());
        var bag = (RectTransform)((CanvasGroup)data.FindProperty("bag").objectReferenceValue).transform;
        var impact = (RectTransform)((GameObject)data.FindProperty("bagEffect").objectReferenceValue).transform;
        if (bag.parent != impact.parent || bag.anchorMin != impact.anchorMin || bag.anchorMax != impact.anchorMax
            || bag.anchoredPosition != impact.anchoredPosition || impact.pivot != Vector2.one * .5f
            || bag.sizeDelta != new Vector2(123, 120) || bag.anchoredPosition != new Vector2(-165, 600))
            throw new InvalidDataException("Unexpected bag or impact geometry.");
        if (edit)
            bag.pivot = impact.pivot;

        return bag.pivot == impact.pivot;
    }

    /// <summary>Previews or persists only the daily hint reference and the trial lock appearance.</summary>
    /// <param name="mode">Explicit activity request from the editor operator.</param>
    /// <returns>Persistent state before and after each operation.</returns>
    private static JObject RepairActivity(string mode)
    {
        const string daily = folder + "UIDailyTask.prefab";
        const string row = "Assets/Data/Widgets/GrowthTrial/UIGrowthTrialRow.prefab";
        bool apply = mode == "activity-apply";
        bool preview = mode == "activity-preview";
        bool hintBefore = HasHint(AssetDatabase.LoadAssetAtPath<GameObject>(daily));
        bool lockBefore = HasLock(AssetDatabase.LoadAssetAtPath<GameObject>(row));
        if (apply || preview)
        {
            if (!hintBefore)
                Edit(daily, root =>
                {
                    Set(root.GetComponent<UIDailyTask>(), "closeHint", root.transform.Find("Panel/Dismiss").GetComponent<Text>());
                    if (!HasHint(root))
                        throw new InvalidOperationException("Invalid daily dismissal hint.");
                }, preview, false);

            if (!lockBefore)
                Edit(row, root =>
                {
                    if (!GrowthTrialSetup.LockAppearance(root.transform.Find("Locked/LockBtn").GetComponent<Button>(), true))
                        throw new InvalidOperationException("Invalid trial lock appearance.");
                }, preview, false);
        }

        bool hintAfter = HasHint(AssetDatabase.LoadAssetAtPath<GameObject>(daily));
        bool lockAfter = HasLock(AssetDatabase.LoadAssetAtPath<GameObject>(row));

        return new JObject {
            ["mode"] = mode, ["hintBefore"] = hintBefore, ["lockBefore"] = lockBefore,
            ["hintAfter"] = hintAfter, ["lockAfter"] = lockAfter,
            ["ok"] = preview ? hintBefore == hintAfter && lockBefore == lockAfter : hintAfter && lockAfter
        };
    }

    /// <summary>Checks the actual label, independently of the preview dismissal button.</summary>
    /// <param name="root">Daily prefab root.</param>
    /// <returns>Whether the hint reference is assigned and does not consume input.</returns>
    private static bool HasHint(GameObject root)
    {
        var hint = root.transform.Find("Panel/Dismiss").GetComponent<Text>();
        var page = new SerializedObject(root.GetComponent<UIDailyTask>());

        return hint && !hint.raycastTarget && page.FindProperty("closeHint").objectReferenceValue == hint;
    }

    /// <summary>Checks the original locked variant without changing the ready variant.</summary>
    /// <param name="root">Trial task prefab root.</param>
    /// <returns>Whether the locked button uses grayscale and remains interactive.</returns>
    private static bool HasLock(GameObject root)
    {
        return GrowthTrialSetup.LockAppearance(root.transform.Find("Locked/LockBtn").GetComponent<Button>(), false);
    }

    /// <summary>Checks the existing daily page and changes only its two root rendering components.</summary>
    /// <param name="mode">Explicit preview, apply or readback request.</param>
    /// <returns>Root component counts before and after the operation, read from the persistent prefab.</returns>
    private static JObject RepairSurface(string mode)
    {
        const string path = folder + "UIDailyTask.prefab";
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!root || !root.GetComponent<UIDailyTask>() || !root.GetComponent<GrowthPopupBackdrop>()
            || !root.GetComponent<CanvasGroup>())
            throw new InvalidOperationException("Unexpected daily prefab: " + path);

        bool matched = HasSurface(root);
        var result = new JObject {
            ["mode"] = mode, ["path"] = path, ["alreadyMatched"] = matched,
            ["canvasBefore"] = root.GetComponents<Canvas>().Length,
            ["raycasterBefore"] = root.GetComponents<GraphicRaycaster>().Length
        };
        bool apply = mode == "surface-apply";
        if (!matched && mode != "surface-verify")
            Edit(path, AddSurface, !apply, false);

        root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        result["saved"] = apply && !matched;
        result["canvasAfter"] = root.GetComponents<Canvas>().Length;
        result["raycasterAfter"] = root.GetComponents<GraphicRaycaster>().Length;
        result["ok"] = mode == "surface-preview" ? HasSurface(root) == matched : HasSurface(root);

        return result;
    }

    /// <summary>Checks the parent components borrowed by GrowthPopupBackdrop.Capture.</summary>
    /// <param name="root">Root of the daily activity page.</param>
    /// <returns>Whether both components exist once and accept normal presentation.</returns>
    private static bool HasSurface(GameObject root)
    {
        var canvases = root.GetComponents<Canvas>();
        var raycasters = root.GetComponents<GraphicRaycaster>();

        return canvases.Length == 1 && canvases[0].enabled
            && raycasters.Length == 1 && raycasters[0].enabled;
    }

    /// <summary>Mirrors the sign and trial page roots without replacing any existing components.</summary>
    /// <param name="root">Isolated prefab contents.</param>
    private static void AddSurface(GameObject root)
    {
        if (!root.GetComponent<Canvas>())
            root.AddComponent<Canvas>();
        if (!root.GetComponent<GraphicRaycaster>())
            root.AddComponent<GraphicRaycaster>();

        if (!HasSurface(root))
            throw new InvalidOperationException("Daily canvas or raycaster is disabled or duplicated.");
    }

    private static void Edit(string path, Action<GameObject> build, bool dry, bool metadata = true)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            build(root);
            if (!dry && !PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new IOException(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        if (dry || !metadata || !path.StartsWith(folder))
            return;

        var name = Path.GetFileNameWithoutExtension(path);
        string vm = name == "UIDailyTaskRow" ? "VMChapterTaskRow" : "VMDailyTask";
        foreach (bool validate in new[] { true, false })
        {
            var report = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(path, name, vm, validate));
            File.WriteAllText("Library/GameCLI/MW037/" + name + "-metadata-" + validate + ".json", report.ToString());
            if (!(bool)report["ok"])
                throw new InvalidOperationException(report.ToString());
        }
    }

    private static void Set(Component owner, string field, params Object[] values)
    {
        var serialized = new SerializedObject(owner);
        var property = serialized.FindProperty(field);
        if (property.isArray)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        else
            property.objectReferenceValue = values[0];

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RectTransform Rect(Transform parent, string name, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.gameObject.layer = 5;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(w, h);

        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void List(Transform frame, bool horizontal)
    {
        var scroll = horizontal ? frame.gameObject.AddComponent<UIChapterTaskScroll>()
            : frame.gameObject.AddComponent<ScrollRect>();
        var viewport = Rect(frame, "Viewport", 0, 0);
        Stretch(viewport);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Rect(viewport, "Content", 0, 0);
        content.anchorMin = horizontal ? new Vector2(.5f, 0) : Vector2.up;
        content.anchorMax = horizontal ? new Vector2(.5f, 1) : Vector2.one;
        content.pivot = horizontal ? Vector2.one / 2 : new Vector2(.5f, 1);
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = horizontal;
        scroll.vertical = !horizontal;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        var grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = (horizontal ? new Vector2(154, 157) : new Vector2(573, 188)) * 1.5f;
        grid.spacing = new Vector2(16, 3) * 1.5f;
        grid.childAlignment = horizontal ? TextAnchor.MiddleCenter : TextAnchor.UpperCenter;
        grid.constraint = horizontal ? GridLayoutGroup.Constraint.FixedRowCount : GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 1;
        var fit = content.gameObject.AddComponent<ContentSizeFitter>();
        if (horizontal)
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        else
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(horizontal ? reward : folder + "UIDailyTaskRow.prefab");
        var prototype = (GameObject)PrefabUtility.InstantiatePrefab(asset, viewport);
        prototype.SetActive(false);
    }

    private static void Caption(Text text, int size, Color color, int id = 0)
    {
        text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/"
            + (size >= 38 ? "hanyijingkai" : "fangzhenglanting") + ".ttf");
        text.color = color;
        text.fontSize = size;
        text.resizeTextForBestFit = true;
        text.resizeTextMaxSize = size;
        text.resizeTextMinSize = 17;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        var outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color32(44, 33, 25, 255);
        outline.effectDistance = new Vector2(3, -3);
        if (id == 0)
            return;

        const string data = "Assets/Data/Jsons/Excels/";
        string value = (string)JObject.Parse(File.ReadAllText(data + "CommonTextConfig.bytes"))["data"][id.ToString()]["Context"];
        text.text = int.TryParse(value, out _) ?
            (string)JObject.Parse(File.ReadAllText(data + "LanguageConfig.bytes"))["data"][value] : value;
    }

    private static void Row(GameObject root)
    {
        var row = root.AddComponent<UIDailyTaskRow>();
        Set(row, "labels", root.transform.Find("Description").GetComponent<Text>(),
            root.transform.Find("Progress").GetComponent<Text>());
        var rect = (RectTransform)root.transform;
        rect.anchorMin = rect.anchorMax = Vector2.one / 2;
        rect.sizeDelta = new Vector2(573, 188) * 1.5f;
        foreach (var image in root.GetComponentsInChildren<Image>(true))
            image.raycastTarget = image.GetComponent<Button>();

        foreach (var button in root.GetComponentsInChildren<Button>(true))
            button.targetGraphic = button.GetComponent<Image>();

        foreach (var text in root.GetComponentsInChildren<Text>(true))
        {
            int id = text.name == "JumpLabel" ? Config.Excel.TEXT_BUILDING_GO :
                text.name == "ReceiveLabel" ? Config.Excel.TEXT_TASK_CHAPTER_RECEIVE :
                text.name == "Done" ? Config.Excel.TEXT_TASK_CHAPTER_DONE : 0;
            Caption(text, 39, new Color32(255, 245, 228, 255), id);
            if (text.name == "Description")
                text.alignment = TextAnchor.MiddleLeft;
        }

        var rewards = rect.Find("Rewards");
        rewards.localScale = Vector3.one * .6f;
        ((RectTransform)rewards).anchoredPosition += new Vector2(-97.2f, 48.9f);
        List(rewards, true);
    }

    private static void Page(GameObject root)
    {
        var page = root.AddComponent<UIDailyTask>();
        AddSurface(root);
        var rect = (RectTransform)root.transform;
        Stretch(rect);
        var panel = Rect(rect, "Panel", 1080, 2340);
        foreach (var child in rect.Cast<RectTransform>().ToArray())
        {
            if (child != panel && child.name != "Snapshot" && child.name != "CloseClick")
                child.SetParent(panel, false);
        }

        foreach (var image in root.GetComponentsInChildren<Image>(true))
            image.raycastTarget = image.GetComponent<Button>() || image.name == "common_bg_9_5";
        foreach (var button in root.GetComponentsInChildren<Button>(true))
            button.targetGraphic = button.GetComponent<Image>();

        var snapshot = rect.Find("Snapshot").gameObject.AddComponent<RawImage>();
        snapshot.raycastTarget = false;
        Stretch(snapshot.rectTransform);
        var close = rect.Find("CloseClick").GetComponent<Image>();
        Stretch(close.rectTransform);
        close.color = new Color(0, 0, 0, .8f);
        var backdrop = root.AddComponent<GrowthPopupBackdrop>();
        Set(backdrop, "snapshot", snapshot);
        Set(backdrop, "presentation", root.AddComponent<CanvasGroup>());
        Set(backdrop, "shade", close.rectTransform);
        Set(page, "backdrop", backdrop);
        Set(page, "closeHint", panel.Find("Dismiss").GetComponent<Text>());
        var fill = panel.Find("ProgressFill").GetComponent<Image>();
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        Set(page, "fill", fill);
        var boxes = Enumerable.Range(0, 3).Select(i => panel.Find("Box" + i).GetComponent<Button>()).ToArray();
        foreach (var box in boxes)
        {
            var rt = (RectTransform)box.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.up;
            var label = (RectTransform)rt.GetChild(0);
            label.anchorMin = label.anchorMax = new Vector2(.5f, 0);
            label.anchoredPosition = Vector2.down * 23;
        }

        Set(page, "boxes", boxes);
        var checks = new GameObject[boxes.Length];
        for (int i = 0; i < boxes.Length; i++)
        {
            var mark = Rect(boxes[i].transform, "Received", 55.5f, 46.5f);
            mark.anchorMin = mark.anchorMax = new Vector2(.75f, .25f);
            var graphic = mark.gameObject.AddComponent<Image>();
            graphic.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Data/Widgets/Common/Icons/common_icon_4.png");
            graphic.raycastTarget = false;
            checks[i] = mark.gameObject;
        }

        Set(page, "checks", checks);
        Set(page, "thresholds", boxes.Select(b => b.GetComponentInChildren<Text>()).ToArray());
        Set(page, "artwork", new[] { "Chest_icon_2", "Chest_icon_2_0", "Chest_icon_5", "Chest_icon_5_0" }
            .Select(key => AssetDatabase.LoadAssetAtPath<Sprite>(folder + "Images/" + key + ".png")).ToArray());
        foreach (var text in panel.GetComponentsInChildren<Text>())
            Caption(text, text.name == "Dismiss" ? 36 : 28, text.name == "Score" ? Color.yellow : Color.white,
                text.name == "Dismiss" ? Config.Excel.TEXT_HERO_PAGE_CLOSE_HINT : 0);

        panel.Find("common_bg_6_8").GetComponent<Image>().color = new Color(0, 0, 0, .6f);
        panel.Find("common_bg_5").GetComponent<Image>().color = new Color(0, 0, 0, .85f);
        panel.Find("common_bg_5").SetSiblingIndex(panel.Find("Score").GetSiblingIndex() - 1);
        List(panel.Find("Tasks"), false);
        Set(page, "content", panel.Find("Tasks").GetComponent<ScrollRect>().content);
        var mask = Rect(rect, "Preview", 0, 0);
        Stretch(mask);
        mask.gameObject.AddComponent<Image>().color = Color.clear;
        Set(page, "dismiss", mask.gameObject.AddComponent<Button>());
        var item = Rect(mask, "ItemBubble", 744, 420);
        var stage = Rect(mask, "RewardBubble", 498, 326);
        var arrows = new RectTransform[2];
        for (int i = 0; i < 2; i++)
        {
            var tip = i == 0 ? item : stage;
            var plate = tip.gameObject.AddComponent<Image>();
            plate.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(i == 0
                ? "Assets/Data/Widgets/Battle/Images/common_bg_13_2.png"
                : "Assets/Data/Widgets/Common/Icons/common_bg_11_1.png");
            plate.type = Image.Type.Sliced;
            arrows[i] = Rect(tip, "Arrow", 60, 33);
            if (i == 0)
                MiniwowUiPolishSetup.SetPreviewArrow(arrows[i]);
            else
                arrows[i].pivot = new Vector2(.5f, 1);

            var pointer = arrows[i].gameObject.AddComponent<Image>();
            pointer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(i == 0
                ? "Assets/Data/Widgets/Explore/Preview/Images/common_bg_13_3.png"
                : folder + "Images/common_icon_5_8.png");
            if (i == 1)
                pointer.color = stageTint;
            pointer.raycastTarget = false;
        }

        Set(page, "arrows", arrows);
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(reward);
        var icon = (GameObject)PrefabUtility.InstantiatePrefab(asset, item);
        icon.transform.localScale = Vector3.one * .8f;
        ((RectTransform)icon.transform).anchoredPosition = new Vector2(-269, 104);
        Set(page, "itemIcon", icon.GetComponent<UIChapterTaskReward>());
        var title = Detail(item, "Info", 110, 92, 470, 155);
        Set(page, "description", title);
        var labels = new Text[5];
        labels[0] = Detail(item, "Details", 0, -92, 661, 116);
        var slots = new UIChapterTaskReward[2];
        for (int i = 0; i < slots.Length; i++)
        {
            var slot = (GameObject)PrefabUtility.InstantiatePrefab(asset, stage);
            slots[i] = slot.GetComponent<UIChapterTaskReward>();
            float y = 70 - i * 139.5f;
            ((RectTransform)slot.transform).anchoredPosition = new Vector2(-164, y);
            slot.transform.localScale = Vector3.one * .5f;
            labels[i + 1] = Detail(stage, "RewardName" + i, 6, y, 210, 48);
            labels[i + 3] = Detail(stage, "Count" + i, 164, y, 104, 48);
        }

        var line = Rect(stage, "Separator", 449, 4).gameObject.AddComponent<Image>();
        line.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Data/Widgets/Common/Icons/common_line_1.png");
        line.raycastTarget = false;
        Set(page, "details", labels);
        Set(page, "preview", slots);
        mask.gameObject.SetActive(false);
    }

    private static Text Detail(Transform owner, string name, float x, float y, float width, float height)
    {
        var rect = Rect(owner, name, width, height);
        rect.anchoredPosition = new Vector2(x, y);
        var caption = rect.gameObject.AddComponent<Text>();
        Caption(caption, 32, Color.white);
        caption.alignment = TextAnchor.MiddleLeft;

        return caption;
    }

    private static void Home(GameObject root)
    {
        var entries = root.transform.Find("SafeArea/CampVisible/Entries");
        var home = root.GetComponent<UIHome>();
        if (new SerializedObject(home).FindProperty("dailyTarget").objectReferenceValue)
            return;

        var market = entries.GetComponentsInChildren<TaskGuideTarget>(true)
            .Single(t => new SerializedObject(t).FindProperty("targetKey").stringValue == "Main/MainPage/FunctionBtns/0");
        var owner = entries.Find("Entry202");
        var button = (Button)owner.GetComponent<Metadata>().metadatas.Single(m => m.name == "openClick").components.Single();
        var dot = Rect(button.transform, "DailyDot", 30, 30);
        dot.anchorMin = dot.anchorMax = Vector2.one;
        dot.anchoredPosition = new Vector2(-10, -10);
        var image = dot.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Data/Widgets/Common/Icons/common_icon_12.png");
        image.raycastTarget = false;
        dot.gameObject.SetActive(false);
        Set(home, "dailyDot", dot.gameObject);
        var marker = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Task/UITaskGuideFinger.prefab");
        var finger = (GameObject)PrefabUtility.InstantiatePrefab(marker, button.transform);
        Stretch((RectTransform)finger.transform);
        foreach (var graphic in finger.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        finger.SetActive(false);
        var target = button.gameObject.AddComponent<TaskGuideTarget>();
        target.enabled = false;
        Set(target, "finger", finger);
        var link = new SerializedObject(target);
        link.FindProperty("targetKey").stringValue = "Main/MainPage/FunctionBtns/0";
        link.ApplyModifiedPropertiesWithoutUndo();
        Set(home, "marketTarget", market);
        Set(home, "dailyTarget", target);
    }
}
