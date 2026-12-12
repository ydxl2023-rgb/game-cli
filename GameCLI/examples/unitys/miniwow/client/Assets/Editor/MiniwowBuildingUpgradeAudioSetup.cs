using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Imports and binds only the recovered original building upgrade sound.</summary>
public static class MiniwowBuildingUpgradeAudioSetup
{
    /// <summary>Pinned source and decoded PCM format used by the narrow stopped authoring operation.</summary>
    private const string inputPath = "../tools/building-system/fixes/upgrade-audio-r01/audio-input.json";

    /// <summary>Prepared original-payload decode; this is not claimed to be the original WAV bytes.</summary>
    private const string preparedPath = "../tools/building-system/fixes/upgrade-audio-r01/sfx_upgrade.wav";

    /// <summary>Home-owned sound imported without another lossy encode or sample-rate conversion.</summary>
    private const string clipPath = "Assets/Data/Scenes/Home/BuildingGrowth/sfx_upgrade.wav";

    /// <summary>Executes an explicit preview, hash-matched apply or saved-scene verification.</summary>
    /// <param name="operation">Existing building-world queue's exact audio operation.</param>
    /// <param name="request">Preview input and scene hashes required for apply.</param>
    /// <returns>Actual scene-owner references and imported native format before and after reload.</returns>
    public static string Execute(string operation, JObject request)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPaused
            || EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("Upgrade sound authoring requires stopped, idle edit mode.");

        bool apply = operation == "upgrade-audio-apply";
        bool preview = operation == "upgrade-audio-plan";
        if (!apply && !preview && operation != "upgrade-audio-verify")
            throw new InvalidOperationException("Unknown upgrade sound operation.");

        var input = JObject.Parse(File.ReadAllText(inputPath));
        if ((string)input["destination"] != clipPath || Hash(preparedPath) != (string)input["preparedSha256"]
            || Hash("../" + (string)input["recoveredSource"]) != (string)input["recoveredSourceSha256"]
            || Hash("../" + (string)input["serializedSource"]) != (string)input["serializedSourceSha256"])
            throw new InvalidDataException("Original upgrade audio differs from the pinned source decode.");
        if (File.Exists(clipPath) && Hash(clipPath) != (string)input["preparedSha256"])
            throw new InvalidDataException("A different sound already occupies the intended native clip path.");

        string path = (string)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"))
            ["data"]["10002"]["Path"];
        string sceneBeforeHash = Hash(path);
        string originalScene = File.ReadAllText(path);
        string sceneMetaHash = Hash(path + ".meta");
        var dependencies = Directory.GetFiles(Path.GetDirectoryName(clipPath), "*", SearchOption.AllDirectories)
            .Where(file => file.Replace('\\', '/') != clipPath && file.Replace('\\', '/') != clipPath + ".meta")
            .ToDictionary(file => file, Hash);
        string inputHash = Hash(inputPath);
        if (apply && ((string)request["inputSha256"] != inputHash
            || (string)request["sceneSha256"] != sceneBeforeHash))
            throw new InvalidDataException("Upgrade sound scene or decode changed after preview.");

        var scene = SceneManager.GetSceneByPath(path);
        bool wasLoaded = scene.isLoaded;
        var active = SceneManager.GetActiveScene();
        string activePath = active.path;
        if (wasLoaded && scene.isDirty)
            throw new InvalidOperationException("Upgrade sound cannot save unrelated unsaved Home scene edits.");
        if (!wasLoaded)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        try
        {
            var before = Inspect(scene, input, false);
            var listenerBefore = InspectListener(scene, false);
            if (apply)
            {
                string archive = "Library/GameCLI/BuildingGrowth/upgrade-audio-evidence/" + sceneBeforeHash + ".bin";
                Directory.CreateDirectory(Path.GetDirectoryName(archive));
                if (!File.Exists(archive))
                    File.Copy(path, archive);
                if (Hash(archive) != sceneBeforeHash)
                    throw new InvalidDataException("The immutable pre-audio scene archive differs from its hash.");

                if (!File.Exists(clipPath))
                    File.Copy(preparedPath, clipPath);
                AssetDatabase.ImportAsset(clipPath, ImportAssetOptions.ForceSynchronousImport);
                ConfigureImporter();
                InspectImporter();
                var clip = RequireClip(input);
                foreach (var view in Views(scene, input))
                {
                    var fields = new SerializedObject(view);
                    var source = fields.FindProperty("upgradeAudio").objectReferenceValue as AudioSource;
                    if (!source)
                    {
                        if (view.GetComponents<AudioSource>().Length != 0)
                            throw new InvalidDataException("An unrelated audio source occupies a building owner.");

                        source = view.gameObject.AddComponent<AudioSource>();
                    }

                    source.enabled = true;
                    source.playOnAwake = false;
                    source.loop = false;
                    source.spatialBlend = 0f;
                    source.volume = 1f;
                    source.pitch = 1f;
                    source.mute = false;
                    source.clip = clip;
                    fields.FindProperty("upgradeAudio").objectReferenceValue = source;
                    fields.ApplyModifiedPropertiesWithoutUndo();
                }

                var camera = SceneCamera(scene);
                var listener = camera.GetComponent<AudioListener>();
                if (!listener)
                    listener = camera.gameObject.AddComponent<AudioListener>();

                listener.enabled = true;
            }

            var beforeSave = Inspect(scene, input, !preview);
            var listenerBeforeSave = InspectListener(scene, !preview);
            JArray saved = new JArray();
            JArray reloaded = new JArray();
            JObject listenerReloaded = null;
            if (apply)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Native building upgrade audio scene save failed.");
                if (MaskOwnedAudio(originalScene, scene) != MaskOwnedAudio(File.ReadAllText(path), scene))
                    throw new InvalidDataException(
                        "Native save changed scene fields beyond the five sounds and listener.");
            }

            if (!preview)
            {
                saved = Inspect(scene, input, true);
                var listenerSaved = InspectListener(scene, true);
                if (SceneManager.sceneCount == 1)
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                else
                {
                    if (!EditorSceneManager.CloseScene(scene, true))
                        throw new IOException("Home scene could not close for upgrade audio reload verification.");
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                }

                reloaded = Inspect(scene, input, true);
                listenerReloaded = InspectListener(scene, true);
                if (!JToken.DeepEquals(saved, reloaded) || !JToken.DeepEquals(listenerSaved, listenerReloaded))
                    throw new InvalidDataException("Native upgrade audio references differ after saved reload.");
            }

            if (Hash(path + ".meta") != sceneMetaHash)
                throw new InvalidDataException("Upgrade audio authoring changed the existing Home scene GUID.");
            if (dependencies.Any(file => !File.Exists(file.Key) || Hash(file.Key) != file.Value))
                throw new InvalidDataException(
                    "Upgrade audio authoring changed an existing growth model or effect asset.");

            var activeTarget = EditorUserBuildSettings.activeBuildTarget;

            return new JObject
            {
                ["activeBuildTarget"] = activeTarget.ToString(),
                ["activeBuildTargetGroup"] = BuildPipeline.GetBuildTargetGroup(activeTarget).ToString(),
                ["inputSha256"] = inputHash,
                ["sceneSha256"] = sceneBeforeHash,
                ["savedSceneSha256"] = Hash(path),
                ["sceneMetaSha256"] = sceneMetaHash,
                ["nativeWrites"] = apply,
                ["before"] = before,
                ["beforeSave"] = beforeSave,
                ["saved"] = saved,
                ["reloaded"] = reloaded,
                ["listenerBefore"] = listenerBefore,
                ["listenerBeforeSave"] = listenerBeforeSave,
                ["listenerReloaded"] = listenerReloaded,
                ["protectedDependencies"] = JObject.FromObject(dependencies),
                ["importer"] = preview ? null : InspectImporter(),
                ["clipGuid"] = AssetDatabase.AssetPathToGUID(clipPath),
                ["sourceWavByteExact"] = false,
                ["decodedFormat"] = input.DeepClone()
            }.ToString();
        }
        finally
        {
            if (!wasLoaded && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
            if (active.isLoaded)
                SceneManager.SetActiveScene(active);
            else if (!string.IsNullOrEmpty(activePath) && SceneManager.GetSceneByPath(activePath).isLoaded)
                SceneManager.SetActiveScene(SceneManager.GetSceneByPath(activePath));
        }
    }

    /// <summary>Uses native import settings to preserve decoded channels, rate and PCM samples.</summary>
    private static void ConfigureImporter()
    {
        var importer = (AudioImporter)AssetImporter.GetAtPath(clipPath);
        var settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = AudioCompressionFormat.PCM;
        settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        settings.preloadAudioData = true;
        importer.forceToMono = false;
        importer.ambisonic = false;
        importer.loadInBackground = false;
        importer.defaultSampleSettings = settings;
        foreach (string platform in new[] { "Standalone", "Android", "iPhone" })
        {
            if (!importer.SetOverrideSampleSettings(platform, settings))
                throw new InvalidDataException("Upgrade audio override was rejected: " + new JObject
                {
                    ["platform"] = platform,
                    ["containsOverride"] = importer.ContainsSampleSettingsOverride(platform),
                    ["requested"] = SampleSettings(settings),
                    ["actual"] = SampleSettings(importer.GetOverrideSampleSettings(platform))
                }.ToString());
        }

        importer.SaveAndReimport();
    }

    /// <summary>Requires all five original building identities and no extra presentation owner.</summary>
    /// <param name="scene">The formally configured Home scene.</param>
    /// <param name="input">Original building identities.</param>
    /// <returns>The five native owners in deterministic identity order.</returns>
    private static HomeBuildingWorldView[] Views(Scene scene, JObject input)
    {
        var views = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<HomeBuildingWorldView>(true))
            .OrderBy(view => new SerializedObject(view).FindProperty("buildingId").intValue).ToArray();
        int[] actual = views.Select(view => new SerializedObject(view).FindProperty("buildingId").intValue).ToArray();
        if (!actual.SequenceEqual(input["buildingIds"].Values<int>()))
            throw new InvalidDataException("Upgrade audio requires exactly the five existing growth owners.");

        return views;
    }

    /// <summary>Requires the decoded original payload's actual native sample format.</summary>
    /// <param name="input">Pinned decoded format and hash.</param>
    /// <returns>The native clip retaining the entire recovered AAC decode.</returns>
    private static AudioClip RequireClip(JObject input)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        if (!clip || clip.channels != (int)input["channels"] || clip.frequency != (int)input["sampleRate"]
            || clip.samples != (int)input["sampleCount"] || Hash(clipPath) != (string)input["preparedSha256"])
            throw new InvalidDataException("Native upgrade clip changed decoded channels, rate, samples or bytes.");

        return clip;
    }

    /// <summary>Uses only the HomeScene's existing serialized camera, retaining its precise native identity.</summary>
    /// <param name="scene">The configured Home scene.</param>
    /// <returns>The existing Home camera without changing any camera or GameObject properties.</returns>
    private static Camera SceneCamera(Scene scene)
    {
        var home = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<HomeScene>(true))
            .Single();
        var camera = new SerializedObject(home).FindProperty("sceneCamera").objectReferenceValue as Camera;
        if (!camera || camera.gameObject.scene != scene
            || GlobalObjectId.GetGlobalObjectIdSlow(camera).targetObjectId != 450782334UL)
            throw new InvalidDataException("The original serialized Home camera identity changed.");

        return camera;
    }

    /// <summary>Requires zero-to-one listener ownership on the existing Home camera only.</summary>
    /// <param name="scene">The Home scene whose normal unload owns the listener lifetime.</param>
    /// <param name="required">Whether native authoring must already have bound the listener.</param>
    /// <returns>The exact camera, listener identity and same-scene listener count.</returns>
    private static JObject InspectListener(Scene scene, bool required)
    {
        var camera = SceneCamera(scene);
        var listeners = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<AudioListener>(true)).ToArray();
        var listener = camera.GetComponent<AudioListener>();
        if (listeners.Length > 1 || listeners.Length == 1 && listeners[0] != listener
            || required && (!listener || !listener.enabled || listeners.Length != 1))
            throw new InvalidDataException("Home audio requires one listener on its already-bound scene camera.");

        return new JObject
        {
            ["camera"] = GlobalObjectId.GetGlobalObjectIdSlow(camera).ToString(),
            ["cameraGameObject"] = GlobalObjectId.GetGlobalObjectIdSlow(camera.gameObject).ToString(),
            ["listener"] = listener ? GlobalObjectId.GetGlobalObjectIdSlow(listener).ToString() : null,
            ["listenerCount"] = listeners.Length,
            ["enabled"] = listener && listener.enabled
        };
    }

    /// <summary>Masks only the owned audio additions when comparing native scene saves; never writes YAML.</summary>
    /// <param name="text">Original or saved native scene text.</param>
    /// <param name="scene">Saved native identities of the five sources and camera listener.</param>
    /// <returns>All unrelated scene fields, including the existing camera properties, unchanged.</returns>
    private static string MaskOwnedAudio(string text, Scene scene)
    {
        var views = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<HomeBuildingWorldView>(true)).ToArray();
        var viewIds = views.Select(view => LocalId(view)).ToArray();
        var sources = views.Select(view => new SerializedObject(view).FindProperty("upgradeAudio")
            .objectReferenceValue as AudioSource).ToArray();
        var listener = SceneCamera(scene).GetComponent<AudioListener>();
        var audioIds = sources.Select(source => LocalId(source)).Concat(new[] { LocalId(listener) }).ToArray();
        var owners = sources.Select(source => LocalId(source.gameObject))
            .Concat(new[] { LocalId(listener.gameObject) }).ToArray();
        string component = @"(?m)^  - component: \{fileID: (?:" + string.Join("|", audioIds) + @")\}\r?\n";

        return Regex.Replace(text, @"(?ms)^--- !u!(?<type>\d+) &(?<id>-?\d+).*?(?=^--- !u!|\z)", match =>
        {
            string id = match.Groups["id"].Value;
            string type = match.Groups["type"].Value;
            if ((type == "82" || type == "81") && audioIds.Contains(id))
                return string.Empty;
            if (type == "114" && viewIds.Contains(id))
                return Regex.Replace(match.Value, @"(?m)^  upgradeAudio:.*\r?\n", string.Empty);
            if (type == "1" && owners.Contains(id))
                return Regex.Replace(match.Value, component, string.Empty);

            return match.Value;
        }).Replace("\r\n", "\n");
    }

    /// <summary>Reads a stable signed native scene identity after native save.</summary>
    /// <param name="value">Owned scene object.</param>
    /// <returns>The native serialized local file ID.</returns>
    private static string LocalId(UnityEngine.Object value)
    {
        return unchecked((long)GlobalObjectId.GetGlobalObjectIdSlow(value).targetObjectId).ToString();
    }

    /// <summary>Records and validates the exact owned native source and clip bindings.</summary>
    /// <param name="scene">Loaded Home scene without unrelated unsaved edits.</param>
    /// <param name="input">Pinned original audio identity and decoded format.</param>
    /// <param name="required">Whether every source must already be authored and valid.</param>
    /// <returns>Stable native local identities and source settings, without runtime playback.</returns>
    private static JArray Inspect(Scene scene, JObject input, bool required)
    {
        var clip = required ? RequireClip(input) : AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        var rows = new JArray();
        foreach (var view in Views(scene, input))
        {
            var fields = new SerializedObject(view);
            var source = fields.FindProperty("upgradeAudio").objectReferenceValue as AudioSource;
            if (required && (!source || source.gameObject != view.gameObject
                || view.GetComponents<AudioSource>().Length != 1 || source.clip != clip || !source.enabled
                || source.playOnAwake || source.loop || source.spatialBlend != 0f || source.volume != 1f
                || source.pitch != 1f || source.mute || source.outputAudioMixerGroup))
                throw new InvalidDataException("Native building sound lacks the exact owned 2D one-shot binding.");

            rows.Add(new JObject
            {
                ["buildingId"] = fields.FindProperty("buildingId").intValue,
                ["view"] = GlobalObjectId.GetGlobalObjectIdSlow(view).ToString(),
                ["audioSource"] = source ? GlobalObjectId.GetGlobalObjectIdSlow(source).ToString() : null,
                ["clip"] = source && source.clip
                    ? GlobalObjectId.GetGlobalObjectIdSlow(source.clip).ToString() : null,
                ["audioSourceCount"] = view.GetComponents<AudioSource>().Length,
                ["enabled"] = source && source.enabled,
                ["playOnAwake"] = source && source.playOnAwake,
                ["loop"] = source && source.loop,
                ["spatialBlend"] = source ? (float?)source.spatialBlend : null,
                ["volume"] = source ? (float?)source.volume : null,
                ["pitch"] = source ? (float?)source.pitch : null,
                ["mute"] = source && source.mute
            });
        }

        return rows;
    }

    /// <summary>Requires uncompressed native defaults and platform overrides for the original payload.</summary>
    /// <returns>Actual native importer values read after saved reload.</returns>
    private static JObject InspectImporter()
    {
        var importer = (AudioImporter)AssetImporter.GetAtPath(clipPath);
        if (importer.forceToMono || importer.ambisonic || importer.loadInBackground)
            throw new InvalidDataException("Upgrade audio importer changes decoded channels or preload ownership.");

        var rows = new JArray();
        foreach (string platform in new[] { "Default", "Standalone", "Android", "iPhone" })
        {
            bool overridden = platform != "Default" && importer.ContainsSampleSettingsOverride(platform);
            var settings = platform == "Default" ? importer.defaultSampleSettings
                : importer.GetOverrideSampleSettings(platform);
            var actual = SampleSettings(settings);
            actual["platform"] = platform;
            actual["containsOverride"] = overridden;
            if ((platform != "Default" && !overridden)
                || settings.compressionFormat != AudioCompressionFormat.PCM
                || settings.loadType != AudioClipLoadType.DecompressOnLoad
                || settings.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate
                || !settings.preloadAudioData)
                throw new InvalidDataException("Upgrade audio importer format differs: " + actual.ToString());

            rows.Add(actual);
        }

        return new JObject
        {
            ["forceToMono"] = importer.forceToMono,
            ["loadInBackground"] = importer.loadInBackground,
            ["sampleSettings"] = rows
        };
    }

    /// <summary>Reports the exact native format fields without interpreting an unsupported platform translation.</summary>
    /// <param name="settings">The actual requested or native-returned import settings.</param>
    /// <returns>Enum names, numeric values and preload state for an exact platform failure or success.</returns>
    private static JObject SampleSettings(AudioImporterSampleSettings settings)
    {
        return new JObject
        {
            ["compressionFormat"] = settings.compressionFormat.ToString(),
            ["compressionFormatValue"] = (int)settings.compressionFormat,
            ["loadType"] = settings.loadType.ToString(),
            ["loadTypeValue"] = (int)settings.loadType,
            ["sampleRateSetting"] = settings.sampleRateSetting.ToString(),
            ["sampleRateSettingValue"] = (int)settings.sampleRateSetting,
            ["sampleRateOverride"] = settings.sampleRateOverride,
            ["preloadAudioData"] = settings.preloadAudioData
        };
    }

    /// <summary>Hashes an exact original, prepared or native file.</summary>
    /// <param name="path">Source or destination path.</param>
    /// <returns>The lowercase SHA256 digest.</returns>
    private static string Hash(string path)
    {
        using (var sha = SHA256.Create())
        {
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)))
                .Replace("-", "").ToLowerInvariant();
        }
    }
}
