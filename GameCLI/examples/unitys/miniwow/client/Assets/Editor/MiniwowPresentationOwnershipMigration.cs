using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Migrates the fixed Miniwow presentation assets through native serialized component operations.</summary>
[InitializeOnLoad]
public static class MiniwowPresentationOwnershipMigration
{
    /// <summary>Explicit edit-mode request consumed by this migration alone.</summary>
    private const string requestPath = "../tools/presentation-ownership/migration.request";

    /// <summary>Persisted baseline used after the temporary source fields have been removed.</summary>
    private const string manifestPath = "../tools/presentation-ownership/manifest.json";

    /// <summary>Explicit asset identities covered by this one migration.</summary>
    private static readonly string[] assets = {
        "Assets/Data/Widgets/Battle/UIFight.prefab",
        "Assets/Data/Scenes/FirstBattle/map_0.prefab",
        "Assets/Data/Scenes/FirstBattle/map_11.prefab",
        "Assets/Scenes/Home.unity"
    };

    /// <summary>Explicit source-property to concrete component destinations.</summary>
    private static readonly Dictionary<string, string[]> passageFields = CreatePassageFields();

    /// <summary>Effect assets moved from the report owner to its dedicated presentation.</summary>
    private static readonly string[] effectFields = {
        "sourceEffectKeys", "sourceCastEffects", "sourceHitEffects", "sourceProjectileEffects",
        "effectKeys", "castEffects", "hitEffects", "projectilePrefab", "bossFinish", "defeatDebris", "comboIcon"
    };

    /// <summary>Scene input values, including shared camera and hospital-raycast references.</summary>
    private static readonly string[] inputFields = {
        "joystick", "sceneCamera", "hospitalCollider", "buildingCollider", "visitorCollider",
        "visitorId", "buildingId", "clickThreshold"
    };

    /// <summary>Registers the edit-mode request processor supported by this project's Editor bridge.</summary>
    static MiniwowPresentationOwnershipMigration()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Records every source value and exact target without changing any Unity asset.</summary>
    /// <returns>Native dry-run manifest summary.</returns>
    public static string DryRun()
    {
        RequireEditor();
        if (File.Exists(manifestPath))
            return new JObject {
                ["preservedBaseline"] = ReadManifest(),
                ["currentVerification"] = JObject.Parse(Verify())
            }.ToString(Formatting.None);

        var manifest = new JObject {
            ["projectId"] = "p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3",
            ["unityProjectId"] = "83c29c9f-21c1-4597-9691-6707ca146fa7",
            ["assets"] = new JArray()
        };

        foreach (string path in assets)
            Visit(path, (root, save) => Capture(root, path, (JArray)manifest["assets"]));

        string template = "Assets/Data/Widgets/Battle/UIBattlePassage.prefab";
        var structure = AssetDatabase.LoadAssetAtPath<GameObject>(template);
        manifest["structureTemplate"] = new JObject {
            ["asset"] = template,
            ["guid"] = AssetDatabase.AssetPathToGUID(template),
            ["transforms"] = structure.GetComponentsInChildren<Transform>(true).Length,
            ["missingScripts"] = MissingScripts(structure)
        };

        Directory.CreateDirectory(Path.GetDirectoryName(manifestPath));
        if (File.Exists(manifestPath))
            throw new InvalidOperationException("Preserve the existing migration baseline; dry-run cannot replace it.");

        File.WriteAllText(manifestPath, manifest.ToString(Formatting.Indented));

        return manifest.ToString(Formatting.None);
    }

    /// <summary>Applies the fixed native component migration or confirms its already migrated values.</summary>
    /// <returns>Number of changed assets and the independent final verification result.</returns>
    public static string Apply()
    {
        RequireEditor();
        var manifest = ReadManifest();
        int changedAssets = 0;
        foreach (JObject entry in manifest["assets"])
        {
            string path = (string)entry["asset"];

            Visit(path, (root, save) =>
            {
                bool changed = false;
                var created = new HashSet<Component>();
                foreach (JObject field in entry["fields"])
                {
                    if ((bool?)field["retired"] == true)
                        continue;

                    var source = FindComponent(root, (string)field["sourcePath"], (string)field["sourceType"]);
                    string targetPath = (string)field["targetPath"];
                    var targetObject = FindTransform(root, targetPath).gameObject;
                    var targetType = Resolve((string)field["targetType"]);
                    var target = targetObject.GetComponent(targetType);
                    if (!target)
                    {
                        target = targetObject.AddComponent(targetType);
                        created.Add(target);
                        changed = true;
                    }

                    var data = new SerializedObject(target);
                    var property = data.FindProperty((string)field["property"]);
                    if (property == null)
                        throw new InvalidOperationException("Missing target property: " + field);

                    if (Same(Value(property, root), field["value"]))
                        continue;

                    if (!created.Contains(target)
                        && (!Same(Value(property, root), field["targetInitial"])
                            || !IsDefault(property)))
                        throw new InvalidOperationException(
                            "Existing target binding conflicts with baseline: " + field);

                    var sourceData = new SerializedObject(source);
                    var original = sourceData.FindProperty((string)field["property"]);
                    if (original == null || !Same(Value(original, root), field["value"]))
                        throw new InvalidOperationException("Source baseline is unavailable or changed: " + field);

                    if ((bool?)entry["applied"] == true)
                        throw new InvalidOperationException("An already migrated target binding was changed: " + field);

                    data.CopyFromSerializedProperty(original);
                    data.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }
                changed |= BindOwners(root);
                if (changed)
                {
                    save();
                    changedAssets++;
                }
            });

            entry["applied"] = true;
        }
        File.WriteAllText(manifestPath, manifest.ToString(Formatting.Indented));
        AssetDatabase.SaveAssets();

        return new JObject {
            ["changedAssets"] = changedAssets,
            ["verification"] = JObject.Parse(Verify())
        }.ToString(Formatting.None);
    }

    /// <summary>Verifies current component values against the preserved pre-migration manifest.</summary>
    /// <returns>Verified asset, field and component identity evidence.</returns>
    public static string Verify()
    {
        RequireEditor();
        var manifest = ReadManifest();
        var results = new JArray();
        foreach (JObject entry in manifest["assets"])
        {
            string path = (string)entry["asset"];
            if (AssetDatabase.AssetPathToGUID(path) != (string)entry["guid"])
                throw new InvalidOperationException("Asset GUID changed: " + path);

            Visit(path, (root, save) =>
            {
                foreach (JObject field in entry["fields"])
                {
                    var target = FindComponent(root, (string)field["targetPath"], (string)field["targetType"]);
                    var property = new SerializedObject(target).FindProperty((string)field["property"]);
                    if ((bool?)field["retired"] == true)
                    {
                        if (property != null)
                            throw new InvalidOperationException("Retired legacy binding still exists: " + field);

                        continue;
                    }
                    if (property == null || !Same(Value(property, root), field["value"]))
                        throw new InvalidOperationException("Migrated binding differs from baseline: " + field);
                }
                if (MissingScripts(root) != 0)
                    throw new InvalidOperationException("Missing scripts: " + path);

                VerifyOwners(root);
                results.Add(new JObject {
                    ["asset"] = path,
                    ["guid"] = AssetDatabase.AssetPathToGUID(path),
                    ["fields"] = ((JArray)entry["fields"]).Count,
                    ["missingScripts"] = 0
                });
            });
        }
        var template = manifest["structureTemplate"];
        var structure = AssetDatabase.LoadAssetAtPath<GameObject>((string)template["asset"]);
        if (AssetDatabase.AssetPathToGUID((string)template["asset"]) != (string)template["guid"]
            || structure.GetComponentsInChildren<Transform>(true).Length != (int)template["transforms"]
            || MissingScripts(structure) != 0)
            throw new InvalidOperationException("The original structure template changed unexpectedly.");

        return new JObject { ["verified"] = true, ["assets"] = results }.ToString(Formatting.None);
    }

    /// <summary>Compares a natively rebuilt isolated copy with its original migration semantics.</summary>
    /// <param name="copyPath">Explicit isolated asset produced by the current source chain.</param>
    /// <param name="sourcePath">Original fixed asset identity in the preserved manifest.</param>
    /// <returns>Exact property comparisons, independent of the copied asset GUID.</returns>
    public static string VerifyRebuiltAsset(string copyPath, string sourcePath)
    {
        RequireEditor();
        var entry = ReadManifest()["assets"].Single(item => (string)item["asset"] == sourcePath);
        string copyGuid = AssetDatabase.AssetPathToGUID(copyPath);
        int count = 0;

        Visit(copyPath, (root, save) =>
        {
            foreach (JObject field in entry["fields"])
            {
                var target = FindComponent(root, (string)field["targetPath"], (string)field["targetType"]);
                var property = new SerializedObject(target).FindProperty((string)field["property"]);
                if ((bool?)field["retired"] == true)
                {
                    if (property != null)
                        throw new InvalidOperationException("Retired field reintroduced by source chain: " + field);

                    continue;
                }
                var value = JToken.Parse(Value(property, root).ToString(Formatting.None)
                    .Replace(copyGuid, (string)entry["guid"]));
                if (!Same(value, field["value"]))
                    throw new InvalidOperationException("Rebuilt binding differs: " + field["targetType"] + "."
                        + field["property"] + " expected=" + field["value"] + " actual=" + value);

                count++;
            }
            VerifyOwners(root);
            if (MissingScripts(root) != 0)
                throw new InvalidOperationException("Rebuilt copy contains missing scripts: " + copyPath);
        });

        return new JObject { ["copy"] = copyPath, ["source"] = sourcePath,
            ["verified"] = true, ["fields"] = count }.ToString();
    }

    /// <summary>Executes one explicit dry-run, apply or verify request outside Play Mode.</summary>
    private static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode
            || !File.Exists(requestPath))
            return;

        var request = JObject.Parse(File.ReadAllText(requestPath));
        File.Delete(requestPath);
        try
        {
            string action = (string)request["action"];
            string result = action == "dry-run" ? DryRun() : action == "apply" ? Apply()
                : action == "verify" ? Verify() : throw new InvalidOperationException("Unknown migration action.");
            File.WriteAllText((string)request["output"], result);
        }
        catch (Exception exception)
        {
            File.WriteAllText((string)request["output"], new JObject {
                ["error"] = exception.ToString()
            }.ToString(Formatting.Indented));
            Debug.LogException(exception);
        }
    }

    /// <summary>Captures fixed field mappings while old serialized values still exist.</summary>
    /// <param name="root">Natively loaded source hierarchy.</param>
    /// <param name="path">Explicit asset path.</param>
    /// <param name="entries">Manifest asset entries.</param>
    private static void Capture(GameObject root, string path, JArray entries)
    {
        var fields = new JArray();
        var passage = root.GetComponentInChildren<BattlePassageView>(true);
        if (passage)
        {
            foreach (var mapping in passageFields)
                foreach (string target in mapping.Value)
                    CaptureField(root, passage, passage.transform, target, mapping.Key, fields);
        }
        var lane = root.GetComponentInChildren<BattleLaneView>(true);
        if (lane)
            foreach (string field in effectFields)
                CaptureField(root, lane, lane.transform, nameof(BattleLaneEffects), field, fields);

        var home = root.GetComponentInChildren<HomeScene>(true);
        if (home)
        {
            foreach (string field in inputFields)
                CaptureField(root, home, home.transform, nameof(HomeSceneInput), field, fields);
            var camera = new SerializedObject(home).FindProperty("cameraControls").objectReferenceValue as Component;
            CaptureField(root, home, camera.transform, nameof(HomeSceneCamera), "gatheringFocus", fields);
            CaptureField(root, home, camera.transform, nameof(HomeSceneCamera), "gatheringWideZoom", fields);
        }
        entries.Add(new JObject {
            ["asset"] = path,
            ["guid"] = AssetDatabase.AssetPathToGUID(path),
            ["fields"] = fields
        });
    }

    /// <summary>Records exact source identity, type and value before adding a destination.</summary>
    /// <param name="root">Native hierarchy whose recorded references are being inspected.</param>
    /// <param name="source">Original component containing the pre-migration serialized value.</param>
    /// <param name="destination">Exact recorded destination transform.</param>
    /// <param name="targetType">Concrete presentation component type recorded by this migration.</param>
    /// <param name="name">Exact serialized property identity.</param>
    /// <param name="fields">Manifest entries receiving the original source identity and value.</param>
    private static void CaptureField(GameObject root, Component source, Transform destination,
        string targetType, string name, JArray fields)
    {
        var property = new SerializedObject(source).FindProperty(name);
        if (property == null)
            throw new InvalidOperationException("Missing source field: " + source.GetType().Name + "." + name);

        var target = destination.GetComponent(Resolve(targetType));
        var current = target ? new SerializedObject(target).FindProperty(name) : null;
        if (current != null && !Same(Value(current, root), Value(property, root)) && !IsDefault(current))
            throw new InvalidOperationException(
                "Existing target binding conflicts with source: " + targetType + "." + name);

        fields.Add(new JObject {
            ["sourcePath"] = Relative(root.transform, source.transform),
            ["sourceType"] = source.GetType().Name,
            ["sourceGlobalId"] = GlobalObjectId.GetGlobalObjectIdSlow(source).ToString(),
            ["sourceScriptGuid"] = AssetDatabase.AssetPathToGUID(
                AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour((MonoBehaviour)source))),
            ["targetPath"] = Relative(root.transform, destination),
            ["targetType"] = targetType,
            ["property"] = name,
            ["serializedType"] = property.type,
            ["targetInitial"] = current == null ? JValue.CreateNull() : Value(current, root),
            ["value"] = Value(property, root)
        });
    }

    /// <summary>Connects explicit new components to their original composition owner.</summary>
    /// <param name="root">Native hierarchy whose recorded references are being inspected.</param>
    /// <returns>Whether any explicit composition reference changed.</returns>
    private static bool BindOwners(GameObject root)
    {
        bool changed = false;
        var passage = root.GetComponentInChildren<BattlePassageView>(true);
        if (passage)
        {
            changed |= Link(passage, "gathering", passage.GetComponent<BattleGatheringView>());
            changed |= Link(passage, "fightHud", passage.GetComponent<BattleFightHud>());
            changed |= Link(passage, "outcomeView", passage.GetComponent<BattleOutcomeView>());
        }
        var lane = root.GetComponentInChildren<BattleLaneView>(true);
        if (lane)
            changed |= Link(lane, "effects", lane.GetComponent<BattleLaneEffects>());
        var home = root.GetComponentInChildren<HomeScene>(true);
        if (home)
        {
            changed |= Link(home, "sceneInput", home.GetComponent<HomeSceneInput>());
            var camera = (MonoBehaviour)new SerializedObject(home).FindProperty("cameraControls").objectReferenceValue;
            if (!camera.enabled)
            {
                camera.enabled = true;
                changed = true;
            }
        }

        return changed;
    }

    /// <summary>Rejects duplicate components and composition references to other instances.</summary>
    /// <param name="root">Native hierarchy whose recorded references are being inspected.</param>
    private static void VerifyOwners(GameObject root)
    {
        foreach (var owner in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            string[] names = owner is BattlePassageView ? new[] { "gathering", "fightHud", "outcomeView" }
                : owner is BattleLaneView ? new[] { "effects" }
                : owner is HomeScene ? new[] { "sceneInput" } : Array.Empty<string>();
            foreach (string name in names)
            {
                var target = new SerializedObject(owner).FindProperty(name).objectReferenceValue as Component;
                if (!target || target.gameObject != owner.gameObject
                    || owner.GetComponents(target.GetType()).Length != 1)
                    throw new InvalidOperationException("Invalid composition owner: " + name);
            }
        }
    }

    /// <summary>Copies an explicit composition reference only when it differs.</summary>
    /// <param name="owner">Explicit native component owning this composition reference.</param>
    /// <param name="name">Exact serialized property identity.</param>
    /// <param name="target">Exact native destination object.</param>
    /// <returns>Whether the previously unassigned composition reference changed.</returns>
    private static bool Link(Component owner, string name, Component target)
    {
        var data = new SerializedObject(owner);
        var field = data.FindProperty(name);
        if (field.objectReferenceValue == target)
            return false;

        if (field.objectReferenceValue)
            throw new InvalidOperationException("Existing composition reference conflicts: " + owner + "." + name);

        field.objectReferenceValue = target;
        data.ApplyModifiedPropertiesWithoutUndo();

        return true;
    }

    /// <summary>Reads serializable values without instance IDs that change on prefab reload.</summary>
    /// <param name="property">Native serialized property read without changing its value.</param>
    /// <param name="root">Native hierarchy whose recorded references are being inspected.</param>
    /// <returns>Canonical serialized data including stable native reference identities.</returns>
    private static JToken Value(SerializedProperty property, GameObject root)
    {
        if (property.isArray && property.propertyType != SerializedPropertyType.String)
        {
            var array = new JArray();
            for (int index = 0; index < property.arraySize; index++)
                array.Add(Value(property.GetArrayElementAtIndex(index), root));

            return array;
        }
        switch (property.propertyType)
        {
            case SerializedPropertyType.ObjectReference:
                var value = property.objectReferenceValue;
                if (!value)
                    return JValue.CreateNull();
                var transform = value is Component component ? component.transform
                    : value is GameObject gameObject ? gameObject.transform : null;
                if (transform && (transform == root.transform || transform.IsChildOf(root.transform)))
                    return new JObject {
                        ["path"] = Relative(root.transform, transform),
                        ["type"] = value.GetType().FullName,
                        ["componentIndex"] = value is Component item
                            ? Array.IndexOf(item.GetComponents(item.GetType()), item) : 0
                    };

                if (transform && transform.gameObject.scene.IsValid())
                    return new JObject {
                        ["globalId"] = GlobalObjectId.GetGlobalObjectIdSlow(value).ToString(),
                        ["type"] = value.GetType().FullName
                    };

                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(value, out string guid, out long localId);

                return new JObject { ["guid"] = guid, ["localId"] = localId, ["type"] = value.GetType().FullName };
            case SerializedPropertyType.Integer:
            case SerializedPropertyType.Enum:
                return new JValue(property.longValue);
            case SerializedPropertyType.Float:
                return new JValue(property.doubleValue);
            case SerializedPropertyType.Boolean:
                return new JValue(property.boolValue);
            case SerializedPropertyType.String:
                return new JValue(property.stringValue);
            case SerializedPropertyType.Vector2:
                return new JArray(property.vector2Value.x, property.vector2Value.y);
            case SerializedPropertyType.Vector3:
                return new JArray(property.vector3Value.x, property.vector3Value.y, property.vector3Value.z);
            case SerializedPropertyType.Vector4:
                var vector = property.vector4Value;

                return new JArray(vector.x, vector.y, vector.z, vector.w);
            default:
                throw new InvalidOperationException("Unsupported fixed mapping value: " + property.propertyPath);
        }
    }

    /// <summary>Loads and saves one explicit asset using Unity's prefab or scene APIs.</summary>
    /// <param name="path">Explicit native asset or recorded hierarchy path.</param>
    /// <param name="action">Operation receiving the loaded hierarchy and its native save callback.</param>
    private static void Visit(string path, Action<GameObject, Action> action)
    {
        if (path.EndsWith(".prefab", StringComparison.Ordinal))
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                action(root, () => PrefabUtility.SaveAsPrefabAsset(root, path));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        else
        {
            var previous = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (!opened && scene.isDirty)
                throw new InvalidOperationException("Migration cannot overwrite an already dirty scene: " + path);
            if (opened)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var home = scene.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<HomeScene>(true))
                    .Single();
                var root = home.transform.root.gameObject;
                action(root, () => EditorSceneManager.SaveScene(scene));
            }
            finally
            {
                if (opened)
                    EditorSceneManager.CloseScene(scene, true);
                SceneManager.SetActiveScene(previous);
            }
        }
    }

    /// <summary>Reads the preserved source baseline rather than inferring missing original fields.</summary>
    /// <returns>The preserved original field baseline and migration identities.</returns>
    private static JObject ReadManifest()
    {
        if (!File.Exists(manifestPath))
            throw new InvalidOperationException("Run dry-run first and preserve its baseline manifest.");

        return JObject.Parse(File.ReadAllText(manifestPath));
    }

    /// <summary>Compares the manifest's canonical JSON values across Unity float and JSON double representations.</summary>
    /// <param name="current">Current native value normalized to manifest JSON representation.</param>
    /// <param name="expected">Preserved baseline value from the original source manifest.</param>
    /// <returns>Whether both values have identical canonical JSON meaning.</returns>
    private static bool Same(JToken current, JToken expected)
    {
        return JToken.DeepEquals(JToken.Parse(current.ToString(Formatting.None)),
            JToken.Parse(expected.ToString(Formatting.None)));
    }

    /// <summary>Checks explicit project identity and clean edit mode before native migration.</summary>
    private static void RequireEditor()
    {
        var identity = JObject.Parse(File.ReadAllText("ProjectSettings/GameCLIProject.json"));
        if ((string)identity["projectId"] != "p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3"
            || (string)identity["unityProjectId"] != "83c29c9f-21c1-4597-9691-6707ca146fa7"
            || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Migration requires this verified Miniwow project in edit mode.");

    }

    /// <summary>Recognizes only unassigned destination values allowed during the first fixed migration.</summary>
    /// <param name="property">Native serialized property read without changing its value.</param>
    /// <returns>Whether the target has an explicitly supported unassigned value.</returns>
    private static bool IsDefault(SerializedProperty property)
    {
        if (property.isArray && property.propertyType != SerializedPropertyType.String)
            return property.arraySize == 0;

        switch (property.propertyType)
        {
            case SerializedPropertyType.ObjectReference:
                return !property.objectReferenceValue;
            case SerializedPropertyType.Integer:
            case SerializedPropertyType.Enum:
                return property.longValue == 0;
            case SerializedPropertyType.Float:
                return property.doubleValue == 0;
            case SerializedPropertyType.Vector2:
                return property.vector2Value == Vector2.zero;
            case SerializedPropertyType.Vector3:
                return property.vector3Value == Vector3.zero;
            case SerializedPropertyType.Vector4:
                return property.vector4Value == Vector4.zero;
            default:
                return false;
        }
    }

    /// <summary>Finds the exact recorded transform without runtime discovery fallbacks.</summary>
    /// <param name="root">Native hierarchy whose recorded references are being inspected.</param>
    /// <param name="path">Explicit native asset or recorded hierarchy path.</param>
    /// <returns>The uniquely recorded transform, with no inferred replacement.</returns>
    private static Transform FindTransform(GameObject root, string path)
    {
        if (path.Length == 0)
            return root.transform;

        var target = root.transform.Find(path);
        if (target)
            return target;

        // CalculateTransformPath records a full scene path when the target belongs to another root.
        var matches = root.scene.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<Transform>(true))
            .Where(item => AnimationUtility.CalculateTransformPath(item, null) == path).ToArray();
        if (matches.Length != 1)
            throw new InvalidOperationException("Recorded scene target path is missing or ambiguous: " + path);

        return matches[0];
    }

    /// <summary>Finds one exact component identity recorded by dry-run.</summary>
    /// <param name="root">Native hierarchy whose recorded references are being inspected.</param>
    /// <param name="path">Explicit native asset or recorded hierarchy path.</param>
    /// <param name="type">Exact recorded runtime component type name.</param>
    /// <returns>The required exact native component.</returns>
    private static Component FindComponent(GameObject root, string path, string type)
    {
        var transform = FindTransform(root, path);
        var component = transform ? transform.GetComponent(Resolve(type)) : null;
        if (!component)
            throw new InvalidOperationException("Missing recorded component: " + path + " / " + type);

        return component;
    }

    /// <summary>Resolves the fixed runtime component names from their existing assembly.</summary>
    /// <param name="type">Exact recorded runtime component type name.</param>
    /// <returns>The runtime type of the fixed concrete presentation component.</returns>
    private static Type Resolve(string type)
    {
        return typeof(BattlePassageView).Assembly.GetType(type, true);
    }

    /// <summary>Records original hierarchy identity without changing names or animation paths.</summary>
    /// <param name="root">Native hierarchy whose recorded references are being inspected.</param>
    /// <param name="target">Exact native destination object.</param>
    /// <returns>The original relative hierarchy path or full cross-root scene path.</returns>
    private static string Relative(Transform root, Transform target)
    {
        return AnimationUtility.CalculateTransformPath(target, root);
    }

    /// <summary>Counts missing scripts in the complete inactive hierarchy.</summary>
    /// <param name="root">Native hierarchy whose recorded references are being inspected.</param>
    /// <returns>Number of missing MonoBehaviour scripts in the complete hierarchy.</returns>
    private static int MissingScripts(GameObject root)
    {
        return root.GetComponentsInChildren<Transform>(true)
            .Sum(item => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject));
    }

    /// <summary>Returns this migration's explicit fixed presentation field ownership.</summary>
    /// <returns>The fixed source-property ownership map for this production migration.</returns>
    private static Dictionary<string, string[]> CreatePassageFields()
    {
        return new Dictionary<string, string[]> {
            { "gather", new[] { "BattleGatheringView" } },
            { "panel", new[] { "BattleGatheringView" } },
            { "portal", new[] { "BattleGatheringView" } },
            { "depart", new[] { "BattleGatheringView" } },
            { "back", new[] { "BattleGatheringView" } },
            { "members", new[] { "BattleGatheringView" } },
            { "gatheringHeads", new[] { "BattleGatheringView" } },
            { "gatheringEmptyHeads", new[] { "BattleGatheringView" } },
            { "gatheringLevelShields", new[] { "BattleGatheringView" } },
            { "status", new[] { "BattleGatheringView" } },
            { "gatheringStatusEase", new[] { "BattleGatheringView" } },
            { "teams", new[] { "BattleGatheringView" } },
            { "gatherRoles", new[] { "BattleGatheringView" } },
            { "stats", new[] { "BattleGatheringView" } },
            { "gatheringPowerIcons", new[] { "BattleGatheringView" } },
            { "gatheringCards", new[] { "BattleGatheringView" } },
            { "gatheringProfessionTexts", new[] { "BattleGatheringView" } },
            { "gatheringProfessionButtons", new[] { "BattleGatheringView" } },
            { "gatheringHeaders", new[] { "BattleGatheringView" } },
            { "gatheringProfessionCells", new[] { "BattleGatheringView" } },
            { "emptyProfession", new[] { "BattleGatheringView" } },
            { "activeProfession", new[] { "BattleGatheringView" } },
            { "portalName", new[] { "BattleGatheringView" } },
            { "portalPrefab", new[] { "BattleGatheringView" } },
            { "mageModel", new[] { "BattleGatheringView" } },
            { "gatheringGroups", new[] { "BattleGatheringView" } },
            { "gatheringLevels", new[] { "BattleGatheringView" } },
            { "gatheringHealthTemplate", new[] { "BattleGatheringView" } },
            { "gatheringModelScale", new[] { "BattleGatheringView" } },
            { "gatheringPartScales", new[] { "BattleGatheringView" } },
            { "gatheringMoveSpeed", new[] { "BattleGatheringView" } },
            { "gatheringTransferSlots", new[] { "BattleGatheringView" } },
            { "gatheringTransferSpread", new[] { "BattleGatheringView" } },
            { "gatheringCircles", new[] { "BattleGatheringView" } },
            { "portalLabelBacking", new[] { "BattleGatheringView" } },
            { "memberControls", new[] { "BattleGatheringView" } },
            { "heroOperation", new[] { "BattleGatheringView" } },
            { "heroOperationClose", new[] { "BattleGatheringView" } },
            { "heroSwap", new[] { "BattleGatheringView" } },
            { "heroReplace", new[] { "BattleGatheringView" } },
            { "operatedPortrait", new[] { "BattleGatheringView" } },
            { "operatedLabels", new[] { "BattleGatheringView" } },
            { "partyHeads", new[] { "BattleGatheringView" } },
            { "partyFrames", new[] { "BattleGatheringView" } },
            { "partyIconGroups", new[] { "BattleGatheringView" } },
            { "partyShields", new[] { "BattleGatheringView" } },
            { "partyLevels", new[] { "BattleGatheringView" } },
            { "partyControls", new[] { "BattleGatheringView" } },
            { "portraits", new[] { "BattleGatheringView", "BattleOutcomeView" } },
            { "portraitFrames", new[] { "BattleGatheringView", "BattleOutcomeView" } },
            { "portraitKeys", new[] { "BattleGatheringView", "BattleFightHud", "BattleOutcomeView" } },
            { "lanes", new[] { "BattleFightHud" } },
            { "warnings", new[] { "BattleFightHud" } },
            { "warningText", new[] { "BattleFightHud" } },
            { "bossNames", new[] { "BattleFightHud" } },
            { "bossAnnouncement", new[] { "BattleFightHud" } },
            { "bossAnnouncementCanvasScale", new[] { "BattleFightHud" } },
            { "spineMaterial", new[] { "BattleFightHud" } },
            { "bossBars", new[] { "BattleFightHud" } },
            { "bossFills", new[] { "BattleFightHud" } },
            { "bossMeters", new[] { "BattleFightHud" } },
            { "bossTitles", new[] { "BattleFightHud" } },
            { "laneEnds", new[] { "BattleFightHud" } },
            { "seals", new[] { "BattleFightHud" } },
            { "laneOutcomeClips", new[] { "BattleFightHud" } },
            { "bossRevealClip", new[] { "BattleFightHud" } },
            { "winSealSize", new[] { "BattleFightHud" } },
            { "lossSealSize", new[] { "BattleFightHud" } },
            { "winSealOffset", new[] { "BattleFightHud" } },
            { "lossSealOffset", new[] { "BattleFightHud" } },
            { "defeat", new[] { "BattleFightHud", "BattleOutcomeView" } },
            { "routeDetails", new[] { "BattleFightHud" } },
            { "routePortraits", new[] { "BattleFightHud" } },
            { "routeHealth", new[] { "BattleFightHud" } },
            { "routeNames", new[] { "BattleFightHud" } },
            { "routeMembers", new[] { "BattleFightHud" } },
            { "routeHeadings", new[] { "BattleFightHud" } },
            { "detailToggle", new[] { "BattleFightHud" } },
            { "bodyPortraits", new[] { "BattleFightHud", "BattleOutcomeView" } },
            { "bodySizes", new[] { "BattleFightHud", "BattleOutcomeView" } },
            { "outcome", new[] { "BattleOutcomeView" } },
            { "resultStage", new[] { "BattleOutcomeView" } },
            { "groupSeal", new[] { "BattleOutcomeView" } },
            { "groupDefeat", new[] { "BattleOutcomeView" } },
            { "resultMembers", new[] { "BattleOutcomeView" } },
            { "overviewPortraits", new[] { "BattleOutcomeView" } },
            { "cardSeals", new[] { "BattleOutcomeView" } },
            { "resultRoles", new[] { "BattleOutcomeView" } },
            { "resultTeams", new[] { "BattleOutcomeView" } },
            { "resultStats", new[] { "BattleOutcomeView" } },
            { "settlementPowerIcons", new[] { "BattleOutcomeView" } },
            { "settlementLevels", new[] { "BattleOutcomeView" } },
            { "settlementFrames", new[] { "BattleOutcomeView" } },
            { "settlementShields", new[] { "BattleOutcomeView" } },
            { "settlementHeads", new[] { "BattleOutcomeView" } },
            { "settlementMemberLevels", new[] { "BattleOutcomeView" } },
            { "statistics", new[] { "BattleOutcomeView" } },
            { "statisticsText", new[] { "BattleOutcomeView" } },
            { "statisticsButtons", new[] { "BattleOutcomeView" } },
            { "statisticsClose", new[] { "BattleOutcomeView" } },
            { "clearTask", new[] { "BattleOutcomeView" } },
            { "questRibbon", new[] { "BattleOutcomeView" } },
            { "questBadge", new[] { "BattleOutcomeView" } },
            { "questIcon", new[] { "BattleOutcomeView" } },
            { "questCheck", new[] { "BattleOutcomeView" } },
            { "outcomeBackdrop", new[] { "BattleOutcomeView" } },
            { "rewardCaption", new[] { "BattleOutcomeView" } },
            { "rewardItem", new[] { "BattleOutcomeView" } },
            { "rewardQuantity", new[] { "BattleOutcomeView" } },
            { "rewardCards", new[] { "BattleOutcomeView" } },
            { "rewardIcons", new[] { "BattleOutcomeView" } },
            { "rewardQuantities", new[] { "BattleOutcomeView" } },
            { "rewardIconKeys", new[] { "BattleOutcomeView" } },
            { "rewardIconSprites", new[] { "BattleOutcomeView" } },
            { "resultProfessionTexts", new[] { "BattleOutcomeView" } },
            { "resultProfessionCells", new[] { "BattleOutcomeView" } },
        };
    }

}
