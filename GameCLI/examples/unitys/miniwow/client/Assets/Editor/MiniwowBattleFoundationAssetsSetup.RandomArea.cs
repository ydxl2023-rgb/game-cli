using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Installs the original second-area random encounter with the existing native room authoring.</summary>
public static partial class MiniwowBattleFoundationAssetsSetup
{
    /// <summary>Checks the exact staged inputs before changing native assets.</summary>
    /// <param name="dryRun">Only verify source availability when true.</param>
    /// <returns>Selected room, enemy identities and source effect keys.</returns>
    private static JObject InstallRandomArea(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        const string folder = "Library/GameCLI/RandomDungeonSystem/assets/";
        var source = JObject.Parse(File.ReadAllText(folder + "room-source.json"));
        var bindings = JObject.Parse(File.ReadAllText(folder + "bindings.json"));
        var particles = JArray.Parse(File.ReadAllText(folder + "effects-source.json"));
        string path = (string)source["rooms"].Single()["destination"];
        if (path != "Assets/Data/Scenes/Battle/map_2.prefab" || bindings["models"].Count() != 7
            || bindings["plays"].Count() != 7 || particles.Count != 2)
            throw new InvalidDataException("Unexpected area 2 selection.");

        foreach (var asset in bindings["imports"])
        {
            VerifyHash((string)asset["source"], (string)asset["sha256"]);
            if (File.Exists((string)asset["destination"]))
                VerifyHash((string)asset["destination"], (string)asset["sha256"]);
        }
        foreach (var play in bindings["plays"])
            foreach (string key in new[] { "cast", "hit", "bullet" })
            {
                string name = (string)play[key];
                if (!particles.Any(item => (string)item["name"] == name))
                    Effect(name);
            }

        if (!dryRun)
        {
            ImportInputs(bindings, false);
            CreateEffects(particles);
            RestoreAreaMask();
            foreach (var row in bindings["models"])
            {
                var asset = MiniwowBattleSceneSetup.ImportModel((string)row["model"]);
                var fields = new SerializedObject(asset);
                fields.FindProperty("scale").floatValue = (float)row["skeletonScale"];
                fields.ApplyModifiedPropertiesWithoutUndo();
                asset.Clear();
                var skeleton = asset.GetSkeletonData(false);
                foreach (string clip in new[] { "attack", "battle_idle", "hit", "run" })
                    if (skeleton.FindAnimation(clip) == null)
                        throw new InvalidDataException("Missing area 2 animation " + clip);

                EditorUtility.SetDirty(asset);
            }
            CreateScenery(source, bindings);
            BindRandomArea(path, bindings);
            BindPage(source);
            BindAreaEntrance(bindings);
            AssetDatabase.SaveAssets();
        }

        return new JObject {
            ["room"] = path, ["dryRun"] = dryRun, ["guid"] = AssetDatabase.AssetPathToGUID(path),
            ["models"] = new JArray(bindings["models"].Select(row => (int)row["id"])),
            ["plays"] = new JArray(bindings["plays"].Select(row => (int)row["id"]))
        };
    }

    /// <summary>Applies the two original MASKONEUVCLAMP consumers through their exclusive texture sampler.</summary>
    /// <returns>Verified native sampler after reimport.</returns>
    private static JObject RestoreAreaMask()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        const string mask = effects + "ef_tex_mask_12.png";
        foreach (string name in new[] { "ef_mat_zd_chilun_01", "ef_mat_splash_11" })
        {
            var material = Required<Material>(effects + name + ".mat");
            if (AssetDatabase.GetAssetPath(material.GetTexture("_Tex2")) != mask)
                throw new InvalidDataException("Original projectile mask changed for " + name);
        }

        var importer = (TextureImporter)AssetImporter.GetAtPath(mask);
        importer.wrapModeU = TextureWrapMode.Clamp;
        importer.wrapModeV = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        var texture = Required<Texture2D>(mask);
        if (texture.wrapModeU != TextureWrapMode.Clamp || texture.wrapModeV != TextureWrapMode.Clamp)
            throw new InvalidDataException("Projectile mask did not retain clamp addressing.");

        return new JObject { ["mask"] = mask, ["wrap"] = texture.wrapModeU.ToString() };
    }

    /// <summary>Preserves the installed roster while adding exact original attachments and projectiles.</summary>
    /// <param name="path">New room containing original map geometry.</param>
    /// <param name="bindings">Seven configured monsters and their original attack playback keys.</param>
    private static void BindRandomArea(string path, JObject bindings)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var data = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>(), false);
            foreach (var row in bindings["models"])
            {
                BindModel(data, row);
                var keys = data.FindProperty("textModelIds");
                var points = data.FindProperty("upPoints");
                points.arraySize = keys.arraySize;
                points.GetArrayElementAtIndex(Find(keys, (int)row["id"])).vector3Value = Vector(row["up"]);
            }
            foreach (var play in bindings["plays"])
            {
                int index = Key(data, "sourceEffectKeys",
                    new[] { "sourceCastEffects", "sourceHitEffects", "sourceProjectileEffects" }, (int)play["id"]);
                SetEffect(data, "sourceCastEffects", index, (string)play["cast"]);
                SetEffect(data, "sourceHitEffects", index, (string)play["hit"]);
                SetEffect(data, "sourceProjectileEffects", index, (string)play["bullet"]);
            }
            CheckAreaCatalog(data, "nativeModelIds", "nativeMeshPositions", "nativeMeshScales",
                "nativeMeshRotations", "nativeMeshOrders", "legacyColumns", "legacyElites", "legacyBosses");
            CheckAreaCatalog(data, "textModelIds", "textPoints", "buffPoints", "footPoints", "upPoints");
            CheckAreaCatalog(data, "monsterIds", "monsterModels");
            CheckAreaCatalog(data, "sourceEffectKeys", "sourceCastEffects", "sourceHitEffects", "sourceProjectileEffects");
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Rejects duplicate identities and drift between key and parallel native fields.</summary>
    /// <param name="data">Actual lane and effects owners.</param>
    /// <param name="key">Serialized identity array.</param>
    /// <param name="fields">All associated values.</param>
    private static void CheckAreaCatalog(MiniwowBattleAuthoring data, string key, params string[] fields)
    {
        var ids = data.FindProperty(key);
        if (fields.Any(field => data.FindProperty(field).arraySize != ids.arraySize)
            || Enumerable.Range(0, ids.arraySize).Select(i => ids.GetArrayElementAtIndex(i).intValue)
                .Distinct().Count() != ids.arraySize)
            throw new InvalidDataException("Invalid room bindings for " + key);
    }

    /// <summary>Uses the original stage's preview skeleton and authored displacement.</summary>
    /// <param name="bindings">MonsterShow and relative transform from the original battle configuration.</param>
    private static void BindAreaEntrance(JObject bindings)
    {
        const string path = "Assets/Data/Widgets/Battle/UIBattleEntry.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var entry = root.GetComponentInChildren<BattleRandomEntranceView>(true);
            var fields = new SerializedObject(entry);
            var ids = fields.FindProperty("previewStageIds");
            var previews = fields.FindProperty("qualityPreviews");
            int index = Find(ids, 202001);
            if (ids.arraySize != previews.arraySize || Find(ids, 201001) < 0)
                throw new InvalidDataException("Base random entrance previews are not ready.");

            var first = (GameObject)previews.GetArrayElementAtIndex(Find(ids, 201001)).objectReferenceValue;
            var original = first.GetComponent<SkeletonGraphic>();
            if (index < 0)
            {
                index = ids.arraySize++;
                previews.arraySize = ids.arraySize;
                var copy = Object.Instantiate(original, original.transform.parent);
                ids.GetArrayElementAtIndex(index).intValue = 202001;
                previews.GetArrayElementAtIndex(index).objectReferenceValue = copy.gameObject;
            }
            var target = (GameObject)previews.GetArrayElementAtIndex(index).objectReferenceValue;
            var preview = target.GetComponent<SkeletonGraphic>();
            preview.name = "PreviewMonster" + (int)bindings["preview"];
            preview.skeletonDataAsset = MiniwowBattleSceneSetup.ImportModel((string)bindings["models"][0]["model"]);
            preview.Initialize(true);
            preview.transform.localPosition = original.transform.localPosition + Vector3.up * (float)bindings["offset"];
            preview.transform.localScale = original.transform.localScale * (float)bindings["scale"];
            target.SetActive(false);
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
