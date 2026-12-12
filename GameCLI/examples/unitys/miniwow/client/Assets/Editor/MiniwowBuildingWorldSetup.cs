using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>Authors verified building growth models, effects and entrances through existing native tools.</summary>
[InitializeOnLoad]
public static class MiniwowBuildingWorldSetup
{
    /// <summary>Explicit edit-mode request consumed by the existing Miniwow authoring pattern.</summary>
    private const string requestPath = "Library/GameCLI/BuildingGrowth/world.request.json";

    /// <summary>Raw result of the requested preview or native authoring operation.</summary>
    private const string resultPath = "Library/GameCLI/BuildingGrowth/world-result.json";

    /// <summary>Verified original model graphs and reused native material identities.</summary>
    private const string manifestPath = "../tools/building-system/logic/world-models/manifest.json";

    /// <summary>Model dependency files in the existing neutral scene export schema.</summary>
    private const string modelFolder = "../tools/building-system/logic/world-models";

    /// <summary>Original construction and upgrade particle modules collected by the existing recovery tool.</summary>
    private const string effectSource = "../tools/building-system/logic/world-effects-source.json";

    /// <summary>Exact original material programs, native stream consumers and texture sampling state.</summary>
    private const string effectShaderAudit = "../tools/building-system/logic/building-shader-audit.json";

    /// <summary>Building-only port of the four programs selected by the original five materials.</summary>
    private const string effectShaderSource = "../tools/building-system/logic/SourceBuildingParticle.shader";

    /// <summary>Product-owned original dependencies and native effect prefabs.</summary>
    private const string assetFolder = "Assets/Data/Scenes/Home/BuildingGrowth";

    /// <summary>Verified original missing-mount fallback and five-view required native contracts.</summary>
    private const string constructionPolicy =
        "../tools/building-system/fixes/construction-visible-countdown-r01/policy.json";

    /// <summary>Existing serialized entrance page whose GUID and current references are retained.</summary>
    private const string entriesPath = "Assets/Data/Widgets/Home/UIHomeBuildingEntries.prefab";

    /// <summary>Registers explicit requests without automatically authoring or opening any scene.</summary>
    static MiniwowBuildingWorldSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Validates the recovered graphs and their exact existing dependencies before native writes.</summary>
    /// <returns>The source hashes required by the matching apply request.</returns>
    public static string Preview()
    {
        var data = JObject.Parse(File.ReadAllText(manifestPath));
        foreach (var row in data["models"])
        {
            string path = modelFolder + "/" + row["file"];
            if (Hash(path) != (string)row["sha256"])
                throw new InvalidDataException("Original building graph differs from its evidence: " + path);
        }

        foreach (var row in data["meshes"])
        {
            string path = modelFolder + "/" + row["file"];
            if (Hash(path) != (string)row["sha256"])
                throw new InvalidDataException("Original building mesh differs from its evidence: " + path);
        }

        foreach (var row in data["materials"])
        {
            string path = (string)row["nativePath"];
            if (!AssetDatabase.LoadAssetAtPath<Material>(path) || Hash(path) != (string)row["nativeSha256"])
                throw new InvalidDataException("Original shared building material differs: " + path);
        }

        var effects = JArray.Parse(File.ReadAllText(effectSource));

        return new JObject
        {
            ["manifestSha256"] = Hash(manifestPath),
            ["effectsSha256"] = Hash(effectSource),
            ["effectShaderSha256"] = Hash(effectShaderSource),
            ["effectShaderAuditSha256"] = Hash(effectShaderAudit),
            ["models"] = data["models"].DeepClone(),
            ["meshCount"] = data["meshes"].Count(),
            ["sharedMaterialCount"] = data["materials"].Count(),
            ["effects"] = new JArray(effects.Select(row => (string)row["name"])),
            ["nativeSceneAndPrefabWrites"] = false
        }.ToString();
    }

    /// <summary>Installs only source-backed building growth assets and extends existing scene and page bindings.</summary>
    /// <param name="expectedManifestHash">Immediately preceding validated model manifest hash.</param>
    /// <param name="expectedEffectsHash">Immediately preceding validated particle source hash.</param>
    /// <returns>The applied source identities, scene resident order and actual effect lifetimes.</returns>
    public static string Apply(string expectedManifestHash, string expectedEffectsHash)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Building world authoring requires exclusive edit mode.");
        if (Hash(manifestPath) != expectedManifestHash || Hash(effectSource) != expectedEffectsHash)
            throw new InvalidDataException("Building source changed after preview.");

        Preview();
        var data = JObject.Parse(File.ReadAllText(manifestPath));
        var meshes = ImportMeshes(data);
        var materials = data["materials"].ToDictionary(row => (string)row["id"], row =>
            AssetDatabase.LoadAssetAtPath<Material>((string)row["nativePath"]));
        ImportEffects();
        string path = (string)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"))
            ["data"]["10002"]["Path"];
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        JArray residents;
        JArray effectLifetimes;
        try
        {
            var nodes = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var home = nodes.Select(node => node.GetComponent<HomeScene>()).Single(component => component);
            var opening = home.GetComponent<HomeOpeningScene>();
            var fields = new SerializedObject(opening);
            foreach (var row in data["models"])
            {
                int id = (int)row["buildingId"];
                var building = nodes.Single(node => node.name.EndsWith("_" + id)
                    && node.parent && node.parent.name == "BuildingRoot");
                var anchor = building.Find("Model");
                var graph = JObject.Parse(File.ReadAllText(modelFolder + "/" + row["file"]));
                MiniwowAuctionSetup.InstallModel(graph, anchor, meshes, materials);
                string field = id == 60003 ? "accessories" : "armor";
                var built = anchor.Find((string)graph["nodes"][0]["name"]).gameObject;
                fields.FindProperty(field + "Built").objectReferenceValue = built;
                string initialName = id == 60003 ? "AccessoriesStore_initial" : "tailor_initial";
                fields.FindProperty(field + "Initial").objectReferenceValue = anchor.Find(initialName).gameObject;
                anchor.Find((string)graph["nodes"][0]["name"]).gameObject.SetActive(false);
            }

            fields.ApplyModifiedPropertiesWithoutUndo();
            residents = BindResidents(home, nodes, data);
            effectLifetimes = BindWorldEffects(opening, nodes, data);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }

        BindEntrances(residents, data);
        AssetDatabase.SaveAssets();

        return new JObject
        {
            ["ok"] = true,
            ["manifestSha256"] = expectedManifestHash,
            ["effectsSha256"] = expectedEffectsHash,
            ["residents"] = residents,
            ["effectLifetimes"] = effectLifetimes,
            ["entriesGuid"] = AssetDatabase.AssetPathToGUID(entriesPath),
            ["formalMetadataRefreshRequired"] = true
        }.ToString();
    }

    /// <summary>Reports reviewed building-only shader inputs without writing native assets or opening scenes.</summary>
    /// <returns>The exact source hashes and existing material identities for a matching repair request.</returns>
    public static string PreviewEffectMaterials()
    {
        var audit = JObject.Parse(File.ReadAllText(effectShaderAudit));
        if (Hash(effectSource) != (string)audit["effectsSourceSha256"]
            || Hash(effectShaderSource) != (string)audit["portSha256"])
            throw new InvalidDataException("Building shader source differs from its exact program audit.");
        foreach (var sampler in audit["materials"].SelectMany(material => material["samplers"]))
        {
            if (Hash((string)sampler["destination"]) != (string)sampler["recoveredPngSha256"])
                throw new InvalidDataException("Recovered building texture changed after source pixel verification.");
        }


        return new JObject
        {
            ["effectShaderSha256"] = Hash(effectShaderSource),
            ["effectShaderAuditSha256"] = Hash(effectShaderAudit),
            ["effectsSha256"] = Hash(effectSource),
            ["programs"] = audit["selectedPrograms"].DeepClone(),
            ["materials"] = new JArray(audit["materials"].Select(row => new JObject
            {
                ["name"] = row["name"].DeepClone(),
                ["guid"] = AssetDatabase.AssetPathToGUID(assetFolder + "/" + (string)row["name"] + ".mat")
            })),
            ["nativeWrites"] = false
        }.ToString();
    }

    /// <summary>Reauthors only the existing growth effects and their five original material identities.</summary>
    /// <param name="expectedShaderHash">Reviewed building-only shader source hash.</param>
    /// <param name="expectedAuditHash">Reviewed exact source program, material and sampler evidence hash.</param>
    /// <returns>Actual native shader, material and particle stream identities after the repair.</returns>
    public static string RepairEffectMaterials(string expectedShaderHash, string expectedAuditHash)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Building effect repair requires exclusive edit mode.");
        if (Hash(effectShaderSource) != expectedShaderHash || Hash(effectShaderAudit) != expectedAuditHash)
            throw new InvalidDataException("Building effect shader changed after review.");

        ImportEffects();
        AssetDatabase.SaveAssets();
        var audit = JObject.Parse(File.ReadAllText(effectShaderAudit));
        var particles = new JArray();
        foreach (var source in JArray.Parse(File.ReadAllText(effectSource)))
        {
            string path = assetFolder + "/" + (string)source["name"] + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            foreach (var particle in prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                var streams = new List<ParticleSystemVertexStream>();
                particle.GetComponent<ParticleSystemRenderer>().GetActiveVertexStreams(streams);
                particles.Add(new JObject
                {
                    ["prefab"] = path,
                    ["name"] = particle.name,
                    ["streams"] = new JArray(streams.Select(stream => (int)stream)),
                    ["customData"] = JObject.Parse(EditorJsonUtility.ToJson(particle))
                        ["ParticleSystem"]["CustomDataModule"]
                });
            }
        }

        string shaderPath = assetFolder + "/SourceBuildingParticle.shader";

        return new JObject
        {
            ["shaderSha256"] = Hash(shaderPath),
            ["shaderGuid"] = AssetDatabase.AssetPathToGUID(shaderPath),
            ["materials"] = new JArray(audit["materials"].Select(row => new JObject
            {
                ["name"] = row["name"].DeepClone(),
                ["guid"] = AssetDatabase.AssetPathToGUID(assetFolder + "/" + (string)row["name"] + ".mat"),
                ["programs"] = row["programs"].DeepClone(),
                ["native"] = JObject.Parse(EditorJsonUtility.ToJson(AssetDatabase.LoadAssetAtPath<Material>(
                    assetFolder + "/" + (string)row["name"] + ".mat")))
            })),
            ["samplers"] = new JArray(audit["materials"].SelectMany(material => material["samplers"])
                .Select(row => new JObject
                {
                    ["path"] = row["destination"].DeepClone(),
                    ["native"] = JObject.Parse(EditorJsonUtility.ToJson(
                        AssetImporter.GetAtPath((string)row["destination"])))
                })),
            ["particles"] = particles
        }.ToString();
    }

    /// <summary>Inspects or repairs only construction references while retaining unrelated scene and asset state.</summary>
    /// <param name="operation">Explicit stopped preview, repair or saved verification request.</param>
    /// <param name="request">Reviewed scene and original-policy hashes for a repair.</param>
    /// <returns>Actual required references, exact native save boundary and saved-reload evidence.</returns>
    private static string ConstructionAnchors(string operation, JObject request)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPaused)
            throw new InvalidOperationException("Construction anchor authoring requires stopped, unpaused edit mode.");

        string path = (string)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"))
            ["data"]["10002"]["Path"];
        string beforeHash = Hash(path);
        string policyHash = Hash(constructionPolicy);
        bool repair = operation == "repairConstructionAnchors";
        bool preview = operation == "previewConstructionAnchors";
        if (repair && (beforeHash != (string)request["sceneSha256"]
            || policyHash != (string)request["policySha256"]))
            throw new InvalidDataException("Construction anchor inputs changed after the reviewed stopped preview.");

        var active = SceneManager.GetActiveScene();
        string activePath = active.path;
        var scene = SceneManager.GetSceneByPath(path);
        bool wasLoaded = scene.isLoaded;
        if (wasLoaded && scene.isDirty)
            throw new InvalidOperationException("The narrow repair cannot save unrelated unsaved Home scene edits.");
        if (!wasLoaded)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        var others = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
            .Where(item => item.handle != scene.handle).ToArray();
        bool[] otherDirty = others.Select(item => item.isDirty).ToArray();
        bool saved = false;
        try
        {
            var before = InspectConstructionAnchors(scene, preview || repair);
            var dependencies = ConstructionDependencies(path);
            var changedIds = before.Where(row => (bool)row["constructionAnchorNeedsUpdate"])
                .Select(row => (string)row["viewFileId"]).ToArray();
            string original = File.ReadAllText(path);
            string archive = "Library/GameCLI/BuildingGrowth/construction-anchor-evidence/" + beforeHash + ".bin";
            if (repair)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(archive));
                if (!File.Exists(archive))
                    File.Copy(path, archive);
                if (Hash(archive) != beforeHash)
                    throw new InvalidDataException(
                        "The immutable pre-repair scene byte archive differs from its hash.");

                foreach (var view in scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<HomeBuildingWorldView>(true)))
                {
                    var fields = new SerializedObject(view);
                    int id = fields.FindProperty("buildingId").intValue;
                    var expected = ConstructionAnchor(view.transform, id);
                    if (fields.FindProperty("constructionAnchor").objectReferenceValue != expected)
                    {
                        fields.FindProperty("constructionAnchor").objectReferenceValue = expected;
                        fields.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                InspectConstructionAnchors(scene, false);
                if (changedIds.Length > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene))
                        throw new IOException("Native construction anchor scene save failed.");
                    saved = true;
                    if (MaskConstructionReferences(original, changedIds)
                        != MaskConstructionReferences(File.ReadAllText(path), changedIds))
                        throw new InvalidDataException(
                            "Native save changed scene fields beyond the three permitted construction anchors.");
                }
            }

            JArray reloaded;
            if (repair || !preview)
            {
                if (SceneManager.sceneCount == 1)
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                else
                {
                    if (!EditorSceneManager.CloseScene(scene, true))
                        throw new IOException("The saved Home scene could not be unloaded for required verification.");
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                }

                reloaded = InspectConstructionAnchors(scene, false);
            }
            else
                reloaded = new JArray();

            if (!JToken.DeepEquals(dependencies, ConstructionDependencies(path)))
                throw new InvalidDataException(
                    "Construction reference repair changed a protected dependency or metadata file.");

            return new JObject
            {
                ["scenePath"] = path,
                ["sceneSha256Before"] = beforeHash,
                ["sceneSha256After"] = Hash(path),
                ["policySha256"] = policyHash,
                ["before"] = before,
                ["reloaded"] = reloaded,
                ["changedViewFileIds"] = repair ? new JArray(changedIds) : new JArray(),
                ["sceneSaved"] = saved,
                ["beforeBytesArchive"] = repair ? archive : null,
                ["protectedDependencies"] = dependencies,
                ["onlyConstructionReferenceFieldsChanged"] = repair,
                ["unrelatedDirtyScenesPreserved"] = true,
                ["nativeDynamicAcceptance"] = false
            }.ToString();
        }
        finally
        {
            if (repair && !saved && scene.isDirty && SceneManager.sceneCount == 1)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (scene.isLoaded && (!wasLoaded || (repair && !saved && scene.isDirty)))
                EditorSceneManager.CloseScene(scene, true);
            if (wasLoaded && !scene.isLoaded)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            if (wasLoaded && activePath == path)
                SceneManager.SetActiveScene(scene);
            else if (active.IsValid() && active.isLoaded)
                SceneManager.SetActiveScene(active);

            for (int index = 0; index < others.Length; index++)
            {
                if (!others[index].isLoaded || others[index].isDirty != otherDirty[index])
                    throw new InvalidOperationException("An unrelated scene's loaded or dirty state changed.");
            }
        }
    }

    /// <summary>Resolves the retained source mount or the documented forge visibility adaptation.</summary>
    /// <param name="building">Existing original scene building root; never moved or replaced.</param>
    /// <param name="id">Original building identity.</param>
    /// <returns>The unchanged service PeopleBubble or the forge's existing original Bubble.</returns>
    private static Transform ConstructionAnchor(Transform building, int id)
    {
        var row = JObject.Parse(File.ReadAllText(constructionPolicy))["views"]
            .Single(value => (int)value["buildingId"] == id);
        if (building.name != (string)row["building"] || !building.parent || building.parent.name != "BuildingRoot")
            throw new InvalidDataException("Construction anchor building differs from the original source identity.");
        bool forge = (string)row["mode"] == "OriginalBubblePresentation";
        var anchor = building.Find(forge ? "Bubble" : "PeopleBubble");
        if (!anchor || (forge && building.Find("PeopleBubble")))
            throw new InvalidDataException("The exact existing source construction mount is required.");
        var original = row[forge ? "sourceBubble" : "sourcePeopleBubble"];
        if (!anchor.localPosition.Equals(Vector(original["localPosition"]))
            || !anchor.localRotation.Equals(original["localRotation"].ToObject<Quaternion>())
            || !anchor.localScale.Equals(Vector(original["localScale"])))
            throw new InvalidDataException("Original construction mount transform differs from its source graph.");

        return anchor;
    }

    /// <summary>Checks all five required view contracts without accepting nulls as a clean missing-reference count.</summary>
    /// <param name="scene">Only the configured Home scene being inspected.</param>
    /// <param name="allowMissing">Whether the three documented null or world-zero forge references may be migrated.</param>
    /// <returns>The complete required view and original transform identities.</returns>
    private static JArray InspectConstructionAnchors(Scene scene, bool allowMissing)
    {
        var views = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<HomeBuildingWorldView>(true)).ToArray();
        var opening = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<HomeOpeningScene>(true)).Single();
        var registered = new SerializedObject(opening).FindProperty("buildingGrowthViews");
        var policy = JObject.Parse(File.ReadAllText(constructionPolicy));
        if (views.Length != 5 || registered.arraySize != 5)
            throw new InvalidDataException("Exactly five source growth views and registrations are required.");

        var result = new JArray();
        foreach (var row in policy["views"])
        {
            int id = (int)row["buildingId"];
            var view = views.Single(item => new SerializedObject(item).FindProperty("buildingId").intValue == id);
            var fields = new SerializedObject(view);
            var expected = ConstructionAnchor(view.transform, id);
            var current = (Transform)fields.FindProperty("constructionAnchor").objectReferenceValue;
            bool missing = !current;
            bool needsUpdate = current != expected;
            bool legacyForge = (string)row["mode"] == "OriginalBubblePresentation"
                && (missing || (current == view.transform && view.transform.position.Equals(Vector3.zero)));
            if (needsUpdate && (!allowMissing || !legacyForge))
                throw new InvalidDataException(
                    "Construction reference is neither its approved source mount"
                    + " nor the documented old forge fallback.");
            if (!Enumerable.Range(0, registered.arraySize)
                .Any(index => registered.GetArrayElementAtIndex(index).objectReferenceValue == view))
                throw new InvalidDataException("A required view is absent from the opening owner's actual array.");
            if (fields.FindProperty("scene").objectReferenceValue != opening
                || fields.FindProperty("repairAnchor").objectReferenceValue != view.transform.Find("Bubble"))
                throw new InvalidDataException(
                    "A required view scene owner or repair mount differs from its original source.");

            var smoke = (GameObject)fields.FindProperty("constructionSmoke").objectReferenceValue;
            var glow = (GameObject)fields.FindProperty("upgradeGlow").objectReferenceValue;
            if (!smoke || !glow || !view.transform.Find("Bubble")
                || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(smoke) != (string)row["smokePrefab"]
                || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(glow) != (string)policy["upgradePrefab"]
                || glow.transform.parent != view.transform.Find("Bubble")
                || smoke.transform.parent != opening.transform.Find("BuildingGrowthEffects"))
                throw new InvalidDataException(
                    "A required construction or upgrade effect differs from its original prefab owner.");
            foreach (string field in new[] { "constructionSeconds", "smokeSeconds", "upgradeSeconds" })
            {
                if (fields.FindProperty(field).floatValue != (float)row[field])
                    throw new InvalidDataException(
                        "Construction repair cannot alter the original effect clocks: " + field);
            }

            result.Add(new JObject
            {
                ["buildingId"] = id,
                ["viewFileId"] = GlobalObjectId.GetGlobalObjectIdSlow(view).targetObjectId.ToString(),
                ["viewInstanceId"] = view.GetInstanceID(),
                ["sourceMode"] = row["mode"].DeepClone(),
                ["missingConstructionAnchor"] = missing,
                ["constructionAnchorNeedsUpdate"] = needsUpdate,
                ["legacyForgeFallback"] = legacyForge,
                ["constructionAnchor"] = current ? ConstructionTransform(current) : null,
                ["expectedConstructionAnchor"] = ConstructionTransform(expected),
                ["repairAnchor"] = ConstructionTransform(
                    (Transform)fields.FindProperty("repairAnchor").objectReferenceValue),
                ["sceneOwner"] = GlobalObjectId.GetGlobalObjectIdSlow(opening).ToString(),
                ["smokePrefab"] = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(smoke),
                ["upgradePrefab"] = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(glow),
                ["constructionSeconds"] = fields.FindProperty("constructionSeconds").floatValue,
                ["smokeSeconds"] = fields.FindProperty("smokeSeconds").floatValue,
                ["upgradeSeconds"] = fields.FindProperty("upgradeSeconds").floatValue
            });
        }

        return result;
    }

    /// <summary>Records the actual transform, parent and instance without moving or manufacturing a mount.</summary>
    /// <param name="target">Required existing source transform.</param>
    /// <returns>Exact native identity and world/local transform values.</returns>
    private static JObject ConstructionTransform(Transform target)
    {
        Vector3 position = target.position;
        Quaternion rotation = target.rotation;
        Vector3 scale = target.lossyScale;
        Vector3 localPosition = target.localPosition;
        Quaternion localRotation = target.localRotation;
        Vector3 localScale = target.localScale;

        return new JObject
        {
            ["name"] = target.name,
            ["globalId"] = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString(),
            ["instanceId"] = target.GetInstanceID(),
            ["parentId"] = target.parent ? GlobalObjectId.GetGlobalObjectIdSlow(target.parent).ToString() : null,
            ["parentName"] = target.parent ? target.parent.name : null,
            ["position"] = new JArray(position.x, position.y, position.z),
            ["rotation"] = new JArray(rotation.x, rotation.y, rotation.z, rotation.w),
            ["scale"] = new JArray(scale.x, scale.y, scale.z),
            ["localPosition"] = new JArray(localPosition.x, localPosition.y, localPosition.z),
            ["localRotation"] = new JArray(localRotation.x, localRotation.y, localRotation.z, localRotation.w),
            ["localScale"] = new JArray(localScale.x, localScale.y, localScale.z)
        };
    }

    /// <summary>Freezes every existing scene dependency and metadata without saving unrelated dirty assets.</summary>
    /// <param name="path">Actual configured scene path.</param>
    /// <returns>Exact file hashes, including the retained scene metadata.</returns>
    private static JObject ConstructionDependencies(string path)
    {
        var paths = AssetDatabase.GetDependencies(path, true).Where(item => item != path)
            .Concat(new[] { path + ".meta" }).ToArray();
        var result = new JObject();
        foreach (string item in paths.SelectMany(item => new[] { item, item + ".meta" })
            .Distinct().OrderBy(item => item))
        {
            if (File.Exists(item))
                result[item] = Hash(item);
        }

        return result;
    }

    /// <summary>Masks only the three permitted reference fields for a read-only exact native scene save comparison.</summary>
    /// <param name="text">Before or after native scene serialization; never written by this method.</param>
    /// <param name="fileIds">Existing view component identifiers whose documented construction fields may change.</param>
    /// <returns>Scene text with only permitted fields masked and line endings normalized for comparison.</returns>
    private static string MaskConstructionReferences(string text, string[] fileIds)
    {
        foreach (string id in fileIds)
        {
            string pattern = @"(?ms)^--- !u!114 &" + Regex.Escape(id) + @"(?: stripped)?\r?\n.*?(?=^--- !u!|\z)";
            var blocks = Regex.Matches(text, pattern);
            if (blocks.Count != 1)
                throw new InvalidDataException("Native saved view identifier was not unique: " + id);

            var field = new Regex(@"(?m)^  constructionAnchor: \{fileID: -?\d+\}\r?$");
            if (field.Matches(blocks[0].Value).Count != 1)
                throw new InvalidDataException("Native saved view lacks its exact construction field: " + id);

            text = Regex.Replace(text, pattern, match =>
            {
                return field.Replace(match.Value, "  constructionAnchor: <permitted-reference>");
            });
        }

        return text.Replace("\r\n", "\n");
    }

    /// <summary>Consumes one explicit preview or hash-matched apply request while the editor is idle.</summary>
    private static void Poll()
    {
        if (!File.Exists(requestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        try
        {
            var request = JObject.Parse(File.ReadAllText(requestPath));
            File.Delete(requestPath);
            string operation = (string)request["operation"];
            string result;
            if (operation == "preview")
                result = Preview();
            else if (operation == "apply")
                result = Apply((string)request["manifestSha256"], (string)request["effectsSha256"]);
            else if (operation == "previewEffectMaterials")
                result = PreviewEffectMaterials();
            else if (operation == "repairEffectMaterials")
                result = RepairEffectMaterials((string)request["effectShaderSha256"],
                    (string)request["effectShaderAuditSha256"]);
            else if (operation == "previewConstructionAnchors" || operation == "repairConstructionAnchors"
                || operation == "verifyConstructionAnchors")
                result = ConstructionAnchors(operation, request);
            else if (operation == "deployment-native-readback")
                result = MiniwowBattleDeploymentSetup.InspectNative();
            else if (operation == "upgrade-audio-plan" || operation == "upgrade-audio-apply"
                || operation == "upgrade-audio-verify")
                result = MiniwowBuildingUpgradeAudioSetup.Execute(operation, request);
            else
                throw new InvalidOperationException("Unknown building world operation: " + operation);

            File.WriteAllText(resultPath, new JObject
            {
                ["ok"] = true,
                ["operation"] = operation,
                ["result"] = JObject.Parse(result)
            }.ToString());
        }
        catch (Exception exception)
        {
            File.WriteAllText(resultPath, new JObject { ["ok"] = false, ["error"] = exception.ToString() }.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Reuses exact installed meshes and the existing neutral mesh importer for newly needed originals.</summary>
    /// <param name="data">Verified original dependency manifest.</param>
    /// <returns>Meshes keyed by original serialized-file and PathID hash.</returns>
    private static Dictionary<string, Mesh> ImportMeshes(JObject data)
    {
        var meshes = new Dictionary<string, Mesh>();
        var missing = new JArray();
        foreach (var row in data["meshes"])
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>((string)row["existingNativePath"]);
            if (existing)
                meshes.Add((string)row["id"], existing);
            else
                missing.Add(row.DeepClone());
        }

        if (missing.Count > 0)
        {
            var subset = new JObject
            {
                ["meshes"] = missing,
                ["textures"] = new JArray(),
                ["materials"] = new JArray()
            };

            MiniwowMainSceneSetup.ImportAssets(subset, modelFolder, assetFolder + "/Models",
                out var imported, out _);
            foreach (var pair in imported)
                meshes.Add(pair.Key, pair.Value);
        }

        return meshes;
    }

    /// <summary>Reuses the existing source particle-module importer and retains native prefab GUIDs.</summary>
    private static void ImportEffects()
    {
        var audit = JObject.Parse(File.ReadAllText(effectShaderAudit));
        if (Hash(effectSource) != (string)audit["effectsSourceSha256"]
            || Hash(effectShaderSource) != (string)audit["portSha256"])
            throw new InvalidDataException("Building particle inputs differ from the reviewed exact program audit.");
        foreach (var sampler in audit["materials"].SelectMany(material => material["samplers"]))
        {
            if (Hash((string)sampler["destination"]) != (string)sampler["recoveredPngSha256"])
                throw new InvalidDataException("Recovered building texture changed after source pixel verification.");
        }


        Directory.CreateDirectory(assetFolder);
        AssetDatabase.Refresh();
        string shaderPath = assetFolder + "/SourceBuildingParticle.shader";
        File.Copy(effectShaderSource, shaderPath, true);
        AssetDatabase.ImportAsset(shaderPath, ImportAssetOptions.ForceSynchronousImport);
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
        if (ShaderUtil.ShaderHasError(shader))
            throw new InvalidDataException("Original building particle programs failed native compilation.");

        foreach (var source in JArray.Parse(File.ReadAllText(effectSource)))
        {
            var effect = MiniwowOpeningEffectsSetup.CreateEffect(source);
            try
            {
                RestoreEffectStreams(effect.transform, source);
                PrefabUtility.SaveAsPrefabAsset(effect, assetFolder + "/" + effect.name + ".prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(effect);
            }
        }

        RestoreEffectMaterials(shader);
    }

    /// <summary>Restores original native stream enums without changing the imported custom data modules.</summary>
    /// <param name="node">Native node authored by the existing original particle importer.</param>
    /// <param name="source">The matching original serialized node.</param>
    private static void RestoreEffectStreams(Transform node, JToken source)
    {
        if (source["renderer"] != null)
        {
            var streams = source["renderer"]["m_VertexStreams"].Values<int>()
                .Select(value => (ParticleSystemVertexStream)value).ToList();
            node.GetComponent<ParticleSystemRenderer>().SetActiveVertexStreams(streams);
        }

        for (int index = 0; index < source["children"].Count(); index++)
            RestoreEffectStreams(node.GetChild(index), source["children"][index]);
    }

    /// <summary>Reapplies all supported original uniforms and textures after changing only growth material shaders.</summary>
    /// <param name="shader">New building-owned shader, leaving every earlier shader asset untouched.</param>
    private static void RestoreEffectMaterials(Shader shader)
    {
        var audit = JObject.Parse(File.ReadAllText(effectShaderAudit));
        foreach (var row in audit["materials"])
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(assetFolder + "/" + (string)row["name"] + ".mat");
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
                if (material.HasProperty((string)pair[0]))
                    material.SetColor((string)pair[0], pair[1].ToObject<Color>());
            }

            foreach (var pair in properties["m_TexEnvs"])
            {
                string key = (string)pair[0];
                if (!material.HasProperty(key))
                    continue;

                var slot = pair[1];
                string path = (string)row["textures"][key];
                material.SetTexture(key, path != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(path) : null);
                material.SetTextureScale(key, slot["m_Scale"].ToObject<Vector2>());
                material.SetTextureOffset(key, slot["m_Offset"].ToObject<Vector2>());
            }

            material.shaderKeywords = row["raw"]["m_ValidKeywords"].Values<string>().ToArray();
            material.renderQueue = (int)row["raw"]["m_CustomRenderQueue"];
            EditorUtility.SetDirty(material);
        }

        foreach (var row in audit["materials"].SelectMany(material => material["samplers"]))
        {
            string path = (string)row["destination"];
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = row["settings"];
            importer.wrapModeU = (TextureWrapMode)(int)settings["m_WrapU"];
            importer.wrapModeV = (TextureWrapMode)(int)settings["m_WrapV"];
            importer.wrapModeW = (TextureWrapMode)(int)settings["m_WrapW"];
            importer.filterMode = (FilterMode)(int)settings["m_FilterMode"];
            importer.anisoLevel = (int)settings["m_Aniso"];
            importer.mipMapBias = (float)settings["m_MipBias"];
            importer.sRGBTexture = (int)row["textureFields"]["m_ColorSpace"] == 1;
            importer.mipmapEnabled = (int)row["textureFields"]["m_MipCount"] > 1;
            importer.alphaIsTransparency = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    /// <summary>Extends existing resident bindings while retaining their order, selection objects and references.</summary>
    /// <param name="home">Existing Home scene owner.</param>
    /// <param name="nodes">Actual scene nodes.</param>
    /// <param name="data">Source-backed entrance collider and resident identities.</param>
    /// <returns>The resulting complete resident order used by the title projection array.</returns>
    private static JArray BindResidents(HomeScene home, Transform[] nodes, JObject data)
    {
        var fields = new SerializedObject(home);
        var residents = fields.FindProperty("npcSelections");
        foreach (var source in data["entrances"])
        {
            int id = (int)source["buildingId"];
            var building = nodes.Single(node => node.name == (string)source["building"]);
            int slot = FindResident(residents, id);
            if (slot < 0)
                slot = residents.arraySize++;

            var row = residents.GetArrayElementAtIndex(slot);
            row.FindPropertyRelative("buildingId").intValue = id;
            row.FindPropertyRelative("entryAnchor").objectReferenceValue = building.Find("EntranceBubble");
            row.FindPropertyRelative("titleAnchor").objectReferenceValue = building.Find("Bubble");
            row.FindPropertyRelative("occupant").objectReferenceValue = nodes
                .Single(node => node.name == (string)source["npc"]).gameObject;
            row.FindPropertyRelative("entrance").objectReferenceValue = building.Find("Collider");
            row.FindPropertyRelative("center").vector3Value = Vector(source["center"]);
            row.FindPropertyRelative("size").vector3Value = Vector(source["size"]);
            var anchor = building.Find("TriggerEffect");
            var selection = anchor.Find("BuildingSelection");
            if (!selection)
            {
                var original = (GameObject)fields.FindProperty("hospitalSelection").objectReferenceValue;
                var clone = UnityEngine.Object.Instantiate(original, anchor, false);
                clone.name = "BuildingSelection";
                selection = clone.transform;
                selection.localPosition = Vector3.zero;
            }

            anchor.gameObject.SetActive(true);
            selection.gameObject.SetActive(false);
            row.FindPropertyRelative("effect").objectReferenceValue = selection.gameObject;
        }

        fields.ApplyModifiedPropertiesWithoutUndo();
        var result = new JArray();
        for (int index = 0; index < residents.arraySize; index++)
            result.Add(residents.GetArrayElementAtIndex(index).FindPropertyRelative("buildingId").intValue);

        return result;
    }

    /// <summary>Authors each actual source effect transform and lifetime on its existing building owner.</summary>
    /// <param name="opening">Existing model projection owner.</param>
    /// <param name="nodes">Actual scene nodes.</param>
    /// <param name="data">Verified original building effect transforms.</param>
    /// <returns>Actual native source lifetimes and their building identities.</returns>
    private static JArray BindWorldEffects(HomeOpeningScene opening, Transform[] nodes, JObject data)
    {
        var fields = new SerializedObject(opening);
        var views = fields.FindProperty("buildingGrowthViews");
        views.arraySize = data["upgradeEffects"].Count();
        var group = opening.transform.Find("BuildingGrowthEffects");
        if (!group)
        {
            group = new GameObject("BuildingGrowthEffects").transform;
            group.SetParent(opening.transform, false);
        }

        string[] smokeKinds = { "weapon", "accessories", "tailor", "hotel", "priest" };
        int[] buildingIds = { 60002, 60003, 60016, 60017, 60018 };
        var result = new JArray();
        for (int index = 0; index < buildingIds.Length; index++)
        {
            int id = buildingIds[index];
            var building = nodes.Single(node => node.name.EndsWith("_" + id)
                && node.parent && node.parent.name == "BuildingRoot");
            var view = building.GetComponent<HomeBuildingWorldView>();
            if (!view)
                view = building.gameObject.AddComponent<HomeBuildingWorldView>();

            var smoke = PlaceEffect("e_jianzhu_jiesuo_" + smokeKinds[index] + "_smoke_1", group, "Construction" + id);
            var upgrade = PlaceEffect("ef_ms_shengji_jianzhu", building.Find("Bubble"), "UpgradeGlow");
            var source = data["upgradeEffects"].Single(row => (int)row["buildingId"] == id)["transform"];
            upgrade.transform.localPosition = OriginalVector(source["Position"]);
            upgrade.transform.localEulerAngles = OriginalVector(source["Rotation"]);
            upgrade.transform.localScale = OriginalVector(source["Scale"]);
            var binding = new SerializedObject(view);
            binding.FindProperty("buildingId").intValue = id;
            binding.FindProperty("scene").objectReferenceValue = opening;
            binding.FindProperty("constructionSmoke").objectReferenceValue = smoke;
            binding.FindProperty("upgradeGlow").objectReferenceValue = upgrade;
            binding.FindProperty("constructionSeconds").floatValue = 3f;
            binding.FindProperty("smokeSeconds").floatValue = OriginalDuration(smoke);
            binding.FindProperty("upgradeSeconds").floatValue = OriginalDuration(upgrade);
            binding.FindProperty("constructionAnchor").objectReferenceValue = ConstructionAnchor(building, id);
            binding.FindProperty("repairAnchor").objectReferenceValue = building.Find("Bubble");
            binding.ApplyModifiedPropertiesWithoutUndo();
            views.GetArrayElementAtIndex(index).objectReferenceValue = view;
            result.Add(new JObject
            {
                ["buildingId"] = id,
                ["constructionSeconds"] = 3f,
                ["smokeSeconds"] = OriginalDuration(smoke),
                ["upgradeSeconds"] = OriginalDuration(upgrade)
            });
        }

        fields.ApplyModifiedPropertiesWithoutUndo();
        InspectConstructionAnchors(opening.gameObject.scene, false);

        return result;
    }

    /// <summary>Extends the existing entrance skin, resident-title order and source construction countdown skin.</summary>
    /// <param name="residents">Resulting actual scene resident order.</param>
    /// <param name="data">Verified new resident names and identities.</param>
    private static void BindEntrances(JArray residents, JObject data)
    {
        var root = PrefabUtility.LoadPrefabContents(entriesPath);
        try
        {
            var fields = new SerializedObject(root.GetComponent<UIHomeBuildingEntries>());
            var template = (RectTransform)fields.FindProperty("forgeEntry").objectReferenceValue;
            var titles = fields.FindProperty("residentTitles");
            int previousCount = titles.arraySize;
            titles.arraySize = residents.Count;
            foreach (var source in data["entrances"])
            {
                int id = (int)source["buildingId"];
                string name = id == 60003 ? "Accessories" : "Armor";
                var entry = root.GetComponentsInChildren<RectTransform>(true)
                    .SingleOrDefault(node => node.name == name + "Entry");
                if (!entry)
                {
                    entry = UnityEngine.Object.Instantiate(template, template.parent, false);
                    entry.name = name + "Entry";
                    var button = entry.GetComponentInChildren<Button>(true);
                    button.name = name + "Click";
                }

                fields.FindProperty(char.ToLowerInvariant(name[0]) + name.Substring(1) + "Entry")
                    .objectReferenceValue = entry;
                int slot = residents.Select((value, index) => new { value, index })
                    .Single(row => (int)row.value == id).index;
                var title = root.GetComponentsInChildren<Text>(true)
                    .SingleOrDefault(node => node.name == name + "Title");
                if (!title)
                {
                    var original = ((RectTransform)titles.GetArrayElementAtIndex(0).objectReferenceValue)
                        .GetComponentInChildren<Text>(true);
                    title = UnityEngine.Object.Instantiate(original, root.transform, false);
                    title.name = name + "Title";
                }

                title.text = (string)source["npcName"];
                var titleRoot = MiniwowBuildingMarkerSetup.ConfigureTitle(title);
                titles.GetArrayElementAtIndex(slot).objectReferenceValue = titleRoot;
            }

            if (previousCount > residents.Count)
                throw new InvalidOperationException("Building authoring cannot remove existing resident titles.");

            BindCountdowns(fields);
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, entriesPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Clones only the existing source-backed three-second construction template for four additional owners.</summary>
    /// <param name="fields">Existing entrance widget serialization.</param>
    private static void BindCountdowns(SerializedObject fields)
    {
        var template = (GameObject)fields.FindProperty("construction").objectReferenceValue;
        var rows = fields.FindProperty("growthConstructions");
        int[] ids = { 60002, 60003, 60016, 60017 };
        rows.arraySize = ids.Length;
        string timeName = fields.FindProperty("constructionTime").objectReferenceValue.name;
        string fillName = fields.FindProperty("constructionFill").objectReferenceValue.name;
        for (int index = 0; index < ids.Length; index++)
        {
            var row = rows.GetArrayElementAtIndex(index);
            var node = row.FindPropertyRelative("root").objectReferenceValue as RectTransform;
            if (!node)
            {
                var clone = UnityEngine.Object.Instantiate(template, template.transform.parent, false);
                clone.name = "Construction" + ids[index];
                node = clone.GetComponent<RectTransform>();
            }

            node.gameObject.SetActive(false);
            row.FindPropertyRelative("buildingId").intValue = ids[index];
            row.FindPropertyRelative("root").objectReferenceValue = node;
            row.FindPropertyRelative("time").objectReferenceValue = node.GetComponentsInChildren<Text>(true)
                .Single(text => text.name == timeName);
            row.FindPropertyRelative("fill").objectReferenceValue = node.GetComponentsInChildren<Image>(true)
                .Single(image => image.name == fillName);
        }
    }

    /// <summary>Finds an existing resident slot without changing the ordering used by current title projections.</summary>
    /// <param name="rows">Actual scene resident binding array.</param>
    /// <param name="buildingId">Original new building identity.</param>
    /// <returns>The matching index, or minus one before this building is bound.</returns>
    private static int FindResident(SerializedProperty rows, int buildingId)
    {
        for (int index = 0; index < rows.arraySize; index++)
            if (rows.GetArrayElementAtIndex(index).FindPropertyRelative("buildingId").intValue == buildingId)
                return index;

        return -1;
    }

    /// <summary>Retains the original prefab transform while owning only a specifically named native instance.</summary>
    /// <param name="prefabName">Verified original effect prefab.</param>
    /// <param name="parent">Explicit original world owner.</param>
    /// <param name="instanceName">Stable product scene instance name.</param>
    /// <returns>The inactive native effect instance.</returns>
    private static GameObject PlaceEffect(string prefabName, Transform parent, string instanceName)
    {
        var old = parent.Find(instanceName);
        if (old)
            UnityEngine.Object.DestroyImmediate(old.gameObject);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetFolder + "/" + prefabName + ".prefab");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = instanceName;
        instance.SetActive(false);

        return instance;
    }

    /// <summary>Uses source EffectBehaviour lifetime arithmetic while rejecting visible looping effects.</summary>
    /// <param name="effect">Recovered native hierarchy.</param>
    /// <returns>The maximum original nonloop-emitter lifetime including delay and particle tails.</returns>
    private static float OriginalDuration(GameObject effect)
    {
        float duration = 0f;
        foreach (var particles in effect.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = particles.main;
            if (main.loop)
            {
                if (particles.emission.enabled)
                    throw new InvalidOperationException("A visible original looping effect needs explicit ownership.");

                continue;
            }

            float lifetime = Mathf.Max(main.startLifetime.constantMax, main.startLifetime.constantMin);
            duration = Mathf.Max(duration, main.startDelayMultiplier + lifetime + main.duration);
        }

        return duration;
    }

    /// <summary>Reads a source collider vector without changing original units.</summary>
    /// <param name="value">Original lower-case serialized vector.</param>
    /// <returns>The exact original vector.</returns>
    private static Vector3 Vector(JToken value)
    {
        return new Vector3((float)value["x"], (float)value["y"], (float)value["z"]);
    }

    /// <summary>Reads the original configured effect transform.</summary>
    /// <param name="value">Original upper-case configuration vector.</param>
    /// <returns>The exact original configured vector.</returns>
    private static Vector3 OriginalVector(JToken value)
    {
        return new Vector3((float)value["X"], (float)value["Y"], (float)value["Z"]);
    }

    /// <summary>Hashes the exact source or native dependency used by preview and apply.</summary>
    /// <param name="path">Actual file path.</param>
    /// <returns>The lowercase SHA256 digest.</returns>
    private static string Hash(string path)
    {
        using (var sha = SHA256.Create())
        {
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
        }
    }
}
