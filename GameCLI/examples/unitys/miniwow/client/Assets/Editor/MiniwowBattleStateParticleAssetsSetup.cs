using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Repairs two source-proven state-particle bindings through the existing explicit asset queue.</summary>
public static class MiniwowBattleStateParticleAssetsSetup
{
    /// <summary>Immutable original material, curve and current candidate identities.</summary>
    private const string inputPath = "../tools/battle-system/handoff/whole-fix01-assets/request.json";

    /// <summary>Reviewed exact source request digest.</summary>
    private const string inputHash = "1492ef9975e3169d09330939ae6f8e959a24a8e14e27caebb3800c34b23ab4a8";

    /// <summary>Previews, applies or verifies the two state-particle fixes without rebuilding a room.</summary>
    /// <param name="dryRun">Whether persistent assets must remain untouched.</param>
    /// <param name="verifyOnly">Whether the saved original bindings must already be repaired.</param>
    /// <returns>Actual native comparison, persistent identities and protected-input verification.</returns>
    public static string Repair(bool dryRun, bool verifyOnly = false)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("State particle repair requires stopped idle edit mode.");

        VerifyHash(inputPath, inputHash);
        var input = JObject.Parse(File.ReadAllText(inputPath));
        CheckProtected(input);
        var shieldBefore = CheckShield(input, false);
        var saved = Required<AnimationClip>((string)input["clip"]["path"]);
        VerifyIdentity(input["clip"]);
        var replacement = CreateSourceClip(input);
        try
        {
            var before = ProbeBurn(input, null);
            var candidate = ProbeBurn(input, replacement);
            bool sourceBinding = SourceCurveMatches(saved, input);
            bool alreadyRepaired = sourceBinding && (bool)before["passed"];
            bool diagnosed = (bool)before["completed"] && (bool)before["originalFailureReproduced"]
                && (bool)candidate["completed"] && (bool)candidate["passed"];

            var result = new JObject
            {
                ["dryRun"] = dryRun,
                ["verifyOnly"] = verifyOnly,
                ["requestSha256"] = inputHash,
                ["burnBefore"] = before,
                ["burnCandidate"] = candidate,
                ["shieldBefore"] = shieldBefore,
                ["bindingRepairDemonstrated"] = diagnosed,
                ["ready"] = alreadyRepaired || diagnosed,
                ["playerLoopOrPixelsAccepted"] = false
            };

            if (verifyOnly && !alreadyRepaired)
                throw new InvalidDataException("Saved burn binding has not passed its native driver check. " + result);

            if (!dryRun)
            {
                if (!alreadyRepaired && !diagnosed)
                    throw new InvalidDataException("Native comparison did not isolate a passing repair. "
                        + result);

                if (!alreadyRepaired)
                {
                    VerifyHash((string)input["clip"]["path"], (string)input["clip"]["sha256"]);
                    EditorUtility.CopySerialized(replacement, saved);
                    EditorUtility.SetDirty(saved);
                    AssetDatabase.SaveAssetIfDirty(saved);
                    AssetDatabase.ImportAsset((string)input["clip"]["path"], ImportAssetOptions.ForceSynchronousImport);
                }

                ApplyShield(input);
            }

            result["shield"] = CheckShield(input, !dryRun || verifyOnly);
            if (!dryRun || verifyOnly)
            {
                var after = ProbeBurn(input, null);
                if (!(bool)after["completed"] || !(bool)after["passed"] || !(bool)after["sourceCurveMatches"])
                    throw new InvalidDataException("Persisted burn clip failed after unload/reload: " + after);

                result["burnSavedReload"] = after;
                VerifyIdentity(input["clip"]);
            }

            CheckProtected(input);
            result["protectedInputBytesUnchanged"] = true;
            result["assetState"] = new JArray(new[]
            {
                (string)input["shield"]["path"], (string)input["clip"]["path"],
                (string)input["material"]["destination"], (string)input["texture"]["destination"]
            }.Select(path => new JObject
            {
                ["path"] = path,
                ["guid"] = AssetDatabase.AssetPathToGUID(path),
                ["sha256"] = File.Exists(path) ? Digest(File.ReadAllBytes(path)) : null,
                ["metaSha256"] = File.Exists(path + ".meta") ? Digest(File.ReadAllBytes(path + ".meta")) : null
            }));

            return result.ToString();
        }
        finally
        {
            Object.DestroyImmediate(replacement);
        }
    }

    /// <summary>Recreates the original non-integer step curve as a transient native diagnostic candidate.</summary>
    /// <param name="input">Exact original visibility keys and persistent clip owner.</param>
    /// <returns>An unsaved clip that cannot replace a product asset until the native comparison passes.</returns>
    private static AnimationClip CreateSourceClip(JObject input)
    {
        var original = Required<AnimationClip>((string)input["clip"]["path"]);
        var clip = new AnimationClip { name = original.name, frameRate = original.frameRate };
        var curve = new AnimationCurve(input["curve"]["keys"].Select(key =>
            new Keyframe((float)key["time"], (float)key["value"])).ToArray());
        for (int index = 0; index < curve.length; index++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, index, AnimationUtility.TangentMode.Constant);
            AnimationUtility.SetKeyRightTangentMode(curve, index, AnimationUtility.TangentMode.Constant);
        }

        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve((string)input["curve"]["path"],
            typeof(GameObject), (string)input["curve"]["property"]), curve);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.startTime = 0;
        settings.stopTime = (float)input["curve"]["keys"].Last["time"];
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        return clip;
    }

    /// <summary>Runs the actual Animator state and existing particle Tick on a disposable prefab scene.</summary>
    /// <param name="input">Exact existing burn root, controller and source curve.</param>
    /// <param name="replacement">Optional transient source clip override; null uses the actual saved clip.</param>
    /// <returns>Resolved native bindings, sampled activation and frame-by-frame real particle values.</returns>
    private static JObject ProbeBurn(JObject input, AnimationClip replacement)
    {
        var root = PrefabUtility.LoadPrefabContents((string)input["burn"]["path"]);
        AnimatorOverrideController overrides = null;
        try
        {
            var animator = root.GetComponent<Animator>();
            var target = root.transform.Find((string)input["curve"]["path"]);
            var saved = Required<AnimationClip>((string)input["clip"]["path"]);
            var clip = replacement ? replacement : saved;
            var bindings = new JArray();
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                var animated = AnimationUtility.GetAnimatedObject(root, binding);
                var valueType = AnimationUtility.GetEditorCurveValueType(root, binding);
                bindings.Add(new JObject
                {
                    ["path"] = binding.path,
                    ["property"] = binding.propertyName,
                    ["type"] = binding.type.FullName,
                    ["discrete"] = binding.isDiscreteCurve,
                    ["pptr"] = binding.isPPtrCurve,
                    ["resolvedName"] = animated ? animated.name : null,
                    ["valueType"] = valueType?.FullName
                });
            }

            animator.enabled = false;
            var samples = new JArray();
            foreach (float time in new[] { 0f, .3333333f, .75f })
            {
                clip.SampleAnimation(root, time);
                samples.Add(new JObject { ["time"] = time, ["active"] = target.gameObject.activeSelf });
            }

            target.gameObject.SetActive(false);
            animator.enabled = true;
            if (replacement)
            {
                overrides = new AnimatorOverrideController(animator.runtimeAnimatorController);
                overrides.ApplyOverrides(new List<KeyValuePair<AnimationClip, AnimationClip>>
                {
                    new KeyValuePair<AnimationClip, AnimationClip>(saved, replacement)
                });
                animator.runtimeAnimatorController = overrides;
            }

            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.speed = 1;
            animator.Rebind();
            animator.Update(0);
            var playback = root.AddComponent<BattleEffectView>();
            playback.Initialize(0, true);
            animator.Play(BattleBuffAnimationNames.trigger, 0, 0);
            animator.Update(0);
            var systems = target.GetComponentsInChildren<ParticleSystem>(true);
            var frames = new JArray();
            for (int frame = 0; frame <= 48; frame++)
            {
                if (frame > 0)
                {
                    animator.Update(1f / 60);
                    playback.Tick(1f / 60);
                }

                frames.Add(new JObject
                {
                    ["frame"] = frame,
                    ["time"] = frame / 60f,
                    ["active"] = target.gameObject.activeSelf,
                    ["trigger"] = animator.GetCurrentAnimatorStateInfo(0).IsName(BattleBuffAnimationNames.trigger),
                    ["normalizedTime"] = animator.GetCurrentAnimatorStateInfo(0).normalizedTime,
                    ["systems"] = new JArray(systems.Select(system => new JObject
                    {
                        ["name"] = system.name,
                        ["active"] = system.gameObject.activeInHierarchy,
                        ["playOnAwake"] = system.main.playOnAwake,
                        ["isPlaying"] = system.isPlaying,
                        ["isEmitting"] = system.isEmitting,
                        ["isStopped"] = system.isStopped,
                        ["isPaused"] = system.isPaused,
                        ["emissionEnabled"] = system.emission.enabled,
                        ["burstCount"] = system.emission.burstCount,
                        ["time"] = system.time,
                        ["count"] = system.particleCount
                    }))
                });
            }

            bool active = frames.Where(row => (int)row["frame"] >= 2 && (int)row["frame"] <= 36)
                .All(row => (bool)row["active"]);
            bool inactive = frames.Where(row => (int)row["frame"] >= 44).All(row => !(bool)row["active"]);
            bool particles = frames.Where(row => (int)row["frame"] >= 6 && (int)row["frame"] <= 30)
                .SelectMany(row => row["systems"]).Any(row => (float)row["time"] > 0 && (int)row["count"] > 0);

            var triggerWindow = frames.Where(row => (int)row["frame"] >= 2 && (int)row["frame"] <= 36)
                .ToArray();
            bool triggerAdvanced = triggerWindow.Length == 35 && triggerWindow.All(row => (bool)row["trigger"])
                && (float)triggerWindow.Last()["normalizedTime"]
                    > (float)triggerWindow.First()["normalizedTime"] + .5f
                && Enumerable.Range(1, triggerWindow.Length - 1).All(index =>
                    (float)triggerWindow[index]["normalizedTime"] > (float)triggerWindow[index - 1]["normalizedTime"]);
            bool originalFailureReproduced = systems.Length == 7 && triggerAdvanced
                && triggerWindow.All(row => !(bool)row["active"] && row["systems"].Count() == 7
                    && row["systems"].All(system => !(bool)system["active"]
                        && (float)system["time"] == 0 && (int)system["count"] == 0));
            bool sourceCurveMatches = SourceCurveMatches(clip, input);

            return new JObject
            {
                ["domain"] = "StoppedPreview_AnimatorUpdateAndBattleEffectViewTick",
                ["replacement"] = replacement != null,
                ["completed"] = true,
                ["triggerAdvanced"] = triggerAdvanced,
                ["originalFailureReproduced"] = originalFailureReproduced,
                ["sourceCurveMatches"] = sourceCurveMatches,
                ["activeWindow"] = active,
                ["inactiveExit"] = inactive,
                ["liveParticles"] = particles,
                ["bindings"] = bindings,
                ["clipSamples"] = samples,
                ["particleSystems"] = systems.Length,
                ["frames"] = frames,
                ["passed"] = active && inactive && particles && systems.Length == 7
                    && triggerAdvanced && sourceCurveMatches
            };
        }
        catch (Exception exception)
        {
            return new JObject
            {
                ["domain"] = "StoppedPreview_AnimatorUpdateAndBattleEffectViewTick",
                ["replacement"] = replacement != null,
                ["completed"] = false,
                ["triggerAdvanced"] = false,
                ["originalFailureReproduced"] = false,
                ["sourceCurveMatches"] = false,
                ["passed"] = false,
                ["exception"] = exception.ToString()
            };
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
            if (overrides)
                Object.DestroyImmediate(overrides);
        }
    }

    /// <summary>Restores only the original shield wind trail slot with its real source texture and material.</summary>
    /// <param name="input">Exact original trail fields and existing native prefab identity.</param>
    private static void ApplyShield(JObject input)
    {
        string texturePath = (string)input["texture"]["destination"];
        if (!File.Exists(texturePath))
            File.Copy((string)input["texture"]["source"], texturePath);

        VerifyHash(texturePath, (string)input["texture"]["sha256"]);
        AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.textureType = TextureImporterType.Default;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        var sampler = input["texture"]["original"]["m_TextureSettings"];
        importer.filterMode = (FilterMode)(int)sampler["m_FilterMode"];
        importer.wrapModeU = (TextureWrapMode)(int)sampler["m_WrapU"];
        importer.wrapModeV = (TextureWrapMode)(int)sampler["m_WrapV"];
        importer.anisoLevel = (int)sampler["m_Aniso"];
        importer.SaveAndReimport();
        string materialPath = (string)input["material"]["destination"];
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        var shader = Required<Shader>((string)input["shader"]["path"]);
        if (!material)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, materialPath);
        }

        material.shader = shader;
        var raw = input["material"]["raw"];
        foreach (var pair in raw["m_SavedProperties"]["m_Floats"])
            if (material.HasProperty((string)pair[0]))
                material.SetFloat((string)pair[0], (float)pair[1]);
        foreach (var pair in raw["m_SavedProperties"]["m_Colors"])
            if (material.HasProperty((string)pair[0]))
                material.SetColor((string)pair[0], pair[1].ToObject<Color>());

        var slot = raw["m_SavedProperties"]["m_TexEnvs"].Single(row => (string)row[0] == "_MainTex")[1];
        material.SetTexture("_MainTex", Required<Texture2D>(texturePath));
        material.SetTextureScale("_MainTex", new Vector2((float)slot["m_Scale"]["x"], (float)slot["m_Scale"]["y"]));
        material.SetTextureOffset("_MainTex", new Vector2((float)slot["m_Offset"]["x"], (float)slot["m_Offset"]["y"]));
        material.shaderKeywords = raw["m_ValidKeywords"].Values<string>().ToArray();
        material.renderQueue = (int)raw["m_CustomRenderQueue"];
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        var root = PrefabUtility.LoadPrefabContents((string)input["shield"]["path"]);
        try
        {
            var renderer = root.transform.Find("2_dun/wind").GetComponent<ParticleSystemRenderer>();
            renderer.trailMaterial = material;
            if (!PrefabUtility.SaveAsPrefabAsset(root, (string)input["shield"]["path"]))
                throw new InvalidDataException("Shield trail prefab save failed.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.ImportAsset((string)input["shield"]["path"], ImportAssetOptions.ForceSynchronousImport);
    }

    /// <summary>Checks the exact saved shield slot and all serialized bytes outside its material association.</summary>
    /// <param name="input">Frozen native identity and source material contract.</param>
    /// <param name="required">Whether the saved original material must already be installed.</param>
    /// <returns>Actual reloaded slot identities and native program1 compilation.</returns>
    private static JObject CheckShield(JObject input, bool required)
    {
        VerifyIdentity(input["shield"]);
        string path = (string)input["shield"]["path"];
        string pattern = @"(?ms)(^--- !u!199 &" + input["shield"]["rendererFileID"]
            + @"\r?\n(?:(?!^--- !u!).)*?)(^  m_Materials:[^\r\n]*(?:\r?\n  - [^\r\n]*)*)";
        string text = Encoding.UTF8.GetString(File.ReadAllBytes(path));
        var expression = new Regex(pattern);
        var matches = expression.Matches(text);
        if (matches.Count != 1)
            throw new InvalidDataException("Exact shield renderer comparison no longer resolves.");

        var slot = matches[0].Groups[2];
        string preserved = text.Remove(slot.Index, slot.Length);
        if (Digest(Encoding.UTF8.GetBytes(preserved)) != (string)input["shield"]["preservedSha256"])
            throw new InvalidDataException("Unrelated shield fields changed outside the trail material association.");

        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var renderer = root.transform.Find("2_dun/wind").GetComponent<ParticleSystemRenderer>();
            var material = renderer.trailMaterial;
            bool installed = material
                && AssetDatabase.GetAssetPath(material) == (string)input["material"]["destination"];
            if (required && !installed)
                throw new InvalidDataException("Original shield trail material is still absent.");

            if (renderer.sharedMaterial || !renderer.GetComponent<ParticleSystem>().trails.enabled)
                throw new InvalidDataException("The deliberately empty primary slot or original trail module changed.");

            if (installed)
            {
                var shader = Required<Shader>((string)input["shader"]["path"]);
                var expected = input["material"]["raw"]["m_ValidKeywords"].Values<string>().OrderBy(value => value);
                if (material.shader != shader
                    || !material.shaderKeywords.OrderBy(value => value).SequenceEqual(expected)
                    || AssetDatabase.GetAssetPath(material.mainTexture) != (string)input["texture"]["destination"])
                    throw new InvalidDataException("Shield original program1 or its real trail texture differs.");

                CheckTrailMaterial(material, input);
                bool asynchronous = ShaderUtil.allowAsyncCompilation;
                try
                {
                    ShaderUtil.allowAsyncCompilation = false;
                    ShaderUtil.CompilePass(material, 0, true);
                    if (!ShaderUtil.IsPassCompiled(material, 0) || ShaderUtil.ShaderHasError(shader))
                        throw new InvalidDataException("Shield actual program1 material failed native compilation.");
                }
                finally
                {
                    ShaderUtil.allowAsyncCompilation = asynchronous;
                }
            }

            return new JObject
            {
                ["reloaded"] = true,
                ["installed"] = installed,
                ["prefabGuid"] = AssetDatabase.AssetPathToGUID(path),
                ["materialGuid"] = installed
                    ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(material)) : null,
                ["program"] = 1,
                ["primarySlotStillEmpty"] = true,
                ["unrelatedBytesPreserved"] = true
            };
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Checks exact original visible material properties and its native imported sampler.</summary>
    /// <param name="material">Actual saved and reloaded trail material.</param>
    /// <param name="input">Source material fields and original texture settings.</param>
    private static void CheckTrailMaterial(Material material, JObject input)
    {
        var properties = input["material"]["raw"]["m_SavedProperties"];
        foreach (var pair in properties["m_Floats"])
        {
            string name = (string)pair[0];
            if (material.HasProperty(name) && !Mathf.Approximately(material.GetFloat(name), (float)pair[1]))
                throw new InvalidDataException("Saved original trail material scalar differs: " + name);
        }

        foreach (var pair in properties["m_Colors"])
        {
            string name = (string)pair[0];
            if (!material.HasProperty(name))
                continue;

            Color actual = material.GetColor(name);
            Color expected = pair[1].ToObject<Color>();
            if (((Vector4)actual - (Vector4)expected).sqrMagnitude > .00000001f)
                throw new InvalidDataException("Saved original trail material colour differs: " + name);
        }

        string path = (string)input["texture"]["destination"];
        VerifyHash(path, (string)input["texture"]["sha256"]);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        var sampler = input["texture"]["original"]["m_TextureSettings"];
        var texture = Required<Texture2D>(path);
        var mainSlot = properties["m_TexEnvs"].Single(row => (string)row[0] == "_MainTex")[1];
        var scale = new Vector2((float)mainSlot["m_Scale"]["x"], (float)mainSlot["m_Scale"]["y"]);
        var offset = new Vector2((float)mainSlot["m_Offset"]["x"], (float)mainSlot["m_Offset"]["y"]);
        if (texture.width != 256 || texture.height != 256 || importer.mipmapEnabled
            || importer.textureCompression != TextureImporterCompression.Uncompressed
            || importer.filterMode != (FilterMode)(int)sampler["m_FilterMode"]
            || importer.wrapModeU != (TextureWrapMode)(int)sampler["m_WrapU"]
            || importer.wrapModeV != (TextureWrapMode)(int)sampler["m_WrapV"]
            || importer.anisoLevel != (int)sampler["m_Aniso"]
            || material.GetTextureScale("_MainTex") != scale || material.GetTextureOffset("_MainTex") != offset)
            throw new InvalidDataException("Saved original trail texture or sampler differs.");
    }

    /// <summary>Requires the exact original non-integer binding and constant visibility keys.</summary>
    /// <param name="clip">Actual persistent or transient native clip.</param>
    /// <param name="input">Reviewed source binding and two exact keys.</param>
    /// <returns>Whether the saved curve follows the source binding contract.</returns>
    private static bool SourceCurveMatches(AnimationClip clip, JObject input)
    {
        var bindings = AnimationUtility.GetCurveBindings(clip);
        if (bindings.Length != 1 || bindings[0].isDiscreteCurve || bindings[0].isPPtrCurve
            || bindings[0].type != typeof(GameObject) || bindings[0].path != (string)input["curve"]["path"]
            || bindings[0].propertyName != (string)input["curve"]["property"])
            return false;

        var curve = AnimationUtility.GetEditorCurve(clip, bindings[0]);
        var keys = input["curve"]["keys"].ToArray();
        if (curve.length != keys.Length)
            return false;

        return Enumerable.Range(0, curve.length).All(index =>
            Mathf.Approximately(curve.keys[index].time, (float)keys[index]["time"])
            && Mathf.Approximately(curve.keys[index].value, (float)keys[index]["value"])
            && AnimationUtility.GetKeyLeftTangentMode(curve, index) == AnimationUtility.TangentMode.Constant
            && AnimationUtility.GetKeyRightTangentMode(curve, index) == AnimationUtility.TangentMode.Constant);
    }

    /// <summary>Protects the four room templates, other used materials, source bytes and persistent identities.</summary>
    /// <param name="input">Reviewed fixed candidate and original request.</param>
    private static void CheckProtected(JObject input)
    {
        var unchanged = input["protected"].Concat(new[] { input["burn"], input["controller"], input["shader"] });
        foreach (var row in unchanged)
        {
            VerifyHash((string)row["path"], (string)row["sha256"]);
            VerifyIdentity(row);
        }

        VerifyHash((string)input["texture"]["source"], (string)input["texture"]["sha256"]);
        VerifyIdentity(input["shield"]);
    }

    /// <summary>Rejects changes to an existing product GUID or importer identity file.</summary>
    /// <param name="row">Exact native path and meta digest.</param>
    private static void VerifyIdentity(JToken row)
    {
        string path = (string)row["path"];
        VerifyHash(path + ".meta", (string)row["metaSha256"]);
        if (AssetDatabase.AssetPathToGUID(path) != (string)row["guid"])
            throw new InvalidDataException("State particle persistent identity changed: " + path);
    }

    /// <summary>Reads a required existing native object without fallback artwork.</summary>
    /// <typeparam name="T">Exact native type.</typeparam>
    /// <param name="path">Reviewed project-relative asset path.</param>
    /// <returns>The actual persistent native object.</returns>
    private static T Required<T>(string path) where T : Object
    {
        var value = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!value)
            throw new InvalidDataException("Missing state particle native object: " + path);

        return value;
    }

    /// <summary>Rejects changed source or protected product bytes.</summary>
    /// <param name="path">Exact file path.</param>
    /// <param name="expected">Frozen SHA256.</param>
    private static void VerifyHash(string path, string expected)
    {
        if (Digest(File.ReadAllBytes(path)) != expected)
            throw new InvalidDataException("State particle input bytes changed: " + path);
    }

    /// <summary>Computes the exact lowercase digest used by offline and native checks.</summary>
    /// <param name="bytes">Original bytes to inspect.</param>
    /// <returns>Lowercase SHA256.</returns>
    private static string Digest(byte[] bytes)
    {
        using (var algorithm = SHA256.Create())
            return BitConverter.ToString(algorithm.ComputeHash(bytes)).Replace("-", string.Empty).ToLowerInvariant();
    }
}
