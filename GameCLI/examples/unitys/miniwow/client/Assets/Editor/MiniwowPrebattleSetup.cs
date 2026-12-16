using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Binds original opening mounts after formal UnityCLI prefab generation.</summary>
[InitializeOnLoad]
public static class MiniwowPrebattleSetup
{
    /// <summary>Explicit authoring request, independent from historical scene installers.</summary>
    private const string request = "../tools/prebattle-fidelity/install.request";

    /// <summary>Formal opening widget asset.</summary>
    private const string prefabPath = "Assets/Data/Widgets/Opening/UIHomeOpening.prefab";

    /// <summary>Registers edit-time request handling.</summary>
    static MiniwowPrebattleSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Installs new references without replacing existing effects or building models.</summary>
    public static void Install()
    {
        MiniwowOpeningEffectsSetup.Install();
        MiniwowOpeningSetup.BindUI();
        MiniwowOpeningSetup.BindHome();
        BindWidget();
        InstallClearOperation();
        BindScene();
    }

    /// <summary>Composes the formally generated TaskCom subtree without rebuilding the rest of Home.</summary>
    public static void InstallTaskBar()
    {
        const string homePath = "Assets/Data/Widgets/Home/UIHome.prefab";
        var root = PrefabUtility.LoadPrefabContents(homePath);
        var source = PrefabUtility.LoadPrefabContents("Assets/Data/Widgets/Home/TaskBar/UIHomeTaskBar.prefab");
        try
        {
            var old = root.GetComponentsInChildren<Transform>(true).Single(node => node.name == "TaskClick");
            var task = source.transform.Find("TaskClick");
            task.SetParent(old.parent, false);
            var rect = (RectTransform)task;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(0f, 390f);
            rect.sizeDelta = new Vector2(597f, 129f);
            task.SetSiblingIndex(old.GetSiblingIndex());
            UnityEngine.Object.DestroyImmediate(old.gameObject);
            task.Find("TaskChapterPlate").GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
            foreach (var text in task.GetComponentsInChildren<Text>(true))
            {
                text.font = font;
                text.raycastTarget = false;
            }

            foreach (var image in task.GetComponentsInChildren<Image>(true))
                image.raycastTarget = image.transform == task;

            task.GetComponent<Image>().color = Color.clear;
            var binding = new SerializedObject(root.GetComponent<UIHome>());
            binding.FindProperty("taskControl").objectReferenceValue = task.gameObject;
            binding.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, homePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(source);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Processes only explicitly requested authoring outside Play mode.</summary>
    private static void OnUpdate()
    {
        const string taskRequest = "../tools/prebattle-fidelity/taskbar.request";
        if ((!File.Exists(request) && !File.Exists(taskRequest))
            || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        try
        {
            if (File.Exists(taskRequest))
            {
                File.Delete(taskRequest);
                InstallTaskBar();
            }
            else
            {
                string operation = File.ReadAllText(request).Trim();
                File.Delete(request);
                if (operation == "smoke")
                    InstallClearingEffect();
                else if (operation == "clear")
                    InstallClearOperation();
                else if (operation == "widget")
                    BindWidget();
                else
                    Install();
            }

            File.WriteAllText("../tools/prebattle-fidelity/install-result.json", "{\"ok\":true}");
        }
        catch (Exception exception)
        {
            File.WriteAllText("../tools/prebattle-fidelity/install-result.json",
                JsonConvert.SerializeObject(new { ok = false, error = exception.ToString() }));
            Debug.LogException(exception);
        }
    }

    /// <summary>Imports and binds only the original construction effect.</summary>
    private static void InstallClearingEffect()
    {
        MiniwowOpeningEffectsSetup.InstallSource("../tools/prebattle-fidelity/smoke-source.json");
        const string path = "Assets/Data/Scenes/Home/Opening/Recovered/e_jianzhu_jiesuo_priest_smoke_1.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Data/Scenes/Home/Opening/Recovered/Construction.controller");
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        var configuration = JsonConvert.DeserializeObject<Config.SceneConfig>(
            File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"));
        string scenePath = configuration.data[Config.Excel.SCENE_HOME].Path;
        var scene = SceneManager.GetSceneByPath(scenePath);
        bool opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

        try
        {
            var opening = scene.GetRootGameObjects()
                .SelectMany(item => item.GetComponentsInChildren<HomeOpeningScene>(true)).Single();
            var binding = new SerializedObject(opening);
            MiniwowOpeningEffectsSetup.BindClearing(opening.transform, binding);
            binding.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Composes the original dry-operation bubble without replacing the opening page.</summary>
    private static void InstallClearOperation()
    {
        MiniwowOpeningEffectsSetup.InstallSource("../tools/prebattle-fidelity/arrow-source.json");
        const string arrowPath = "Assets/Data/Scenes/Home/Opening/Recovered/e_ui_jiantou_1.prefab";
        var effect = PrefabUtility.LoadPrefabContents(arrowPath);
        try
        {
            var animator = effect.transform.Find("Effect/ui").gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Data/Widgets/Opening/Opening/GuideArrow.controller");
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            PrefabUtility.SaveAsPrefabAsset(effect, arrowPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(effect);
        }

        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        var source = PrefabUtility.LoadPrefabContents("Assets/Data/Widgets/Opening/Opening/UIClearOperation.prefab");
        try
        {
            var operation = root.GetComponentsInChildren<Transform>(true)
                .Single(node => node.name == "RescueVisible");
            var old = operation.Find("DryOperation");
            if (old)
                UnityEngine.Object.DestroyImmediate(old.gameObject);

            var dry = (RectTransform)source.transform.Find("DryOperation");
            dry.SetParent(operation, false);
            dry.anchorMin = new Vector2(0.5f, 1f);
            dry.anchorMax = dry.anchorMin;
            dry.pivot = new Vector2(0.5f, 0f);
            dry.anchoredPosition = Vector2.zero;
            dry.sizeDelta = new Vector2(117f, 124.5f);
            var hint = (RectTransform)dry.Find("ClearHint");
            hint.anchorMin = new Vector2(0.5f, 0f);
            hint.anchorMax = hint.anchorMin;
            hint.pivot = new Vector2(1f, 0.45f);
            var label = hint.GetComponentInChildren<Text>();
            label.color = new Color32(48, 23, 8, 255);
            foreach (var text in dry.GetComponentsInChildren<Text>())
                text.font = AssetDatabase.LoadAssetAtPath<Font>(
                    "Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");

            var arrowObject = dry.Find("OperationArrow").gameObject;
            var placeholder = arrowObject.GetComponent<Image>();
            if (placeholder)
                UnityEngine.Object.DestroyImmediate(placeholder);

            const string surfaceMaterialPath = "Assets/Data/Widgets/Opening/Opening/GuideArrowSurface.mat";
            var surfaceMaterial = AssetDatabase.LoadAssetAtPath<Material>(surfaceMaterialPath);
            if (!surfaceMaterial)
            {
                surfaceMaterial = new Material(Shader.Find("Spine/SkeletonGraphic"));
                AssetDatabase.CreateAsset(surfaceMaterial, surfaceMaterialPath);
            }

            var arrow = arrowObject.AddComponent<OperationArrowRenderer>();
            arrowObject.GetComponent<RawImage>().material = surfaceMaterial;
            var arrowFields = new SerializedObject(arrow);
            arrowFields.FindProperty("effectPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Scenes/Home/Opening/Recovered/e_ui_jiantou_1.prefab");
            arrowFields.ApplyModifiedPropertiesWithoutUndo();
            foreach (var graphic in dry.GetComponentsInChildren<Graphic>())
                graphic.raycastTarget = graphic.GetComponent<Button>();

            var fields = new SerializedObject(root.GetComponent<UIHomeOpening>());
            fields.FindProperty("dryOperation").objectReferenceValue = dry.gameObject;
            fields.FindProperty("waterOperation").objectReferenceValue = operation.Find("RescueClick").gameObject;
            fields.FindProperty("operationHint").objectReferenceValue = hint;
            fields.ApplyModifiedPropertiesWithoutUndo();
            dry.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
            PrefabUtility.UnloadPrefabContents(source);
        }
    }

    /// <summary>Binds pooled icons, original portraits and world-space bubble rectangles.</summary>
    private static void BindWidget()
    {
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var nodes = root.GetComponentsInChildren<Transform>(true).ToDictionary(node => node.name);
            var binding = new SerializedObject(root.GetComponent<UIHomeOpening>());
            BindPortrait(binding, "priestWater", "conversation_priest_2");
            BindPortrait(binding, "priest", "conversation_priest");
            BindPortrait(binding, "merchant", "conversation_auction_2");
            BindPortrait(binding, "hotelOwner", "conversation_hotel_2");
            BindPortrait(binding, "garen", "conversation_hero_20025_2");
            binding.FindProperty("resourceBubble").objectReferenceValue = nodes["ObjectiveVisible"];
            binding.FindProperty("operationBubble").objectReferenceValue = nodes["RescueVisible"];
            binding.FindProperty("waterIcon").objectReferenceValue = nodes["WaterIcon"].gameObject;
            binding.FindProperty("resourceButton").objectReferenceValue = nodes["ResourceClick"].GetComponent<Button>();
            binding.FindProperty("operationWater").objectReferenceValue = nodes["RescueWater"].gameObject;
            binding.FindProperty("characterInterval").floatValue = 0.05f;
            binding.FindProperty("dialogueInputDelay").floatValue = 0.3f;
            binding.FindProperty("dialogueArrow").objectReferenceValue = nodes["DialogueArrow"].gameObject;
            binding.FindProperty("countdownBubble").objectReferenceValue = nodes["CountdownVisible"];
            var countdownFill = nodes["CountdownFill"].GetComponent<Image>();
            countdownFill.type = Image.Type.Filled;
            countdownFill.fillMethod = Image.FillMethod.Horizontal;
            countdownFill.fillOrigin = 0;
            binding.FindProperty("countdownFill").objectReferenceValue = countdownFill;
            binding.FindProperty("continueButton").objectReferenceValue = nodes["ContinueClick"].GetComponent<Button>();
            var icons = binding.FindProperty("resourceIcons");
            icons.arraySize = 5;
            for (int index = 0; index < icons.arraySize; index++)
            {
                var icon = (RectTransform)nodes["ResourceFly" + index];
                Center(icon, new Vector2(0.5f, 0.5f));
                icons.GetArrayElementAtIndex(index).objectReferenceValue = icon;
                icon.gameObject.SetActive(false);
            }

            Center((RectTransform)nodes["ObjectiveVisible"], new Vector2(0.48f, 0f));
            Center((RectTransform)nodes["RescueVisible"], new Vector2(0.5f, 1f));
            Center((RectTransform)nodes["CountdownVisible"], new Vector2(0.5f, 0.5f));
            nodes["CountdownVisible"].gameObject.SetActive(false);
            nodes["ContinueClick"].GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);
            var speaker = nodes["Speaker"].GetComponent<Text>();
            speaker.color = new Color32(255, 245, 228, 255);
            speaker.alignment = TextAnchor.MiddleCenter;
            speaker.fontSize = 48;
            speaker.font = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");

            var dialogue = nodes["Dialogue"].GetComponent<Text>();
            dialogue.color = new Color32(39, 19, 12, 255);
            dialogue.alignment = TextAnchor.UpperLeft;
            dialogue.fontSize = 39;

            var background = (RectTransform)nodes["ResourceBackground"];
            background.anchorMin = new Vector2(0f, 1f);
            background.anchorMax = background.anchorMin;
            background.pivot = new Vector2(0.16f, 0f);
            background.anchoredPosition = new Vector2(40.8f + 117.6f * 0.16f, -133.2f);
            background.localScale = Vector3.one * 0.9f;
            background.localRotation = Quaternion.Euler(0f, 0f, 30f);
            nodes["ResourceClick"].GetComponent<Image>().color = Color.clear;

            nodes["Portrait"].GetComponent<Image>().preserveAspect = true;
            nodes["WaterCount"].GetComponent<Text>().verticalOverflow = VerticalWrapMode.Overflow;
            nodes["WaterCount"].GetComponent<Text>().fontSize = 28;
            nodes["RescueCost"].GetComponent<Text>().verticalOverflow = VerticalWrapMode.Overflow;
            binding.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Imports the exact FullBody variant referenced by the original conversation table.</summary>
    /// <param name="binding">Opening widget serialized references.</param>
    /// <param name="field">Portrait reference on the widget.</param>
    /// <param name="name">Recovered original asset name.</param>
    private static void BindPortrait(SerializedObject binding, string field, string name)
    {
        string path = "Assets/Data/Widgets/Opening/Opening/" + name + ".png";
        File.Copy("../extracted-resources/assets/data/ui/fullbody/" + name + ".png", path, true);
        AssetDatabase.ImportAsset(path);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
        binding.FindProperty(field).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>Changes only root anchoring while preserving the authored child layout.</summary>
    /// <param name="rect">World-projected root.</param>
    /// <param name="pivot">Original mount pivot.</param>
    private static void Center(RectTransform rect, Vector2 pivot)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = pivot;
        rect.anchoredPosition = Vector2.zero;
    }

    /// <summary>Restores original building operation offsets and well mount references.</summary>
    private static void BindScene()
    {
        var configuration = JsonConvert.DeserializeObject<Config.SceneConfig>(
            File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"));
        string path = configuration.data[Config.Excel.SCENE_HOME].Path;
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        try
        {
            var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true));
            var opening = nodes.Select(node => node.GetComponent<HomeOpeningScene>()).Single(component => component);
            var binding = new SerializedObject(opening);
            MiniwowOpeningEffectsSetup.Bind(opening.transform, binding);
            BindResidents(opening, binding);
            BindGuideRoute(nodes, binding);
            binding.FindProperty("wellBubble").objectReferenceValue = nodes.Single(node => node.name == "Tax_60020")
                .Find("Bubble");

            string[] buildings = { "AuctionHouse_60019", "Hotel_60017", "Hospital_60018",
                "Hospital_60018", "Hospital_60018" };

            Vector3[] offsets = { new Vector3(2.92f, 0.5f, -0.53f), new Vector3(0f, 0.5f, -4.38f),
                new Vector3(-3.66f, 0.5f, 0f), Vector3.zero, Vector3.zero };

            var mounts = binding.FindProperty("operationBubbles");
            mounts.arraySize = buildings.Length;
            for (int index = 0; index < buildings.Length; index++)
            {
                var building = nodes.Single(node => node.name == buildings[index]);
                var parent = building.Find(index < 3 ? "Bubble" : "PeopleBubble");
                string name = "OpeningOperation" + index;
                var mount = parent.Find(name);
                if (!mount)
                {
                    mount = new GameObject(name).transform;
                    mount.SetParent(parent, false);
                }

                mount.position = parent.position + offsets[index];
                mounts.GetArrayElementAtIndex(index).objectReferenceValue = mount;
            }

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

    /// <summary>Retains independent rescue visibility while delaying ordinary village residents.</summary>
    /// <param name="opening">Home opening scene owner.</param>
    /// <param name="binding">Serialized opening presentation references.</param>
    private static void BindResidents(HomeOpeningScene opening, SerializedObject binding)
    {
        var scene = new SerializedObject(opening.GetComponent<HomeScene>());
        var residents = scene.FindProperty("npcSelections");
        var targets = binding.FindProperty("villageResidents");
        targets.arraySize = 0;
        for (int index = 0; index < residents.arraySize; index++)
        {
            var resident = residents.GetArrayElementAtIndex(index);
            int building = resident.FindPropertyRelative("buildingId").intValue;
            if (building == 60017 || building == 60019)
                continue;

            int target = targets.arraySize++;
            targets.GetArrayElementAtIndex(target).objectReferenceValue =
                resident.FindPropertyRelative("occupant").objectReferenceValue;
        }

        var keeper = opening.gameObject.scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Single(node => node.name == "NPC_doghouse");
        MiniwowRecruitSetup.BindKeeperVisibility(targets, keeper.gameObject);
    }

    /// <summary>Converts the former marker to the recovered original navigation-line component.</summary>
    /// <param name="nodes">Scene-owned transforms available only during authoring.</param>
    /// <param name="binding">Opening scene references being authored.</param>
    private static void BindGuideRoute(System.Collections.Generic.IEnumerable<Transform> nodes,
        SerializedObject binding)
    {
        var target = nodes.Single(node => node.name == "Destination" || node.name == "OpeningGuideRoute");
        target.name = "OpeningGuideRoute";
        target.position = Vector3.zero;
        var line = target.GetComponent<LineRenderer>();
        var source = JObject.Parse(File.ReadAllText(
            "../extracted-resources/assets/data/models/ui/navigation/line.mat.json"));
        var properties = source["m_SavedProperties"];
        var color = properties["m_Colors"].Single(item => (string)item[0] == "_Color")[1];
        const string path = "Assets/Data/Scenes/Home/Opening/NavigationLine.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Miniwow/NavigationLine"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetColor("_Color", new Color((float)color["r"], (float)color["g"],
            (float)color["b"], (float)color["a"]));
        foreach (string name in new[] { "_Step", "_Length" })
            material.SetFloat(name, (float)properties["m_Floats"].Single(item => (string)item[0] == name)[1]);

        material.renderQueue = (int)source["m_CustomRenderQueue"];
        EditorUtility.SetDirty(material);
        line.sharedMaterial = material;
        line.useWorldSpace = true;
        line.loop = false;
        line.widthMultiplier = 0.16129169f;
        line.widthCurve = AnimationCurve.Constant(0f, 1f, 1f);
        line.startColor = Color.white;
        line.endColor = Color.white;
        line.textureMode = (LineTextureMode)4;
        line.alignment = LineAlignment.View;
        line.positionCount = 0;
        target.gameObject.SetActive(false);
        binding.FindProperty("guideRoute").objectReferenceValue = line;
        AssetDatabase.SaveAssets();
    }
}
