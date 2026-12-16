using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Rebuilds only the native duel room and its page-owned projection components.</summary>
public static class ArenaBattleSetup
{
    /// <summary>Decoded local v106 bundles and verified source dependencies.</summary>
    private const string arenaWork = "Library/GameCLI/ArenaSystem/battle/";

    /// <summary>Dedicated camera prefab, distinct from the dungeon template.</summary>
    private const string arenaRoom = "Assets/Data/Widgets/Arena/ArenaBattleScene.prefab";

    /// <summary>Connects the page to the existing battle camera, skill assets and projection mechanisms.</summary>
    /// <param name="layer">Transparent full-width viewport above the arena background.</param>
    /// <returns>The component owning playback on this page.</returns>
    public static ArenaBattlePlayback Build(RectTransform layer)
    {
        return BuildDuel(layer, arenaWork, arenaRoom);
    }

    /// <summary>Builds a native camera from the specified original scene and its own manifest.</summary>
    /// <param name="layer">Page projection owner.</param>
    /// <param name="work">Validated asset staging location.</param>
    /// <param name="roomPath">Destination camera prefab.</param>
    /// <param name="configure">Mode-specific room effects.</param>
    /// <returns>Bound report playback.</returns>
    internal static ArenaBattlePlayback BuildDuel(RectTransform layer, string work, string roomPath,
        Action<SerializedObject> configure = null)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Arena authoring needs a stopped editor.");

        var manifest = JObject.Parse(File.ReadAllText(work + "assets.json"));
        var fight = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Battle/UIFight.prefab");
        var template = new SerializedObject(fight.GetComponent<UIFight>());
        var lane = (BattleLaneView)template.FindProperty("room").objectReferenceValue;
        var original = (BattleNumberPresenter)template.FindProperty("indicators").objectReferenceValue;

        ImportAssets(manifest, work);
        var scene = BuildRoom(lane, manifest, roomPath, configure);
        var surface = layer.gameObject.AddComponent<RawImage>();
        surface.enabled = false;
        surface.raycastTarget = false;

        var indicators = layer.gameObject.AddComponent<BattleNumberPresenter>();
        EditorUtility.CopySerialized(original, indicators);
        var projection = new SerializedObject(indicators);
        projection.FindProperty("layer").objectReferenceValue = layer;
        projection.ApplyModifiedPropertiesWithoutUndo();

        var playback = layer.gameObject.AddComponent<ArenaBattlePlayback>();
        var binding = new SerializedObject(playback);
        binding.FindProperty("room").objectReferenceValue = scene;
        binding.FindProperty("surface").objectReferenceValue = surface;
        binding.FindProperty("indicators").objectReferenceValue = indicators;
        var models = (JArray)manifest["models"];
        Resize(binding, models.Count, "heroIds", "heroes");
        for (int index = 0; index < models.Count; index++)
        {
            At(binding, "heroIds", index).intValue = (int)models[index]["id"];
            At(binding, "heroes", index).objectReferenceValue = Model(models[index]);
        }

        binding.ApplyModifiedPropertiesWithoutUndo();

        return playback;
    }

    /// <summary>Imports missing original files after checking both staging and any existing destinations.</summary>
    /// <param name="manifest">Exact local bundle projection from the preparation tool.</param>
    /// <param name="work">Source staging directory.</param>
    private static void ImportAssets(JObject manifest, string work)
    {
        var dependencies = JObject.Parse(File.ReadAllText(work + "effects-imports.json"));
        var imports = dependencies["assets"].Concat(manifest["actorImports"]).ToArray();
        using (var sha = SHA256.Create())
        {
            foreach (var row in imports)
            {
                string destination = (string)row["destination"];
                string source = File.Exists(destination) ? destination : work + "staging/client/" + destination;
                string hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(source))).Replace("-", "");
                if (!hash.Equals((string)row["sha256"], StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(source);
            }
        }

        foreach (var row in imports)
        {
            string path = (string)row["destination"];
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.Copy(work + "staging/client/" + path, path);
            }
            if (!AssetDatabase.LoadMainAssetAtPath(path))
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        foreach (var row in manifest["models"])
        {
            string path = (string)row["skeleton"];
            if (!AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(path))
                MiniwowBattleSceneSetup.ImportModel(Path.GetFileName(Path.GetDirectoryName(path)));
        }

        foreach (var row in JArray.Parse(File.ReadAllText(work + "effects-source.json")))
        {
            string path = (string)row["outputFolder"] + "/" + (string)row["name"] + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path))
                continue;

            var particle = MiniwowOpeningEffectsSetup.CreateEffect(row);
            try
            {
                if (!PrefabUtility.SaveAsPrefabAsset(particle, path))
                    throw new InvalidDataException(path);
            }
            finally
            {
                Object.DestroyImmediate(particle);
            }
        }
    }

    /// <summary>Reuses the native lane player while replacing dungeon geometry with the original arena transforms.</summary>
    /// <param name="source">Reviewed lane template referenced by the actual battle page.</param>
    /// <param name="manifest">Exact arena positions, model mounts and skill references.</param>
    /// <returns>Saved arena camera owner.</returns>
    /// <param name="roomPath">Mode-specific prefab destination.</param>
    /// <param name="configure">Optional additions for the current mode.</param>
    private static BattleLaneView BuildRoom(BattleLaneView source, JObject manifest, string roomPath,
        Action<SerializedObject> configure)
    {
        var root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(source.gameObject));
        try
        {
            root.name = Path.GetFileNameWithoutExtension(roomPath);
            var binding = new SerializedObject(root.GetComponent<BattleLaneView>());
            var background = (Transform)binding.FindProperty("rooms").objectReferenceValue;
            binding.FindProperty("parallax").arraySize = 0;
            while (background.childCount > 0)
                Object.DestroyImmediate(background.GetChild(0).gameObject);

            var positions = manifest["roots"];
            background.localPosition = positions["room"].ToObject<Vector3>();
            var camera = (Camera)binding.FindProperty("laneCamera").objectReferenceValue;
            camera.transform.localPosition = positions["Camera"].ToObject<Vector3>();
            camera.transform.localRotation = Quaternion.identity;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.orthographic = true;
            binding.FindProperty("heroTeamPosition").vector3Value = positions["team_0"].ToObject<Vector3>();
            binding.FindProperty("enemyTeamPosition").vector3Value = positions["team_1"].ToObject<Vector3>();

            BindModels(binding, (JArray)manifest["models"]);
            binding.ApplyModifiedPropertiesWithoutUndo();
            var effects = new SerializedObject(root.GetComponent<BattleLaneEffects>());
            BindEffects(effects, manifest);
            configure?.Invoke(effects);
            var saved = PrefabUtility.SaveAsPrefabAsset(root, roomPath);
            if (!saved)
                throw new InvalidDataException(roomPath);

            return saved.GetComponent<BattleLaneView>();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Binds each authored skeleton to its own mesh transform, team column and four effect mounts.</summary>
    /// <param name="lane">Isolated room clone.</param>
    /// <param name="models">Source-ordered actor data.</param>
    private static void BindModels(SerializedObject lane, JArray models)
    {
        Resize(lane, models.Count, "monsterIds", "monsterModels", "nativeModelIds", "nativeMeshPositions",
            "nativeMeshScales", "nativeMeshRotations", "nativeMeshOrders", "legacyColumns", "legacyElites",
            "legacyBosses", "textModelIds", "textPoints", "buffPoints", "footPoints", "upPoints");

        for (int index = 0; index < models.Count; index++)
        {
            var row = models[index];
            At(lane, "monsterIds", index).intValue = (int)row["id"];
            At(lane, "monsterModels", index).objectReferenceValue = Model(row);
            At(lane, "nativeModelIds", index).intValue = (int)row["id"];
            At(lane, "nativeMeshPositions", index).vector3Value = row["position"].ToObject<Vector3>();
            At(lane, "nativeMeshScales", index).vector3Value = row["scale"].ToObject<Vector3>();
            At(lane, "nativeMeshRotations", index).quaternionValue = row["rotation"].ToObject<Quaternion>();
            At(lane, "nativeMeshOrders", index).intValue = (int)row["order"];
            At(lane, "legacyColumns", index).intValue = (int)row["column"];
            At(lane, "legacyElites", index).boolValue = false;
            At(lane, "legacyBosses", index).boolValue = false;
            At(lane, "textModelIds", index).intValue = (int)row["id"];
            At(lane, "textPoints", index).vector3Value = row["Text"].ToObject<Vector3>();
            At(lane, "footPoints", index).vector3Value = row["hit_1"].ToObject<Vector3>();
            At(lane, "buffPoints", index).vector3Value = row["hit_2"].ToObject<Vector3>();
            At(lane, "upPoints", index).vector3Value = row["hit_3"].ToObject<Vector3>();
        }
    }

    /// <summary>Binds original attacks, skill effects, projectiles and individual cast timeline keys.</summary>
    /// <param name="effects">Room-owned particle player.</param>
    /// <param name="manifest">Verified source play and resource catalog.</param>
    private static void BindEffects(SerializedObject effects, JObject manifest)
    {
        var plays = (JArray)manifest["plays"];
        var paths = (JObject)manifest["paths"];
        Resize(effects, plays.Count, "sourceEffectKeys", "sourceCastEffects", "sourceHitEffects",
            "sourceProjectileEffects");
        for (int index = 0; index < plays.Count; index++)
        {
            var play = plays[index];
            At(effects, "sourceEffectKeys", index).intValue = (int)play["id"];
            At(effects, "sourceCastEffects", index).objectReferenceValue = Effect(paths, play["casts"].First);
            At(effects, "sourceHitEffects", index).objectReferenceValue = Effect(paths, play["hit"]);
            At(effects, "sourceProjectileEffects", index).objectReferenceValue = Effect(paths, play["bullet"]);
        }

        Resize(effects, paths.Count, "sourceParticleKeys", "sourceParticlePrefabs");
        int slot = 0;
        foreach (var pair in paths.Properties())
        {
            At(effects, "sourceParticleKeys", slot).stringValue = pair.Name;
            At(effects, "sourceParticlePrefabs", slot).objectReferenceValue = Effect(paths, pair.Name);
            slot++;
        }

        effects.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Resolves a required model after native import.</summary>
    /// <param name="row">Exact actor record.</param>
    /// <returns>Original loaded skeleton.</returns>
    private static SkeletonDataAsset Model(JToken row)
    {
        string path = (string)row["skeleton"];
        var actor = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(path);
        if (!actor || actor.GetSkeletonData(false) == null)
            throw new InvalidDataException(path);

        return actor;
    }

    /// <summary>Resolves one declared particle or an explicitly absent cast, hit or projectile.</summary>
    /// <param name="paths">Original particle keys and installed paths.</param>
    /// <param name="token">Optional source effect key.</param>
    /// <returns>Bound authored prefab.</returns>
    private static GameObject Effect(JObject paths, JToken token)
    {
        string key = (string)token;
        if (string.IsNullOrEmpty(key))
            return null;

        var item = AssetDatabase.LoadAssetAtPath<GameObject>((string)paths[key]);
        if (!item)
            throw new InvalidDataException(key);

        return item;
    }

    /// <summary>Resizes each linked field before filling rows.</summary>
    /// <param name="binding">Authored component.</param>
    /// <param name="count">Exact number of configured entries.</param>
    /// <param name="fields">Parallel array names.</param>
    private static void Resize(SerializedObject binding, int count, params string[] fields)
    {
        foreach (string field in fields)
            binding.FindProperty(field).arraySize = count;
    }

    /// <summary>Addresses one element by its row in a verified parallel array.</summary>
    /// <param name="binding">Authored component.</param>
    /// <param name="name">Array name.</param>
    /// <param name="index">Original catalog slot.</param>
    /// <returns>Native serialized field.</returns>
    private static SerializedProperty At(SerializedObject binding, string name, int index)
    {
        return binding.FindProperty(name).GetArrayElementAtIndex(index);
    }
}
