using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Authors the original dungeon map and existing-framework village hero projections.</summary>
[InitializeOnLoad]
public static class MiniwowDungeonTaxSetup
{
    /// <summary>Explicit integration-owned native authoring request.</summary>
    private const string requestPath = "Library/GameCLI/NextCapabilityBatch/dungeon-setup.request";

    /// <summary>Original map production input with verified source identities.</summary>
    private const string sourcePath = "../tools/dungeon-tax-batch/map-source.json";

    /// <summary>Stable battle asset folder shared with the already installed original skins.</summary>
    private const string folder = "Assets/Data/Scenes/FirstBattle/";

    /// <summary>Registers native work without changing assets on domain reload.</summary>
    static MiniwowDungeonTaxSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Reads the original camp anchors before the product Excel records new hero positions.</summary>
    /// <returns>Actual original scene anchors in world coordinates.</returns>
    public static string ExportHeroProjection()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        string path = ScenePath();
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var home = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<HomeScene>(true)).Single();
            var field = new SerializedObject(home).FindProperty("gatheringPoints");
            var points = new JArray();
            for (int index = 0; index < field.arraySize; index++)
            {
                var anchor = (Transform)field.GetArrayElementAtIndex(index).objectReferenceValue;
                points.Add(new JObject
                {
                    ["path"] = AnimationUtility.CalculateTransformPath(anchor, null),
                    ["position"] = new JArray(anchor.position.x, anchor.position.y, anchor.position.z)
                });
            }
            var rest = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Single(node => node.name == "RestPoint");
            points.Add(new JObject
            {
                ["path"] = AnimationUtility.CalculateTransformPath(rest, null),
                ["position"] = new JArray(rest.position.x, rest.position.y, rest.position.z)
            });
            File.WriteAllText("../tools/dungeon-tax-batch/hero-projection-source.json", points.ToString());

            return points.ToString();
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Validates or authors the selected original map using native meshes and preserved shared references.</summary>
    /// <param name="dryRun">Whether to validate only.</param>
    /// <param name="target">Explicit native random-map output.</param>
    /// <param name="pagePath">Explicit native fight-page output; defaults to the existing production page.</param>
    /// <param name="baseRoomPath">Verified native base room copied before applying original random-map geometry.</param>
    /// <returns>The original node and mesh count and resulting prefab GUID.</returns>
    public static string InstallMap(bool dryRun,
        string target = "Assets/Data/Scenes/FirstBattle/map_11.prefab",
        string pagePath = "Assets/Data/Widgets/Battle/UIFight.prefab",
        string baseRoomPath = "Assets/Data/Scenes/FirstBattle/map_0.prefab")
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Dungeon authoring requires exclusive edit mode.");

        MiniwowAndroidBuildSetup.RequireIdentity();
        var source = JObject.Parse(File.ReadAllText(sourcePath));
        if (source["nodes"].Count() != 13 || source["meshes"].Count() != 4)
            throw new InvalidDataException("The selected original dungeon requires thirteen nodes and four meshes.");
        if (dryRun)
            return new JObject { ["ok"] = true, ["dryRun"] = true, ["nodes"] = 13, ["meshes"] = 4 }.ToString();

        string texturePath = folder + "rm5.png";
        if (!File.Exists(texturePath))
            File.Copy("../" + (string)source["texture"]["path"], texturePath);
        AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.SaveAndReimport();
        string materialPath = folder + "DungeonBattle9.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (!material)
        {
            material = new Material(Shader.Find("Miniwow/SourceMapUnlit"));
            AssetDatabase.CreateAsset(material, materialPath);
        }
        var original = source["material"];
        foreach (var pair in original["m_SavedProperties"]["m_Floats"])
            if (material.HasProperty((string)pair[0]))
                material.SetFloat((string)pair[0], (float)pair[1]);
        foreach (var pair in original["m_SavedProperties"]["m_Colors"])
            if (material.HasProperty((string)pair[0]))
            {
                var value = pair[1];
                material.SetColor((string)pair[0], new Color((float)value["r"], (float)value["g"],
                    (float)value["b"], (float)value["a"]));
            }
        material.shaderKeywords = original["m_ValidKeywords"].Select(value => (string)value).ToArray();
        material.renderQueue = (int)original["m_CustomRenderQueue"];
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetTextureScale("_BaseMap", Vector2.one);
        material.SetTextureOffset("_BaseMap", Vector2.zero);
        material.SetFloat("_CaptureAlphaSrc", material.GetFloat("_SrcColorBlend"));
        material.SetFloat("_CaptureAlphaDst", material.GetFloat("_DstColorBlend"));
        EditorUtility.SetDirty(material);
        var meshes = new Dictionary<string, Mesh>();
        foreach (var row in source["meshes"])
        {
            string path = folder + "Dungeon" + (string)row["name"] + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                mesh = new Mesh { name = (string)row["name"] };
                mesh.vertices = row["vertices"].Select(value => new Vector3((float)value[0], (float)value[1], (float)value[2])).ToArray();
                mesh.uv = row["uv"].Select(value => new Vector2((float)value[0], (float)value[1])).ToArray();
                mesh.triangles = row["triangles"].Select(value => (int)value).ToArray();
                mesh.RecalculateBounds();
                mesh.RecalculateNormals();
                AssetDatabase.CreateAsset(mesh, path);
            }
            meshes.Add((string)row["id"], mesh);
        }
        if (!File.Exists(target) && !AssetDatabase.CopyAsset(baseRoomPath, target))
            throw new IOException("Could not preserve the existing lane framework while creating map_11.");
        var root = PrefabUtility.LoadPrefabContents(target);
        try
        {
            root.name = "map_11";
            var fields = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>());
            var previous = (Transform)fields.FindProperty("rooms").objectReferenceValue;
            UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var nodes = new Dictionary<string, Transform> { ["/map_11"] = root.transform };
            foreach (var node in source["nodes"].Skip(1))
            {
                string path = (string)node["path"];
                int slash = path.LastIndexOf('/');
                var transform = new GameObject(path.Substring(slash + 1)).transform;
                transform.SetParent(nodes[path.Substring(0, slash)], false);
                transform.localPosition = Vector(node["position"]);
                transform.localScale = Vector(node["scale"]);
                var rotation = node["rotation"];
                transform.localRotation = new Quaternion((float)rotation["x"], (float)rotation["y"],
                    (float)rotation["z"], (float)rotation["w"]);
                nodes.Add(path, transform);
                var filter = node["components"].FirstOrDefault(component => (string)component["type"] == "MeshFilter");
                if (filter == null)
                    continue;

                transform.gameObject.AddComponent<MeshFilter>().sharedMesh = meshes[(string)filter["mesh"]["pathId"]];
                var renderer = transform.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                var state = node["components"].Single(component => (string)component["type"] == "MeshRenderer")["renderState"];
                // GroupBattleController.PreLoad moves zero-order room layers behind both actor rows.
                int order = (int)state["m_SortingOrder"];
                renderer.sortingOrder = order == 0 ? -100 : order;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            fields.FindProperty("rooms").objectReferenceValue = nodes["/map_11/rooms"];
            var parallax = fields.FindProperty("parallax");
            parallax.arraySize = 3;
            for (int index = 0; index < 3; index++)
                parallax.GetArrayElementAtIndex(index).objectReferenceValue = nodes["/map_11/rooms/" + index];
            foreach (var alias in source["aliases"])
            {
                Alias(fields, "monsterIds", new[] { "monsterModels" }, (int)alias["id"], (int)alias["alias"]);
                Alias(fields, "nativeModelIds", new[] { "nativeMeshPositions", "nativeMeshScales", "nativeMeshRotations",
                    "nativeMeshOrders", "legacyColumns", "legacyElites", "legacyBosses" }, (int)alias["id"], (int)alias["alias"]);
                Alias(fields, "textModelIds", new[] { "textPoints", "buffPoints", "footPoints" }, (int)alias["id"], (int)alias["alias"]);
            }
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, target);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        var page = PrefabUtility.LoadPrefabContents(pagePath);
        try
        {
            var binding = new SerializedObject(page.GetComponent<UIFight>());
            binding.FindProperty("randomRoom").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(target).GetComponent<BattleLaneView>();
            binding.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(page, pagePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(page);
        }
        AssetDatabase.SaveAssets();

        return new JObject { ["ok"] = true, ["nodes"] = 13, ["meshes"] = 4,
            ["prefabGuid"] = AssetDatabase.AssetPathToGUID(target) }.ToString();
    }

    /// <summary>Creates actual owned-hero projections while preserving all existing village actors.</summary>
    /// <param name="dryRun">Whether to inspect the source bindings without writing.</param>
    /// <returns>The native scene actor identities.</returns>
    public static string InstallActors(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var rows = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/RecruitHeroConfig.bytes"))["data"];
        var scene = EditorSceneManager.OpenScene(ScenePath(), OpenSceneMode.Additive);
        try
        {
            var home = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<HomeScene>(true)).Single();
            var fields = new SerializedObject(home);
            var actors = fields.FindProperty("actors");
            var camera = (Camera)fields.FindProperty("sceneCamera").objectReferenceValue;
            var shapes = new List<ActorShape>();
            foreach (var property in ((JObject)rows).Properties())
            {
                var row = property.Value;
                int id = (int)row["ActorID"];
                if (id == 0)
                    continue;

                var existing = home.transform.Find("RecruitHero" + (int)row["ID"]);
                if (dryRun)
                    continue;

                var root = existing ? existing.gameObject : new GameObject("RecruitHero" + (int)row["ID"]);
                root.transform.SetParent(home.transform, false);
                if (id >= 9)
                    root.transform.position = new Vector3((float)row["EndX"], (float)row["EndY"], (float)row["EndZ"]);
                var visual = root.transform.Find("Visual");
                if (!visual)
                {
                    visual = new GameObject("Visual").transform;
                    visual.SetParent(root.transform, false);
                    visual.rotation = Quaternion.Euler(30f, -135f, 0f);
                    visual.localScale = Vector3.one * 1.65f;
                }
                var skeleton = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>((string)row["SkeletonPath"]);
                if (!skeleton)
                    throw new InvalidDataException("The original owned-hero skeleton is missing.");
                var animation = visual.GetComponent<SkeletonAnimation>();
                if (!animation)
                    animation = SkeletonAnimation.AddToGameObject(visual.gameObject, skeleton);
                var shape = root.GetComponent<ActorShape>();
                if (!shape)
                    shape = root.AddComponent<ActorShape>();
                var binding = new SerializedObject(shape);
                binding.FindProperty("animationView").objectReferenceValue = animation;
                binding.FindProperty("sceneCamera").objectReferenceValue = camera;
                binding.FindProperty("walkAnimation").stringValue = ActorAnimationNames.walk;
                binding.ApplyModifiedPropertiesWithoutUndo();
                shapes.Add(shape);
                int index = -1;
                for (int candidate = 0; candidate < actors.arraySize; candidate++)
                    if (actors.GetArrayElementAtIndex(candidate).FindPropertyRelative("actorId").intValue == id)
                        index = candidate;
                if (index < 0)
                    index = actors.arraySize++;
                var actor = actors.GetArrayElementAtIndex(index);
                actor.FindPropertyRelative("actorId").intValue = id;
                actor.FindPropertyRelative("configId").intValue = (int)row["ID"];
                actor.FindPropertyRelative("destinationId").intValue = 0;
                actor.FindPropertyRelative("moveSpeed").floatValue = 3.2f;
                actor.FindPropertyRelative("shape").objectReferenceValue = shape;
                actor.FindPropertyRelative("route").arraySize = 1;
                actor.FindPropertyRelative("route").GetArrayElementAtIndex(0).objectReferenceValue = root.transform;
            }
            if (!dryRun)
            {
                fields.ApplyModifiedPropertiesWithoutUndo();
                var presentation = new SerializedObject(home.GetComponent<HomeRecruitScene>());
                var recruits = presentation.FindProperty("recruits");
                recruits.arraySize = shapes.Count;
                for (int index = 0; index < shapes.Count; index++)
                    recruits.GetArrayElementAtIndex(index).objectReferenceValue = shapes[index];
                presentation.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            return new JObject { ["ok"] = true, ["dryRun"] = dryRun, ["actors"] = actors.arraySize }.ToString();
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Processes the explicit edit-mode request through the existing integration queue pattern.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(requestPath) || EditorApplication.isPlayingOrWillChangePlaymode
            || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        var request = JObject.Parse(File.ReadAllText(requestPath));
        File.Delete(requestPath);
        string resultPath = (string)request["resultPath"];
        try
        {
            string operation = (string)request["operation"];
            bool dryRun = (bool?)request["dryRun"] ?? true;
            string result = operation == "projection" ? ExportHeroProjection()
                : operation == "map" ? InstallMap(dryRun)
                : operation == "idle-inspect" ? MiniwowIdleSetup.Inspect()
                : operation == "idle-preview" ? MiniwowIdleSetup.Preview()
                : operation == "idle-apply" ? MiniwowIdleSetup.Apply()
                : operation == "tax-preview" ? MiniwowTaxSetup.Preview()
                : operation == "tax-import" ? MiniwowTaxSetup.ImportAssets()
                : operation == "tax-bind" ? MiniwowTaxSetup.BindScene()
                : operation == "tax-apply" ? MiniwowTaxSetup.Apply() : InstallActors(dryRun);
            File.WriteAllText(resultPath, new JObject { ["ok"] = true, ["operation"] = operation,
                ["dryRun"] = dryRun, ["result"] = JToken.Parse(result) }.ToString());
        }
        catch (Exception exception)
        {
            File.WriteAllText(resultPath, new JObject { ["ok"] = false, ["error"] = exception.ToString() }.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Copies installed exact-model resource entries to newly registered original identities.</summary>
    internal static void Alias(SerializedObject data, string keyName, string[] names, int id, int original)
    {
        var keys = data.FindProperty(keyName);
        int from = -1;
        int target = -1;
        for (int index = 0; index < keys.arraySize; index++)
        {
            if (keys.GetArrayElementAtIndex(index).intValue == original)
                from = index;
            if (keys.GetArrayElementAtIndex(index).intValue == id)
                target = index;
        }
        if (from < 0)
            throw new InvalidDataException("Original shared model identity is unavailable.");
        if (target < 0)
            target = keys.arraySize++;
        keys.GetArrayElementAtIndex(target).intValue = id;
        foreach (string name in names)
        {
            var array = data.FindProperty(name);
            array.arraySize = keys.arraySize;
            var source = array.GetArrayElementAtIndex(from);
            var value = array.GetArrayElementAtIndex(target);
            switch (value.propertyType)
            {
                case SerializedPropertyType.Integer: value.intValue = source.intValue; break;
                case SerializedPropertyType.Boolean: value.boolValue = source.boolValue; break;
                case SerializedPropertyType.Vector3: value.vector3Value = source.vector3Value; break;
                case SerializedPropertyType.Quaternion: value.quaternionValue = source.quaternionValue; break;
                case SerializedPropertyType.ObjectReference: value.objectReferenceValue = source.objectReferenceValue; break;
                default: throw new InvalidDataException("Unsupported original model mapping.");
            }
        }
    }

    /// <summary>Reads an original serialized coordinate without changing its orientation.</summary>
    private static Vector3 Vector(JToken value)
    {
        return new Vector3((float)value["x"], (float)value["y"], (float)value["z"]);
    }

    /// <summary>Uses the same product scene table as the runtime.</summary>
    private static string ScenePath()
    {
        return (string)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"))["data"]["10002"]["Path"];
    }

    /// <summary>Uses the same production operation on concrete battle component bindings.</summary>
    internal static void Alias(MiniwowBattleAuthoring data, string keyName, string[] names, int id, int original)
    {
        var keys = data.FindProperty(keyName);
        int from = -1;
        int target = -1;
        for (int index = 0; index < keys.arraySize; index++)
        {
            if (keys.GetArrayElementAtIndex(index).intValue == original)
                from = index;
            if (keys.GetArrayElementAtIndex(index).intValue == id)
                target = index;
        }
        if (from < 0)
            throw new InvalidDataException("Original shared model identity is unavailable.");
        if (target < 0)
            target = keys.arraySize++;
        keys.GetArrayElementAtIndex(target).intValue = id;
        foreach (string name in names)
        {
            var array = data.FindProperty(name);
            array.arraySize = keys.arraySize;
            var source = array.GetArrayElementAtIndex(from);
            var value = array.GetArrayElementAtIndex(target);
            switch (value.propertyType)
            {
                case SerializedPropertyType.Integer: value.intValue = source.intValue; break;
                case SerializedPropertyType.Boolean: value.boolValue = source.boolValue; break;
                case SerializedPropertyType.Vector3: value.vector3Value = source.vector3Value; break;
                case SerializedPropertyType.Quaternion: value.quaternionValue = source.quaternionValue; break;
                case SerializedPropertyType.ObjectReference: value.objectReferenceValue = source.objectReferenceValue; break;
                default: throw new InvalidDataException("Unsupported original model mapping.");
            }
        }
    }
}
