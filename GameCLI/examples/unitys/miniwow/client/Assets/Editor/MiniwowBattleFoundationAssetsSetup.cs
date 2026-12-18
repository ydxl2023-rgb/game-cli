using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Appends original mainline room geometry, model identities and source particle catalogs.</summary>
[InitializeOnLoad]
public static partial class MiniwowBattleFoundationAssetsSetup
{
    /// <summary>Explicit integration-owned request consumed only in idle edit mode.</summary>
    private const string requestPath = "Library/GameCLI/BattleSystem/assets.request.json";

    /// <summary>Raw native authoring result or original exception for the consumed request.</summary>
    private const string resultPath = "Library/GameCLI/BattleSystem/assets.result.json";

    /// <summary>Offline source evidence prepared without changing the product assets.</summary>
    private const string inputs = "../tools/battle-system/assets/";

    /// <summary>Existing source skill asset owner used by the native particle importer.</summary>
    private const string effects = "Assets/Data/Widgets/Battle/RecoveredSkills/";

    /// <summary>Existing fight page retaining its fixed and random room references.</summary>
    private const string page = "Assets/Data/Widgets/Battle/UIFight.prefab";

    /// <summary>Exact independent request for the already recovered optional revival cast mapping.</summary>
    private const string revivalRequest = "../tools/battle-system/assets/revive-mapping/request.json";

    /// <summary>Reviewed source and four existing native catalogs; no particle import is needed.</summary>
    private const string revivalRequestHash = "aba808dd5624fc4b085d32476144621425a541cababbf16ad6cccd6b339dd8e5";

    /// <summary>Frozen narrow request for existing original Buff prefabs and four persistent rooms.</summary>
    private const string buffCatalogRequest = "../tools/battle-system/assets/buff-catalog-fix01/request.json";

    /// <summary>Rejects input changes before the independent Buff catalog operation.</summary>
    private const string buffCatalogRequestHash = "b47103fd4f7a563e20ab1603372316c5bba65985c9f7ac9aa22a295d0836746a";

    /// <summary>Registers the established request-file entry without authoring assets on domain reload.</summary>
    static MiniwowBattleFoundationAssetsSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Validates all source bytes before importing and appending native assets.</summary>
    /// <param name="dryRun">Whether to validate without writing or importing any asset.</param>
    /// <param name="geometryOnly">Whether to install only original maps, models and attachment mounts.</param>
    /// <returns>Actual input counts and the resulting persistent room identities.</returns>
    public static string Install(bool dryRun, bool geometryOnly = false)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Battle asset authoring requires exclusive edit mode.");

        var bindings = JObject.Parse(File.ReadAllText(inputs + "bindings.json"));
        var scenery = JObject.Parse(File.ReadAllText(inputs + "room-source.json"));
        var sources = JArray.Parse(File.ReadAllText(inputs + "effects-source.json"));
        Validate(bindings, scenery, sources, geometryOnly);

        var report = new JObject
        {
            ["dryRun"] = dryRun,
            ["geometryOnly"] = geometryOnly,
            ["models"] = bindings["models"].Count(),
            ["upMounts"] = bindings["mounts"].Count(),
            ["effects"] = geometryOnly ? 0 : sources.Count,
            ["effectsPending"] = geometryOnly ? sources.Count : 0,
            ["imports"] = bindings["imports"].Count(row => !geometryOnly
                || (string)row["kind"] == "Spine" || (string)row["kind"] == "Texture2D"),
            ["existingRoomsPreserved"] = bindings["existingRooms"].DeepClone()
        };

        if (dryRun)
            return report.ToString();

        ImportInputs(bindings, geometryOnly);
        if (!geometryOnly)
        {
            ImportAdditionalShader();
            RestoreSamplers();
            CreateEffects(sources);
            RestoreAdditionalMaterials();
            CreateBuffAnimator();
        }
        ImportModel(bindings);
        foreach (var room in bindings["existingRooms"])
            BindRoom((string)room["path"], bindings, geometryOnly);

        CreateScenery(scenery, bindings);
        BindPage(scenery);
        AssetDatabase.SaveAssets();
        report["rooms"] = new JArray(scenery["rooms"].Select(room => new JObject
        {
            ["path"] = (string)room["destination"],
            ["guid"] = AssetDatabase.AssetPathToGUID((string)room["destination"])
        }));
        report["nativeMappings"] = new JArray(bindings["imports"].Where(row => !geometryOnly
                || (string)row["kind"] == "Spine" || (string)row["kind"] == "Texture2D")
            .Select(row => (string)row["destination"])
            .Concat(scenery["meshes"].Select(row => (string)row["destination"]))
            .Concat(scenery["materials"].Select(row => (string)row["destination"]))
            .Concat(bindings["effects"].Where(row => !geometryOnly).Select(row => (string)row["destination"]))
            .Distinct().Select(path => new JObject
            {
                ["path"] = path,
                ["guid"] = AssetDatabase.AssetPathToGUID(path)
            }));

        return report.ToString();
    }

    /// <summary>Appends only the original revival cast association to four existing native room catalogs.</summary>
    /// <param name="dryRun">Whether to inspect the exact append without saving a prefab.</param>
    /// <param name="verifyOnly">Whether all four persisted revival associations must already exist.</param>
    /// <returns>Actual native catalog identities and saved roundtrip verification for each room.</returns>
    public static string InstallRevival(bool dryRun, bool verifyOnly = false)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("Revival mapping requires exclusive stopped and idle edit mode.");

        VerifyHash(revivalRequest, revivalRequestHash);
        var request = JObject.Parse(File.ReadAllText(revivalRequest));
        var particle = request["particle"];
        string particlePath = (string)particle["path"];
        VerifyHash(particlePath, (string)particle["sha256"]);
        VerifyHash(particlePath + ".meta", (string)particle["metaSha256"]);
        var effect = Required<GameObject>(particlePath);
        if (!JToken.DeepEquals(RevivalObject(effect), new JObject {
            ["guid"] = (string)particle["guid"], ["fileID"] = (long)particle["fileID"]
        }))
            throw new InvalidDataException("Original revival particle native identity changed.");

        foreach (var room in request["rooms"])
        {
            string path = (string)room["path"];
            if (AssetDatabase.AssetPathToGUID(path) != (string)room["guid"])
                throw new InvalidDataException("Revival room identity changed: " + path);

            var root = Required<GameObject>(path);
            CheckRevivalCatalog(new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>(), false),
                room, request, verifyOnly);
        }

        var results = new JArray();
        foreach (var room in request["rooms"])
        {
            string path = (string)room["path"];
            if (!dryRun && !verifyOnly)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var data = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>(), false);
                    int index = CheckRevivalCatalog(data, room, request, false);
                    if (index < 0)
                    {
                        var keys = data.FindProperty("sourceEffectKeys");
                        index = keys.arraySize++;
                        keys.GetArrayElementAtIndex(index).intValue = (int)request["playID"];
                        foreach (string field in new[] {
                            "sourceCastEffects", "sourceHitEffects", "sourceProjectileEffects"
                        })
                        {
                            var values = data.FindProperty(field);
                            values.arraySize = keys.arraySize;
                            values.GetArrayElementAtIndex(index).objectReferenceValue =
                                field == "sourceCastEffects" ? effect : null;
                        }

                        data.ApplyModifiedPropertiesWithoutUndo();
                        CheckRevivalCatalog(data, room, request, true);
                        if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                            throw new InvalidDataException("Could not save revival room: " + path);
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            var loaded = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int index = CheckRevivalCatalog(new MiniwowBattleAuthoring(
                    loaded.GetComponent<BattleLaneView>(), false), room, request, !dryRun || verifyOnly);
                results.Add(new JObject { ["path"] = path, ["guid"] = AssetDatabase.AssetPathToGUID(path),
                    ["index"] = index, ["present"] = index >= 0, ["originalCatalogPreserved"] = true });
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(loaded);
            }
        }

        VerifyHash(particlePath, (string)particle["sha256"]);
        VerifyHash(particlePath + ".meta", (string)particle["metaSha256"]);

        return new JObject { ["dryRun"] = dryRun, ["verifyOnly"] = verifyOnly,
            ["requestSha256"] = revivalRequestHash, ["rooms"] = results }.ToString();
    }

    /// <summary>Repairs only two Buff arrays and verifies their saved native identities.</summary>
    /// <param name="dryRun">Whether to inspect without saving any asset.</param>
    /// <param name="verifyOnly">Whether all four saved catalogs must already be complete.</param>
    /// <returns>Exact persisted references, preserved byte hashes and save/reload outcomes.</returns>
    public static string InstallBuffCatalog(bool dryRun, bool verifyOnly = false)
    {
        var request = ReadBuffCatalogRequest();
        var catalog = (JArray)request["catalog"];
        var rooms = request["rooms"].ToArray();
        foreach (var room in rooms)
        {
            string path = (string)room["path"];
            VerifyBuffRoomBytes(room);
            var data = new SerializedObject(Required<GameObject>(path).GetComponent<BattleLaneEffects>());
            bool complete = CheckBuffCatalog(data, catalog, !verifyOnly);
            if (!complete || (int)room["initialCount"] == catalog.Count)
                VerifyHash(path, (string)room["sha256"]);
        }

        var results = new JArray();
        foreach (var room in rooms)
        {
            string path = (string)room["path"];
            string before = HashBuffBytes(File.ReadAllBytes(path));
            bool saved = false;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var data = new SerializedObject(root.GetComponent<BattleLaneEffects>());
                bool complete = CheckBuffCatalog(data, catalog, !verifyOnly);
                if (!dryRun && !verifyOnly && !complete)
                {
                    var keys = data.FindProperty("buffParticleKeys");
                    var prefabs = data.FindProperty("buffParticlePrefabs");
                    keys.arraySize = catalog.Count;
                    prefabs.arraySize = catalog.Count;
                    for (int index = 0; index < catalog.Count; index++)
                    {
                        keys.GetArrayElementAtIndex(index).stringValue = (string)catalog[index]["key"];
                        prefabs.GetArrayElementAtIndex(index).objectReferenceValue =
                            Required<GameObject>((string)catalog[index]["path"]);
                    }

                    data.ApplyModifiedPropertiesWithoutUndo();
                    CheckBuffCatalog(data, catalog, false);
                    if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                        throw new InvalidDataException("Buff catalog save failed: " + path);

                    saved = true;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            if (saved)
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var loaded = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var data = new SerializedObject(loaded.GetComponent<BattleLaneEffects>());
                bool complete = CheckBuffCatalog(data, catalog, dryRun && !verifyOnly);
                VerifyBuffRoomBytes(room);
                if (!saved && HashBuffBytes(File.ReadAllBytes(path)) != before)
                    throw new InvalidDataException("Unwritten Buff room bytes changed: " + path);

                results.Add(new JObject
                {
                    ["path"] = path,
                    ["guid"] = AssetDatabase.AssetPathToGUID(path),
                    ["saved"] = saved,
                    ["reloaded"] = true,
                    ["complete"] = complete,
                    ["count"] = data.FindProperty("buffParticleKeys").arraySize,
                    ["catalog"] = complete ? catalog.DeepClone() : new JArray(),
                    ["beforeSha256"] = before,
                    ["afterSha256"] = HashBuffBytes(File.ReadAllBytes(path)),
                    ["unrelatedBytesPreserved"] = true
                });
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(loaded);
            }
        }

        ReadBuffCatalogRequest();

        return new JObject
        {
            ["dryRun"] = dryRun,
            ["verifyOnly"] = verifyOnly,
            ["requestSha256"] = buffCatalogRequestHash,
            ["rooms"] = results,
            ["runtimeBuffConsumptionVerified"] = false
        }.ToString();
    }

    /// <summary>Synchronously compiles six existing program180 materials with exact keywords.</summary>
    /// <returns>Native pass compilation and diagnostics, without claiming a rendered-pixel comparison.</returns>
    public static string CompileBuffProgram180()
    {
        var request = ReadBuffCatalogRequest();
        string shaderPath = (string)request["shader"]["path"];
        VerifyHash(shaderPath, (string)request["shader"]["sha256"]);
        VerifyHash(shaderPath + ".meta", (string)request["shader"]["metaSha256"]);
        var shader = Required<Shader>(shaderPath);
        var expected = request["keywords"].Select(row => (string)row).OrderBy(value => value).ToArray();
        var results = new JArray();
        bool asynchronous = ShaderUtil.allowAsyncCompilation;
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            foreach (var row in request["materials"])
            {
                string path = (string)row["path"];
                VerifyHash(path, (string)row["sha256"]);
                VerifyHash(path + ".meta", (string)row["metaSha256"]);
                var material = Required<Material>(path);
                if (material.shader != shader
                    || !material.shaderKeywords.OrderBy(value => value).SequenceEqual(expected))
                    throw new InvalidDataException("Program180 shader/keyword combination changed: " + path);

                var passes = new JArray();
                for (int pass = 0; pass < material.passCount; pass++)
                {
                    ShaderUtil.CompilePass(material, pass, true);
                    bool compiled = ShaderUtil.IsPassCompiled(material, pass);
                    passes.Add(new JObject { ["pass"] = pass, ["compiled"] = compiled });
                    if (!compiled || ShaderUtil.ShaderHasError(shader))
                        throw new InvalidDataException("Program180 native compilation failed: " + path
                            + " " + string.Join("\n", ShaderUtil.GetShaderMessages(shader)
                                .Select(value => value.message)));
                }

                if (material.passCount == 0)
                    throw new InvalidDataException("Program180 material has no native shader pass: " + path);

                VerifyHash(path, (string)row["sha256"]);
                VerifyHash(path + ".meta", (string)row["metaSha256"]);
                results.Add(new JObject { ["path"] = path, ["keywords"] = JArray.FromObject(material.shaderKeywords),
                    ["passes"] = passes, ["assetBytesUnchanged"] = true });
            }
        }
        finally
        {
            ShaderUtil.allowAsyncCompilation = asynchronous;
        }

        VerifyHash(shaderPath, (string)request["shader"]["sha256"]);
        VerifyHash(shaderPath + ".meta", (string)request["shader"]["metaSha256"]);

        return new JObject { ["program"] = 180, ["materials"] = results,
            ["graphicsDevice"] = SystemInfo.graphicsDeviceName,
            ["graphicsApi"] = SystemInfo.graphicsDeviceType.ToString(),
            ["messages"] = JArray.FromObject(ShaderUtil.GetShaderMessages(shader)),
            ["asyncCompilationRestored"] = ShaderUtil.allowAsyncCompilation == asynchronous,
            ["pixelComparisonPerformed"] = false }.ToString();
    }

    /// <summary>Reads only exact reviewed existing assets in idle edit mode.</summary>
    /// <returns>The immutable Buff and program180 request.</returns>
    private static JObject ReadBuffCatalogRequest()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("Buff catalog authoring requires stopped idle edit mode.");

        VerifyHash(buffCatalogRequest, buffCatalogRequestHash);
        var request = JObject.Parse(File.ReadAllText(buffCatalogRequest));
        if (request["catalog"].Count() != 11 || request["rooms"].Count() != 4
            || request["catalog"].Select(row => (string)row["key"]).Distinct().Count() != 11)
            throw new InvalidDataException("The frozen four-room eleven-key Buff request changed.");

        foreach (var row in request["catalog"])
        {
            string path = (string)row["path"];
            VerifyHash(path, (string)row["sha256"]);
            VerifyHash(path + ".meta", (string)row["metaSha256"]);
            var expected = new JObject { ["guid"] = (string)row["guid"], ["fileID"] = (long)row["fileID"] };
            if (!JToken.DeepEquals(RevivalObject(Required<GameObject>(path)), expected))
                throw new InvalidDataException("Original Buff prefab native identity changed: " + path);
        }

        return request;
    }

    /// <summary>Allows only an initially empty catalog or the complete exact ordered catalog.</summary>
    /// <param name="data">Actual room effects serialization.</param>
    /// <param name="catalog">Eleven reviewed original particle identities.</param>
    /// <param name="allowEmpty">Whether an empty pair is permitted before applying.</param>
    /// <returns>Whether every exact native association is present.</returns>
    private static bool CheckBuffCatalog(SerializedObject data, JArray catalog, bool allowEmpty)
    {
        var keys = data.FindProperty("buffParticleKeys");
        var prefabs = data.FindProperty("buffParticlePrefabs");
        if (allowEmpty && keys.arraySize == 0 && prefabs.arraySize == 0)
            return false;

        if (keys.arraySize != catalog.Count || prefabs.arraySize != catalog.Count)
            throw new InvalidDataException("Buff parallel arrays are not the exact eleven-key catalog.");

        for (int index = 0; index < catalog.Count; index++)
        {
            var row = catalog[index];
            var expected = new JObject { ["guid"] = (string)row["guid"], ["fileID"] = (long)row["fileID"] };
            if (keys.GetArrayElementAtIndex(index).stringValue != (string)row["key"]
                || !JToken.DeepEquals(RevivalObject(prefabs.GetArrayElementAtIndex(index).objectReferenceValue),
                    expected))
                throw new InvalidDataException("Buff key/order/native reference differs at slot " + index);
        }

        return true;
    }

    /// <summary>Proves all serialized bytes outside the two Buff arrays and every room meta are unchanged.</summary>
    /// <param name="room">Frozen initial room identity and excluded-field digest.</param>
    private static void VerifyBuffRoomBytes(JToken room)
    {
        string path = (string)room["path"];
        VerifyHash(path + ".meta", (string)room["metaSha256"]);
        if (AssetDatabase.AssetPathToGUID(path) != (string)room["guid"])
            throw new InvalidDataException("Buff room GUID changed: " + path);

        string text = System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(path));
        const string pattern = @"(?ms)^  buffParticle(?:Keys|Prefabs):[^\r\n]*(?:\r?\n(?!  [A-Za-z_]|---)[^\r\n]*)*";
        var expression = new System.Text.RegularExpressions.Regex(pattern);
        if (expression.Matches(text).Count != 2)
            throw new InvalidDataException("Buff byte comparison requires exactly the two existing fields.");

        string preserved = expression.Replace(text, string.Empty);
        if (HashBuffBytes(System.Text.Encoding.UTF8.GetBytes(preserved)) != (string)room["preservedSha256"])
            throw new InvalidDataException("Unrelated model/projectile/revival room bytes changed: " + path);
    }

    /// <summary>Computes a read-only digest without rewriting serialized Unity asset text.</summary>
    /// <param name="bytes">Original file bytes or the comparison-only excluded-field text.</param>
    /// <returns>Lowercase SHA256.</returns>
    private static string HashBuffBytes(byte[] bytes)
    {
        using (var algorithm = SHA256.Create())
            return BitConverter.ToString(algorithm.ComputeHash(bytes)).Replace("-", string.Empty).ToLowerInvariant();
    }


    /// <summary>Consumes one explicit geometry or full operation after Play and compilation have stopped.</summary>
    private static void Poll()
    {
        if (!File.Exists(requestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        string request;
        try
        {
            request = File.ReadAllText(requestPath);
        }
        catch (IOException exception) when ((exception.HResult & 0xffff) == 32)
        {
            return;
        }
        File.Delete(requestPath);
        var result = new JObject();
        try
        {
            string operation = (string)JObject.Parse(request)["operation"];
            result["operation"] = operation;
            switch (operation)
            {
                case "mystic-battle-plan":
                case "mystic-battle-apply":
                    result["result"] = InstallMysticBattle(operation == "mystic-battle-plan");
                    break;
                case "lake-expansion-plan":
                case "lake-expansion-apply":
                    result["result"] = InstallAreaExpansion(operation == "lake-expansion-plan", true);
                    break;
                case "boss-items-plan":
                case "boss-items-apply":
                    result["result"] = MiniwowBattleStageListSetup.InstallRewards(operation == "boss-items-plan");
                    break;
                case "fixed-late-material-plan":
                case "fixed-late-material-apply":
                    result["result"] = RepairFixedMaterials(operation == "fixed-late-material-plan");
                    break;
                case "fixed-late-plan":
                case "fixed-late-apply":
                    result["result"] = InstallFixedBattles(operation == "fixed-late-plan", late: true);
                    break;
                case "fixed-late-sample":
                    result["result"] = SampleRandomRooms(true, true);
                    break;
                case "fixed-expansion-plan":
                case "fixed-expansion-apply":
                    result["result"] = InstallFixedBattles(operation == "fixed-expansion-plan", true);
                    break;
                case "fixed-battles-plan":
                case "fixed-battles-apply":
                    result["result"] = InstallFixedBattles(operation == "fixed-battles-plan");
                    break;
                case "reaction-audio-plan":
                case "reaction-audio-apply":
                    result["result"] = InstallReactionAudio(operation == "reaction-audio-plan");
                    break;
                case "fixed-expansion-sample":
                    result["result"] = SampleRandomRooms(true);
                    break;
                case "random-rollout-sample":
                    result["result"] = SampleRandomRooms();
                    break;
                case "random-rollout-dependencies":
                    result["result"] = InstallRandomDependencies();
                    break;
                case "random-rollout-scales":
                    result["result"] = BindRandomScales();
                    break;
                case "random-rollout-plan":
                case "random-rollout-apply":
                    result["result"] = InstallAreaExpansion(operation == "random-rollout-plan", true, rollout: true);
                    break;
                case "chapter-battles-plan":
                case "chapter-battles-apply":
                    result["result"] = InstallAreaExpansion(operation == "chapter-battles-plan", true, false, true);
                    break;
                case "lake-completion-plan":
                case "lake-completion-apply":
                    result["result"] = InstallAreaExpansion(operation == "lake-completion-plan", true, true);
                    break;
                case "mine-expansion-plan":
                case "mine-expansion-apply":
                    result["result"] = InstallAreaExpansion(operation == "mine-expansion-plan", false);
                    break;
                case "mine-timeline":
                    result["result"] = BindMineTimeline();
                    break;
                case "mine-plan":
                case "mine-apply":
                    result["result"] = InstallMine(operation == "mine-plan");
                    break;
                case "random-area2-mask":
                    result["result"] = RestoreAreaMask();
                    break;
                case "random-area2-plan":
                case "random-area2-apply":
                    result["result"] = InstallRandomArea(operation == "random-area2-plan");
                    break;
                case "state-particles-preview":
                    result["result"] = JObject.Parse(MiniwowBattleStateParticleAssetsSetup.Repair(true));
                    break;
                case "state-particles-apply":
                    result["result"] = JObject.Parse(MiniwowBattleStateParticleAssetsSetup.Repair(false));
                    break;
                case "state-particles-verify":
                    result["result"] = JObject.Parse(MiniwowBattleStateParticleAssetsSetup.Repair(true, true));
                    break;
                case "buff-catalog-plan":
                    result["result"] = JObject.Parse(InstallBuffCatalog(true));
                    break;
                case "buff-catalog-apply":
                    result["result"] = JObject.Parse(InstallBuffCatalog(false));
                    break;
                case "buff-catalog-verify":
                    result["result"] = JObject.Parse(InstallBuffCatalog(true, true));
                    break;
                case "program180-compile":
                    result["result"] = JObject.Parse(CompileBuffProgram180());
                    break;
                case "geometry-plan":
                    result["result"] = JObject.Parse(Install(true, true));
                    break;
                case "geometry-apply":
                    result["result"] = JObject.Parse(Install(false, true));
                    break;
                case "full-plan":
                    result["result"] = JObject.Parse(Install(true));
                    break;
                case "full-apply":
                    result["result"] = JObject.Parse(Install(false));
                    break;
                case "revival-plan":
                    result["result"] = JObject.Parse(InstallRevival(true));
                    break;
                case "revival-apply":
                    result["result"] = JObject.Parse(InstallRevival(false));
                    break;
                case "revival-verify":
                    result["result"] = JObject.Parse(InstallRevival(true, true));
                    break;
                default:
                    throw new InvalidDataException("Unknown battle asset operation: " + operation);
            }
            result["ok"] = true;
        }
        catch (Exception exception)
        {
            result["ok"] = false;
            result["exception"] = exception.ToString();
            Debug.LogException(exception);
        }
        finally
        {
            File.WriteAllText(resultPath, result.ToString());
        }
    }

    /// <summary>Requires exact original catalogs and at most one matching optional revival append.</summary>
    /// <param name="data">Actual native room composition.</param>
    /// <param name="room">Reviewed original parallel catalog rows.</param>
    /// <param name="request">Frozen play and recovered particle identity.</param>
    /// <param name="required">Whether the persisted append is mandatory.</param>
    /// <returns>The matching revival slot, or minus one before its explicit append.</returns>
    private static int CheckRevivalCatalog(MiniwowBattleAuthoring data, JToken room, JObject request, bool required)
    {
        var keys = data.FindProperty("sourceEffectKeys");
        var casts = data.FindProperty("sourceCastEffects");
        var hits = data.FindProperty("sourceHitEffects");
        var bullets = data.FindProperty("sourceProjectileEffects");
        if (keys.arraySize != casts.arraySize || keys.arraySize != hits.arraySize
            || keys.arraySize != bullets.arraySize)
            throw new InvalidDataException("Revival source catalog parallel-array lengths disagree.");

        var catalog = new JArray();
        int revival = -1;
        for (int index = 0; index < keys.arraySize; index++)
        {
            var row = new JObject { ["id"] = keys.GetArrayElementAtIndex(index).intValue,
                ["cast"] = RevivalObject(casts.GetArrayElementAtIndex(index).objectReferenceValue),
                ["hit"] = RevivalObject(hits.GetArrayElementAtIndex(index).objectReferenceValue),
                ["bullet"] = RevivalObject(bullets.GetArrayElementAtIndex(index).objectReferenceValue) };

            if ((int)row["id"] == (int)request["playID"])
            {
                if (revival >= 0 || (string)row["cast"]["guid"] != (string)request["particle"]["guid"]
                    || (long)row["cast"]["fileID"] != (long)request["particle"]["fileID"]
                    || (long)row["hit"]["fileID"] != 0 || (long)row["bullet"]["fileID"] != 0)
                    throw new InvalidDataException("Revival mapping differs from its exact original particle.");

                revival = index;
            }
            else
                catalog.Add(row);
        }
        if (!JToken.DeepEquals(catalog, room["catalog"]))
            throw new InvalidDataException("An original room effect catalog entry changed: " + room["path"]);
        if (required && revival < 0)
            throw new InvalidDataException("Persisted original revival mapping is absent: " + room["path"]);

        return revival;
    }

    /// <summary>Reads the actual persisted native reference without instantiating replacement artwork.</summary>
    /// <param name="value">Native prefab, component or intentionally empty reference.</param>
    /// <returns>Exact GUID and local file identifier, or the original zero reference.</returns>
    private static JObject RevivalObject(Object value)
    {
        if (!value)
            return new JObject { ["guid"] = string.Empty, ["fileID"] = 0 };
        if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(value, out string guid, out long localId))
            throw new InvalidDataException("Revival catalog contains a nonpersistent native reference.");

        return new JObject { ["guid"] = guid, ["fileID"] = localId };
    }

    /// <summary>Checks source bytes, reused GUIDs and concrete serialized fields without mutating prefabs.</summary>
    /// <param name="bindings">Frozen model and particle inputs.</param>
    /// <param name="scenery">Exact source mesh and material data.</param>
    /// <param name="sources">Native particle hierarchy inputs.</param>
    /// <param name="geometryOnly">Whether only map and model inputs will be installed.</param>
    private static void Validate(JObject bindings, JObject scenery, JArray sources, bool geometryOnly)
    {
        if (!geometryOnly)
        {
            var shaders = JObject.Parse(File.ReadAllText(inputs + "shader-audit.json"));
            if (shaders["unresolved"].Any())
                throw new InvalidDataException("Selected original shader programs remain unresolved.");

            VerifyHash((string)shaders["additionalPort"]["source"], (string)shaders["additionalPort"]["sha256"]);
            var animator = JObject.Parse(File.ReadAllText(inputs + "animator-source.json"));
            VerifyHash((string)animator["controllerSource"], (string)animator["controllerSha256"]);
            VerifyHash((string)animator["clipSource"], (string)animator["clipSha256"]);
        }

        foreach (var asset in bindings["imports"])
        {
            VerifyHash((string)asset["source"], (string)asset["sha256"]);
            string destination = (string)asset["destination"];
            if (File.Exists(destination))
                VerifyHash(destination, (string)asset["sha256"]);
        }
        foreach (string shader in new[] { "Miniwow/SourceMapUnlit", "Miniwow/SourceBattleParticle", "Spine/Skeleton" })
        {
            if (!Shader.Find(shader))
                throw new InvalidDataException("Missing original shader port: " + shader);
        }
        foreach (var room in bindings["existingRooms"])
        {
            string path = (string)room["path"];
            if (AssetDatabase.AssetPathToGUID(path) != (string)room["guid"])
                throw new InvalidDataException("Reused room GUID changed: " + path);

            var root = Required<GameObject>(path);
            var data = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>(), false);
            foreach (var alias in bindings["models"].Where(row => (int?)row["aliasFromModelId"] > 0))
            {
                foreach (string key in new[] { "monsterIds", "nativeModelIds", "textModelIds" })
                {
                    if (Find(data.FindProperty(key), (int)alias["aliasFromModelId"]) < 0)
                        throw new InvalidDataException("Missing original model alias: " + path + ":" + alias["id"]);
                }
            }
            foreach (int id in Enumerable.Range(0, data.FindProperty("textModelIds").arraySize)
                .Select(index => data.FindProperty("textModelIds").GetArrayElementAtIndex(index).intValue))
            {
                if (!bindings["mounts"].Any(row => (int)row["id"] == id))
                    throw new InvalidDataException("Missing original hit_3 mount: " + id);
            }
            new SerializedObject(root.GetComponent<BattleLaneView>()).FindProperty("upPoints").Copy();
            var state = new SerializedObject(root.GetComponent<BattleLaneEffects>());
            state.FindProperty("buffParticleKeys").Copy();
            state.FindProperty("buffParticlePrefabs").Copy();
        }
        var fight = new SerializedObject(Required<GameObject>(page).GetComponent<UIFight>());
        fight.FindProperty("roomPaths").Copy();
        fight.FindProperty("stageRooms").Copy();
        foreach (var room in scenery["rooms"])
        {
            if (room["children"].Single(row => (string)row["name"] == "rooms")["children"].Count() != 3)
                throw new InvalidDataException("Original battle map must retain its three room groups.");
        }
        foreach (var source in sources)
        {
            if (!bindings["effects"].Any(row => (string)row["name"] == (string)source["name"]))
                throw new InvalidDataException("Unlisted original particle: " + source["name"]);
        }
    }

    /// <summary>Imports only reviewed binary inputs, leaving equal existing bytes and their GUIDs intact.</summary>
    /// <param name="bindings">Exact source-to-destination import requests.</param>
    /// <param name="geometryOnly">Whether to import only original map and model bytes.</param>
    private static void ImportInputs(JObject bindings, bool geometryOnly)
    {
        foreach (var asset in bindings["imports"])
        {
            if (geometryOnly && (string)asset["kind"] != "Spine" && (string)asset["kind"] != "Texture2D")
                continue;

            string path = (string)asset["destination"];
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (!File.Exists(path))
                File.Copy((string)asset["source"], path);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if ((string)asset["kind"] != "Texture2D")
                continue;

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapModeU = (TextureWrapMode)(int)asset["sampler"]["m_WrapU"];
            importer.wrapModeV = (TextureWrapMode)(int)asset["sampler"]["m_WrapV"];
            importer.filterMode = (FilterMode)(int)asset["sampler"]["m_FilterMode"];
            importer.SaveAndReimport();
        }
    }

    /// <summary>Uses the existing native hierarchy importer for source effects absent from the current catalog.</summary>
    /// <param name="sources">Exact source transforms, particle modules and dependency paths.</param>
    private static void CreateEffects(JArray sources)
    {
        foreach (var source in sources)
        {
            string path = effects + (string)source["name"] + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path))
                continue;

            var root = MiniwowOpeningEffectsSetup.CreateEffect(source);
            try
            {
                if (source["originalParticle"] != null)
                    MiniwowBattleProjectileShaderSetup.ApplyOriginalStreams(root, (string)source["originalParticle"]);

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }

    /// <summary>Imports the seven additional original programs without replacing the signed legacy shader.</summary>
    private static void ImportAdditionalShader()
    {
        var source = JObject.Parse(File.ReadAllText(inputs + "shader-audit.json"))["additionalPort"];
        string path = (string)source["destination"];
        if (File.Exists(path))
            VerifyHash(path, (string)source["sha256"]);
        else
            File.Copy((string)source["source"], path);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var shader = Required<Shader>(path);
        if (ShaderUtil.ShaderHasError(shader))
            throw new InvalidDataException("Additional original particle shader failed native compilation.");
    }

    /// <summary>Restores the exact original per-texture sampler state before source materials are created.</summary>
    private static void RestoreSamplers()
    {
        var source = JObject.Parse(File.ReadAllText(inputs + "shader-audit.json"));
        foreach (var row in source["samplers"])
        {
            string path = (string)row["destination"];
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = row["settings"];
            importer.wrapModeU = (TextureWrapMode)(int)settings["m_WrapU"];
            importer.wrapModeV = (TextureWrapMode)(int)settings["m_WrapV"];
            importer.wrapModeW = (TextureWrapMode)(int)settings["m_WrapW"];
            importer.filterMode = (FilterMode)(int)settings["m_FilterMode"];
            importer.anisoLevel = (int)settings["m_Aniso"];
            importer.SaveAndReimport();
        }
    }

    /// <summary>Assigns only new program consumers to their exact port and restores previously unsupported uniforms.</summary>
    private static void RestoreAdditionalMaterials()
    {
        var source = JObject.Parse(File.ReadAllText(inputs + "shader-audit.json"));
        int[] programs = source["addedPrograms"].Values<int>().ToArray();
        var shader = Required<Shader>((string)source["additionalPort"]["destination"]);
        foreach (var row in source["materials"].Where(row => row["programs"].Values<int>().Any(programs.Contains)))
        {
            var material = Required<Material>(effects + (string)row["name"] + ".mat");
            material.shader = shader;
            var properties = row["raw"]["m_SavedProperties"];
            foreach (var pair in properties["m_Floats"])
            {
                if (material.HasProperty((string)pair[0]))
                    material.SetFloat((string)pair[0], (float)pair[1]);
            }
            foreach (var pair in properties["m_Ints"])
            {
                if (material.HasProperty((string)pair[0]))
                    material.SetInt((string)pair[0], (int)pair[1]);
            }
            foreach (var pair in properties["m_Colors"])
            {
                var value = pair[1];
                if (material.HasProperty((string)pair[0]))
                    material.SetColor((string)pair[0], new Color((float)value["r"], (float)value["g"],
                        (float)value["b"], (float)value["a"]));
            }
            foreach (var texture in ((JObject)row["textures"]).Properties())
            {
                if (!material.HasProperty(texture.Name))
                    continue;

                var slot = properties["m_TexEnvs"].Single(pair => (string)pair[0] == texture.Name)[1];
                material.SetTexture(texture.Name, Required<Texture2D>((string)texture.Value));
                material.SetTextureScale(texture.Name, new Vector2((float)slot["m_Scale"]["x"],
                    (float)slot["m_Scale"]["y"]));
                material.SetTextureOffset(texture.Name, new Vector2((float)slot["m_Offset"]["x"],
                    (float)slot["m_Offset"]["y"]));
            }
            material.shaderKeywords = row["raw"]["m_ValidKeywords"].Values<string>().ToArray();
            material.renderQueue = (int)row["raw"]["m_CustomRenderQueue"];
            EditorUtility.SetDirty(material);
        }
    }

    /// <summary>Restores the source normal Buff's idle and trigger states with its exact visibility keys.</summary>
    private static void CreateBuffAnimator()
    {
        var source = JObject.Parse(File.ReadAllText(inputs + "animator-source.json"));
        VerifyHash((string)source["controllerSource"], (string)source["controllerSha256"]);
        VerifyHash((string)source["clipSource"], (string)source["clipSha256"]);
        string clipPath = (string)source["clipDestination"];
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (!clip)
        {
            clip = new AnimationClip
            {
                name = (string)source["clipRaw"]["m_Name"],
                frameRate = (float)source["clipRaw"]["m_SampleRate"]
            };

            var curve = new AnimationCurve(source["curve"]["keys"].Select(key =>
                new Keyframe((float)key["time"], (float)key["value"])).ToArray());
            for (int index = 0; index < curve.length; index++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, index, AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetKeyRightTangentMode(curve, index, AnimationUtility.TangentMode.Constant);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(
                (string)source["curve"]["path"], typeof(GameObject), (string)source["curve"]["property"]), curve);
            AssetDatabase.CreateAsset(clip, clipPath);
        }
        string controllerPath = (string)source["destination"];
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (!controller)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = controller.layers[0].stateMachine;
            var idle = machine.AddState((string)source["defaultState"]);
            var trigger = machine.AddState((string)source["triggerState"]);
            machine.defaultState = idle;
            trigger.motion = clip;
            trigger.writeDefaultValues = true;
            idle.writeDefaultValues = true;
            var transition = trigger.AddTransition(idle);
            transition.hasExitTime = true;
            transition.exitTime = (float)source["exitTime"];
            transition.duration = (float)source["transitionDuration"];
            transition.hasFixedDuration = true;
            EditorUtility.SetDirty(controller);
        }
        string path = effects + (string)source["particle"] + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var animator = root.GetComponent<Animator>();
            if (!animator)
                animator = root.AddComponent<Animator>();

            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.updateMode = AnimatorUpdateMode.Normal;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Reuses the installed Spine importer and applies the original SkeletonData scale explicitly.</summary>
    /// <param name="bindings">Original new model and measured setup-pose scale.</param>
    private static void ImportModel(JObject bindings)
    {
        foreach (string name in bindings["models"].Where(row => (int?)row["aliasFromModelId"] == 0)
            .Select(row => (string)row["model"]).Distinct())
        {
            var asset = MiniwowBattleSceneSetup.ImportModel(name);
            var fields = new SerializedObject(asset);
            fields.FindProperty("scale").floatValue = (float)bindings["skeletonScale"];
            fields.ApplyModifiedPropertiesWithoutUndo();
            asset.Clear();
            var data = asset.GetSkeletonData(false);
            foreach (string clip in new[] { "battle_idle", "attack", "skill", "death", "birth" })
            {
                if (data.FindAnimation(clip) == null)
                    throw new InvalidDataException("Original monster animation missing: " + name + ":" + clip);
            }
            EditorUtility.SetDirty(asset);
        }
    }

    /// <summary>Appends model aliases and source effects while preserving existing room geometry and references.</summary>
    /// <param name="path">Existing native room path.</param>
    /// <param name="bindings">Frozen original model, mount and particle mappings.</param>
    /// <param name="geometryOnly">Whether to retain the current source effect catalog unchanged.</param>
    private static void BindRoom(string path, JObject bindings, bool geometryOnly)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var lane = root.GetComponent<BattleLaneView>();
            var data = new MiniwowBattleAuthoring(lane, false);
            foreach (var row in bindings["models"])
                BindModel(data, row);

            var up = new SerializedObject(lane);
            var keys = data.FindProperty("textModelIds");
            data.ApplyModifiedPropertiesWithoutUndo();
            up.Update();
            var points = up.FindProperty("upPoints");
            points.arraySize = keys.arraySize;
            for (int index = 0; index < keys.arraySize; index++)
            {
                int id = keys.GetArrayElementAtIndex(index).intValue;
                points.GetArrayElementAtIndex(index).vector3Value =
                    Vector(bindings["mounts"].Single(row => (int)row["id"] == id)["up"]);
            }
            up.ApplyModifiedPropertiesWithoutUndo();
            foreach (var play in bindings["plays"].Where(row => !geometryOnly))
            {
                int index = Key(data, "sourceEffectKeys",
                    new[] { "sourceCastEffects", "sourceHitEffects", "sourceProjectileEffects" }, (int)play["id"]);
                SetEffect(data, "sourceCastEffects", index, (string)play["cast"]);
                SetEffect(data, "sourceHitEffects", index, (string)play["hit"]);
                SetEffect(data, "sourceProjectileEffects", index, (string)play["bullet"]);
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            var particles = new SerializedObject(root.GetComponent<BattleLaneEffects>());
            var particleKeys = particles.FindProperty("buffParticleKeys");
            var particlePrefabs = particles.FindProperty("buffParticlePrefabs");
            foreach (string name in bindings["buffs"].Where(row => !geometryOnly)
                .Select(row => (string)row["particle"]).Distinct())
            {
                int index = Enumerable.Range(0, particleKeys.arraySize)
                    .Where(slot => particleKeys.GetArrayElementAtIndex(slot).stringValue == name)
                    .DefaultIfEmpty(-1).First();
                if (index < 0)
                    index = particleKeys.arraySize++;

                particlePrefabs.arraySize = particleKeys.arraySize;
                particleKeys.GetArrayElementAtIndex(index).stringValue = name;
                particlePrefabs.GetArrayElementAtIndex(index).objectReferenceValue = Effect(name);
            }
            particles.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Copies exact existing model mappings or appends the new source Boss geometry and mounts.</summary>
    /// <param name="data">Concrete room bindings.</param>
    /// <param name="row">Original monster identity and exact source-model alias.</param>
    private static void BindModel(MiniwowBattleAuthoring data, JToken row)
    {
        int id = (int)row["id"];
        int alias = (int?)row["aliasFromModelId"] ?? 0;

        string[] meshFields = { "nativeMeshPositions", "nativeMeshScales", "nativeMeshRotations",
            "nativeMeshOrders", "legacyColumns", "legacyElites", "legacyBosses" };

        string[] pointFields = { "textPoints", "buffPoints", "footPoints" };
        int monster = Key(data, "monsterIds", new[] { "monsterModels" }, id);
        int native = Key(data, "nativeModelIds", meshFields, id);
        int point = Key(data, "textModelIds", pointFields, id);
        if (alias > 0)
        {
            CopyEntry(data, "monsterIds", "monsterModels", alias, monster);
            foreach (string field in meshFields)
                CopyEntry(data, "nativeModelIds", field, alias, native);
            foreach (string field in pointFields)
                CopyEntry(data, "textModelIds", field, alias, point);
        }
        else
        {
            data.FindProperty("monsterModels").GetArrayElementAtIndex(monster).objectReferenceValue =
                MiniwowBattleSceneSetup.ImportModel((string)row["model"]);
            data.FindProperty("nativeMeshPositions").GetArrayElementAtIndex(native).vector3Value =
                Vector(row["mesh"]["position"]);
            data.FindProperty("nativeMeshScales").GetArrayElementAtIndex(native).vector3Value =
                Vector(row["mesh"]["scale"]);
            data.FindProperty("nativeMeshRotations").GetArrayElementAtIndex(native).quaternionValue =
                Rotation(row["mesh"]["rotation"]);
            data.FindProperty("nativeMeshOrders").GetArrayElementAtIndex(native).intValue =
                (int)row["mesh"]["components"].Single(part => (string)part["type"] == "MeshRenderer")
                    ["tree"]["m_SortingOrder"];
            data.FindProperty("textPoints").GetArrayElementAtIndex(point).vector3Value = Vector(row["text"]);
            data.FindProperty("buffPoints").GetArrayElementAtIndex(point).vector3Value = Vector(row["center"]);
            data.FindProperty("footPoints").GetArrayElementAtIndex(point).vector3Value = Vector(row["foot"]);
        }
        data.FindProperty("legacyColumns").GetArrayElementAtIndex(native).intValue = (int)row["column"];
        data.FindProperty("legacyElites").GetArrayElementAtIndex(native).boolValue =
            alias > 0 ? (int)row["monsterQuality"]["value"] == 1 : (bool)row["isElite"];
        data.FindProperty("legacyBosses").GetArrayElementAtIndex(native).boolValue =
            alias > 0 ? (int)row["monsterQuality"]["value"] == 2 : (bool)row["isBoss"];
    }

    /// <summary>Creates exact room meshes and original material parameters through AssetDatabase.</summary>
    /// <param name="source">Frozen original room object graph.</param>
    /// <param name="bindings">Verified existing room chosen as the lane framework source.</param>
    private static void CreateScenery(JObject source, JObject bindings)
    {
        Directory.CreateDirectory("Assets/Data/Scenes/Battle/Dependencies");
        AssetDatabase.Refresh();
        var meshes = new Dictionary<string, Mesh>();
        foreach (var row in source["meshes"])
        {
            string path = (string)row["destination"];
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                mesh = new Mesh { name = (string)row["name"] };
                mesh.vertices = row["vertices"].Select(value =>
                    new Vector3((float)value[0], (float)value[1], (float)value[2])).ToArray();
                mesh.uv = row["uv"].Select(value => new Vector2((float)value[0], (float)value[1])).ToArray();
                mesh.triangles = row["triangles"].Select(value => (int)value).ToArray();
                mesh.RecalculateBounds();
                mesh.RecalculateNormals();
                AssetDatabase.CreateAsset(mesh, path);
            }
            meshes.Add((string)row["id"], mesh);
        }
        var materials = source["materials"].ToDictionary(row => (string)row["id"], CreateMaterial);
        foreach (var room in source["rooms"])
        {
            string path = (string)room["destination"];
            if (!File.Exists(path) && !AssetDatabase.CopyAsset((string)bindings["existingRooms"][0]["path"], path))
                throw new IOException("Could not copy the existing lane framework: " + path);

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.name = (string)room["name"];
                foreach (var child in room["children"])
                {
                    var previous = root.transform.Find((string)child["name"]);
                    if (previous)
                        Object.DestroyImmediate(previous.gameObject);

                    CreateNode(child, root.transform, meshes, materials);
                }
                var fields = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>(), false);
                var rooms = root.transform.Find("rooms");
                fields.FindProperty("rooms").objectReferenceValue = rooms;
                fields.FindProperty("parallax").arraySize = 3;
                for (int index = 0; index < 3; index++)
                    fields.FindProperty("parallax").GetArrayElementAtIndex(index).objectReferenceValue =
                        rooms.Find(index.ToString());

                fields.FindProperty("heroTeamPosition").vector3Value = root.transform.Find("team_0").localPosition;
                fields.FindProperty("enemyTeamPosition").vector3Value = root.transform.Find("team_1").localPosition;
                fields.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }

    /// <summary>Creates or updates one source map material while preserving its persistent GUID.</summary>
    /// <param name="row">Raw original properties and exact imported texture slots.</param>
    /// <returns>The source-compatible native map material.</returns>
    private static Material CreateMaterial(JToken row)
    {
        string path = (string)row["destination"];
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Miniwow/SourceMapUnlit"));
            AssetDatabase.CreateAsset(material, path);
        }
        var properties = row["raw"]["m_SavedProperties"];
        foreach (var pair in properties["m_Floats"])
        {
            if (material.HasProperty((string)pair[0]))
                material.SetFloat((string)pair[0], (float)pair[1]);
        }
        foreach (var pair in properties["m_Colors"])
        {
            var color = pair[1];
            if (material.HasProperty((string)pair[0]))
                material.SetColor((string)pair[0], new Color((float)color["r"], (float)color["g"],
                    (float)color["b"], (float)color["a"]));
        }
        foreach (var texture in ((JObject)row["textures"]).Properties())
        {
            var slot = properties["m_TexEnvs"].Single(pair => (string)pair[0] == texture.Name)[1];
            material.SetTexture(texture.Name, Required<Texture2D>((string)texture.Value));
            material.SetTextureScale(texture.Name, new Vector2((float)slot["m_Scale"]["x"],
                (float)slot["m_Scale"]["y"]));
            material.SetTextureOffset(texture.Name, new Vector2((float)slot["m_Offset"]["x"],
                (float)slot["m_Offset"]["y"]));
        }
        material.shaderKeywords = row["raw"]["m_ValidKeywords"].Values<string>().ToArray();
        material.renderQueue = (int)row["raw"]["m_CustomRenderQueue"];
        material.SetFloat("_CaptureAlphaSrc", material.GetFloat("_SrcColorBlend"));
        material.SetFloat("_CaptureAlphaDst", material.GetFloat("_DstColorBlend"));
        EditorUtility.SetDirty(material);

        return material;
    }

    /// <summary>Restores one original map node and its mesh, material slots and runtime renderer order.</summary>
    /// <param name="row">Exact original object and transform data.</param>
    /// <param name="parent">Native original parent.</param>
    /// <param name="meshes">Source CAB and PathID to native mesh mapping.</param>
    /// <param name="materials">Source CAB and PathID to native material mapping.</param>
    private static void CreateNode(JToken row, Transform parent,
        Dictionary<string, Mesh> meshes, Dictionary<string, Material> materials)
    {
        var node = new GameObject((string)row["name"]);
        node.layer = parent.gameObject.layer;
        node.transform.SetParent(parent, false);
        node.transform.localPosition = Vector(row["position"]);
        node.transform.localScale = Vector(row["scale"]);
        node.transform.localRotation = Rotation(row["rotation"]);
        if (row["mesh"] != null)
            node.AddComponent<MeshFilter>().sharedMesh = meshes[(string)row["mesh"]];
        if (row["renderer"] != null)
        {
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = row["materials"].Select(value => materials[(string)value]).ToArray();
            int order = (int)row["renderer"]["m_SortingOrder"];
            renderer.sortingOrder = order == 0 ? -100 : order;
            renderer.enabled = (bool)row["renderer"]["m_Enabled"];
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        foreach (var child in row["children"])
            CreateNode(child, node.transform, meshes, materials);

        node.SetActive((bool)row["active"]);
    }

    /// <summary>Appends frozen report room paths without changing the legacy fixed or random references.</summary>
    /// <param name="source">Original room destinations consumed by new frozen reports.</param>
    private static void BindPage(JObject source)
    {
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var fields = new SerializedObject(root.GetComponent<UIFight>());
            var paths = fields.FindProperty("roomPaths");
            var rooms = fields.FindProperty("stageRooms");
            foreach (var row in source["rooms"])
            {
                string path = (string)row["destination"];
                int index = Enumerable.Range(0, paths.arraySize)
                    .Where(slot => paths.GetArrayElementAtIndex(slot).stringValue == path)
                    .DefaultIfEmpty(-1).First();
                if (index < 0)
                    index = paths.arraySize++;

                rooms.arraySize = paths.arraySize;
                paths.GetArrayElementAtIndex(index).stringValue = path;
                rooms.GetArrayElementAtIndex(index).objectReferenceValue =
                    Required<GameObject>(path).GetComponent<BattleLaneView>();
            }
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, page);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Appends one model or play key while retaining every prior serialized entry.</summary>
    /// <param name="data">Concrete room bindings.</param>
    /// <param name="name">Integer key field.</param>
    /// <param name="parallel">Parallel payload fields sharing key order.</param>
    /// <param name="id">Original configuration identity.</param>
    /// <returns>The existing or appended entry index.</returns>
    private static int Key(MiniwowBattleAuthoring data, string name, string[] parallel, int id)
    {
        var keys = data.FindProperty(name);
        int index = Find(keys, id);
        if (index < 0)
        {
            index = keys.arraySize++;
            keys.GetArrayElementAtIndex(index).intValue = id;
        }
        foreach (string field in parallel)
            data.FindProperty(field).arraySize = keys.arraySize;

        return index;
    }

    /// <summary>Finds one exact original integer key.</summary>
    /// <param name="keys">Serialized key array.</param>
    /// <param name="id">Original configuration identity.</param>
    /// <returns>The index, or minus one when absent.</returns>
    private static int Find(SerializedProperty keys, int id)
    {
        for (int index = 0; index < keys.arraySize; index++)
        {
            if (keys.GetArrayElementAtIndex(index).intValue == id)
                return index;
        }

        return -1;
    }

    /// <summary>Copies an explicitly source-equivalent model entry to its own identity.</summary>
    /// <param name="data">Concrete room bindings.</param>
    /// <param name="keys">Source identity array.</param>
    /// <param name="field">Parallel payload field.</param>
    /// <param name="alias">Source-equivalent original identity.</param>
    /// <param name="index">Destination entry.</param>
    private static void CopyEntry(MiniwowBattleAuthoring data, string keys, string field, int alias, int index)
    {
        var values = data.FindProperty(field);
        var source = values.GetArrayElementAtIndex(Find(data.FindProperty(keys), alias));
        var target = values.GetArrayElementAtIndex(index);
        CopyEntry(source, target);
    }

    /// <summary>Copies a parallel native field after the source and destination slots have been resolved.</summary>
    /// <param name="source">The existing model payload.</param>
    /// <param name="target">The matching field for the new monster identity.</param>
    private static void CopyEntry(SerializedProperty source, SerializedProperty target)
    {
        switch (source.propertyType)
        {
            case SerializedPropertyType.ObjectReference:
                target.objectReferenceValue = source.objectReferenceValue;
                break;
            case SerializedPropertyType.Vector3:
                target.vector3Value = source.vector3Value;
                break;
            case SerializedPropertyType.Quaternion:
                target.quaternionValue = source.quaternionValue;
                break;
            case SerializedPropertyType.Boolean:
                target.boolValue = source.boolValue;
                break;
            default:
                target.intValue = source.intValue;
                break;
        }
    }

    /// <summary>Resolves one original cast, hit or projectile slot including explicit empty source values.</summary>
    /// <param name="data">Concrete room effects.</param>
    /// <param name="field">Parallel native effect field.</param>
    /// <param name="index">Original skill-play entry.</param>
    /// <param name="name">Original full particle key.</param>
    private static void SetEffect(MiniwowBattleAuthoring data, string field, int index, string name)
    {
        data.FindProperty(field).GetArrayElementAtIndex(index).objectReferenceValue = Effect(name);
    }

    /// <summary>Resolves an original particle key to its persistent source-owned prefab.</summary>
    /// <param name="name">Original key, optionally empty for an absent effect.</param>
    /// <returns>The source prefab, or null for an explicit empty source key.</returns>
    private static GameObject Effect(string name)
    {
        if (string.IsNullOrEmpty(name))
            return null;

        return Required<GameObject>(effects + name.Split('/').Last() + ".prefab");
    }

    /// <summary>Reads one exact persistent native dependency.</summary>
    /// <typeparam name="T">Required native object type.</typeparam>
    /// <param name="path">Exact source-identified destination.</param>
    /// <returns>The persistent native asset.</returns>
    private static T Required<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset)
            throw new InvalidDataException("Missing original battle asset: " + path);

        return asset;
    }

    /// <summary>Rejects changed original source or reused destination bytes before asset authoring.</summary>
    /// <param name="path">Original source or exact native destination.</param>
    /// <param name="expected">Reviewed SHA256.</param>
    private static void VerifyHash(string path, string expected)
    {
        using (var sha = SHA256.Create())
        {
            string actual = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)))
                .Replace("-", string.Empty).ToLowerInvariant();
            if (actual != expected)
                throw new InvalidDataException("Original battle resource hash changed: " + path);
        }
    }

    /// <summary>Reads one original native vector without rounding.</summary>
    /// <param name="value">Original vector fields.</param>
    /// <returns>The exact decoded native vector.</returns>
    private static Vector3 Vector(JToken value)
    {
        return new Vector3((float)value["x"], (float)value["y"], (float)value["z"]);
    }

    /// <summary>Reads one original native quaternion without converting through Euler angles.</summary>
    /// <param name="value">Original quaternion fields.</param>
    /// <returns>The exact decoded native quaternion.</returns>
    private static Quaternion Rotation(JToken value)
    {
        return new Quaternion((float)value["x"], (float)value["y"], (float)value["z"], (float)value["w"]);
    }

    /// <summary>Bind verified shared hit responses without rewriting existing action timeline cues.</summary>
    /// <param name="dryRun">Validate all inputs and lane owners without saving prefabs.</param>
    /// <returns>Persistent room identities and whether each catalogue was changed.</returns>
    private static JObject InstallReactionAudio(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();

        return BindRoomAudio(dryRun, JObject.Parse(File.ReadAllText("Library/GameCLI/MW073/reactions.json")));
    }

    /// <summary>Updates only the named sound groups on existing room audio owners.</summary>
    /// <param name="dryRun">Whether to discard all edits.</param>
    /// <param name="plan">Verified clip groups and room asset paths.</param>
    /// <returns>Room changes by asset path.</returns>
    internal static JObject BindRoomAudio(bool dryRun, JObject plan)
    {
        const string folder = "Assets/Data/Widgets/Battle/Sounds/";
        var groups = ((JObject)plan["groups"]).Properties().ToDictionary(group => group.Name,
            group => group.Value.Values<string>().Select(key => Required<AudioClip>(folder + key + ".wav")).ToArray());
        var report = new JObject();
        foreach (string path in plan["rooms"].Values<string>())
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var effects = new SerializedObject(root.GetComponent<BattleLaneEffects>());
                if (!effects.FindProperty("battleAudio").objectReferenceValue || !root.GetComponent<BattleLaneView>())
                    throw new InvalidDataException(path);

                foreach (var group in groups)
                {
                    var clips = effects.FindProperty(group.Key);
                    clips.arraySize = group.Value.Length;
                    for (int i = 0; i < group.Value.Length; i++)
                        clips.GetArrayElementAtIndex(i).objectReferenceValue = group.Value[i];
                }
                if (plan["actors"] != null)
                {
                    var ids = plan["actors"].Where(row => (bool)row["combat"]).Select(row => (int)row["hero"]).ToArray();
                    var voices = effects.FindProperty("voicedHeroIds");
                    voices.arraySize = ids.Length;
                    for (int i = 0; i < ids.Length; i++)
                        voices.GetArrayElementAtIndex(i).intValue = ids[i];
                }
                effects.FindProperty("reactionVolume").floatValue = (float)plan["volume"];
                bool changed = effects.hasModifiedProperties;
                if (!dryRun && effects.ApplyModifiedPropertiesWithoutUndo()
                    && !PrefabUtility.SaveAsPrefabAsset(root, path))
                    throw new IOException(path);

                report.Add(path, new JObject
                {
                    ["guid"] = AssetDatabase.AssetPathToGUID(path),
                    ["changed"] = changed
                });
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        return report;
    }
}
