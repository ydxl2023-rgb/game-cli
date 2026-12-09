using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Appends reviewed fixed-stage aliases to existing native battle resource tables.</summary>
[InitializeOnLoad]
public static class MiniwowFixedBattleSetup
{
    /// <summary>Integration-owned original-source evidence.</summary>
    private const string source = "../tools/next-capability-batch/a/source-evidence-fixed-stages.json";

    /// <summary>Existing shared room whose identities must be preserved.</summary>
    private const string roomPath = "Assets/Data/Scenes/FirstBattle/map_0.prefab";

    /// <summary>Existing battle page holding the independent reward icon catalog.</summary>
    private const string pagePath = "Assets/Data/Widgets/Battle/UIFight.prefab";

    /// <summary>Single integration-owned edit-mode request.</summary>
    private const string requestPath = "Library/GameCLI/NextCapabilityBatch/fixed-setup.request";

    /// <summary>Raw result retained for the integration owner.</summary>
    private const string resultPath = "Library/GameCLI/NextCapabilityBatch/fixed-setup.result.json";

    /// <summary>Registers explicit edit-mode work without mutating assets on domain load.</summary>
    static MiniwowFixedBattleSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Imports only the reviewed missing reward icon and keeps the existing horn untouched.</summary>
    /// <param name="dryRun">Whether to inspect without copying or changing import settings.</param>
    /// <returns>Prepared source hashes and native sprite identities.</returns>
    public static string ImportRewards(bool dryRun)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Reward import requires exclusive edit mode.");

        MiniwowAndroidBuildSetup.RequireIdentity();
        var input = (JObject)MiniwowBattleAuthoring.ReadSource(source);
        var rows = new JArray();
        foreach (var reward in input["rewards"])
        {
            string target = (string)reward["destination"];
            string prepared = (string)reward["prepared"];
            if (prepared != null)
            {
                string path = "../" + prepared;
                string expected = (string)reward["preparedSha256"];
                if (Hash(path) != expected || File.Exists(target) && Hash(target) != expected)
                    throw new InvalidOperationException("Reviewed reward PNG changed: " + target);

                if (!dryRun)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    if (!File.Exists(target))
                        File.Copy(path, target);
                    AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(target);
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = false;
                    importer.alphaIsTransparency = true;
                    importer.SaveAndReimport();
                }
            }
            else if (!AssetDatabase.LoadAssetAtPath<Sprite>(target))
                throw new InvalidOperationException("Existing original reward sprite is unavailable: " + target);

            rows.Add(new JObject {
                ["id"] = reward["id"].DeepClone(),
                ["path"] = target,
                ["reused"] = prepared == null,
                ["guid"] = AssetDatabase.AssetPathToGUID(target)
            });
        }

        return new JObject { ["ok"] = true, ["dryRun"] = dryRun, ["sprites"] = rows }.ToString();
    }

    /// <summary>Validates or appends aliases without rebuilding models, rooms or reward cards.</summary>
    /// <param name="dryRun">Whether to validate without changing assets.</param>
    /// <param name="roomPath">Explicit native room output; defaults to the existing production room.</param>
    /// <param name="pagePath">Explicit native fight-page output; defaults to the existing production page.</param>
    /// <returns>Exact source and resulting asset identities.</returns>
    public static string Install(bool dryRun,
        string roomPath = MiniwowFixedBattleSetup.roomPath, string pagePath = MiniwowFixedBattleSetup.pagePath)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Fixed battle installation requires exclusive edit mode.");

        MiniwowAndroidBuildSetup.RequireIdentity();
        var input = (JObject)MiniwowBattleAuthoring.ReadSource(source);
        var roomAsset = AssetDatabase.LoadAssetAtPath<GameObject>(roomPath);
        var pageAsset = AssetDatabase.LoadAssetAtPath<GameObject>(pagePath);
        if (!roomAsset || !pageAsset)
            throw new InvalidOperationException("Existing native battle assets are required.");

        var report = new JObject {
            ["dryRun"] = dryRun,
            ["roomGuid"] = AssetDatabase.AssetPathToGUID(roomPath),
            ["pageGuid"] = AssetDatabase.AssetPathToGUID(pagePath)
        };

        ValidateAliases(new MiniwowBattleAuthoring(roomAsset.GetComponent<BattleLaneView>()), input);
        foreach (var reward in input["rewards"])
        {
            if (!AssetDatabase.LoadAssetAtPath<Sprite>((string)reward["destination"]))
                throw new InvalidOperationException("Import the reviewed original reward sprite first: "
                    + reward["destination"]);
        }
        if (dryRun)
        {
            report["ok"] = true;

            return report.ToString();
        }

        var room = PrefabUtility.LoadPrefabContents(roomPath);
        try
        {
            var data = new MiniwowBattleAuthoring(room.GetComponent<BattleLaneView>());
            foreach (var alias in input["aliases"])
            {
                int id = (int)alias["id"];
                int original = (int)alias["aliasFromModelId"];
                Alias(data, "nativeModelIds", new[] { "nativeMeshPositions", "nativeMeshScales",
                    "nativeMeshRotations", "nativeMeshOrders", "legacyColumns", "legacyElites", "legacyBosses" },
                    id, original);
                Alias(data, "monsterIds", new[] { "monsterModels" }, id, original);
                Alias(data, "textModelIds", new[] { "textPoints", "buffPoints", "footPoints" }, id, original);
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(room, roomPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(room);
        }
        var page = PrefabUtility.LoadPrefabContents(pagePath);
        try
        {
            var data = new MiniwowBattleAuthoring(page.GetComponentInChildren<BattlePassageView>(true));
            var keys = data.FindProperty("rewardIconKeys");
            var sprites = data.FindProperty("rewardIconSprites");
            foreach (var reward in input["rewards"])
            {
                int index = Find(keys, (int)reward["id"]);
                if (index < 0)
                {
                    index = keys.arraySize;
                    keys.arraySize++;
                    sprites.arraySize++;
                }
                keys.GetArrayElementAtIndex(index).intValue = (int)reward["id"];
                sprites.GetArrayElementAtIndex(index).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>((string)reward["destination"]);
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(page, pagePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(page);
        }
        AssetDatabase.SaveAssets();
        if ((string)report["roomGuid"] != AssetDatabase.AssetPathToGUID(roomPath)
            || (string)report["pageGuid"] != AssetDatabase.AssetPathToGUID(pagePath))
            throw new InvalidOperationException("Fixed battle installation changed an existing prefab GUID.");

        report["aliases"] = input["aliases"].DeepClone();
        report["rewardIcons"] = input["rewards"].DeepClone();
        report["ok"] = true;

        return report.ToString();
    }

    /// <summary>Prepares the remaining original pool model without changing the selected wave arrays.</summary>
    /// <param name="dryRun">Whether to validate sources without importing or updating the room.</param>
    /// <param name="roomPath">Explicit native room output; defaults to the existing production room.</param>
    /// <returns>Original payload, geometry and installed skeleton identities.</returns>
    public static string InstallPool(bool dryRun,
        string roomPath = MiniwowFixedBattleSetup.roomPath)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Pool model installation requires exclusive edit mode.");

        MiniwowAndroidBuildSetup.RequireIdentity();
        var input = JObject.Parse(File.ReadAllText("../tools/next-capability-batch/a/monster4-source.json"));
        if (!Shader.Find("Spine/Skeleton"))
            throw new InvalidOperationException("Existing Spine shader is required.");
        foreach (var payload in input["imports"])
        {
            string original = "../" + (string)payload["source"];
            string target = (string)payload["destination"];
            string expected = (string)payload["sha256"];
            if (Hash(original) != expected || File.Exists(target) && Hash(target) != expected)
                throw new InvalidOperationException("Original pool payload changed: " + target);
        }
        var report = new JObject { ["ok"] = true, ["dryRun"] = dryRun, ["source"] = input.DeepClone() };
        if (dryRun)
            return report.ToString();

        foreach (var payload in input["imports"])
        {
            string target = (string)payload["destination"];
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            if (!File.Exists(target))
                File.Copy("../" + (string)payload["source"], target);
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
        }
        var skeleton = MiniwowBattleSceneSetup.ImportModel((string)input["model"]);
        var clips = skeleton.GetSkeletonData(false).Animations.Select(clip => clip.Name).ToArray();
        if (input["geometry"]["clips"].Any(clip => !clips.Contains((string)clip["name"])))
            throw new InvalidOperationException("Original pool model animations did not import completely.");

        var root = PrefabUtility.LoadPrefabContents(roomPath);
        try
        {
            var data = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>());
            var mesh = input["originalPartMesh"];
            foreach (int id in input["modelIds"].Values<int>())
            {
                Alias(data, "nativeModelIds", new[] { "nativeMeshPositions", "nativeMeshScales",
                    "nativeMeshRotations", "nativeMeshOrders", "legacyColumns", "legacyElites", "legacyBosses" },
                    id, 30001);
                Alias(data, "monsterIds", new[] { "monsterModels" }, id, 30001);
                Alias(data, "textModelIds", new[] { "textPoints", "buffPoints", "footPoints" }, id, 30001);
                int modelIndex = Find(data.FindProperty("nativeModelIds"), id);
                data.FindProperty("nativeMeshPositions").GetArrayElementAtIndex(modelIndex).vector3Value =
                    Vector(mesh["position"]);
                data.FindProperty("nativeMeshScales").GetArrayElementAtIndex(modelIndex).vector3Value =
                    Vector(mesh["scale"]);
                var rotation = mesh["rotation"];
                data.FindProperty("nativeMeshRotations").GetArrayElementAtIndex(modelIndex).quaternionValue =
                    new Quaternion((float)rotation["x"], (float)rotation["y"], (float)rotation["z"],
                        (float)rotation["w"]);
                data.FindProperty("nativeMeshOrders").GetArrayElementAtIndex(modelIndex).intValue =
                    (int)mesh["rendererOrders"].Single();
                data.FindProperty("monsterModels").GetArrayElementAtIndex(
                    Find(data.FindProperty("monsterIds"), id)).objectReferenceValue = skeleton;
                int mount = Find(data.FindProperty("textModelIds"), id);
                foreach (var pair in new[] { ("textPoints", "Text"), ("buffPoints", "hit_2"),
                    ("footPoints", "hit_1") })
                    data.FindProperty(pair.Item1).GetArrayElementAtIndex(mount).vector3Value =
                        Vector(input["nodes"].Single(node => (string)node["name"] == pair.Item2)["position"]);
            }
            Alias(data, "sourceEffectKeys", new[] { "sourceCastEffects", "sourceHitEffects",
                "sourceProjectileEffects" }, 30004, (int)input["existingCastAndHitAlias"]);
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, roomPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        report["skeletonGuid"] = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(skeleton));

        return report.ToString();
    }

    /// <summary>Processes one explicit request only while the shared editor is idle in edit mode.</summary>
    private static void OnUpdate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || !File.Exists(requestPath))
            return;

        try
        {
            var input = JObject.Parse(File.ReadAllText(requestPath));
            File.Delete(requestPath);
            string operation = (string)input["operation"];
            bool dryRun = (bool)input["dryRun"];
            string result;
            if (operation == "import-rewards")
                result = ImportRewards(dryRun);
            else if (operation == "install")
                result = Install(dryRun);
            else if (operation == "install-pool")
                result = InstallPool(dryRun);
            else if (operation == "stage-list")
                result = MiniwowBattleStageListSetup.Install(dryRun);
            else if (operation == "stage-list-title")
                result = MiniwowBattleStageListSetup.RepairTitleBindings(dryRun);
            else
                throw new InvalidOperationException("Unsupported fixed battle setup operation: " + operation);

            File.WriteAllText(resultPath, new JObject {
                ["ok"] = true,
                ["operation"] = operation,
                ["dryRun"] = dryRun,
                ["result"] = JObject.Parse(result)
            }.ToString());
        }
        catch (Exception error)
        {
            File.WriteAllText(resultPath, new JObject { ["ok"] = false, ["error"] = error.ToString() }.ToString());
            Debug.LogException(error);
        }
    }

    /// <summary>Checks every alias input before modifying either shared prefab.</summary>
    /// <param name="data">Read-only installed room.</param>
    /// <param name="input">Reviewed alias identities.</param>
    private static void ValidateAliases(SerializedObject data, JObject input)
    {
        var definitions = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/FightModelConfig.bytes"))["data"];
        foreach (var alias in input["aliases"])
        {
            int id = (int)alias["id"];
            int original = (int)alias["aliasFromModelId"];
            var model = definitions[id.ToString()];
            if (model == null || (int)model["AttackPlayID"] != (int)alias["sourceAttackPlayId"]
                || (int)model["SkillID"] != alias["sourceSkills"].Values<int>().FirstOrDefault())
                throw new InvalidOperationException("Export reviewed source model configuration first: " + id);

            foreach (string field in new[] { "nativeModelIds", "monsterIds", "textModelIds" })
                if (Find(data.FindProperty(field), original) < 0)
                    throw new InvalidOperationException("Original installed alias is missing: " + original);
        }
    }

    /// <summary>Appends one exact installed alias while retaining all earlier entries.</summary>
    /// <param name="data">Editable native room.</param>
    /// <param name="keyName">Identity array.</param>
    /// <param name="fields">Parallel value arrays.</param>
    /// <param name="id">New original configuration identity.</param>
    /// <param name="original">Existing exact-model identity.</param>
    private static void Alias(SerializedObject data, string keyName, string[] fields, int id, int original)
    {
        var keys = data.FindProperty(keyName);
        int from = Find(keys, original);
        int index = Find(keys, id);
        if (index < 0)
        {
            index = keys.arraySize;
            keys.arraySize++;
        }
        keys.GetArrayElementAtIndex(index).intValue = id;
        foreach (string field in fields)
        {
            var array = data.FindProperty(field);
            if (array.arraySize < keys.arraySize)
                array.arraySize = keys.arraySize;
            var sourceValue = array.GetArrayElementAtIndex(from);
            var value = array.GetArrayElementAtIndex(index);
            switch (value.propertyType)
            {
                case SerializedPropertyType.Integer: value.intValue = sourceValue.intValue; break;
                case SerializedPropertyType.Boolean: value.boolValue = sourceValue.boolValue; break;
                case SerializedPropertyType.Vector3: value.vector3Value = sourceValue.vector3Value; break;
                case SerializedPropertyType.Quaternion: value.quaternionValue = sourceValue.quaternionValue; break;
                case SerializedPropertyType.ObjectReference:
                    value.objectReferenceValue = sourceValue.objectReferenceValue;
                    break;
                default: throw new InvalidOperationException("Unsupported authored alias type: " + field);
            }
        }
    }

    /// <summary>Finds an original numeric identity in a native serialized array.</summary>
    /// <param name="keys">Serialized identity array.</param>
    /// <param name="id">Original identity.</param>
    /// <returns>The current index, or minus one.</returns>
    private static int Find(SerializedProperty keys, int id)
    {
        for (int index = 0; index < keys.arraySize; index++)
            if (keys.GetArrayElementAtIndex(index).intValue == id)
                return index;

        return -1;
    }

    /// <summary>Reads the original serialized coordinate value.</summary>
    /// <param name="value">Original vector object.</param>
    /// <returns>Detached native vector.</returns>
    private static Vector3 Vector(JToken value)
    {
        return new Vector3((float)value["x"], (float)value["y"], (float)value["z"]);
    }

    /// <summary>Checks reviewed raster bytes before a native import.</summary>
    /// <param name="path">Existing source or destination PNG.</param>
    /// <returns>Lowercase SHA256.</returns>
    private static string Hash(string path)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
    }

    /// <summary>Uses the same production operation on concrete battle component bindings.</summary>
    private static void ValidateAliases(MiniwowBattleAuthoring data, JObject input)
    {
        var definitions = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/FightModelConfig.bytes"))["data"];
        foreach (var alias in input["aliases"])
        {
            int id = (int)alias["id"];
            int original = (int)alias["aliasFromModelId"];
            var model = definitions[id.ToString()];
            if (model == null || (int)model["AttackPlayID"] != (int)alias["sourceAttackPlayId"]
                || (int)model["SkillID"] != alias["sourceSkills"].Values<int>().FirstOrDefault())
                throw new InvalidOperationException("Export reviewed source model configuration first: " + id);

            foreach (string field in new[] { "nativeModelIds", "monsterIds", "textModelIds" })
                if (Find(data.FindProperty(field), original) < 0)
                    throw new InvalidOperationException("Original installed alias is missing: " + original);
        }
    }

    /// <summary>Uses the same production operation on concrete battle component bindings.</summary>
    private static void Alias(MiniwowBattleAuthoring data, string keyName, string[] fields, int id, int original)
    {
        var keys = data.FindProperty(keyName);
        int from = Find(keys, original);
        int index = Find(keys, id);
        if (index < 0)
        {
            index = keys.arraySize;
            keys.arraySize++;
        }
        keys.GetArrayElementAtIndex(index).intValue = id;
        foreach (string field in fields)
        {
            var array = data.FindProperty(field);
            if (array.arraySize < keys.arraySize)
                array.arraySize = keys.arraySize;
            var sourceValue = array.GetArrayElementAtIndex(from);
            var value = array.GetArrayElementAtIndex(index);
            switch (value.propertyType)
            {
                case SerializedPropertyType.Integer: value.intValue = sourceValue.intValue; break;
                case SerializedPropertyType.Boolean: value.boolValue = sourceValue.boolValue; break;
                case SerializedPropertyType.Vector3: value.vector3Value = sourceValue.vector3Value; break;
                case SerializedPropertyType.Quaternion: value.quaternionValue = sourceValue.quaternionValue; break;
                case SerializedPropertyType.ObjectReference:
                    value.objectReferenceValue = sourceValue.objectReferenceValue;
                    break;
                default: throw new InvalidOperationException("Unsupported authored alias type: " + field);
            }
        }
    }
}
