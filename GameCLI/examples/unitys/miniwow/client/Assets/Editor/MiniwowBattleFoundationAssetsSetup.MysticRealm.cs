using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;

/// <summary>Appends the Mystic Realm encounter identities to the original shared room.</summary>
public static partial class MiniwowBattleFoundationAssetsSetup
{
    /// <summary>Validates the recovered encounter graph and optionally installs its native dependencies.</summary>
    /// <param name="dryRun">Read source files without changing the project.</param>
    /// <returns>The selected model, play and resource counts.</returns>
    private static JObject InstallMysticBattle(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        const string folder = "Library/GameCLI/MysticBattle/";
        const string room = "Assets/Data/Scenes/FirstBattle/map_11.prefab";
        var bindings = JObject.Parse(File.ReadAllText(folder + "bindings.json"));
        var particles = JArray.Parse(File.ReadAllText(folder + "effects-source.json"));
        var audit = JObject.Parse(File.ReadAllText(folder + "shader-audit.json"));
        var models = bindings["models"].ToDictionary(row => (int)row["id"]);
        var originals = models.Values.Where(row => (int)row["aliasFromModelId"] == 0).ToArray();
        var aliases = models.Values.Where(row => (int)row["aliasFromModelId"] != 0).ToArray();
        if (originals.Length != 120 || models.Count != 2800 || bindings["plays"].Count() != 126
            || particles.Count != 31 || audit["unresolved"].Any())
            throw new InvalidDataException("Unexpected Mystic Realm battle source selection.");

        foreach (var alias in aliases)
        {
            var original = models[(int)alias["aliasFromModelId"]];
            if ((int)original["aliasFromModelId"] != 0 || (string)alias["model"] != (string)original["model"])
                throw new InvalidDataException("Mismatched original monster prototype.");
        }

        Required<GameObject>(room);
        var missing = new JArray();
        foreach (var asset in bindings["imports"])
        {
            string path = (string)asset["destination"];
            VerifyHash((string)asset["source"], (string)asset["sha256"]);
            if (File.Exists(path))
                VerifyHash(path, (string)asset["sha256"]);
            else
                missing.Add(asset);
        }

        var keys = bindings["plays"].SelectMany(row => new[]
        {
            (string)row["cast"], (string)row["hit"], (string)row["bullet"]
        }).Where(key => !string.IsNullOrEmpty(key)).Distinct().ToDictionary(key => key.Split('/').Last());

        foreach (var particle in particles)
        {
            string name = (string)particle["name"];
            if (!File.Exists(effects + name + ".prefab"))
                particle["originalParticle"] = keys[name];
        }

        if (!dryRun)
        {
            ImportInputs(new JObject { ["imports"] = missing }, false);
            foreach (var asset in missing.Where(row => (string)row["kind"] == "Texture2D"))
            {
                var texture = (TextureImporter)AssetImporter.GetAtPath((string)asset["destination"]);
                texture.alphaIsTransparency = true;
                texture.wrapModeW = (TextureWrapMode)(int)asset["sampler"]["m_WrapW"];

                texture.SaveAndReimport();
            }

            foreach (var node in particles.Descendants().OfType<JObject>().ToArray())
            {
                if (node["material"] != null)
                    node["reuseDependencies"] = true;

                if (node["sprites"] is JArray sprites)
                {
                    foreach (var sprite in sprites.OfType<JObject>())
                    {
                        if (AssetDatabase.LoadAssetAtPath<Sprite>((string)sprite["path"]))
                            sprite["reuseSprite"] = true;
                    }
                }
            }

            CreateEffects(particles);
            foreach (var row in audit["materials"])
            {
                var material = Required<Material>(effects + (string)row["name"] + ".mat");
                if (!material.shader || ShaderUtil.ShaderHasError(material.shader))
                    throw new InvalidDataException("Invalid Mystic Realm particle shader " + material.name);
            }

            var catalog = new JObject
            {
                ["models"] = new JArray(originals),
                ["plays"] = bindings["plays"].DeepClone()
            };

            BindRandomArea(room, catalog);
            BindMysticMonsters(room, originals, aliases);
            catalog["plays"] = new JArray(bindings["plays"].Where(row => !string.IsNullOrEmpty((string)row["cast"])));
            BindMineTimeline(room, catalog);
            AssetDatabase.SaveAssets();
        }

        return new JObject
        {
            ["dryRun"] = dryRun,
            ["room"] = AssetDatabase.AssetPathToGUID(room),
            ["prototypes"] = originals.Length,
            ["monsters"] = models.Count,
            ["imports"] = missing.Count,
            ["plays"] = bindings["plays"].Count(),
            ["effects"] = particles.Count
        };
    }

    /// <summary>Preserves the existing room scale and appends aliases with their original column and quality.</summary>
    /// <param name="path">Shared native room.</param>
    /// <param name="originals">First identity for each source skeleton.</param>
    /// <param name="aliases">Subsequent monster identities referring to those skeletons.</param>
    private static void BindMysticMonsters(string path, JToken[] originals, JToken[] aliases)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var data = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>(), false);
            var keys = data.FindProperty("monsterIds");
            var assets = data.FindProperty("monsterModels");
            foreach (var row in originals)
            {
                var slot = assets.GetArrayElementAtIndex(Find(keys, (int)row["id"]));
                var asset = (SkeletonDataAsset)slot.objectReferenceValue;
                float scale = (float)row["skeletonScale"];
                if (asset.scale == scale)
                    continue;

                string folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(asset)).Replace('\\', '/');
                string variant = folder + "/MysticSkeleton.asset";
                var model = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(variant);
                if (!model)
                {
                    model = UnityEngine.Object.Instantiate(asset);
                    model.scale = scale;
                    model.Clear();

                    AssetDatabase.CreateAsset(model, variant);
                }
                if (model.scale != scale || model.skeletonJSON != asset.skeletonJSON)
                    throw new InvalidDataException("Incompatible Mystic Realm skeleton " + variant);

                slot.objectReferenceValue = model;
            }

            AppendMysticAliases(data, aliases, "monsterIds", "monsterModels");
            AppendMysticAliases(data, aliases, "nativeModelIds", "nativeMeshPositions", "nativeMeshScales",
                "nativeMeshRotations", "nativeMeshOrders", "legacyColumns", "legacyElites", "legacyBosses");
            AppendMysticAliases(data, aliases, "textModelIds", "textPoints", "buffPoints", "footPoints", "upPoints");

            data.ApplyModifiedPropertiesWithoutUndo();
            if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new InvalidDataException("Could not save the Mystic Realm battle catalog.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Resolves each original identity once before filling the parallel room fields.</summary>
    /// <param name="data">Authoring access to the existing lane and effect owners.</param>
    /// <param name="aliases">Repeated source skeletons with distinct battle identities.</param>
    /// <param name="key">Integer identity field.</param>
    /// <param name="fields">Native payload fields in the same order.</param>
    private static void AppendMysticAliases(MiniwowBattleAuthoring data, JToken[] aliases, string key,
        params string[] fields)
    {
        var ids = data.FindProperty(key);
        var slots = Enumerable.Range(0, ids.arraySize).ToDictionary(i => ids.GetArrayElementAtIndex(i).intValue);
        foreach (var row in aliases)
        {
            int id = (int)row["id"];
            if (!slots.ContainsKey(id))
                slots.Add(id, slots.Count);
        }

        ids.arraySize = slots.Count;
        foreach (var row in aliases)
        {
            int id = (int)row["id"];
            ids.GetArrayElementAtIndex(slots[id]).intValue = id;
        }

        foreach (string field in fields)
        {
            var values = data.FindProperty(field);
            values.arraySize = slots.Count;
            foreach (var row in aliases)
            {
                var target = values.GetArrayElementAtIndex(slots[(int)row["id"]]);
                if (field == "legacyColumns")
                    target.intValue = (int)row["column"];
                else if (field == "legacyElites")
                    target.boolValue = (bool)row["isElite"];
                else
                    CopyEntry(values.GetArrayElementAtIndex(slots[(int)row["aliasFromModelId"]]), target);
            }
        }

        CheckAreaCatalog(data, key, fields);
    }
}
