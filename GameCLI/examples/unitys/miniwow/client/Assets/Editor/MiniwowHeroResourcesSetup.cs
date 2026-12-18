using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Spine;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Imports and binds only the original hero completion representative resources.</summary>
[InitializeOnLoad]
public static class MiniwowHeroResourcesSetup
{
    /// <summary>Original actor, particle and dependency identities prepared by the integration owner.</summary>
    private const string source = "../tools/hero-system/completion/representative-resources.json";

    /// <summary>Existing native source particle directory.</summary>
    private const string effects = "Assets/Data/Widgets/Battle/RecoveredSkills/";

    /// <summary>Task-scoped explicit authoring request.</summary>
    private const string request = "Library/GameCLI/HeroSystem/completion/resources.request";

    /// <summary>Exact validation or native authoring result.</summary>
    private const string response = "Library/GameCLI/HeroSystem/completion/resources.response";

    /// <summary>Consumes only explicit requests while the unique Editor is stopped.</summary>
    static MiniwowHeroResourcesSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Validates or imports the reviewed resources without changing business configuration.</summary>
    /// <param name="dryRun">Whether to validate input hashes only.</param>
    /// <returns>Actual model geometry and saved prefab identities.</returns>
    public static string Build(bool dryRun)
    {
        return Build(dryRun, source);
    }

    /// <summary>Imports a specific reviewed group of original assets.</summary>
    /// <param name="dryRun">Check the source identities without changing assets.</param>
    /// <param name="manifest">Source file selected by the explicit authoring operation.</param>
    /// <returns>Verified source counts or native readback.</returns>
    private static string Build(bool dryRun, string manifest)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Hero resource authoring requires stopped edit mode.");

        var input = JObject.Parse(File.ReadAllText(manifest));
        var imports = input["models"].SelectMany(item => item["imports"])
            .Concat(input["effectImports"]["assets"]).Concat(input["recruitEffectImports"]["assets"])
            .Concat(input["audioImports"] ?? new JArray())
            .Concat(input["consumerImports"] ?? new JArray()).ToArray();
        foreach (var row in imports)
        {
            Verify((string)row["source"], (string)row["sha256"]);
            string destination = (string)row["destination"];
            if (File.Exists(destination))
                Verify(destination, (string)row["sha256"]);
        }

        Verify((string)input["effectSource"], (string)input["effectSourceSha256"]);
        Verify((string)input["recruitEffectSource"], (string)input["recruitEffectSourceSha256"]);
        foreach (var row in input["reusedEffects"]?.Children<JProperty>() ?? Enumerable.Empty<JProperty>())
            Verify((string)row.Value["path"], (string)row.Value["sha256"]);

        foreach (var row in input["consumerPortraits"])
            Verify((string)row["body"], (string)row["bodySha256"]);

        if (dryRun)
            return new JObject { ["ok"] = true, ["imports"] = imports.Length }.ToString();

        foreach (var row in imports)
        {
            string destination = (string)row["destination"];
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            if (!File.Exists(destination))
            {
                File.Copy((string)row["source"], destination);
                AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
            }
            else if (!AssetDatabase.LoadMainAssetAtPath(destination))
                AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
        }

        foreach (var row in input["consumerImports"])
        {
            string path = (string)row["destination"];
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        var geometries = new JArray();
        foreach (var model in input["models"])
        {
            bool reuse = model["nativePath"] != null;
            var asset = reuse ? Model(model) : MiniwowBattleSceneSetup.ImportModel((string)model["name"]);
            if (!asset || reuse && !Mathf.Approximately(asset.scale, (float)model["skeletonScale"]))
                throw new InvalidDataException("Missing or incompatible native hero skeleton " + model["name"]);

            if (!reuse)
                asset.scale = (float)model["skeletonScale"];
            asset.Clear();
            var skeleton = new Skeleton(asset.GetSkeletonData(false));
            skeleton.SetToSetupPose();
            skeleton.UpdateWorldTransform(Skeleton.Physics.None);
            float[] vertices = null;
            skeleton.GetBounds(out float x, out float y, out float width, out float height, ref vertices);
            if (height <= 0)
                throw new InvalidDataException("Original hero has no visible setup-pose geometry.");

            var mesh = model["nodes"].Single(item => item["components"]
                .Any(component => (string)component["type"] == "MeshRenderer"));
            geometries.Add(new JObject
            {
                ["heroId"] = (int)model["heroId"],
                ["displayHeight"] = height * (float)mesh["scale"]["y"],
                ["skeletonPath"] = AssetDatabase.GetAssetPath(asset),
                ["guid"] = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset))
            });
            if (!reuse)
                EditorUtility.SetDirty(asset);
        }

        foreach (var original in JArray.Parse(File.ReadAllText((string)input["effectSource"])))
        {
            string path = effects + (string)original["name"] + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path))
                continue;

            var root = MiniwowOpeningEffectsSetup.CreateEffect(original);
            try
            {
                if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                    throw new InvalidDataException(path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        foreach (var original in JArray.Parse(File.ReadAllText((string)input["recruitEffectSource"])))
        {
            string path = "Assets/Data/Widgets/Recruit/Calling/Effects/" + (string)original["name"] + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path))
                continue;

            var root = MiniwowOpeningEffectsSetup.CreateEffect(original);
            try
            {
                if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                    throw new InvalidDataException(path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        var rooms = AssetDatabase.FindAssets("t:Prefab", new[]
        {
            "Assets/Data/Scenes/FirstBattle", "Assets/Data/Scenes/Battle"
        }).Select(AssetDatabase.GUIDToAssetPath).Where(path =>
            AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<BattleLaneView>()).ToArray();

        if (input["arenaRoom"] != null)
            rooms = rooms.Append((string)input["arenaRoom"]).Distinct().ToArray();

        foreach (string path in rooms)
            BindRoom(path, input);

        BindFight(input);
        BindMapRoster(input);
        BindExploration(input);
        BindDeployment(input);
        BindWorld(input);
        if (manifest != source)
        {
            BindPage("Assets/Data/Widgets/Hero/UIHero.prefab", "modelIds", "models", input);
            BindPage("Assets/Data/Widgets/Recruit/UIRecruitCall.prefab", "modelIds", "models", input);
            BindPage("Assets/Data/Widgets/Recruit/UIHeroReward.prefab", "heroIds", "skeletons", input);
        }

        AssetDatabase.SaveAssets();

        return new JObject
        {
            ["ok"] = true,
            ["geometry"] = geometries,
            ["rooms"] = new JArray(rooms),
            ["consumerBindings"] = ReadConsumerBindings(input, rooms)
        }.ToString();
    }

    /// <summary>Imports original hero voices and binds the active town and lane owners.</summary>
    /// <param name="preview">Inspect the plan without changing assets or scenes.</param>
    /// <returns>Verified scene binding count and room changes.</returns>
    private static string BindVoices(bool preview)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        const string sourceFolder = "Library/GameCLI/HeroRollout/";
        const string folder = "Assets/Data/Widgets/Battle/Sounds/";
        var plan = JObject.Parse(File.ReadAllText(sourceFolder + "voices.json"));
        var files = (JObject)plan["files"];
        var rows = (JArray)plan["actors"];
        string path = (string)plan["town"];
        if (path != (string)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"))
            ["data"]["10002"]["Path"] || files.Count != 22 || rows.Count != 57 || plan["rooms"].Count() != 41)
            throw new InvalidDataException(path);

        bool installed = true;
        foreach (var file in files.Properties())
        {
            string name = file.Name + ".wav";
            Verify(sourceFolder + "voices/" + name, (string)file.Value);
            if (File.Exists(folder + name))
                Verify(folder + name, (string)file.Value);
            else
                installed = false;
        }

        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (!opened && scene.isDirty)
            throw new InvalidOperationException("Preserve unsaved town edits before binding voices.");

        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var home = scene.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<HomeScene>(true))
                .Single();
            var data = new SerializedObject(home);
            var input = (HomeSceneInput)data.FindProperty("sceneInput").objectReferenceValue;
            var fields = new SerializedObject(input);
            var actors = data.FindProperty("actors");
            var renderers = rows.Select(row =>
            {
                var binding = Enumerable.Range(0, actors.arraySize).Select(i => actors.GetArrayElementAtIndex(i))
                    .Single(item => item.FindPropertyRelative("actorId").intValue == (int)row["actor"]);
                var shape = new SerializedObject(binding.FindPropertyRelative("shape").objectReferenceValue);
                var view = (SkeletonAnimation)shape.FindProperty("animationView").objectReferenceValue;

                return view.GetComponent<MeshRenderer>();
            }).ToArray();
            if (renderers.Any(item => !item) || renderers.Distinct().Count() != rows.Count)
                throw new InvalidDataException("Invalid hero renderers.");

            var result = new JObject { ["actors"] = rows.Count, ["files"] = files.Count, ["installed"] = installed };
            if (!installed && preview)
                return result.ToString();

            foreach (var file in files.Properties())
            {
                string name = file.Name + ".wav";
                if (!File.Exists(folder + name))
                {
                    File.Copy(sourceFolder + "voices/" + name, folder + name);
                    AssetDatabase.ImportAsset(folder + name, ImportAssetOptions.ForceSynchronousImport);
                }
            }
            var clips = files.Properties().ToDictionary(file => file.Name,
                file => AssetDatabase.LoadAssetAtPath<AudioClip>(folder + file.Name + ".wav"));
            if (clips.Values.Any(clip => !clip || clip.samples <= 0))
                throw new InvalidDataException("Invalid voice import.");

            var audio = fields.FindProperty("heroAudio");
            if (!audio.objectReferenceValue && !preview)
            {
                var speaker = input.gameObject.AddComponent<AudioSource>();
                speaker.playOnAwake = false;
                speaker.spatialBlend = 0;
                audio.objectReferenceValue = speaker;
            }
            var voices = fields.FindProperty("heroVoices");
            voices.arraySize = rows.Count;
            for (int i = 0; i < rows.Count; i++)
            {
                var voice = voices.GetArrayElementAtIndex(i);
                voice.FindPropertyRelative("visual").objectReferenceValue = renderers[i];
                var choices = voice.FindPropertyRelative("clips");
                var names = rows[i]["clips"].Values<string>().ToArray();
                choices.arraySize = names.Length;
                for (int j = 0; j < names.Length; j++)
                    choices.GetArrayElementAtIndex(j).objectReferenceValue = clips[names[j]];
            }

            result["townChanged"] = fields.hasModifiedProperties || !audio.objectReferenceValue;
            if (!preview && fields.ApplyModifiedPropertiesWithoutUndo() && !EditorSceneManager.SaveScene(scene))
                throw new IOException(path);

            result["rooms"] = MiniwowBattleFoundationAssetsSetup.BindRoomAudio(preview, plan);

            return result.ToString();
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Dispatches one explicit preview or apply operation.</summary>
    private static void Poll()
    {
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        string operation = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            if (operation == "preview-voices" || operation == "apply-voices")
            {
                File.WriteAllText(response, BindVoices(operation == "preview-voices"));

                return;
            }

            if (operation == "preview-arena" || operation == "apply-arena")
            {
                File.WriteAllText(response, BindArena(operation == "preview-arena"));

                return;
            }

            if (operation == "preview-roster" || operation == "apply-roster")
            {
                File.WriteAllText(response, Build(operation == "preview-roster",
                    "Library/GameCLI/MW049Heroes/representative-resources.json"));

                return;
            }

            if (operation == "bind-owned")
            {
                File.WriteAllText(response, BindOwnedHeroes());

                return;
            }

            if (operation == "preview-owned" || operation == "apply-owned")
            {
                File.WriteAllText(response, Build(operation == "preview-owned",
                    "Library/GameCLI/Dec16Gifts/hero135.json"));

                return;
            }

            if (operation == "preview-mainline" || operation == "apply-mainline")
            {
                File.WriteAllText(response, Build(operation == "preview-mainline",
                    "Library/GameCLI/MW054/heroes/representative-resources.json"));

                return;
            }

            if (operation != "preview" && operation != "apply")
                throw new InvalidDataException(operation);

            File.WriteAllText(response, Build(operation == "preview"));
        }
        catch (Exception error)
        {
            File.WriteAllText(response, error.ToString());
        }
    }

    /// <summary>Connects already installed battle models to the roster and world consumers.</summary>
    /// <returns>Actual native bindings read back from all affected resources.</returns>
    private static string BindOwnedHeroes()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var input = JObject.Parse(File.ReadAllText("../tools/hero-system/completion/representative-resources.json"));
        var deployment = JArray.Parse(File.ReadAllText("../tools/hero-system/completion/owned-deployment.json"));
        int[] ids = deployment.Select(row => (int)row["heroId"]).ToArray();
        input["businessRepresentatives"] = new JArray(ids);
        input["deployment"] = deployment;
        input["models"] = new JArray(input["models"].Where(row => ids.Contains((int)row["heroId"])));
        foreach (var row in deployment)
        {
            foreach (string field in new[] { "half", "body", "frame", "ribbon" })
            {
                if (!AssetDatabase.LoadAssetAtPath<Sprite>((string)row[field]))
                    throw new InvalidDataException((string)row[field]);
            }
        }

        BindWorld(input);
        BindDeployment(input);
        BindMapRoster(input);
        BindExploration(input);
        BindPage("Assets/Data/Widgets/Hero/UIHero.prefab", "modelIds", "models", input);
        BindPage("Assets/Data/Widgets/Recruit/UIRecruitCall.prefab", "modelIds", "models", input);
        BindPage("Assets/Data/Widgets/Recruit/UIHeroReward.prefab", "heroIds", "skeletons", input);
        AssetDatabase.SaveAssets();
        var rooms = AssetDatabase.FindAssets("t:Prefab", new[]
        {
            "Assets/Data/Scenes/FirstBattle", "Assets/Data/Scenes/Battle"
        }).Select(AssetDatabase.GUIDToAssetPath).Where(path =>
            AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<BattleLaneView>()).ToArray();

        return new JObject { ["ok"] = true, ["consumerBindings"] = ReadConsumerBindings(input, rooms) }.ToString();
    }

    /// <summary>Extend formation and replay with the same verified references used by regular battles.</summary>
    /// <param name="preview">Validate the temporary prefab contents without saving.</param>
    /// <returns>Per-hero asset and animation readback.</returns>
    private static string BindArena(bool preview)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        const string path = "Assets/Data/Widgets/Arena/UIArena.prefab";
        var fight = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Battle/UIFight.prefab");
        var sourceData = new SerializedObject(fight.GetComponent<UIFight>());
        var ids = sourceData.FindProperty("heroIds");
        var models = sourceData.FindProperty("heroes");
        var roster = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/HeroResourceConfig.bytes"))["data"];
        var ready = roster.Children<JProperty>().Where(row => (bool)row.Value["BattleReady"])
            .Select(row => (int)row.Value["ID"]).ToHashSet();
        var rows = new JArray();
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var page = new SerializedObject(root.GetComponent<UIArena>());
            var replay = new SerializedObject(root.GetComponentsInChildren<ArenaBattlePlayback>(true).Single());
            for (int i = 0; i < ids.arraySize; i++)
            {
                int id = ids.GetArrayElementAtIndex(i).intValue;
                var asset = (SkeletonDataAsset)models.GetArrayElementAtIndex(i).objectReferenceValue;
                if (!asset || !ready.Remove(id))
                    throw new InvalidDataException("Unexpected battle model " + id);

                int slot = Key(page, "modelIds", new[] { "models" }, id);
                int actor = Key(replay, "heroIds", new[] { "heroes" }, id);
                page.FindProperty("models").GetArrayElementAtIndex(slot).objectReferenceValue = asset;
                replay.FindProperty("heroes").GetArrayElementAtIndex(actor).objectReferenceValue = asset;
                rows.Add(InspectActor(id, asset));
            }

            if (ready.Count != 0 || page.FindProperty("modelIds").arraySize != ids.arraySize
                || replay.FindProperty("heroIds").arraySize != ids.arraySize)
                throw new InvalidDataException("Arena and battle identities differ.");

            page.ApplyModifiedPropertiesWithoutUndo();
            replay.ApplyModifiedPropertiesWithoutUndo();
            BindArenaEffects(preview);
            if (!preview && !PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new IOException(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return rows.ToString();
    }

    /// <summary>Fill missing hero timelines from the shared duel catalog, retaining arena-only effects.</summary>
    /// <param name="preview">Leave the room asset unchanged during validation.</param>
    private static void BindArenaEffects(bool preview)
    {
        const string path = "Assets/Data/Widgets/Arena/ArenaBattleScene.prefab";
        var tower = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Tower/BossBattleScene.prefab");
        var donor = new SerializedObject(tower.GetComponent<BattleLaneEffects>());
        var keys = donor.FindProperty("sourceEffectKeys");
        var plays = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/FightPlayConfig.bytes"))["data"];
        string[] fields = { "sourceCastEffects", "sourceHitEffects", "sourceProjectileEffects" };
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var target = new SerializedObject(root.GetComponent<BattleLaneEffects>());
            var installed = target.FindProperty("sourceEffectKeys");
            for (int i = 0; i < keys.arraySize; i++)
            {
                int id = keys.GetArrayElementAtIndex(i).intValue;
                if (Enumerable.Range(0, installed.arraySize).Any(n => installed.GetArrayElementAtIndex(n).intValue == id))
                    continue;

                int slot = Key(target, "sourceEffectKeys", fields, id);
                foreach (string field in fields)
                {
                    var asset = donor.FindProperty(field).GetArrayElementAtIndex(i).objectReferenceValue;
                    target.FindProperty(field).GetArrayElementAtIndex(slot).objectReferenceValue = asset;
                }

                foreach (string name in plays[id.ToString()]["CastParticleKeys"].Values<string>())
                {
                    int index = StringKey(target, "sourceParticleKeys", "sourceParticlePrefabs", name);
                    target.FindProperty("sourceParticlePrefabs").GetArrayElementAtIndex(index).objectReferenceValue =
                        Effect(name);
                }
            }

            target.ApplyModifiedPropertiesWithoutUndo();
            if (!preview && !PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new IOException(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Exercise the Spine runtime without entering a player session or changing shared assets.</summary>
    /// <param name="id">Battle hero identity.</param>
    /// <param name="asset">Installed battle skeleton.</param>
    /// <returns>Native paths, applied animations and emitted events.</returns>
    private static JObject InspectActor(int id, SkeletonDataAsset asset)
    {
        var data = asset.GetSkeletonData(false);
        var skeleton = new Skeleton(data);
        var state = new Spine.AnimationState(asset.GetAnimationStateData());
        var actions = new JArray();
        var events = new JArray();
        state.Event += (track, value) => events.Add(new JArray(track.Animation.Name, value.Data.Name, value.Time));
        foreach (var atlas in asset.atlasAssets)
        {
            foreach (var material in atlas.Materials)
            {
                if (!material || !material.mainTexture || !material.shader || !material.shader.isSupported
                    || material.shader.name == "Hidden/InternalErrorShader")
                    throw new InvalidDataException("Invalid hero material " + id);
            }
        }

        foreach (var animation in data.Animations)
        {
            skeleton.SetToSetupPose();
            state.SetAnimation(0, animation, false);
            state.Apply(skeleton);
            for (int frame = 0; frame < 4; frame++)
            {
                state.Update(animation.Duration / 4);
                state.Apply(skeleton);
                skeleton.UpdateWorldTransform(Skeleton.Physics.None);
            }

            actions.Add(animation.Name);
            state.ClearTracks();
        }

        return new JObject
        {
            ["id"] = id,
            ["asset"] = AssetDatabase.GetAssetPath(asset),
            ["actions"] = actions,
            ["events"] = events,
            ["cleared"] = state.GetCurrent(0) == null
        };
    }

    /// <summary>Adds the reviewed hero skeletons without rebuilding the page or replacing existing identities.</summary>
    /// <param name="path">Existing native page.</param>
    /// <param name="ids">Serialized hero identities.</param>
    /// <param name="models">Parallel skeleton references.</param>
    /// <param name="input">Original business models.</param>
    private static void BindPage(string path, string ids, string models, JObject input)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var owner = root.GetComponentsInChildren<Component>(true).Single(component => component
                && new SerializedObject(component).FindProperty(ids) != null);
            var data = new SerializedObject(owner);
            foreach (int id in input["businessRepresentatives"].Values<int>())
            {
                int index = Key(data, ids, new[] { models }, id);
                var row = input["models"].Single(item => (int)item["heroId"] == id);
                data.FindProperty(models).GetArrayElementAtIndex(index).objectReferenceValue = Model(row);
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Appends exact actor mounts and source keyed effects to one existing native room.</summary>
    /// <param name="path">Actual room prefab.</param>
    /// <param name="input">Reviewed original resource identities.</param>
    private static void BindRoom(string path, JObject input)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var lane = new SerializedObject(root.GetComponent<BattleLaneView>());
            foreach (var model in input["models"])
            {
                int id = (int)model["heroId"];
                int monster = Key(lane, "monsterIds", new[] { "monsterModels" }, id);
                lane.FindProperty("monsterModels").GetArrayElementAtIndex(monster).objectReferenceValue = Model(model);

                string[] meshFields =
                {
                    "nativeMeshPositions", "nativeMeshScales", "nativeMeshRotations", "nativeMeshOrders",
                    "legacyColumns", "legacyElites", "legacyBosses"
                };

                int native = Key(lane, "nativeModelIds", meshFields, id);
                var mesh = model["nodes"].Single(item => item["components"]
                    .Any(component => (string)component["type"] == "MeshRenderer"));
                SetVector(lane, "nativeMeshPositions", native, mesh["position"]);
                SetVector(lane, "nativeMeshScales", native, mesh["scale"]);
                lane.FindProperty("nativeMeshRotations").GetArrayElementAtIndex(native).quaternionValue =
                    mesh["rotation"].ToObject<Quaternion>();
                lane.FindProperty("nativeMeshOrders").GetArrayElementAtIndex(native).intValue =
                    (int)mesh["components"].Single(item => (string)item["type"] == "MeshRenderer")
                        ["tree"]["m_SortingOrder"];
                lane.FindProperty("legacyColumns").GetArrayElementAtIndex(native).intValue = (int)model["column"];
                lane.FindProperty("legacyElites").GetArrayElementAtIndex(native).boolValue = false;
                lane.FindProperty("legacyBosses").GetArrayElementAtIndex(native).boolValue = false;
                string[] pointFields = { "textPoints", "buffPoints", "footPoints", "upPoints" };
                int point = Key(lane, "textModelIds", pointFields, id);
                string[] names = { "Text", "hit_2", "hit_1", "hit_3" };
                for (int index = 0; index < names.Length; index++)
                    SetVector(lane, pointFields[index], point,
                        model["nodes"].Single(item => (string)item["name"] == names[index])["position"]);
            }

            lane.ApplyModifiedPropertiesWithoutUndo();
            var particles = new SerializedObject(root.GetComponent<BattleLaneEffects>());
            var oldKeys = particles.FindProperty("sourceEffectKeys");
            foreach (var mapping in input["installedCastMappings"])
            {
                int old = Enumerable.Range(0, oldKeys.arraySize).Where(index =>
                    oldKeys.GetArrayElementAtIndex(index).intValue == (int)mapping["playId"])
                    .DefaultIfEmpty(-1).First();
                if (old < 0)
                    continue;

                var prefab = particles.FindProperty("sourceCastEffects").GetArrayElementAtIndex(old)
                    .objectReferenceValue;
                if (!prefab)
                    throw new InvalidDataException("Installed original cast has no source prefab: " + mapping);

                int index = StringKey(particles, "sourceParticleKeys", "sourceParticlePrefabs",
                    (string)mapping["name"]);
                particles.FindProperty("sourceParticlePrefabs").GetArrayElementAtIndex(index)
                    .objectReferenceValue = prefab;
            }

            foreach (var play in input["plays"])
            {
                int index = Key(particles, "sourceEffectKeys",
                    new[] { "sourceCastEffects", "sourceHitEffects", "sourceProjectileEffects" }, (int)play["ID"]);
                var casts = (JArray)play["Particles"];
                SetEffect(particles, "sourceCastEffects", index, casts.Count == 0 ? null : casts[0]["Name"]);
                SetEffect(particles, "sourceHitEffects", index,
                    play["HitParticle"] is JObject hit ? hit["Name"] : null);
                SetEffect(particles, "sourceProjectileEffects", index,
                    play["BulletParam"] is JObject bullet ? bullet["Particle"] : null);
            }

            foreach (string name in input["particles"].Values<string>())
            {
                int index = StringKey(particles, "sourceParticleKeys", "sourceParticlePrefabs", name);
                particles.FindProperty("sourceParticlePrefabs").GetArrayElementAtIndex(index).objectReferenceValue =
                    Effect(name);
            }

            var audio = root.GetComponent<AudioSource>();
            if (!audio)
                audio = root.AddComponent<AudioSource>();

            audio.playOnAwake = false;
            audio.loop = false;
            audio.pitch = 1;
            audio.volume = 1;
            audio.spatialBlend = 0;
            particles.FindProperty("battleAudio").objectReferenceValue = audio;
            foreach (var sound in input["audioImports"])
            {
                int index = StringKey(particles, "soundKeys", "soundClips", (string)sound["key"]);
                particles.FindProperty("soundClips").GetArrayElementAtIndex(index).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<AudioClip>((string)sound["destination"]);
            }

            particles.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Appends exact hero models to the existing frozen battle model catalog.</summary>
    /// <param name="input">Reviewed original models.</param>
    private static void BindFight(JObject input)
    {
        const string path = "Assets/Data/Widgets/Battle/UIFight.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var data = new SerializedObject(root.GetComponent<UIFight>());
            foreach (var model in input["models"])
            {
                int index = Key(data, "heroIds", new[] { "heroes" }, (int)model["heroId"]);
                data.FindProperty("heroes").GetArrayElementAtIndex(index).objectReferenceValue = Model(model);
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            BindFightPortraits(root.GetComponentsInChildren<BattleGatheringView>(true).Single(), input, true);
            BindFightPortraits(root.GetComponentsInChildren<BattleOutcomeView>(true).Single(), input, false);
            BindFightPortraits(root.GetComponentsInChildren<BattleFightHud>(true).Single(), input, false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Appends own original portraits to each existing battle presentation consumer.</summary>
    /// <param name="owner">Actual gathering, HUD or settlement component.</param>
    /// <param name="input">Reviewed source portrait and native mesh identities.</param>
    /// <param name="gathering">Whether this consumer also owns the native world mesh scale.</param>
    private static void BindFightPortraits(Component owner, JObject input, bool gathering)
    {
        var data = new SerializedObject(owner);
        var fields = new System.Collections.Generic.List<string>();
        if (data.FindProperty("bodyPortraits") != null)
            fields.AddRange(new[] { "bodyPortraits", "bodySizes" });
        if (data.FindProperty("portraits") != null)
            fields.AddRange(new[] { "portraits", "portraitFrames" });

        if (gathering)
            fields.Add("gatheringPartScales");

        foreach (var row in input["consumerPortraits"])
        {
            int index = Key(data, "portraitKeys", fields.ToArray(), (int)row["heroId"]);
            var body = AssetDatabase.LoadAssetAtPath<Sprite>((string)row["body"]);
            if (!body)
                throw new InvalidDataException((string)row["body"]);

            if (fields.Contains("bodyPortraits"))
            {
                data.FindProperty("bodyPortraits").GetArrayElementAtIndex(index).objectReferenceValue = body;
                data.FindProperty("bodySizes").GetArrayElementAtIndex(index).vector2Value = body.rect.size;
            }
            if (fields.Contains("portraits"))
            {
                data.FindProperty("portraits").GetArrayElementAtIndex(index).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>((string)row["head"]);
                data.FindProperty("portraitFrames").GetArrayElementAtIndex(index).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>((string)row["frame"]);
            }

            if (gathering)
                data.FindProperty("gatheringPartScales").GetArrayElementAtIndex(index).floatValue =
                    (float)row["gatheringPartScale"];
        }

        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Extends the existing six-slot map projection with configured business representatives.</summary>
    /// <param name="input">Source portraits and explicit business resource identities.</param>
    private static void BindMapRoster(JObject input)
    {
        const string path = "Assets/Data/Widgets/Battle/UIBattleEntry.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var data = new SerializedObject(root.GetComponent<BattleMapRosterView>());
            string[] fields = { "portraits", "rawPortraits", "portraitQualities", "portraitBackings" };
            foreach (int id in input["businessRepresentatives"].Values<int>())
            {
                var row = input["consumerPortraits"].Single(item => (int)item["heroId"] == id);
                int index = Key(data, "modelIds", fields, id);
                data.FindProperty("portraits").GetArrayElementAtIndex(index).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>((string)row["head"]);
                data.FindProperty("rawPortraits").GetArrayElementAtIndex(index).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>((string)row["raw"]);
                data.FindProperty("portraitQualities").GetArrayElementAtIndex(index).intValue = (int)row["quality"];
                data.FindProperty("portraitBackings").GetArrayElementAtIndex(index).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>((string)row["frame"]);
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Appends only configured business representatives to original event-detail hero catalogs.</summary>
    /// <param name="input">Original models and explicit business consumers.</param>
    private static void BindExploration(JObject input)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Data/Widgets/Battle" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<ExploreEventDetailView>(true))
                continue;

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (var view in root.GetComponentsInChildren<ExploreEventDetailView>(true))
                {
                    var data = new SerializedObject(view);
                    foreach (int id in input["businessRepresentatives"].Values<int>())
                    {
                        var model = input["models"].Single(item => (int)item["heroId"] == id);
                        int index = Key(data, "heroIds", new[] { "heroModels" }, id);
                        data.FindProperty("heroModels").GetArrayElementAtIndex(index)
                            .objectReferenceValue = Model(model);
                    }

                    data.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }

    /// <summary>Appends the original quality and portrait references without an identity-specific runtime path.</summary>
    /// <param name="input">Reviewed original deployment appearances.</param>
    private static void BindDeployment(JObject input)
    {
        const string path = "Assets/Data/Widgets/Battle/UIBattleDeployment.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var data = new SerializedObject(root.GetComponent<UIBattleDeployment>());
            string[] fields = { "bodyPaths", "bodyNativeSizes", "halfPaths", "cardFramePaths", "nameBackingPaths" };
            foreach (var row in input["deployment"])
            {
                int index = Key(data, "appearanceIds", fields, (int)row["heroId"]);
                data.FindProperty("bodyPaths").GetArrayElementAtIndex(index).stringValue = (string)row["body"];
                data.FindProperty("halfPaths").GetArrayElementAtIndex(index).stringValue = (string)row["half"];
                data.FindProperty("cardFramePaths").GetArrayElementAtIndex(index).stringValue = (string)row["frame"];
                data.FindProperty("nameBackingPaths").GetArrayElementAtIndex(index).stringValue = (string)row["ribbon"];
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>((string)row["body"]);
                data.FindProperty("bodyNativeSizes").GetArrayElementAtIndex(index).vector2Value = sprite.rect.size;
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Appends only missing formally configured world actors, preserving all existing actor bindings.</summary>
    /// <param name="input">Explicit representative identities.</param>
    private static void BindWorld(JObject input)
    {
        var scenes = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"))["data"];
        string path = (string)scenes["10002"]["Path"];
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (!opened && scene.isDirty)
            throw new InvalidOperationException("Preserve the unsaved Home scene before resource authoring.");

        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var home = scene.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<HomeScene>(true))
                .Single();
            var data = new SerializedObject(home);
            var actors = data.FindProperty("actors");
            var rows = ((JObject)JObject.Parse(File.ReadAllText(
                "Assets/Data/Jsons/Excels/RecruitHeroConfig.bytes"))["data"]).Properties()
                .Select(item => item.Value).Where(item => (int)item["ActorID"] > 0).ToArray();
            ValidateNavigation(data, rows.Where(row => input["businessRepresentatives"].Values<int>()
                .Contains((int)row["ID"])).ToArray());
            foreach (var row in rows)
            {
                int id = (int)row["ActorID"];
                if (Enumerable.Range(0, actors.arraySize).Any(index => actors.GetArrayElementAtIndex(index)
                    .FindPropertyRelative("actorId").intValue == id))
                    continue;

                var root = new GameObject("RecruitHero" + (int)row["ID"]);
                root.transform.SetParent(home.transform, false);
                root.transform.position = new Vector3((float)row["StartX"], (float)row["StartY"], (float)row["StartZ"]);
                var visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
                visual.rotation = Quaternion.Euler(30, -135, 0);
                visual.localScale = Vector3.one * 1.65f;
                var model = input["models"].Single(item => (int)item["heroId"] == (int)row["ID"]);
                var animation = SkeletonAnimation.AddToGameObject(visual.gameObject, Model(model));
                var shape = root.AddComponent<ActorShape>();
                var fields = new SerializedObject(shape);
                fields.FindProperty("animationView").objectReferenceValue = animation;
                fields.FindProperty("sceneCamera").objectReferenceValue =
                    data.FindProperty("sceneCamera").objectReferenceValue;
                fields.FindProperty("walkAnimation").stringValue = ActorAnimationNames.walk;
                fields.ApplyModifiedPropertiesWithoutUndo();
                var actor = actors.GetArrayElementAtIndex(actors.arraySize++);
                actor.FindPropertyRelative("actorId").intValue = id;
                actor.FindPropertyRelative("configId").intValue = (int)row["ID"];
                actor.FindPropertyRelative("destinationId").intValue = 0;
                actor.FindPropertyRelative("moveSpeed").floatValue = 3.2f;
                actor.FindPropertyRelative("shape").objectReferenceValue = shape;
                var route = actor.FindPropertyRelative("route");
                route.arraySize = 1;
                route.GetArrayElementAtIndex(0).objectReferenceValue = root.transform;
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            var recruitment = new SerializedObject(home.GetComponent<HomeRecruitScene>());
            var recruits = recruitment.FindProperty("recruits");
            recruits.arraySize = rows.Length;
            for (int index = 0; index < rows.Length; index++)
            {
                int id = (int)rows[index]["ActorID"];
                var actor = Enumerable.Range(0, actors.arraySize).Select(slot => actors.GetArrayElementAtIndex(slot))
                    .Single(item => item.FindPropertyRelative("actorId").intValue == id);
                recruits.GetArrayElementAtIndex(index).objectReferenceValue =
                    actor.FindPropertyRelative("shape").objectReferenceValue;
            }

            recruitment.ApplyModifiedPropertiesWithoutUndo();
            BindServiceMounts(scene.GetRootGameObjects().SelectMany(root =>
                root.GetComponentsInChildren<HomeHospitalWorldView>(true)).Single(),
                data, input, "heroIds", "heroPoints");
            BindServiceMounts(scene.GetRootGameObjects().SelectMany(root =>
                root.GetComponentsInChildren<HomeInnWorldView>(true)).Single(),
                data, input, "heroIds", "heroPoints");
            BindServiceMounts(scene.GetRootGameObjects().SelectMany(root =>
                root.GetComponentsInChildren<HomeEquipmentPurchaseView>(true)).Single(),
                data, input, "resultHeroIds", "resultHeroPoints");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Uses the actual configured actor transform for each service's existing feedback catalog.</summary>
    /// <param name="view">Actual authored world feedback owner.</param>
    /// <param name="home">Existing native actor collection after representative installation.</param>
    /// <param name="input">Explicit business identities without granting ownership.</param>
    /// <param name="keys">The consumer's stable hero identity field.</param>
    /// <param name="mounts">The consumer's parallel real actor mount field.</param>
    private static void BindServiceMounts(Component view, SerializedObject home, JObject input,
        string keys, string mounts)
    {
        var data = new SerializedObject(view);
        var actors = home.FindProperty("actors");
        foreach (int id in input["businessRepresentatives"].Values<int>())
        {
            var actor = Enumerable.Range(0, actors.arraySize).Select(index => actors.GetArrayElementAtIndex(index))
                .Single(item => item.FindPropertyRelative("configId").intValue == id);
            var shape = (ActorShape)actor.FindPropertyRelative("shape").objectReferenceValue;
            if (!shape)
                throw new InvalidDataException("A configured service hero has no native actor: " + id);

            int slot = Key(data, keys, new[] { mounts }, id);
            data.FindProperty(mounts).GetArrayElementAtIndex(slot).objectReferenceValue = shape.transform;
        }

        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Reads every representative catalog from the saved native assets before candidate handoff.</summary>
    /// <param name="input">Bounded representative and business resource identities.</param>
    /// <param name="rooms">Actual installed room paths.</param>
    /// <returns>Actual parallel-array and own-resource readback, never a runtime acceptance signature.</returns>
    private static JArray ReadConsumerBindings(JObject input, string[] rooms)
    {
        var result = new JArray();
        string[] all = input["models"].Select(row => row["heroId"].ToString()).ToArray();
        string[] business = input["businessRepresentatives"].Select(row => row.ToString()).ToArray();
        var fight = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Battle/UIFight.prefab");
        result.Add(ReadCatalog(new SerializedObject(fight.GetComponent<UIFight>()), "heroIds",
            new[] { "heroes" }, all));
        result.Add(ReadCatalog(new SerializedObject(fight.GetComponentsInChildren<BattleGatheringView>(true).Single()),
            "portraitKeys", new[] { "portraits", "portraitFrames", "gatheringPartScales" }, all));
        result.Add(ReadCatalog(new SerializedObject(fight.GetComponentsInChildren<BattleOutcomeView>(true).Single()),
            "portraitKeys", new[] { "portraits", "portraitFrames", "bodyPortraits", "bodySizes" }, all));
        result.Add(ReadCatalog(new SerializedObject(fight.GetComponentsInChildren<BattleFightHud>(true).Single()),
            "portraitKeys", new[] { "bodyPortraits", "bodySizes" }, all));
        var number = new SerializedObject(fight.GetComponent<UIFight>()).FindProperty("indicators")
            .objectReferenceValue;
        var shows = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/FightBuffShowConfig.bytes"))["data"];
        string[] icons = shows.Children<JProperty>().Select(row => (string)row.Value["IconPath"])
            .Where(path => !string.IsNullOrEmpty(path)).Distinct().ToArray();
        result.Add(ReadCatalog(new SerializedObject(number), "buffIconPaths", new[] { "buffIconSprites" }, icons));
        foreach (string path in rooms)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var lane = new SerializedObject(root.GetComponent<BattleLaneView>());
            result.Add(ReadCatalog(lane, "monsterIds", new[] { "monsterModels" }, all));
            result.Add(ReadCatalog(lane, "nativeModelIds", new[] { "nativeMeshPositions", "nativeMeshScales",
                "nativeMeshRotations", "nativeMeshOrders", "legacyColumns", "legacyElites", "legacyBosses" }, all));
            result.Add(ReadCatalog(lane, "textModelIds",
                new[] { "textPoints", "buffPoints", "footPoints", "upPoints" }, all));
            var effectsData = new SerializedObject(root.GetComponent<BattleLaneEffects>());
            result.Add(ReadCatalog(effectsData, "sourceParticleKeys", new[] { "sourceParticlePrefabs" },
                input["particles"].Values<string>().ToArray()));
            result.Add(ReadCatalog(effectsData, "soundKeys", new[] { "soundClips" },
                input["audioImports"].Select(row => (string)row["key"]).ToArray()));
        }

        string[,] pages =
        {
            { "Assets/Data/Widgets/Hero/UIHero.prefab", "modelIds", "models" },
            { "Assets/Data/Widgets/Recruit/UIRecruitCall.prefab", "modelIds", "models" },
            { "Assets/Data/Widgets/Recruit/UIHeroReward.prefab", "heroIds", "skeletons" },
            { "Assets/Data/Widgets/Battle/UIBattleDeployment.prefab", "appearanceIds", "bodyPaths" },
            { "Assets/Data/Widgets/Battle/UIBattleEntry.prefab", "modelIds", "portraits" }
        };

        for (int index = 0; index < pages.GetLength(0); index++)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(pages[index, 0]);
            var owner = root.GetComponentsInChildren<Component>(true).Single(component => component
                && new SerializedObject(component).FindProperty(pages[index, 1]) != null);
            var data = new SerializedObject(owner);
            string[] fields = index == 3 ? new[] { "bodyPaths", "bodyNativeSizes", "halfPaths", "cardFramePaths",
                "nameBackingPaths" } : index == 4 ? new[] { "portraits", "rawPortraits", "portraitQualities",
                "portraitBackings" } : new[] { pages[index, 2] };
            result.Add(ReadCatalog(data, pages[index, 1], fields, business));
            foreach (var view in root.GetComponentsInChildren<ExploreEventDetailView>(true))
                result.Add(ReadCatalog(new SerializedObject(view), "heroIds", new[] { "heroModels" }, business));
        }

        string scenePath = (string)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"))
            ["data"]["10002"]["Path"];
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(scenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            var components = scene.GetRootGameObjects().SelectMany(root =>
                root.GetComponentsInChildren<Component>(true)).Where(component => component).ToArray();
            foreach (var view in components.Where(component => component is HomeHospitalWorldView
                || component is HomeInnWorldView || component is HomeEquipmentPurchaseView))
            {
                bool equipment = view is HomeEquipmentPurchaseView;
                result.Add(ReadCatalog(new SerializedObject(view), equipment ? "resultHeroIds" : "heroIds",
                    new[] { equipment ? "resultHeroPoints" : "heroPoints" }, business));
            }
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }

        var definitions = JObject.Parse(File.ReadAllText(
            "Assets/Data/Jsons/Excels/BlacksmithHeroConfig.bytes"))["data"];
        foreach (string id in all)
            foreach (string field in new[] { "HeadIconPath", "HeadFramePath", "TradeIconPath", "EmptyWeaponPath",
                "BodyIconPath" })
                if (!AssetDatabase.LoadAssetAtPath<Sprite>((string)definitions[id][field]))
                    throw new InvalidDataException("Missing own static consumer resource: " + id + "/" + field);

        return result;
    }

    /// <summary>Checks exact key identities, array lengths and nonempty native references in an existing consumer.</summary>
    /// <param name="data">Actual saved native component.</param>
    /// <param name="keys">The component's real identity field.</param>
    /// <param name="parallel">Only arrays declared by this exact component.</param>
    /// <param name="required">Bounded identities needed by this consumer.</param>
    /// <returns>Saved key order and actual references for independent inspection.</returns>
    private static JObject ReadCatalog(SerializedObject data, string keys, string[] parallel, string[] required)
    {
        var identities = data.FindProperty(keys);
        string[] values = Enumerable.Range(0, identities.arraySize).Select(index =>
        {
            var item = identities.GetArrayElementAtIndex(index);

            return item.propertyType == SerializedPropertyType.String ? item.stringValue : item.intValue.ToString();
        }).ToArray();

        if (values.Distinct().Count() != values.Length)
            throw new InvalidDataException("Duplicate native consumer identities: "
                + data.targetObject.name + "/" + keys);

        var rows = new JArray();
        foreach (string id in required)
        {
            int index = Array.IndexOf(values, id);
            if (index < 0)
                throw new InvalidDataException("Missing native consumer identity: "
                    + data.targetObject.name + "/" + id);

            var row = new JObject { ["id"] = id };
            foreach (string field in parallel)
            {
                var array = data.FindProperty(field);
                if (array == null || array.arraySize != identities.arraySize)
                    throw new InvalidDataException("Native consumer array mismatch: "
                        + data.targetObject.name + "/" + field);

                var value = array.GetArrayElementAtIndex(index);
                if (value.propertyType == SerializedPropertyType.ObjectReference)
                {
                    if (!value.objectReferenceValue)
                        throw new InvalidDataException("Empty native consumer resource: "
                            + data.targetObject.name + "/" + field + "/" + id);

                    string path = AssetDatabase.GetAssetPath(value.objectReferenceValue);
                    row[field] = string.IsNullOrEmpty(path)
                        ? GlobalObjectId.GetGlobalObjectIdSlow(value.objectReferenceValue).ToString() : path;
                }
                else if (value.propertyType == SerializedPropertyType.String)
                {
                    if (!AssetDatabase.LoadMainAssetAtPath(value.stringValue))
                        throw new InvalidDataException("Missing native consumer asset: " + value.stringValue);

                    row[field] = value.stringValue;
                }
                else
                    row[field] = value.propertyType.ToString();
            }

            rows.Add(row);
        }

        return new JObject
        {
            ["component"] = data.targetObject.GetType().Name,
            ["owner"] = data.targetObject.name,
            ["keyField"] = keys,
            ["keys"] = new JArray(values),
            ["required"] = rows
        };
    }

    /// <summary>Rejects representative source placements outside the actual authored town navigation.</summary>
    /// <param name="home">The actual original town component.</param>
    /// <param name="rows">Only the new formally configured representative bindings.</param>
    private static void ValidateNavigation(SerializedObject home, JToken[] rows)
    {
        var navigation = (NavMeshData)home.FindProperty("navigationData").objectReferenceValue;
        if (!navigation)
            throw new InvalidDataException("Original town navigation is missing.");

        var instance = NavMesh.AddNavMeshData(navigation);
        try
        {
            foreach (var row in rows)
                foreach (string prefix in new[] { "Start", "End" })
                {
                    var point = new Vector3((float)row[prefix + "X"], (float)row[prefix + "Y"],
                        (float)row[prefix + "Z"]);
                    if (!NavMesh.SamplePosition(point, out var hit, .5f, NavMesh.AllAreas))
                        throw new InvalidDataException("Representative placement is outside town navigation: "
                            + row["ID"] + "/" + prefix + "/" + point);
                }
        }
        finally
        {
            if (instance.valid)
                instance.Remove();
        }
    }

    /// <summary>Finds or appends one actual integer-keyed catalog entry and extends its parallel arrays.</summary>
    /// <param name="data">Existing native component.</param>
    /// <param name="name">Stable integer key array.</param>
    /// <param name="parallel">Arrays sharing this exact key order.</param>
    /// <param name="id">Actual source identity.</param>
    /// <returns>Index of the actual entry.</returns>
    private static int Key(SerializedObject data, string name, string[] parallel, int id)
    {
        var keys = data.FindProperty(name);
        int index = Enumerable.Range(0, keys.arraySize)
            .Where(slot => keys.GetArrayElementAtIndex(slot).intValue == id).DefaultIfEmpty(-1).First();
        if (index < 0)
        {
            index = keys.arraySize++;
            keys.GetArrayElementAtIndex(index).intValue = id;
            foreach (string field in parallel)
                data.FindProperty(field).arraySize = keys.arraySize;
        }

        return index;
    }

    /// <summary>Finds or appends one original resource-name catalog entry.</summary>
    /// <param name="data">Existing native component.</param>
    /// <param name="name">String key array.</param>
    /// <param name="parallel">Matching resource array.</param>
    /// <param name="key">Unmodified original resource key.</param>
    /// <returns>Index of the original resource.</returns>
    private static int StringKey(SerializedObject data, string name, string parallel, string key)
    {
        var keys = data.FindProperty(name);
        int index = Enumerable.Range(0, keys.arraySize)
            .Where(slot => keys.GetArrayElementAtIndex(slot).stringValue == key).DefaultIfEmpty(-1).First();
        if (index < 0)
        {
            index = keys.arraySize++;
            keys.GetArrayElementAtIndex(index).stringValue = key;
            data.FindProperty(parallel).arraySize = keys.arraySize;
        }

        return index;
    }

    /// <summary>Returns the exact newly imported source skeleton.</summary>
    /// <param name="row">Original model identity.</param>
    /// <returns>The original skeleton asset.</returns>
    private static SkeletonDataAsset Model(JToken row)
    {
        return AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>((string)row["nativePath"] ??
            "Assets/Data/Scenes/FirstBattle/" + (string)row["name"] + "/Skeleton.asset");
    }

    /// <summary>Assigns a raw original mount or mesh vector.</summary>
    /// <param name="data">Native component.</param>
    /// <param name="name">Actual field.</param>
    /// <param name="index">Source model entry.</param>
    /// <param name="value">Original vector.</param>
    private static void SetVector(SerializedObject data, string name, int index, JToken value)
    {
        data.FindProperty(name).GetArrayElementAtIndex(index).vector3Value = value.ToObject<Vector3>();
    }

    /// <summary>Assigns one original source particle without creating a replacement visual.</summary>
    /// <param name="data">Native effect owner.</param>
    /// <param name="name">Actual parallel field.</param>
    /// <param name="index">Source play entry.</param>
    /// <param name="key">Original resource key or no effect.</param>
    private static void SetEffect(SerializedObject data, string name, int index, JToken key)
    {
        data.FindProperty(name).GetArrayElementAtIndex(index).objectReferenceValue =
            key == null ? null : Effect((string)key);
    }

    /// <summary>Resolves the exact original resource name to its imported prefab.</summary>
    /// <param name="key">Original optional folder-qualified name.</param>
    /// <returns>Persistent original effect.</returns>
    private static GameObject Effect(string key)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(effects + Path.GetFileName(key) + ".prefab");
        if (!asset)
        {
            var reused = JObject.Parse(File.ReadAllText(source))["reusedEffects"]?[key];
            if (reused != null)
            {
                Verify((string)reused["path"], (string)reused["sha256"]);
                asset = AssetDatabase.LoadAssetAtPath<GameObject>((string)reused["path"]);
            }
        }

        if (!asset)
            throw new InvalidDataException(key);

        return asset;
    }

    /// <summary>Rejects changed input bytes before native authoring.</summary>
    /// <param name="path">Exact source or persistent destination.</param>
    /// <param name="expected">Reviewed SHA256.</param>
    private static void Verify(string path, string expected)
    {
        using (var sha = SHA256.Create())
        {
            string actual = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)))
                .Replace("-", "").ToLowerInvariant();
            if (actual != expected)
                throw new InvalidDataException(path);
        }
    }
}
