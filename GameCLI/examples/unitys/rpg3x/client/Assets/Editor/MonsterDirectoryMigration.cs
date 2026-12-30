using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Moves Warband resources into independent per-monster packages.</summary>
[InitializeOnLoad]
public static class MonsterDirectoryMigration
{
    /// <summary>Explicit migration or validation request.</summary>
    private const string marker = "Library/MonsterDirectoryMigration.request";

    /// <summary>Reviewed asset move plan.</summary>
    private const string planPath = "../tools/monster-layout/plan.json";

    /// <summary>Migration evidence outside Assets.</summary>
    private const string output = "../runs/20261229-monsters-layout";

    /// <summary>Register the project's existing editor authoring request pattern.</summary>
    static MonsterDirectoryMigration()
    {
        EditorApplication.update += Check;
    }

    /// <summary>Move resources while retaining every existing file GUID and subasset identifier.</summary>
    public static void Move()
    {
        var plan = JObject.Parse(File.ReadAllText(planPath));
        var signatures = new JObject();
        foreach (var row in plan["files"])
        {
            var path = (string)row["source"];
            if (AssetDatabase.AssetPathToGUID(path) != (string)row["guid"])
                throw new InvalidOperationException("Source identity changed: " + path);
            signatures[path] = Snapshot(path);
        }
        foreach (var row in plan["moves"])
        {
            if (!string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID((string)row["destination"])))
                throw new InvalidOperationException("Destination exists: " + row["destination"]);
        }
        File.WriteAllText(output + "/subassets-before.json", signatures.ToString(Formatting.Indented));
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var row in plan["moves"])
            {
                var source = (string)row["source"];
                var destination = (string)row["destination"];
                CreateFolder(Path.GetDirectoryName(destination).Replace('\\', '/'));
                var error = AssetDatabase.MoveAsset(source, destination);
                if (!string.IsNullOrEmpty(error))
                    throw new InvalidOperationException(source + ": " + error);
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var sourceRoot = (string)plan["sourceRoot"];
        if (Directory.GetFiles(sourceRoot, "*", SearchOption.AllDirectories)
            .Any(path => !path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Old directory still contains resources.");
        if (!AssetDatabase.DeleteAsset(sourceRoot))
            throw new InvalidOperationException("Could not remove empty old resource tree.");
        VerifyAssets(plan, signatures);
        File.WriteAllText(output + "/asset-migration.json", JsonConvert.SerializeObject(new
        {
            passed = true, assets = plan["files"].Count(), moves = plan["moves"].Count(),
            destination = (string)plan["destinationRoot"], oldDirectoryRemoved = !Directory.Exists(sourceRoot)
        }, Formatting.Indented));
    }

    /// <summary>Check the final assets, configuration paths and timeline references.</summary>
    public static void Validate()
    {
        var plan = JObject.Parse(File.ReadAllText(planPath));
        var signatures = JObject.Parse(File.ReadAllText(output + "/subassets-before.json"));
        VerifyAssets(plan, signatures);
        var prefabs = new JArray();
        foreach (var name in plan["names"].Values<string>())
        {
            var path = "Assets/Data/Monsters/" + name + "/" + name + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var preview = EditorSceneManager.NewPreviewScene();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            try
            {
                var missingScripts = instance.GetComponentsInChildren<Transform>(true)
                    .Sum(item => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject));
                var renderers = instance.GetComponentsInChildren<Renderer>(true);
                var animators = instance.GetComponentsInChildren<Animator>(true);
                if (missingScripts != 0 || renderers.Length == 0 || animators.Length == 0
                    || renderers.Any(item => item.sharedMaterials.Any(material => !material))
                    || instance.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                        .Any(item => !item.sharedMesh || item.bones.Any(bone => !bone))
                    || animators.Any(item => !item.runtimeAnimatorController || !item.avatar || !item.avatar.isValid))
                    throw new InvalidOperationException("Invalid migrated prefab: " + path);
                prefabs.Add(JObject.FromObject(new
                {
                    path, renderers = renderers.Length, animators = animators.Length, missingScripts,
                    controllers = animators.Select(item => AssetDatabase.GetAssetPath(item.runtimeAnimatorController))
                }));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }
        var configuration = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/CharacterConfig.bytes"));
        var checkedPaths = 0;
        foreach (var character in ((JObject)configuration["data"]).Properties())
        {
            foreach (var field in new[] { "Skeleton", "OverrideController" })
            {
                var path = (string)character.Value[field];
                if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/Data/Monsters/", StringComparison.Ordinal))
                    continue;
                if (!AssetDatabase.LoadMainAssetAtPath(path))
                    throw new InvalidOperationException("Missing character resource: " + path);
                checkedPaths++;
            }
        }
        var catalog = JObject.Parse(File.ReadAllText("Assets/Data/SkillTimelines/catalog.json"));
        var timelinePaths = catalog.Descendants().OfType<JValue>().Where(item => item.Type == JTokenType.String)
            .Select(item => (string)item)
            .Where(item => item.StartsWith("Assets/Data/Monsters/", StringComparison.Ordinal))
            .Distinct().ToArray();
        foreach (var path in timelinePaths)
        {
            if (!AssetDatabase.LoadMainAssetAtPath(path))
                throw new InvalidOperationException("Missing timeline resource: " + path);
        }
        File.WriteAllText(output + "/unity-report.json", JsonConvert.SerializeObject(new
        {
            passed = true, assets = plan["files"].Count(), prefabs, checkedCharacterPaths = checkedPaths,
            checkedTimelinePaths = timelinePaths.Length, oldDirectoryRemoved = !Directory.Exists("Assets/Data/Monster")
        }, Formatting.Indented));
    }

    /// <summary>Consume explicit authoring requests without modifying the active scene.</summary>
    private static void Check()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(marker))
            return;
        var mode = File.ReadAllText(marker).Trim();
        File.Delete(marker);
        try
        {
            if (mode == "move")
                Move();
            else if (mode == "validate")
                Validate();
            else
                throw new InvalidOperationException("Unknown migration request: " + mode);
        }
        catch (Exception error)
        {
            File.WriteAllText(output + "/error.json", JsonConvert.SerializeObject(new
            {
                passed = false, mode, error = error.ToString()
            }, Formatting.Indented));
            Debug.LogException(error);
        }
    }

    /// <summary>Read stable local identifiers before and after an AssetDatabase move.</summary>
    /// <param name="path">Asset path to inspect.</param>
    /// <returns>Sorted object identity signatures.</returns>
    private static JArray Snapshot(string path)
    {
        var signatures = AssetDatabase.LoadAllAssetsAtPath(path).Where(item => item).Select(item =>
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(item, out string guid, out long identifier);

            return item.GetType().FullName + "|" + item.name + "|" + guid + "|" + identifier;
        }).OrderBy(item => item, StringComparer.Ordinal);

        return new JArray(signatures);
    }

    /// <summary>Verify unchanged bytes, GUIDs and local identifiers for every migrated resource.</summary>
    /// <param name="plan">Reviewed path and identity mapping.</param>
    /// <param name="signatures">Pre-move subasset identifiers.</param>
    private static void VerifyAssets(JObject plan, JObject signatures)
    {
        foreach (var row in plan["files"])
        {
            var path = (string)row["destination"];
            if (AssetDatabase.AssetPathToGUID(path) != (string)row["guid"]
                || !JToken.DeepEquals(Snapshot(path), signatures[(string)row["source"]]))
                throw new InvalidOperationException("Asset identity changed: " + path);
            using (var sha = SHA256.Create())
            {
                var digest = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)))
                    .Replace("-", string.Empty).ToLowerInvariant();
                if (digest != (string)row["sha256"])
                    throw new InvalidOperationException("Resource content changed: " + path);
            }
        }
    }

    /// <summary>Create missing folders through AssetDatabase.</summary>
    /// <param name="path">Assets-relative folder path.</param>
    private static void CreateFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        CreateFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
