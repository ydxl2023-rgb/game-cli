using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors the recovered map entrance as a native Unity animation with explicit source bindings.</summary>
public static class MiniwowBattleMapSetup
{
    private const string page = "Assets/Data/Widgets/Battle/UIBattleEntry.prefab";
    private const string clipPath = "Assets/Data/Widgets/Battle/ExploreMapEntrance.anim";
    private const float units = 1.5f;

    /// <summary>Shared source HeroStar artwork reused by hero presentation systems.</summary>
    private const string commonIcons = "Assets/Data/Widgets/Common/Icons/";

    /// <summary>Plans or moves original common star assets without changing their GUIDs.</summary>
    /// <param name="dryRun">Whether to inspect destinations without moving files.</param>
    /// <returns>Native asset paths and GUID preservation evidence.</returns>
    public static string MoveStarIcons(bool dryRun)
    {
        var source = JObject.Parse(File.ReadAllText(
            "../tools/first-battle/fidelity/exact/map-roster-star-source.json"));
        var moves = new JArray();
        foreach (var asset in source["assets"])
        {
            string name = (string)asset["output"];
            string previous = "Assets/Data/Widgets/Battle/Images/" + name;
            string destination = commonIcons + name.Replace("MapStarTier", "HeroStarTier");
            bool originalExists = File.Exists(previous);
            if (originalExists && File.Exists(destination))
                throw new InvalidDataException("Two authored copies of a shared star icon: " + destination);
            if (!originalExists && !File.Exists(destination))
                throw new FileNotFoundException("Missing original star asset for shared migration.", previous);
            string before = AssetDatabase.AssetPathToGUID(originalExists ? previous : destination);
            if (!dryRun && originalExists)
            {
                string error = AssetDatabase.MoveAsset(previous, destination);
                if (!string.IsNullOrEmpty(error)) throw new IOException(error);
            }
            string after = dryRun ? before : AssetDatabase.AssetPathToGUID(destination);
            if (before != after) throw new InvalidDataException("Shared star migration changed its GUID.");
            moves.Add(new JObject
            {
                ["previous"] = previous,
                ["destination"] = destination,
                ["guidBefore"] = before,
                ["guidAfter"] = after,
                ["dryRun"] = dryRun,
                ["moved"] = !dryRun && originalExists
            });
        }
        if (!dryRun) AssetDatabase.SaveAssets();
        if (!dryRun && moves.Any(item => (bool)item["moved"]))
            File.WriteAllText("../tools/first-battle/fidelity/exact/map-star-icon-migration.json", moves.ToString());

        return moves.ToString();
    }

    /// <summary>Restores the exact unlit map variant, source UV transform and native render states.</summary>
    public static void RestoreMapShader()
    {
        var source = JObject.Parse(File.ReadAllText("../tools/first-battle/fidelity/strict/effects.json"));
        var row = source["materials"].Single(item => (string)item["id"] == "1053061750263196806");
        var material = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Data/Scenes/FirstBattle/Effects/" + (string)row["name"] + ".mat");
        var shader = Shader.Find("Miniwow/SourceMapUnlit");
        if (!material || !shader) throw new InvalidDataException("Recovered source map material or shader is missing.");
        material.shader = shader;
        material.shaderKeywords = row["data"]["m_ValidKeywords"].Select(item => (string)item).ToArray();
        var properties = row["data"]["m_SavedProperties"];
        foreach (var pair in properties["m_Floats"])
            if (material.HasProperty((string)pair[0])) material.SetFloat((string)pair[0], (float)pair[1]);
        foreach (var pair in properties["m_Colors"])
            if (material.HasProperty((string)pair[0]))
            {
                var value = pair[1];
                material.SetColor((string)pair[0], new Color((float)value["r"], (float)value["g"],
                    (float)value["b"], (float)value["a"]));
            }
        var texture = source["textures"].Single(item => (string)item["id"] == (string)row["textures"]["_BaseMap"]);
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture>((string)texture["path"]));
        var settings = properties["m_TexEnvs"].Single(item => (string)item[0] == "_BaseMap")[1];
        material.SetTextureScale("_BaseMap", new Vector2((float)settings["m_Scale"]["x"],
            (float)settings["m_Scale"]["y"]));
        material.SetTextureOffset("_BaseMap", new Vector2((float)settings["m_Offset"]["x"],
            (float)settings["m_Offset"]["y"]));
        material.renderQueue = (int)row["data"]["m_CustomRenderQueue"];
        material.SetFloat("_CaptureAlphaSrc", material.GetFloat("_SrcColorBlend"));
        material.SetFloat("_CaptureAlphaDst", material.GetFloat("_DstColorBlend"));
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
    }

    /// <summary>Retains an edit-time structural audit for repeated authoring and serialized reference checks.</summary>
    public static void Audit()
    {
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var nodes = new JArray(root.GetComponentsInChildren<RectTransform>(true).Select(rect => new JObject
            {
                ["path"] = AnimationUtility.CalculateTransformPath(rect, root.transform),
                ["sibling"] = rect.GetSiblingIndex(),
                ["position"] = new JArray(rect.anchoredPosition.x, rect.anchoredPosition.y),
                ["size"] = new JArray(rect.sizeDelta.x, rect.sizeDelta.y),
                ["pivot"] = new JArray(rect.pivot.x, rect.pivot.y),
                ["scale"] = new JArray(rect.localScale.x, rect.localScale.y),
                ["active"] = rect.gameObject.activeSelf
            }));
            var roster = new SerializedObject(root.GetComponent<BattleMapRosterView>());
            var references = new JObject();
            foreach (string field in new[] { "occupied", "empty", "heads", "trades", "levels", "names",
                "selections", "portraits", "tradeIcons", "stars", "starIcons" })
            {
                var property = roster.FindProperty(field);
                var values = new JArray();
                for (int index = 0; index < property.arraySize; index++)
                {
                    var value = property.GetArrayElementAtIndex(index).objectReferenceValue;
                    if (!value) throw new InvalidDataException("Unbound map roster field: " + field + index);
                    values.Add(value is Component component
                        ? AnimationUtility.CalculateTransformPath(component.transform, root.transform)
                        : value is GameObject gameObject
                            ? AnimationUtility.CalculateTransformPath(gameObject.transform, root.transform)
                            : AssetDatabase.GetAssetPath(value));
                }
                references[field] = values;
            }
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            var widget = new SerializedObject(root.GetComponent<UIBattleEntry>());
            var taskReferences = new JObject();
            foreach (string field in new[] { "mapTaskRoot", "mapTaskLabel", "mapTaskBacking",
                "mapTaskIcon", "mapTaskTick" })
            {
                var value = widget.FindProperty(field).objectReferenceValue;
                if (!value) throw new InvalidDataException("Unbound task presentation field: " + field);
                taskReferences[field] = AnimationUtility.CalculateTransformPath(((Component)value).transform,
                    root.transform);
            }
            var taskSprites = widget.FindProperty("mapTaskBackings");
            taskReferences["backings"] = new JArray(Enumerable.Range(0, taskSprites.arraySize)
                .Select(index => AssetDatabase.GetAssetPath(taskSprites.GetArrayElementAtIndex(index)
                    .objectReferenceValue)));
            taskReferences["widthPadding"] = widget.FindProperty("mapTaskWidthPadding").floatValue;
            taskReferences["gutter"] = widget.FindProperty("mapTaskGutter").floatValue;
            var curves = new JArray(AnimationUtility.GetCurveBindings(clip).Select(binding => new JObject
            {
                ["path"] = binding.path,
                ["property"] = binding.propertyName,
                ["keys"] = new JArray(AnimationUtility.GetEditorCurve(clip, binding).keys.Select(key =>
                    new JArray(key.time, key.value)))
            }));
            File.WriteAllText("../tools/first-battle/fidelity/exact/map-audit-current.json",
                new JObject { ["nodes"] = nodes, ["references"] = references,
                    ["taskReferences"] = taskReferences, ["curves"] = curves }.ToString());
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>Renders the original scene planes using the source ScenePanel and GoWrapper projection.</summary>
    public static void PreviewSourceLandscape()
    {
        var source = JObject.Parse(File.ReadAllText("../tools/first-battle/fidelity/exact/source-ui.json"));
        var component = source["components"].Single(item => (string)item["name"] == "ExploreEventDetailCom");
        var panel = component["children"].Single(item => (string)item["name"] == "SceneBG");
        const float pixelsPerWorldUnit = 60;
        const float wrapperY = -130;
        int width = (int)component["width"];
        var mapComponent = source["components"].Single(item => (string)item["name"] == "ExploreMapPage");
        var eventMount = mapComponent["children"].Single(item => (string)item["name"] == "EventCom");
        var blueprint = JObject.Parse(File.ReadAllText("../tools/recruit/UIBattleEntry.json"));
        float viewportHeight = (float)blueprint["referenceResolution"]["height"] / units;
        float eventY = (float)eventMount["y"] + viewportHeight - (float)mapComponent["height"];
        int height = Mathf.RoundToInt(viewportHeight - eventY);
        float cameraX = (width * .5f - (float)panel["x"]) / pixelsPerWorldUnit;
        float cameraY = ((float)panel["y"] - wrapperY - height * .5f) / pixelsPerWorldUnit;
        var scene = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Data/Scenes/FirstBattle/Effects/explore_map_0.prefab"));
        scene.transform.position = new Vector3(8000, 8000, 0);
        var camera = new GameObject("SourceMapPreviewCamera").AddComponent<Camera>();
        var target = new RenderTexture(width, height, 24);
        var picture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        var previous = RenderTexture.active;
        var copies = new Dictionary<Material, Material>();
        try
        {
            foreach (var renderer in scene.GetComponentsInChildren<MeshRenderer>(true))
            {
                var original = renderer.sharedMaterial;
                if (!copies.TryGetValue(original, out var copy))
                {
                    copy = new Material(original);
                    copy.SetFloat("_CaptureAlphaSrc", 1);
                    copy.SetFloat("_CaptureAlphaDst", 10);
                    copies.Add(original, copy);
                }
                renderer.sharedMaterial = copy;
            }
            camera.transform.position = scene.transform.position + new Vector3(cameraX, cameraY, -20);
            camera.orthographic = true;
            camera.orthographicSize = height * .5f / pixelsPerWorldUnit;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            var colors = picture.GetPixels();
            for (int index = 0; index < colors.Length; index++)
            {
                var color = colors[index];
                if (color.a > 0)
                {
                    color.r /= color.a;
                    color.g /= color.a;
                    color.b /= color.a;
                }
                colors[index] = color;
            }
            picture.SetPixels(colors);
            picture.Apply();
            File.WriteAllBytes("../tools/first-battle/fidelity/exact/map-source-preview.png", picture.EncodeToPNG());
            File.WriteAllText("../tools/first-battle/fidelity/exact/map-source-projection.json", new JObject
            {
                ["source"] = "UIExploreEventCom.LoadScene/AttachGraph",
                ["width"] = width,
                ["height"] = height,
                ["eventY"] = eventY,
                ["overflow"] = "Visible: scene extends beyond the component's 428-pixel design height",
                ["captureAlpha"] = "Temporary clones capture coverage; PNG RGB is unpremultiplied for UGUI",
                ["panelX"] = (float)panel["x"],
                ["panelY"] = (float)panel["y"],
                ["wrapperY"] = wrapperY,
                ["pixelsPerWorldUnit"] = pixelsPerWorldUnit,
                ["cameraX"] = cameraX,
                ["cameraY"] = cameraY
            }.ToString());
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(scene);
            foreach (var copy in copies.Values) Object.DestroyImmediate(copy);
        }
    }

    /// <summary>Imports the source projection as a straight-alpha sprite for the fixed resting map preview.</summary>
    public static string BakeSourceLandscape()
    {
        RestoreMapShader();
        PreviewSourceLandscape();
        const string path = "Assets/Data/Widgets/Battle/Images/MapSourceLandscape.png";
        File.Copy("../tools/first-battle/fidelity/exact/map-source-preview.png", path, true);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        return path;
    }

    /// <summary>Installs the source map tracks without changing VM bindings or persistent game data.</summary>
    public static void Install()
    {
        string landscape = BakeSourceLandscape();
        var source = JObject.Parse(File.ReadAllText("../tools/first-battle/fidelity/exact/source-ui.json"));
        var component = source["components"].Single(item => (string)item["name"] == "ExploreMapPage");
        var children = component["children"].ToDictionary(item => (string)item["name"]);
        var transition = component["transitions"].Single(item => (string)item["name"] == "anim");
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var nodes = root.GetComponentsInChildren<RectTransform>(true)
                .GroupBy(node => node.name).ToDictionary(group => group.Key, group => group.First());
            var map = nodes["MapVisible"];
            var footer = nodes["MapControlsVisible"];
            var projection = JObject.Parse(File.ReadAllText(
                "../tools/first-battle/fidelity/exact/map-source-projection.json"));
            float eventY = (float)projection["eventY"];
            Position(nodes["AreaLandscape"], map, 0, eventY, (float)projection["width"], (float)projection["height"]);
            nodes["AreaLandscape"].GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>(landscape);
            Position(nodes["RestBoard"], map, 238, eventY + 156, 243, 131);
            Position(nodes["RestCaption"], map, 288, eventY + 187, 144, 34);
            nodes["RestCaption"].GetComponent<Text>().fontSize = 36;
            nodes["DispatchBar"].gameObject.SetActive(false);
            var title = nodes["Title"].GetComponent<Text>();
            var titleFormat = children["MapTitle"]["textFormat"];
            title.fontSize = Mathf.RoundToInt((float)titleFormat["size"] * units);
            title.color = new Color32((byte)titleFormat["color"][0], (byte)titleFormat["color"][1],
                (byte)titleFormat["color"][2], (byte)titleFormat["color"][3]);
            var titleOutline = title.GetComponent<Outline>();
            if (!titleOutline) titleOutline = title.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = Color.black;
            titleOutline.effectDistance = new Vector2(3, -3);
            RestoreBottomControl(nodes["CloseClick"], children["CloseBtn"], false);
            RestoreBottomControl(nodes["RegionLabel"], children["SwitchMapBtn"], true);
            var switchSource = JObject.Parse(File.ReadAllText(
                "../tools/first-battle/fidelity/exact/map-switch-font-gear.json"));
            var controllers = JArray.Parse(File.ReadAllText(
                "../tools/first-battle/fidelity/exact/map-switch-controller-source.json"));
            var line = controllers.Single(item => (string)item["name"] == "line");
            if ((int)line["homePageType"] != 0)
                throw new InvalidDataException("Map switch line controller requires a fresh source review.");
            string linePage = (string)line["pages"][0][0];
            var fontGear = switchSource["title"]["gears"].Single(item => (int)item["kind"] == 9);
            var switchText = nodes["RegionText"].GetComponent<Text>();
            switchText.font = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
            switchText.fontSize = Mathf.RoundToInt((float)fontGear["values"][linePage] * units);
            switchText.alignment = TextAnchor.MiddleCenter;
            var textSource = switchSource["title"];
            var textRect = switchText.rectTransform;
            textRect.anchorMin = new Vector2(0, 1);
            textRect.anchorMax = new Vector2(0, 1);
            textRect.pivot = new Vector2(.5f, .5f);
            textRect.anchoredPosition = new Vector2((float)textSource["x"], -(float)textSource["y"]) * units;
            textRect.sizeDelta = new Vector2((float)textSource["size"][0], (float)textSource["size"][1]) * units;
            var instance = JObject.Parse(File.ReadAllText(
                "../tools/first-battle/fidelity/exact/map-controls-instance-source.json"));
            string colorPage = (string)instance["SwitchMapBtn"]["controllerOverrides"]["color"];
            var colors = JArray.Parse(File.ReadAllText(
                "../tools/first-battle/fidelity/exact/map-switch-color-gear.json"));
            var colorGear = colors.Single(item => (int)item["kind"] == 4)["values"][colorPage];
            var color = colorGear["color"];
            switchText.color = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
            var switchOutline = switchText.GetComponent<Outline>();
            if (!switchOutline) switchOutline = switchText.gameObject.AddComponent<Outline>();
            var stroke = colorGear["outline"];
            switchOutline.effectColor = new Color32((byte)stroke[0], (byte)stroke[1], (byte)stroke[2], (byte)stroke[3]);
            switchOutline.effectDistance = new Vector2(1, -1)
                * (float)textSource["textFormat"]["outline"][1] * units;
            var targets = new Dictionary<string, RectTransform>();
            targets["BG"] = nodes["MapBackground"];
            SetPivot(targets["BG"], new Vector2(.5f, .5f));
            targets["BossLayer"] = Group("BossLayer", map, "StageClick", "MapName");
            targets["HeroLayer"] = Group("HeroLayer", map, "MapGlow", "PlayerMarker");
            targets["ResList"] = Group("ResList", map,
                "MapResourceBacking", "MapResourceIcon", "MapResourcePlus", "MapResource");
            targets["n62"] = Group("n62", map, "DropCaption", "DropFrame0", "FirstDrop",
                "DropFrame1", "SecondDrop", "DropFrame2", "ThirdDrop");
            targets["TaskCom"] = Group("TaskCom", map, "MapTaskBacking", "MapTaskIcon", "MapTaskText");
            targets["n66"] = nodes["DispatchBar"];
            targets["EventCom"] = Group("EventCom", footer, "AreaLandscape", "RestBoard", "RestCaption");
            targets["DispatchList"] = Group("DispatchList", footer,
                Enumerable.Range(0, 6).Select(index => "QueueCircle" + index)
                    .Concat(Enumerable.Range(2, 4).Select(index => "QueueEmpty" + index))
                    .Concat(new[] { "FirstCompanion", "SecondCompanion" }).ToArray());
            var roster = InstallRoster(root, targets["DispatchList"]);
            targets["CloseBtn"] = nodes["CloseClick"];
            targets["SwitchMapBtn"] = nodes["RegionLabel"];
            targets["n13"] = nodes["MapTitleBacking"];
            SetPivot(targets["n13"], new Vector2(.5f, .5f));
            targets["MapTitle"] = nodes["Title"];

            var shotObject = nodes.TryGetValue("MapTownSnapshot", out var previous)
                ? previous.gameObject : new GameObject("MapTownSnapshot", typeof(RectTransform), typeof(RawImage));
            var shot = (RectTransform)shotObject.transform;
            shot.SetParent(map, false);
            shot.anchorMin = new Vector2(0, 1);
            shot.anchorMax = new Vector2(0, 1);
            shot.pivot = new Vector2(.5f, .6f);
            shot.sizeDelta = new Vector2(1080, 2400);
            shot.anchoredPosition = new Vector2(540, -960);
            shot.localScale = Vector3.one;
            shot.SetSiblingIndex(1);
            var shotImage = shot.GetComponent<RawImage>();
            shotImage.raycastTarget = false;
            targets["ShotBg"] = shot;

            var sourceOrder = component["children"].Select((item, index) => new
                { name = (string)item["name"], index }).ToDictionary(item => item.name, item => item.index);
            foreach (var owner in new[] { map, footer })
            {
                var sorted = owner.Cast<Transform>().OrderBy(child =>
                {
                    if (child == footer) return sourceOrder["n66"];
                    var binding = targets.FirstOrDefault(pair => pair.Value == child);
                    return binding.Key != null ? sourceOrder[binding.Key] : -1;
                }).ToArray();
                for (int index = 0; index < sorted.Length; index++) sorted[index].SetSiblingIndex(index);
            }

            var clip = new AnimationClip
            {
                name = BattleEntryAnimationNames.mapEntrance,
                legacy = true,
                frameRate = 120,
                wrapMode = WrapMode.ClampForever
            };
            var bound = new JArray();
            var absent = new JArray();
            foreach (var group in transition["items"].GroupBy(item => (string)item["name"]))
            {
                if (!targets.TryGetValue(group.Key, out var target))
                {
                    absent.Add(new JObject { ["name"] = group.Key, ["reason"] = "No product control displayed" });
                    continue;
                }
                var tracks = group.ToArray();
                string path = AnimationUtility.CalculateTransformPath(target, root.transform);
                foreach (int kind in tracks.Select(item => (int)item["kind"]).Distinct())
                {
                    var propertyTracks = tracks.Where(item => (int)item["kind"] == kind).ToArray();
                    if (kind == 4)
                    {
                        if (!target.GetComponent<CanvasGroup>()) target.gameObject.AddComponent<CanvasGroup>();
                        AddCurve(path, typeof(CanvasGroup), "m_Alpha", propertyTracks,
                            item => (float)item, false);
                    }
                    else if (kind == 2)
                    {
                        for (int axis = 0; axis < 2; axis++)
                        {
                            int coordinate = axis;
                            AddCurve(path, typeof(Transform), "m_LocalScale." + (axis == 0 ? "x" : "y"),
                                propertyTracks, item => (float)item[coordinate], false);
                        }
                    }
                    else if (kind == 0)
                    {
                        foreach (string axis in new[] { "x", "y" })
                        {
                            var axisTracks = propertyTracks.Where(item =>
                                (bool)(item["from"] ?? item["value"])[axis + "Enabled"]).ToArray();
                            if (axisTracks.Length == 0) continue;
                            var final = axisTracks.Last()["to"] ?? axisTracks.Last()["value"];
                            float sourceFinal = (float)final[axis];
                            float targetFinal = axis == "x" ? target.anchoredPosition.x : target.anchoredPosition.y;
                            float direction = axis == "x" ? units : -units;
                            AddCurve(path, typeof(RectTransform), "m_AnchoredPosition." + axis, axisTracks,
                                item => targetFinal + ((float)item[axis] - sourceFinal) * direction, false);
                        }
                    }
                    else if (kind == 6)
                    {
                        var graphic = target.GetComponent<Graphic>();
                        if (!graphic) throw new InvalidDataException("Map color track requires a Graphic: " + path);
                        for (int axis = 0; axis < 4; axis++)
                        {
                            int coordinate = axis;
                            AddCurve(path, graphic.GetType(), "m_Color." + "rgba"[axis], propertyTracks,
                                item => (float)item[coordinate] / 255, false);
                        }
                    }
                    else if (kind == 8)
                        AddCurve(path, typeof(GameObject), "m_IsActive", propertyTracks,
                            item => (bool)item ? 1 : 0, true);
                    else throw new InvalidDataException("Unsupported displayed source map track: " + kind);
                }
                bound.Add(new JObject { ["source"] = group.Key, ["target"] = path, ["tracks"] = tracks.Length });
            }
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (existing)
            {
                EditorUtility.CopySerialized(clip, existing);
                Object.DestroyImmediate(clip);
                clip = existing;
            }
            else AssetDatabase.CreateAsset(clip, clipPath);
            var animation = root.GetComponent<Animation>();
            if (!animation) animation = root.AddComponent<Animation>();
            animation.playAutomatically = false;
            animation.clip = clip;
            animation.AddClip(clip, BattleEntryAnimationNames.mapEntrance);
            var data = new SerializedObject(root.GetComponent<UIBattleEntry>());
            data.FindProperty("mapEntrance").objectReferenceValue = animation;
            data.FindProperty("mapRoster").objectReferenceValue = roster;
            data.ApplyModifiedPropertiesWithoutUndo();
            MiniwowBattleMapExplorerSetup.Apply(root);
            MiniwowBattleMapRewardSetup.Apply(root);
            PrefabUtility.SaveAsPrefabAsset(root, page);
            AssetDatabase.SaveAssets();
            File.WriteAllText("../tools/first-battle/fidelity/exact/map-motion-bindings.json",
                new JObject { ["source"] = "ExploreMapPage.anim", ["bound"] = bound, ["absent"] = absent }.ToString());

            RectTransform Group(string name, RectTransform parent, params string[] names)
            {
                string groupName = "MapMotion_" + name;
                bool exists = nodes.TryGetValue(groupName, out var found);
                var groupNode = exists ? found
                    : (RectTransform)new GameObject(groupName, typeof(RectTransform)).transform;
                int sibling = exists ? groupNode.GetSiblingIndex()
                    : names.Select(key => nodes[key]).Where(node => node.parent == parent)
                        .Select(node => node.GetSiblingIndex()).DefaultIfEmpty(parent.childCount).Min();
                groupNode.SetParent(parent, false);
                groupNode.anchorMin = new Vector2(0, 1);
                groupNode.anchorMax = new Vector2(0, 1);
                groupNode.pivot = new Vector2(0, 1);
                groupNode.sizeDelta = new Vector2(1080, 2400);
                groupNode.anchoredPosition = Vector2.zero;
                groupNode.localScale = Vector3.one;
                var definition = children[name];
                SetPivot(groupNode, new Vector2((float)definition["x"] / 720,
                    1 - ((float)definition["y"] + 20) / 1600));
                groupNode.SetSiblingIndex(sibling);
                foreach (string key in names)
                    if (!nodes[key].IsChildOf(groupNode)) nodes[key].SetParent(groupNode, true);

                return groupNode;
            }

            void AddCurve(string path, Type type, string property, JToken[] tracks,
                Func<JToken, float> read, bool discrete)
            {
                var ordered = tracks.OrderBy(item => (float)item["time"]).ToArray();
                float duration = transition["items"].Max(item =>
                    (float)item["time"] + ((float?)item["duration"] ?? 0));
                var times = new SortedSet<float>(Enumerable.Range(0, Mathf.CeilToInt(duration * 120) + 1)
                    .Select(index => Mathf.Min(index / 120f, duration)));
                times.Add(duration);
                foreach (var track in ordered)
                {
                    times.Add((float)track["time"]);
                    if (track["duration"] != null) times.Add((float)track["time"] + (float)track["duration"]);
                }
                var curve = new AnimationCurve(times.Select(time =>
                {
                    var track = ordered.LastOrDefault(item => (float)item["time"] <= time) ?? ordered[0];
                    var from = track["from"] ?? track["value"];
                    float value = read(from);
                    if (track["duration"] != null)
                    {
                        float progress = Mathf.Clamp01((time - (float)track["time"]) / (float)track["duration"]);
                        value = Mathf.LerpUnclamped(value, read(track["to"]), Ease(track, progress));
                    }

                    return new Keyframe(time, value);
                }).ToArray());
                for (int index = 0; index < curve.length; index++)
                {
                    var mode = discrete ? AnimationUtility.TangentMode.Constant : AnimationUtility.TangentMode.Linear;
                    AnimationUtility.SetKeyLeftTangentMode(curve, index, mode);
                    AnimationUtility.SetKeyRightTangentMode(curve, index, mode);
                }
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, property), curve);
            }

            void RestoreBottomControl(RectTransform rect, JToken definition, bool centered)
            {
                float width = (float)definition["sourceSize"][0];
                float height = (float)definition["sourceSize"][1];
                rect.anchorMin = new Vector2(centered ? .5f : 0, 0);
                rect.anchorMax = rect.anchorMin;
                rect.pivot = new Vector2(.5f, .5f);
                rect.sizeDelta = new Vector2(width, height) * units;
                rect.anchoredPosition = new Vector2((float)definition["x"] + width * .5f
                    - (centered ? (float)component["width"] * .5f : 0),
                    (float)component["height"] - (float)definition["y"] - height * .5f) * units;
                rect.localScale = new Vector3((float)definition["scale"][0], (float)definition["scale"][1], 1);
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        MiniwowBattleMapCellSetup.Install(false);
        MiniwowBattleMapTaskSetup.Install(false);
    }

    /// <summary>Places an authored rectangle in the source page's coordinate space after grouping.</summary>
    private static void Position(RectTransform rect, RectTransform pageRect,
        float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.localScale = Vector3.one;
        rect.sizeDelta = new Vector2(width * units, height * units);
        rect.position = pageRect.TransformPoint(new Vector3(
            pageRect.rect.xMin + (x + rect.pivot.x * width) * units,
            pageRect.rect.yMax - (y + (1 - rect.pivot.y) * height) * units, 0));
    }

    /// <summary>Authors actual roster slots using the recovered DispatchButton and HeroHeadPro geometry.</summary>
    /// <param name="root">Loaded map page that owns the roster projection.</param>
    /// <param name="parent">Existing footer mount for the original six slots.</param>
    /// <returns>The roster component with its native slot and identity bindings.</returns>
    private static BattleMapRosterView InstallRoster(GameObject root, RectTransform parent)
    {
        foreach (Transform child in parent)
            if (!child.name.StartsWith("MapRoster")) child.gameObject.SetActive(false);
        var roster = root.GetComponent<BattleMapRosterView>();
        if (!roster) roster = root.AddComponent<BattleMapRosterView>();
        var data = new SerializedObject(roster);
        string folder = "Assets/Data/Widgets/Battle/Images/";
        var frame = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "hero_head_frame_native.png");
        var shield = Import("MapLevelShield.png");
        var emptySprite = Import("MapEmptyDispatch.png");
        var selection = Import("MapSelectedDispatch.png");
        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        if (!font) throw new InvalidDataException("Original map font FangZhengLanTing is missing.");
        var fields = new[] { "occupied", "empty", "heads", "trades", "levels", "names", "selections", "backings" };
        var starSource = JObject.Parse(File.ReadAllText(
            "../tools/first-battle/fidelity/exact/map-roster-star-source.json"));
        int maxTierStar = (int)starSource["maxTierStar"];
        data.FindProperty("stars").arraySize = 6 * maxTierStar;
        data.FindProperty("starIcons").arraySize = starSource["assets"].Count();
        foreach (var asset in starSource["assets"])
        {
            int tier = (int)asset["tier"];
            data.FindProperty("starIcons").GetArrayElementAtIndex(tier - 1).objectReferenceValue =
                Import((string)asset["output"], "map-star-assets");
        }
        foreach (string field in fields) data.FindProperty(field).arraySize = 6;
        for (int index = 0; index < 6; index++)
        {
            float x = 40 + index * 110;
            var slot = Rect("MapRosterSlot" + index, parent, x, 1325, 89, 87);
            var selectedOwner = slot.Find("MapExplorerSelect" + index);
            if (selectedOwner) selectedOwner.name = "Occupied";
            var empty = Picture("Empty", slot, emptySprite, 0, 0, 89, 87);
            var occupied = Rect("Occupied", slot, 0, 0, 89, 87);
            var selected = Picture("Selected", occupied, selection, -10, -18, 108.6f, 105);
            var backing = Picture("Frame", occupied, frame, -5, -14, 96, 96);
            var head = Picture("Head", occupied, frame, -5, -14, 96, 96);
            var trade = Picture("Trade", occupied, shield, .4f, -12.2f, 30, 29.4f);
            Picture("LevelBadge", occupied, shield, 73, 59.2f, 42, 42);
            var level = Label("Level", occupied, 76, 68.8f, 36, 21.6f, 23.4f);
            var name = Label("Name", occupied, -8, 84, 104, 29, 30);
            var starList = starSource["starList"];
            var headSource = starSource["heroHeadInDispatch"];
            float headScale = (float)headSource["scale"];
            for (int starIndex = 0; starIndex < maxTierStar; starIndex++)
            {
                float starX = (float)headSource["position"][0] + headScale
                    * ((float)starList["position"][0] + starIndex * (40 + (float)starList["columnGap"]));
                float starY = (float)headSource["position"][1] + headScale * (float)starList["position"][1];
                var star = Picture("Star" + starIndex, occupied,
                    (Sprite)data.FindProperty("starIcons").GetArrayElementAtIndex(0).objectReferenceValue,
                    starX, starY, 40 * headScale, 40 * headScale);
                star.gameObject.SetActive(false);
                data.FindProperty("stars").GetArrayElementAtIndex(index * maxTierStar + starIndex)
                    .objectReferenceValue = star;
            }
            Set("occupied", occupied.gameObject);
            Set("empty", empty.gameObject);
            Set("heads", head);
            Set("backings", backing);
            Set("trades", trade);
            Set("levels", level);
            Set("names", name);
            Set("selections", selected.gameObject);

            void Set(string field, Object value)
            {
                data.FindProperty(field).GetArrayElementAtIndex(index).objectReferenceValue = value;
            }
        }
        data.FindProperty("tradeIcons").arraySize = 5;
        for (int index = 0; index < 5; index++)
            data.FindProperty("tradeIcons").GetArrayElementAtIndex(index).objectReferenceValue =
                Import("MapTrade" + index + ".png");
        var portraits = JObject.Parse(File.ReadAllText(
            "../tools/first-battle/fidelity/exact/map-explorer-assets/binding.json"))["portraits"];
        data.FindProperty("modelIds").arraySize = portraits.Count();
        data.FindProperty("portraits").arraySize = portraits.Count();
        data.FindProperty("portraitBackings").arraySize = portraits.Count();
        for (int index = 0; index < portraits.Count(); index++)
        {
            var row = portraits[index];
            data.FindProperty("modelIds").GetArrayElementAtIndex(index).intValue = (int)row["heroId"];
            var portrait = AssetDatabase.LoadAssetAtPath<Sprite>((string)row["footerPath"]);
            var backing = AssetDatabase.LoadAssetAtPath<Sprite>((string)row["qualityFramePath"]);
            if (!portrait || !backing)
                throw new InvalidDataException("Missing native map portrait or quality backing: " + row["heroId"]);

            data.FindProperty("portraits").GetArrayElementAtIndex(index).objectReferenceValue = portrait;
            data.FindProperty("portraitBackings").GetArrayElementAtIndex(index).objectReferenceValue = backing;
        }
        data.ApplyModifiedPropertiesWithoutUndo();

        return roster;

        RectTransform Rect(string name, RectTransform owner, float x, float y, float width, float height)
        {
            var existing = owner.Find(name);
            var rect = existing ? (RectTransform)existing
                : (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(owner, false);
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x * units, -y * units);
            rect.sizeDelta = new Vector2(width * units, height * units);

            return rect;
        }

        Image Picture(string name, RectTransform owner, Sprite sprite, float x, float y, float width, float height)
        {
            if (!sprite) throw new InvalidDataException("Missing original map sprite: " + name);
            var rect = Rect(name, owner, x, y, width, height);
            var image = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;

            return image;
        }

        Text Label(string name, RectTransform owner, float x, float y, float width, float height, float size)
        {
            var rect = Rect(name, owner, x, y, width, height);
            var label = rect.GetComponent<Text>() ?? rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = Mathf.RoundToInt(size);
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.color = Color.white;
            label.raycastTarget = false;
            var outline = label.GetComponent<Outline>() ?? label.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(1, -1);

            return label;
        }

        Sprite Import(string name, string sourceFolder = "map-native-assets")
        {
            string destination = sourceFolder == "map-star-assets"
                ? commonIcons + name.Replace("MapStarTier", "HeroStarTier") : folder + name;
            File.Copy("../tools/first-battle/fidelity/exact/" + sourceFolder + "/" + name, destination, true);
            AssetDatabase.ImportAsset(destination);
            var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
            importer.textureType = TextureImporterType.Sprite;
            importer.mipmapEnabled = false;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(destination);
        }
    }

    /// <summary>Changes a UI pivot while retaining its authored visible rectangle.</summary>
    private static void SetPivot(RectTransform rect, Vector2 pivot)
    {
        Vector2 offset = pivot - rect.pivot;
        rect.anchoredPosition += Vector2.Scale(offset, rect.rect.size);
        rect.pivot = pivot;
    }

    /// <summary>Evaluates original FairyGUI easing functions selected by recovered native UI transitions.</summary>
    /// <param name="track">Original transition including its declared easing identity.</param>
    /// <param name="progress">Normalized elapsed duration, as used by the original source evaluator.</param>
    /// <returns>The original eased scalar, including back-curve overshoot.</returns>
    internal static float Ease(JToken track, float progress)
    {
        switch ((int)track["ease"])
        {
            case 5: return 1 - (1 - progress) * (1 - progress);
            case 17:
                if (progress == 1)
                    return 1;

                return -(float)Math.Pow(2, -10 * progress) + 1;
            case 19:
                return -((float)Math.Sqrt(1 - progress * progress) - 1);
            case 25:
                return progress * progress * (2.70158f * progress - 1.70158f);
            case 26:
                float shifted = progress - 1;
                return 1 + 2.70158f * shifted * shifted * shifted + 1.70158f * shifted * shifted;
            case 29:
                if (progress < 1f / 2.75f)
                    return 7.5625f * progress * progress;
                if (progress < 2f / 2.75f)
                {
                    progress -= 1.5f / 2.75f;

                    return 7.5625f * progress * progress + .75f;
                }
                if (progress < 2.5f / 2.75f)
                {
                    progress -= 2.25f / 2.75f;

                    return 7.5625f * progress * progress + .9375f;
                }
                progress -= 2.625f / 2.75f;

                return 7.5625f * progress * progress + .984375f;
            case 31:
                var points = track["customEase"];
                Vector2 start = ReadPoint(points[0]["point"]);
                Vector2 control1 = ReadPoint(points[0]["control1"]);
                Vector2 control2 = ReadPoint(points[0]["control2"]);
                Vector2 end = ReadPoint(points[1]["point"]);
                var samples = new Vector2[201];
                for (int index = 0; index <= 200; index++)
                {
                    float middle = index / 200f;
                    float inverse = 1 - middle;
                    samples[index] = inverse * inverse * inverse * start
                        + 3 * inverse * inverse * middle * control1
                        + 3 * inverse * middle * middle * control2 + middle * middle * middle * end;
                }
                samples[0] = Vector2.zero;
                samples[200] = Vector2.one;
                Array.Sort(samples, (first, second) => first.x.CompareTo(second.x));
                int low = 0;
                int high = samples.Length - 1;
                int current = 0;
                while (low != high)
                {
                    current = low + (high - low) / 2;
                    float x = samples[current].x;
                    if (progress == x) break;
                    if (progress > x)
                    {
                        if (low == current) { current = high; break; }
                        low = current;
                    }
                    else
                    {
                        if (high == current) { current = low; break; }
                        high = current;
                    }
                }
                Vector2 first = samples[current];
                Vector2 next = current == samples.Length - 1 ? Vector2.one : samples[current + 1];
                float slope = (next.y - first.y) / (next.x - first.x);
                if (float.IsNaN(slope)) slope = 0;

                return first.y + (progress - first.x) * slope;
            default: throw new InvalidDataException("Unsupported source map ease: " + track["ease"]);
        }
    }

    /// <summary>Reads an original two-coordinate curve control point.</summary>
    private static Vector2 ReadPoint(JToken point)
    {
        return new Vector2((float)point[0], (float)point[1]);
    }
}
