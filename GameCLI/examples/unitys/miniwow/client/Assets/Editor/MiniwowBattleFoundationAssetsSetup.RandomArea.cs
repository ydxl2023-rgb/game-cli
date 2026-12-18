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
    /// <summary>Expands the mine or lake rooms and random previews from decoded stage and monster bindings.</summary>
    /// <param name="dryRun">Check decoded inputs and the original resources without editing assets.</param>
    /// <param name="lake">Use the third area source selection instead of the second area mine.</param>
    /// <param name="completion">Append lake stages seven through thirty and the remaining random previews.</param>
    /// <param name="chapterBattles">Install chapter encounters through area six stage eight.</param>
    /// <param name="rollout">Append remaining random encounters, preserving the existing area six scenery.</param>
    /// <returns>Identities of the added encounters and the native rooms.</returns>
    private static JObject InstallAreaExpansion(bool dryRun, bool lake, bool completion = false,
        bool chapterBattles = false, bool rollout = false)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        string folder = lake ? "Library/GameCLI/LakeExpansion/" : "Library/GameCLI/MineExpansion/";
        if (completion)
            folder = "Library/GameCLI/LakeCompletion/";

        if (chapterBattles)
            folder = "Library/GameCLI/ChapterBattles/";

        if (rollout)
            folder = "Library/GameCLI/MW073/";

        var source = JObject.Parse(File.ReadAllText(folder + "room-source.json"));
        var bindings = JObject.Parse(File.ReadAllText(folder + "bindings.json"));
        var particles = rollout ? new JArray() : JArray.Parse(File.ReadAllText(folder + "effects-source.json"));
        var rooms = (JObject)bindings["rooms"];
        int identities = rooms.Properties().Sum(row => row.Value.Count());
        if (rollout)
        {
            var stages = bindings["previews"].Values<int>("stage").ToArray();
            var maps = rooms.Properties().Where(room => room.Name != "map_30")
                .Select(room => "Assets/Data/Scenes/Battle/" + room.Name + ".prefab");
            if (identities != 1386 || rooms.Count != 18 || rooms["map_30"]?.Count() != 14
                || stages.Length != 198 || stages.Distinct().Count() != stages.Length
                || !source["rooms"].Values<string>("destination").SequenceEqual(maps)
                || !Required<GameObject>("Assets/Data/Scenes/Battle/map_30.prefab").GetComponent<BattleLaneView>())
                throw new InvalidDataException("Unexpected random battle source selection.");
        }
        else if (chapterBattles)
        {
            int[] previews = { 204001, 204002, 204003, 204004, 204005, 205001, 205002, 205003, 205004,
                205005, 206001, 206002, 206004 };
            var maps = rooms.Properties().Select(room => "Assets/Data/Scenes/Battle/" + room.Name + ".prefab");
            if (identities != 635 || !bindings["previews"].Values<int>("stage").SequenceEqual(previews)
                || rooms.Count != 10 || !source["rooms"].Values<string>("destination").SequenceEqual(maps)
                || particles.Count != 13 || bindings["plays"].Count() != 31)
                throw new InvalidDataException("Unexpected chapter battle source selection.");
        }
        else if (completion)
        {
            var previews = bindings["previews"].Select(row => (int)row["stage"]);
            if (identities != 213 || !previews.SequenceEqual(new[] { 203002, 203003, 203005 })
                || (string)source["rooms"].Single()["destination"] != "Assets/Data/Scenes/Battle/map_19.prefab"
                || particles.Count != 4 || rooms.Properties().Count() != 4)
                throw new InvalidDataException("Unexpected lake stage or preview selection.");

            foreach (string room in new[] { "map_16", "map_17", "map_18" })
            {
                var prefab = Required<GameObject>("Assets/Data/Scenes/Battle/" + room + ".prefab");
                if (!prefab.GetComponent<BattleLaneView>())
                    throw new InvalidDataException("Missing lake lane in " + room);
            }
        }
        else if (identities != (lake ? 62 : 109) || bindings["previews"].Count() != (lake ? 2 : 3)
            || source["rooms"].Count() != (lake ? 3 : 2) || particles.Count != (lake ? 4 : 5))
            throw new InvalidDataException("Unexpected area source selection.");

        foreach (var asset in bindings["imports"])
        {
            VerifyHash((string)asset["source"], (string)asset["sha256"]);
            if (File.Exists((string)asset["destination"]))
                VerifyHash((string)asset["destination"], (string)asset["sha256"]);
        }
        var shader = Shader.Find("Miniwow/SourceBattleParticle");
        if (!shader || ShaderUtil.ShaderHasError(shader))
            throw new InvalidDataException("Battle effect shader is unavailable.");

        if (!lake)
            BindMineSearchFeature(dryRun);

        var results = new JObject();
        if (!dryRun)
        {
            ImportInputs(bindings, false);
            CreateEffects(particles);
            CreateScenery(source, bindings);
        }

        foreach (var room in rooms.Properties())
        {
            string path = "Assets/Data/Scenes/Battle/" + room.Name + ".prefab";
            bool hasBoss = room.Value.Any(row => (bool)row["isBoss"] && (int)row["aliasFromModelId"] == 0);
            var plays = bindings["plays"].Where(play => hasBoss || (bool?)play["boss"] == false);
            if (chapterBattles || rollout)
                plays = plays.Where(play => play["rooms"].Values<string>().Contains(room.Name));

            var catalog = new JObject
            {
                ["models"] = room.Value,
                ["plays"] = new JArray(plays)
            };

            if (!dryRun)
            {
                BindRandomArea(path, catalog);
                if (hasBoss)
                {
                    if (chapterBattles)
                        catalog["plays"] = new JArray(plays.Where(play => !string.IsNullOrEmpty((string)play["cast"])));
                    else if (lake)
                        catalog["plays"] = new JArray(plays.Where(play => (bool)play["boss"]));

                    BindMineTimeline(path, catalog);
                }
            }
            results[room.Name] = new JObject
            {
                ["guid"] = AssetDatabase.AssetPathToGUID(path),
                ["identities"] = new JArray(room.Value.Select(row => (int)row["id"]))
            };
        }

        if (!dryRun)
        {
            BindAreaPreviews((JArray)bindings["previews"]);
            BindPage(source);
            AssetDatabase.SaveAssets();
        }

        return new JObject
        {
            ["dryRun"] = dryRun,
            ["rooms"] = results,
            ["previews"] = bindings["previews"]
        };
    }

    /// <summary>Updates the mine search feature independently of lake room installation.</summary>
    /// <param name="dryRun">Validate feature dependencies without saving.</param>
    private static void BindMineSearchFeature(bool dryRun)
    {
        const string featurePath = "Assets/Data/Jsons/Excels/HomeFeatureConfig.bytes";
        var features = (JObject)JObject.Parse(File.ReadAllText(featurePath))["data"];
        if (features["1029"] == null)
            throw new InvalidDataException("Missing mine search feature.");

        const string unlock = "Assets/Data/Widgets/Home/UIFeatureUnlock.prefab";
        var root = PrefabUtility.LoadPrefabContents(unlock);
        try
        {
            var fields = new SerializedObject(root.GetComponent<UIFeatureUnlock>());
            MiniwowFeatureUnlockSetup.BindFeatureCatalog(fields, features, false);
            if (!dryRun && fields.ApplyModifiedPropertiesWithoutUndo())
                PrefabUtility.SaveAsPrefabAsset(root, unlock);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Appends the first mine room using the installed second-area families and the original boss.</summary>
    /// <param name="dryRun">Validate dependencies before any native asset edits.</param>
    /// <returns>Room identity and original monster bindings.</returns>
    private static JObject InstallMine(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        const string folder = "Library/GameCLI/TowerSystem/mine/";
        var source = JObject.Parse(File.ReadAllText(folder + "room-source.json"));
        var bindings = JObject.Parse(File.ReadAllText(folder + "bindings.json"));
        var particles = JArray.Parse(File.ReadAllText(folder + "effects-source.json"));
        string path = (string)source["rooms"].Single()["destination"];
        var boss = bindings["models"].Single(row => (bool)row["isBoss"]);
        if (path != "Assets/Data/Scenes/Battle/map_1.prefab" || bindings["models"].Count() != 8
            || bindings["plays"].Count() != 2 || particles.Count != 3)
            throw new InvalidDataException("Unexpected mine source selection.");

        foreach (var asset in bindings["imports"])
        {
            VerifyHash((string)asset["source"], (string)asset["sha256"]);
            if (File.Exists((string)asset["destination"]))
                VerifyHash((string)asset["destination"], (string)asset["sha256"]);
        }
        var shader = Shader.Find("Miniwow/SourceBattleParticle");
        if (!shader || ShaderUtil.ShaderHasError(shader))
            throw new InvalidDataException("Mine effect shader is unavailable.");

        if (!dryRun)
        {
            ImportInputs(bindings, false);
            CreateEffects(particles);
            var skeleton = MiniwowBattleSceneSetup.ImportModel((string)boss["model"]);
            if (Math.Abs(skeleton.scale - (float)boss["skeletonScale"]) > .000001f
                || skeleton.GetSkeletonData(false).FindAnimation(BattleLaneAnimationNames.birth) == null)
                throw new InvalidDataException("Mine boss skeleton mismatch.");

            CreateScenery(source, bindings);
            BindRandomArea(path, bindings);
            BindMineTimeline();
            BindPage(source);
            AssetDatabase.SaveAssets();
        }

        return new JObject
        {
            ["room"] = path,
            ["dryRun"] = dryRun,
            ["guid"] = AssetDatabase.AssetPathToGUID(path),
            ["models"] = new JArray(bindings["models"].Select(row => (int)row["id"]))
        };
    }

    /// <summary>Installs the original named casts consumed by the mine actor's animation timeline.</summary>
    /// <returns>The resource keys checked against the room's native cast effects.</returns>
    private static JObject BindMineTimeline()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        const string path = "Assets/Data/Scenes/Battle/map_1.prefab";
        const string input = "Library/GameCLI/TowerSystem/mine/bindings.json";
        var bindings = JObject.Parse(File.ReadAllText(input));
        return BindMineTimeline(path, bindings);
    }

    /// <summary>Checks and binds named cast keys for an authored mine room.</summary>
    /// <param name="path">Persistent room prefab.</param>
    /// <param name="bindings">Source plays used by the new boss.</param>
    /// <returns>The installed cast names.</returns>
    private static JObject BindMineTimeline(string path, JObject bindings)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var data = new SerializedObject(root.GetComponent<BattleLaneEffects>());
            var identities = data.FindProperty("sourceEffectKeys");
            var casts = data.FindProperty("sourceCastEffects");
            var keys = data.FindProperty("sourceParticleKeys");
            var prefabs = data.FindProperty("sourceParticlePrefabs");
            if (keys.arraySize != prefabs.arraySize || identities.arraySize != casts.arraySize)
                throw new InvalidDataException("Inconsistent mine effect catalog.");

            var installed = new JArray();
            foreach (var play in bindings["plays"])
            {
                string key = (string)play["cast"];
                var prefab = Effect(key);
                int slot = Find(identities, (int)play["id"]);
                if (!prefab || slot < 0 || casts.GetArrayElementAtIndex(slot).objectReferenceValue != prefab)
                    throw new InvalidDataException("Unexpected mine cast for " + key);

                int index = Enumerable.Range(0, keys.arraySize)
                    .Where(i => keys.GetArrayElementAtIndex(i).stringValue == key).DefaultIfEmpty(-1).Single();
                if (index < 0)
                {
                    index = keys.arraySize++;
                    keys.GetArrayElementAtIndex(index).stringValue = key;
                    prefabs.arraySize = keys.arraySize;
                    prefabs.GetArrayElementAtIndex(index).objectReferenceValue = prefab;
                }
                if (prefabs.GetArrayElementAtIndex(index).objectReferenceValue != prefab)
                    throw new InvalidDataException("Conflicting named mine particle " + key);

                installed.Add(key);
            }
            if (data.ApplyModifiedPropertiesWithoutUndo())
                PrefabUtility.SaveAsPrefabAsset(root, path);

            return new JObject { ["room"] = path, ["casts"] = installed };
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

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
                if (play["hitPath"] == null)
                    SetEffect(data, "sourceHitEffects", index, (string)play["hit"]);
                else
                    data.FindProperty("sourceHitEffects").GetArrayElementAtIndex(index).objectReferenceValue =
                        Required<GameObject>((string)play["hitPath"]);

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
        BindAreaPreviews(new JArray(bindings));
    }

    /// <summary>Save all preview references in one native prefab edit.</summary>
    /// <param name="rows">Stage identities and original model transforms.</param>
    private static void BindAreaPreviews(JArray rows)
    {
        const string path = "Assets/Data/Widgets/Battle/UIBattleEntry.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var entry = root.GetComponentInChildren<BattleRandomEntranceView>(true);
            var fields = new SerializedObject(entry);
            foreach (JObject bindings in rows)
            {
                var ids = fields.FindProperty("previewStageIds");
                var previews = fields.FindProperty("qualityPreviews");
                int stage = (int?)bindings["stage"] ?? 202001;
                int index = Find(ids, stage);
                if (ids.arraySize != previews.arraySize || Find(ids, 201001) < 0)
                    throw new InvalidDataException("Base random entrance previews are not ready.");

                var first = (GameObject)previews.GetArrayElementAtIndex(Find(ids, 201001)).objectReferenceValue;
                var original = first.GetComponent<SkeletonGraphic>();
                if (index < 0)
                {
                    index = ids.arraySize++;
                    previews.arraySize = ids.arraySize;
                    var copy = Object.Instantiate(original, original.transform.parent);
                    ids.GetArrayElementAtIndex(index).intValue = stage;
                    previews.GetArrayElementAtIndex(index).objectReferenceValue = copy.gameObject;
                }
                var target = (GameObject)previews.GetArrayElementAtIndex(index).objectReferenceValue;
                var preview = target.GetComponent<SkeletonGraphic>();
                preview.name = "PreviewMonster" + (int)bindings["preview"];
                string model = (string)bindings["model"] ?? (string)bindings["models"][0]["model"];
                preview.skeletonDataAsset = MiniwowBattleSceneSetup.ImportModel(model);
                preview.Initialize(true);
                preview.transform.localPosition = original.transform.localPosition + Vector3.up * (float)bindings["offset"];
                preview.transform.localScale = original.transform.localScale * (float)bindings["scale"];
                target.SetActive(false);
            }
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Apply original Spine scales to the random battle and entrance catalogues only.</summary>
    /// <returns>Numbers of original rooms and previews checked.</returns>
    private static JObject BindRandomScales()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var source = JObject.Parse(File.ReadAllText("Library/GameCLI/MW073/ratios.json"));
        var rooms = (JObject)source["rooms"];
        var previews = (JObject)source["previews"];
        if (rooms.Count != 23 || rooms.Properties().Sum(room => room.Value.Count()) != 1561 || previews.Count != 223)
            throw new InvalidDataException("Incomplete random model selection.");

        foreach (var room in rooms.Properties())
            BindMysticMonsters(room.Name, room.Value.ToArray(), Array.Empty<JToken>());

        const string path = "Assets/Data/Widgets/Battle/UIBattleEntry.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var fields = new SerializedObject(root.GetComponentInChildren<BattleRandomEntranceView>(true));
            var ids = fields.FindProperty("previewStageIds");
            var targets = fields.FindProperty("qualityPreviews");
            foreach (var row in previews.Properties())
            {
                int index = Find(ids, int.Parse(row.Name));
                var target = (GameObject)targets.GetArrayElementAtIndex(index).objectReferenceValue;
                var graphic = target.GetComponent<SkeletonGraphic>();
                float scale = (float)row.Value["skeletonScale"];
                if (graphic.skeletonDataAsset.scale == scale)
                    continue;

                string folder = "Assets/Data/Scenes/FirstBattle/" + (string)row.Value["model"];
                var variant = Required<SkeletonDataAsset>(folder + "/MysticSkeleton.asset");
                if (variant.scale != scale || variant.skeletonJSON != graphic.skeletonDataAsset.skeletonJSON)
                    throw new InvalidDataException("Incompatible random preview " + row.Name);

                graphic.skeletonDataAsset = variant;
                graphic.Initialize(true);
            }
            if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new IOException("Could not save the random previews.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return new JObject { ["rooms"] = rooms.Count, ["previews"] = previews.Count };
    }

    /// <summary>Bind native cast timeline keys and import the original monster portraits and sounds.</summary>
    /// <returns>Asset paths, persistent identities and the per-room timeline catalogue.</returns>
    private static JObject InstallRandomDependencies()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        const string folder = "Library/GameCLI/MW073/";
        var timeline = JObject.Parse(File.ReadAllText(folder + "timeline.json"));
        var inputs = JArray.Parse(File.ReadAllText(folder + "auxiliary.json"));
        if (inputs.Count != 127 || timeline.Count > 23 || timeline.Count == 0)
            throw new InvalidDataException("Unexpected random dependencies.");

        var report = new JObject();
        foreach (var room in timeline.Properties())
            report[room.Name] = BindMineTimeline(room.Name, new JObject { ["plays"] = room.Value });

        foreach (var input in inputs)
        {
            string path = (string)input["destination"];
            bool image = (string)input["kind"] == "portrait";
            string prefix = "Assets/Data/Widgets/Battle/" + (image ? "Images/" : "Sounds/");
            if (path != prefix + Path.GetFileName(path))
                throw new InvalidDataException(path);

            VerifyHash((string)input["source"], (string)input["sha256"]);
            if (!File.Exists(path))
            {
                File.Copy((string)input["source"], path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                if (image)
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = false;
                    importer.alphaIsTransparency = true;
                    importer.SaveAndReimport();
                }
            }
            if (image)
                Required<Sprite>(path);
            else if (Required<AudioClip>(path).length <= 0)
                throw new InvalidDataException(path);

            report[path] = AssetDatabase.AssetPathToGUID(path);
        }
        return report;
    }

    /// <summary>Read authored lanes in isolated prefab scenes and sample the real Spine timelines.</summary>
    /// <param name="fixedExpansion">Use the fixed encounter bindings instead of the random rollout.</param>
    /// <param name="late">Sample the remaining fixed encounter catalog.</param>
    /// <returns>Loaded room geometry and sampled animation events, without entering game state.</returns>
    private static JObject SampleRandomRooms(bool fixedExpansion = false, bool late = false)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        string input = late ? "Library/GameCLI/DFIX500Assets/bindings.json"
            : fixedExpansion ? "Library/GameCLI/DFIX174Assets/bindings.json"
            : "Library/GameCLI/MW073/ratios.json";
        var source = JObject.Parse(File.ReadAllText(input));
        var rooms = (JObject)source["rooms"];
        var models = new JObject();
        var result = new JObject { ["skeletons"] = models };
        int before = UnityEngine.SceneManagement.SceneManager.sceneCount;
        foreach (var room in rooms.Properties())
        {
            for (int pass = 0; pass < 2; pass++)
            {
                string pathToRoom = fixedExpansion ? "Assets/Data/Scenes/Battle/" + room.Name + ".prefab" : room.Name;
                var root = PrefabUtility.LoadPrefabContents(pathToRoom);
                try
                {
                    var data = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>(), false);
                    var ids = data.FindProperty("monsterIds");
                    var assets = data.FindProperty("monsterModels");
                    var geometry = root.transform.Find("rooms");
                    var meshes = geometry.GetComponentsInChildren<MeshFilter>(true);
                    if (meshes.Length == 0 || meshes.Any(mesh => !mesh.sharedMesh)
                        || !root.transform.Find("team_0") || !root.transform.Find("team_1"))
                        throw new InvalidDataException(room.Name);

                    foreach (var row in room.Value)
                    {
                        int index = Find(ids, (int)row["id"]);
                        var asset = (SkeletonDataAsset)assets.GetArrayElementAtIndex(index).objectReferenceValue;
                        string path = AssetDatabase.GetAssetPath(asset);
                        if (asset.scale != (float)row["skeletonScale"])
                            throw new InvalidDataException(path);

                        if (models[path] == null)
                            models[path] = SampleRandomModel(asset);
                    }
                    result[room.Name] = new JObject
                    {
                        ["loads"] = pass + 1,
                        ["meshes"] = meshes.Length,
                        ["identities"] = room.Value.Count(),
                        ["hero"] = root.transform.Find("team_0").localPosition.ToString("F5"),
                        ["enemy"] = root.transform.Find("team_1").localPosition.ToString("F5")
                    };
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }
        if (rooms.Count != (late ? 13 : fixedExpansion ? 10 : 23) || models.Count != (late ? 81 : fixedExpansion ? 42 : 126)
            || before != UnityEngine.SceneManagement.SceneManager.sceneCount)
            throw new InvalidDataException("Unexpected room, model or scene count.");

        return result;
    }

    /// <summary>Advance each available original clip in sixty steps, retaining fired Spine events.</summary>
    /// <param name="asset">The actual model reference on the installed lane.</param>
    /// <returns>Duration and event times per sampled clip.</returns>
    private static JObject SampleRandomModel(SkeletonDataAsset asset)
    {
        var result = new JObject();
        var data = asset.GetSkeletonData(false);
        foreach (var clip in data.Animations)
        {
            var skeleton = new Spine.Skeleton(data);
            var events = new Spine.ExposedList<Spine.Event>();
            float previous = -1;
            for (int frame = 0; frame <= 60; frame++)
            {
                float time = frame == 60 ? clip.Duration : clip.Duration * frame / 60;
                clip.Apply(skeleton, previous, time, false, events, 1, Spine.MixBlend.Setup, Spine.MixDirection.In);
                skeleton.UpdateWorldTransform(Spine.Skeleton.Physics.None);
                previous = time;
            }
            var fired = new JArray();
            foreach (var item in events)
                fired.Add(new JObject { ["key"] = item.Data.Name, ["time"] = item.Time });

            result[clip.Name] = new JObject { ["duration"] = clip.Duration, ["events"] = fired };
        }
        if (result["attack"] == null || result["battle_idle"] == null || result["hit"] == null)
            throw new InvalidDataException(AssetDatabase.GetAssetPath(asset));

        return result;
    }
}
