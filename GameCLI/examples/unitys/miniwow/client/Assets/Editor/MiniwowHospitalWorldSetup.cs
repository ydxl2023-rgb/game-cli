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

/// <summary>Binds the original hospital points and shared original health feedback through native authoring.</summary>
[InitializeOnLoad]
public static class MiniwowHospitalWorldSetup
{
    /// <summary>Explicit integrator-owned stopped-Editor request queue.</summary>
    private const string requestPath = "Library/GameCLI/HospitalSystem/world-setup.request";

    /// <summary>Hospital-owned original health controller icon.</summary>
    private const string healthIconPath = "Assets/Data/Widgets/Hospital/Resources/Function_13.png";

    /// <summary>Original HP controller resource, distinct from the inn stamina page.</summary>
    private const string healthIconSource = "../extracted-resources/fairygui/FunctionIcon/FunctionIcon/Function_13.png";

    /// <summary>Registers only the existing Editor update mechanism for explicit native authoring requests.</summary>
    static MiniwowHospitalWorldSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Validates or saves the original patient points and independent health world presentation.</summary>
    /// <param name="dryRun">Whether to inspect all inputs without modifying native assets or the scene.</param>
    /// <returns>Native source and output bindings suitable for retained CLI evidence.</returns>
    public static string Install(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating)
            throw new InvalidOperationException("Hospital world authoring requires the exclusive stopped Editor.");

        string path = (string)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"))
            ["data"]["10002"]["Path"];
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        try
        {
            var nodes = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var home = nodes.Select(node => node.GetComponent<HomeScene>()).Single(item => item);
            var wait = nodes.Single(node => node.name == "HealingWaitPoint");
            var healing = nodes.Single(node => node.name == "HealingPoint");
            var inside = nodes.Single(node => node.name == "InHealingPoint");
            var hospital = nodes.Single(node => node.name == "Hospital_60018");
            var title = hospital.Find("Bubble");
            var canvas = nodes.Select(node => node.GetComponent<Canvas>())
                .Single(item => item && item.name == "PlayerInputCanvas");
            var original = nodes.Select(node => node.GetComponent<HomeInnWorldView>()).Single(item => item);
            var originalFields = new SerializedObject(original);
            var homeFields = new SerializedObject(home);
            foreach (string field in new[]
            {
                "hospitalWaitPoint", "hospitalHealingPoint", "hospitalInHealingPoint", "hospitalView"
            })
                if (homeFields.FindProperty(field) == null)
                    throw new InvalidDataException("The integrated hospital scene field is missing: " + field);

            var speechSource = Read<HomeEquipmentPurchaseCaption>(originalFields, "speechTemplate");
            var moneySource = Read<HomeEquipmentPurchaseCaption>(originalFields, "moneyTemplate");
            var healthSource = Read<HomeEquipmentPurchaseCaption>(originalFields, "recoveryTemplate");
            var moneyClip = Read<AnimationClip>(originalFields, "moneyAnimation");
            var healthClip = Read<AnimationClip>(originalFields, "recoveryAnimation");
            var heroPoints = CaptureHeroPoints(homeFields);
            var player = Read<Transform>(originalFields, "playerPoint");
            if (!title || !File.Exists(healthIconSource) || !moneyClip || !healthClip)
                throw new InvalidDataException("Original hospital feedback dependencies are incomplete.");

            var iconEvidence = JObject.Parse(File.ReadAllText(Path.ChangeExtension(healthIconSource, ".json")));
            if ((string)iconEvidence["ui_url"] != "ui://14pwp6qnnd8u1")
                throw new InvalidDataException("Hospital health feedback must use original MoneyFloatCom Type page 2.");

            var evidence = new JObject
            {
                ["ok"] = true,
                ["dryRun"] = dryRun,
                ["scene"] = path,
                ["sceneGuid"] = AssetDatabase.AssetPathToGUID(path),
                ["wait"] = Point(wait),
                ["healing"] = Point(healing),
                ["interior"] = Point(inside),
                ["hospitalBubble"] = GlobalObjectId.GetGlobalObjectIdSlow(title).ToString(),
                ["sharedOriginalSource"] = "Common/ChatCom and Common/MoneyFloatCom, same original controller",
                ["healthControllerPage"] = 2,
                ["healthIconSource"] = healthIconSource,
                ["healthIconUrl"] = (string)iconEvidence["ui_url"],
                ["goldAnimation"] = AssetDatabase.GetAssetPath(moneyClip),
                ["healthAnimation"] = AssetDatabase.GetAssetPath(healthClip),
                ["healthAnimationSeconds"] = healthClip.length,
                ["heroIds"] = new JArray(heroPoints.Select(item => item.Key)),
                ["innPresentationRetained"] = GlobalObjectId.GetGlobalObjectIdSlow(original).ToString()
            };

            if (dryRun)
                return evidence.ToString();

            var sprite = ImportHealthIcon();
            var root = canvas.transform.Find("HospitalWorldPresentation") as RectTransform;
            if (!root)
            {
                var node = new GameObject("HospitalWorldPresentation", typeof(RectTransform));
                root = node.GetComponent<RectTransform>();
                root.SetParent(canvas.transform, false);
            }
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.pivot = new Vector2(.5f, .5f);
            var view = root.GetComponent<HomeHospitalWorldView>();
            if (!view)
                view = root.gameObject.AddComponent<HomeHospitalWorldView>();

            var speech = CloneTemplate(root, speechSource, "OriginalHospitalChat");
            MiniwowInnSystemSetup.ConfigureChat((RectTransform)speech.transform);
            var money = CloneTemplate(root, moneySource, "OriginalHospitalIncome");
            var health = CloneTemplate(root, healthSource, "OriginalHospitalHealth");
            MiniwowInnSystemSetup.ConfigureMount((RectTransform)money.transform);
            MiniwowInnSystemSetup.ConfigureMount((RectTransform)health.transform);
            var healthLoader = health.GetComponentsInChildren<Image>(true).Single(image => image.name == "n6");
            healthLoader.sprite = sprite;
            MiniwowInnSystemSetup.ConfigureWorldLayer(view, canvas);
            var fields = new SerializedObject(view);
            Set(fields, "sceneCamera", homeFields.FindProperty("sceneCamera").objectReferenceValue);
            Set(fields, "speechTemplate", speech);
            Set(fields, "moneyTemplate", money);
            Set(fields, "moneyAnimation", moneyClip);
            Set(fields, "recoveryTemplate", health);
            Set(fields, "recoveryAnimation", healthClip);
            Set(fields, "hospitalTitlePoint", title);
            Set(fields, "playerPoint", player);
            BindHeroPoints(fields, heroPoints);
            fields.ApplyModifiedPropertiesWithoutUndo();
            Set(homeFields, "hospitalWaitPoint", wait);
            Set(homeFields, "hospitalHealingPoint", healing);
            Set(homeFields, "hospitalInHealingPoint", inside);
            Set(homeFields, "hospitalView", view);
            var worldFeedback = homeFields.FindProperty("worldFeedback");

            Object[] feedbackOwners = new Object[]
            {
                view,
                homeFields.FindProperty("innView").objectReferenceValue,
                homeFields.FindProperty("purchaseView").objectReferenceValue
            };

            worldFeedback.arraySize = feedbackOwners.Length;
            for (int index = 0; index < feedbackOwners.Length; index++)
            {
                var owner = ((Component)feedbackOwners[index]).gameObject;
                worldFeedback.GetArrayElementAtIndex(index).objectReferenceValue = ConfigureWorldVisibility(owner);
            }

            homeFields.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            evidence["healthIconGuid"] = AssetDatabase.AssetPathToGUID(healthIconPath);
            evidence["view"] = GlobalObjectId.GetGlobalObjectIdSlow(view).ToString();
            evidence["worldFeedbackGroups"] = new JArray(Enumerable.Range(0, worldFeedback.arraySize)
                .Select(index => GlobalObjectId.GetGlobalObjectIdSlow(
                    worldFeedback.GetArrayElementAtIndex(index).objectReferenceValue).ToString()));

            return evidence.ToString();
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Repairs only the hospital feedback projection without rebuilding the scene templates.</summary>
    /// <param name="dryRun">Whether to return native bindings without saving the scene.</param>
    /// <returns>Preview or save and reload evidence from the shared Home layer checks.</returns>
    public static string WorldLayer(bool dryRun)
    {
        string preview = MiniwowInnSystemSetup.InspectWorldLayer<HomeHospitalWorldView>("world-layer-preview");
        if (dryRun)
            return preview;

        string digest = (string)JObject.Parse(preview)["planSha256"];

        return MiniwowInnSystemSetup.InspectWorldLayer<HomeHospitalWorldView>("world-layer-apply", digest);
    }

    /// <summary>Configures only an existing feedback root, leaving the shared input canvas and joystick untouched.</summary>
    /// <param name="owner">Existing hospital, inn or equipment feedback root.</param>
    /// <returns>The native noninteractive world feedback visibility group.</returns>
    private static CanvasGroup ConfigureWorldVisibility(GameObject owner)
    {
        var group = owner.GetComponent<CanvasGroup>();
        if (!group)
            group = owner.AddComponent<CanvasGroup>();

        group.alpha = 1;
        group.interactable = false;
        group.blocksRaycasts = false;

        return group;
    }

    /// <summary>Consumes an explicit atomic request only while the integrator owns the stopped Editor.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(requestPath) || EditorApplication.isPlayingOrWillChangePlaymode
            || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        var request = JObject.Parse(File.ReadAllText(requestPath));
        File.Delete(requestPath);
        string output = (string)request["resultPath"];
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        try
        {
            bool dryRun = (bool)request["dryRun"];
            string operation = (string)request["operation"];
            if (operation == "world-layer")
                File.WriteAllText(output, WorldLayer(dryRun));
            else if (operation == "result-header")
                File.WriteAllText(output, MiniwowUiAdaptationSetup.ResultHeader(dryRun));
            else if (operation == null || operation == "install")
                File.WriteAllText(output, Install(dryRun));
            else
                throw new InvalidDataException("Unknown native presentation operation: " + operation);
        }
        catch (Exception error)
        {
            var result = new JObject
            {
                ["ok"] = false,
                ["error"] = error.ToString()
            };

            File.WriteAllText(output, result.ToString());
            Debug.LogException(error);
        }
    }

    /// <summary>Imports the reviewed original HP icon while preserving an existing hospital asset GUID.</summary>
    /// <returns>Formally imported original health Sprite.</returns>
    private static Sprite ImportHealthIcon()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(healthIconPath));
        if (File.Exists(healthIconPath)
            && !File.ReadAllBytes(healthIconPath).SequenceEqual(File.ReadAllBytes(healthIconSource)))
            throw new InvalidDataException("An existing hospital health icon differs from its original source.");

        if (!File.Exists(healthIconPath))
            File.Copy(healthIconSource, healthIconPath);

        AssetDatabase.ImportAsset(healthIconPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(healthIconPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(healthIconPath);
    }

    /// <summary>Clones an existing exact original common-component template without modifying its owner.</summary>
    /// <param name="root">Hospital-only presentation root.</param>
    /// <param name="source">Shared original ChatCom or MoneyFloatCom native template.</param>
    /// <param name="name">Stable hospital-owned instance identity.</param>
    /// <returns>Hospital-only clone with the existing serialized Text binding retained.</returns>
    private static HomeEquipmentPurchaseCaption CloneTemplate(Transform root,
        HomeEquipmentPurchaseCaption source, string name)
    {
        var existing = root.Find(name);
        if (existing)
            Object.DestroyImmediate(existing.gameObject);

        var result = Object.Instantiate(source, root, false);
        result.name = name;
        result.gameObject.SetActive(false);

        return result;
    }

    /// <summary>Reads a required serialized dependency from its actual existing component owner.</summary>
    /// <typeparam name="T">Native reference type.</typeparam>
    /// <param name="source">Existing native component fields.</param>
    /// <param name="name">Real serialized member identity.</param>
    /// <returns>Required native reference.</returns>
    private static T Read<T>(SerializedObject source, string name) where T : Object
    {
        var value = source.FindProperty(name).objectReferenceValue as T;
        if (!value)
            throw new InvalidDataException("Original common feedback reference is missing: " + name);

        return value;
    }

    /// <summary>Reads each supported hero's existing Home shape without adding actors.</summary>
    /// <param name="home">Current Home serialized bindings.</param>
    /// <returns>Real hero identities paired with their original model mounts.</returns>
    private static KeyValuePair<int, Transform>[] CaptureHeroPoints(SerializedObject home)
    {
        var recruits = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/RecruitHeroConfig.bytes"))["data"];
        var village = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/VillageSettingConfig.bytes"))
            ["data"]["1"];
        var ids = new List<int> { (int)village["HeroID"] };
        ids.AddRange(recruits.Children<JProperty>().Select(item => int.Parse(item.Name)));
        var actors = home.FindProperty("actors");
        var result = new List<KeyValuePair<int, Transform>>();
        foreach (int heroId in ids.Distinct())
        {
            int actorId = heroId == (int)village["HeroID"] ? (int)village["ActorID"]
                : (int)recruits[heroId.ToString()]["ActorID"];
            ActorShape shape = null;
            for (int index = 0; index < actors.arraySize; index++)
            {
                var actor = actors.GetArrayElementAtIndex(index);
                if (actor.FindPropertyRelative("actorId").intValue == actorId)
                    shape = actor.FindPropertyRelative("shape").objectReferenceValue as ActorShape;
            }
            if (!shape)
                throw new InvalidDataException("A configured hospital patient has no actual Home shape: " + heroId);

            result.Add(new KeyValuePair<int, Transform>(heroId, shape.transform));
        }

        return result.ToArray();
    }

    /// <summary>Binds real hero mounts in a stable corresponding order.</summary>
    /// <param name="target">Hospital world view fields.</param>
    /// <param name="points">Prevalidated actual hero model mounts.</param>
    private static void BindHeroPoints(SerializedObject target, KeyValuePair<int, Transform>[] points)
    {
        var ids = target.FindProperty("heroIds");
        var mounts = target.FindProperty("heroPoints");
        ids.arraySize = points.Length;
        mounts.arraySize = points.Length;
        for (int index = 0; index < points.Length; index++)
        {
            ids.GetArrayElementAtIndex(index).intValue = points[index].Key;
            mounts.GetArrayElementAtIndex(index).objectReferenceValue = points[index].Value;
        }
    }

    /// <summary>Captures the actual original point coordinates and persistent scene identity.</summary>
    /// <param name="point">Original native scene point.</param>
    /// <returns>Retainable native evidence.</returns>
    private static JObject Point(Transform point)
    {
        return new JObject
        {
            ["id"] = GlobalObjectId.GetGlobalObjectIdSlow(point).ToString(),
            ["position"] = new JArray(point.position.x, point.position.y, point.position.z)
        };
    }

    /// <summary>Writes an exact serialized native reference.</summary>
    /// <param name="target">Native component fields.</param>
    /// <param name="name">Actual serialized member identity.</param>
    /// <param name="value">Existing or newly native-authored object.</param>
    private static void Set(SerializedObject target, string name, Object value)
    {
        target.FindProperty(name).objectReferenceValue = value;
    }
}
