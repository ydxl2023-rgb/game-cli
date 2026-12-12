using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Authors original particle position and visibility curves without installing chapter content.</summary>
[InitializeOnLoad]
public static class MiniwowBattleParticleAnimationSetup
{
    /// <summary>Exact original controller, clip, hierarchy and compiled polynomial samples.</summary>
    private const string sourcePath = "../tools/battle-system/assets/projectile-animation/source.json";

    /// <summary>Explicit idle EditMode authoring request.</summary>
    private const string requestPath = "Library/GameCLI/BattleSystem/particle-animation.request.json";

    /// <summary>Native sample verification and asset identities, or the original exception.</summary>
    private const string resultPath = "Library/GameCLI/BattleSystem/particle-animation.result.json";

    /// <summary>Registers the existing request-file mechanism without authoring anything during reload.</summary>
    static MiniwowBattleParticleAnimationSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Builds and numerically verifies the four source controller mechanisms in isolated preview scenes.</summary>
    /// <param name="dryRun">Whether to verify unsaved clips without creating persistent assets.</param>
    /// <returns>Original source identities, native sample counts and actual persistent GUIDs.</returns>
    public static string Install(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Particle animation authoring requires exclusive edit mode.");

        var source = JObject.Parse(File.ReadAllText(sourcePath));
        var results = new JArray();
        foreach (var row in source["activeControllers"])
        {
            VerifyHash((string)row["controllerSource"], (string)row["controllerSha256"]);
            VerifyHash((string)row["clipSource"], (string)row["clipSha256"]);
            var missing = new JArray();
            var clip = CreateClip(row, missing);
            try
            {
                int samples = VerifySamples(row, clip);

                var result = new JObject
                {
                    ["particle"] = (string)row["particle"],
                    ["animatorPath"] = (string)row["animatorPath"],
                    ["samples"] = samples,
                    ["missingOriginalBindings"] = missing,
                    ["sourceClipSha256"] = (string)row["clipSha256"]
                };

                if (!dryRun)
                {
                    string prefix = (string)row["destination"];
                    SaveController(prefix, row, clip);
                    result["clipGuid"] = AssetDatabase.AssetPathToGUID(prefix + ".anim");
                    result["controllerGuid"] = AssetDatabase.AssetPathToGUID(prefix + ".controller");
                }
                results.Add(result);
            }
            finally
            {
                Object.DestroyImmediate(clip);
            }
        }

        return new JObject
        {
            ["dryRun"] = dryRun,
            ["chapterParticlesInstalled"] = false,
            ["controllers"] = results,
            ["nullControllers"] = source["nullControllers"].Count()
        }.ToString();
    }

    /// <summary>Attaches one already-authored original controller when its exact particle content is installed.</summary>
    /// <param name="root">Native original particle root owned by its content author.</param>
    /// <param name="particle">Exact original full particle key.</param>
    public static void Attach(GameObject root, string particle)
    {
        var source = JObject.Parse(File.ReadAllText(sourcePath));
        var row = source["activeControllers"].Single(item => (string)item["particle"] == particle);
        string path = (string)row["animatorPath"];
        var target = string.IsNullOrEmpty(path) ? root.transform : root.transform.Find(path);
        if (!target)
            throw new InvalidDataException("Original particle Animator host is absent: " + particle + ":" + path);

        var animator = target.GetComponent<Animator>();
        if (!animator)
            animator = target.gameObject.AddComponent<Animator>();

        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>((string)row["destination"]
            + ".controller");
        if (!controller)
            throw new InvalidDataException("Original particle controller has not been authored: " + particle);

        animator.runtimeAnimatorController = controller;
        animator.enabled = (bool)row["sourceAnimator"]["raw"]["m_Enabled"];
        animator.applyRootMotion = (bool)row["sourceAnimator"]["raw"]["m_ApplyRootMotion"];
        animator.cullingMode = (AnimatorCullingMode)(int)row["sourceAnimator"]["raw"]["m_CullingMode"];
        animator.updateMode = (AnimatorUpdateMode)(int)row["sourceAnimator"]["raw"]["m_UpdateMode"];
    }

    /// <summary>Consumes one explicit plan/apply request only while the Editor is idle.</summary>
    private static void Poll()
    {
        if (!File.Exists(requestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        string request;
        try
        {
            request = File.ReadAllText(requestPath);
            File.Delete(requestPath);
        }
        catch (IOException)
        {
            return;
        }
        var result = new JObject();
        try
        {
            string operation = (string)JObject.Parse(request)["operation"];
            if (operation != "plan" && operation != "apply")
                throw new InvalidDataException("Unknown source particle animation operation: " + operation);

            result["operation"] = operation;
            result["result"] = JObject.Parse(Install(operation == "plan"));
            result["ok"] = true;
        }
        catch (Exception exception)
        {
            result["ok"] = false;
            result["exception"] = exception.ToString();
            Debug.LogException(exception);
        }
        finally
        {
            File.WriteAllText(resultPath, result.ToString());
        }
    }

    /// <summary>Creates native Hermite and discrete curves from the original compiled polynomial segments.</summary>
    /// <param name="source">Original single-state controller and source curve keys.</param>
    /// <param name="missing">Original bindings whose path hash resolves to no source prefab node.</param>
    /// <returns>The unsaved native clip owned by the caller.</returns>
    private static AnimationClip CreateClip(JToken source, JArray missing)
    {
        var clip = new AnimationClip
        {
            name = (string)source["clip"]["name"],
            frameRate = (float)source["clip"]["frameRate"]
        };

        foreach (var row in source["clip"]["curves"])
        {
            string path = ResolvePath(source, row);
            if (path == null)
            {
                if (!(bool)row["missingOriginalTarget"])
                    throw new InvalidDataException("Reviewed original animation binding no longer resolves: "
                        + source["particle"] + ":" + row["sourcePathHash"]);

                missing.Add(new JObject
                {
                    ["pathHash"] = (long)row["sourcePathHash"],
                    ["property"] = (string)row["property"]
                });

                continue;
            }
            var keys = row["keys"].Select(key => new Keyframe((float)key["time"], (float)key["value"],
                (float)key["inTangent"], (float)key["outTangent"])).ToArray();
            var curve = new AnimationCurve(keys);
            bool discrete = (bool)row["discrete"];
            if (discrete)
            {
                for (int index = 0; index < curve.length; index++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, index, AnimationUtility.TangentMode.Constant);
                    AnimationUtility.SetKeyRightTangentMode(curve, index, AnimationUtility.TangentMode.Constant);
                }
            }
            var binding = discrete
                ? EditorCurveBinding.DiscreteCurve(path, typeof(GameObject), (string)row["property"])
                : EditorCurveBinding.FloatCurve(path, typeof(Transform), (string)row["property"]);
            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.startTime = 0;
        settings.stopTime = (float)source["clip"]["duration"];
        settings.loopTime = (bool)source["clip"]["loop"];
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        return clip;
    }

    /// <summary>Checks source path hashes with the actual installed Animator hash implementation.</summary>
    /// <param name="source">Exact original subtree under its Animator host.</param>
    /// <param name="curve">Original compiled binding hash.</param>
    /// <returns>The actual node path, or null for an unresolved original source binding.</returns>
    private static string ResolvePath(JToken source, JToken curve)
    {
        uint expected = (uint)curve["sourcePathHash"];

        return source["nodes"].Select(node => (string)node["path"])
            .SingleOrDefault(path => unchecked((uint)Animator.StringToHash(path)) == expected);
    }

    /// <summary>Samples actual Unity clip bindings against independent original polynomial samples.</summary>
    /// <param name="source">Original subtree, paths and expected compiled-source values.</param>
    /// <param name="clip">Native clip whose actual binding behavior is verified.</param>
    /// <returns>The number of original scalar binding samples verified.</returns>
    private static int VerifySamples(JToken source, AnimationClip clip)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        var nodes = new Dictionary<string, GameObject>();
        try
        {
            foreach (var row in source["nodes"])
            {
                string path = (string)row["path"];
                var node = new GameObject((string)row["name"]);
                if (path.Length == 0)
                    SceneManager.MoveGameObjectToScene(node, scene);
                else
                {
                    int slash = path.LastIndexOf('/');
                    node.transform.SetParent(
                        nodes[slash < 0 ? string.Empty : path.Substring(0, slash)].transform, false);
                }
                node.transform.localPosition = Vector(row["position"]);
                node.transform.localScale = Vector(row["scale"]);
                var rotation = row["rotation"];
                node.transform.localRotation = new Quaternion((float)rotation["x"], (float)rotation["y"],
                    (float)rotation["z"], (float)rotation["w"]);
                node.SetActive((bool)row["active"]);
                nodes.Add(path, node);
            }
            int count = 0;
            foreach (var curve in source["clip"]["curves"])
            {
                string path = ResolvePath(source, curve);
                if (path == null)
                    continue;

                var node = nodes[path];
                foreach (var sample in curve["expectedSamples"])
                {
                    clip.SampleAnimation(nodes[string.Empty], (float)sample["time"]);
                    float expected = (float)sample["value"];
                    string property = (string)curve["property"];
                    float actual = property == "m_IsActive" ? (node.activeSelf ? 1 : 0)
                        : property.EndsWith(".x") ? node.transform.localPosition.x
                        : property.EndsWith(".y") ? node.transform.localPosition.y : node.transform.localPosition.z;
                    if (Mathf.Abs(actual - expected) > .001f)
                        throw new InvalidDataException("Original particle animation mismatch: " + source["particle"]
                            + ":" + path + ":" + property + ":" + sample["time"]);
                    count++;
                }
            }

            return count;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    /// <summary>Creates stable native clip/controller assets for the already verified source mechanism.</summary>
    /// <param name="prefix">Explicit source-owned native path without an extension.</param>
    /// <param name="source">Original single state and default motion metadata.</param>
    /// <param name="clip">Verified unsaved native source clip.</param>
    private static void SaveController(string prefix, JToken source, AnimationClip clip)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(prefix));
        AssetDatabase.Refresh();
        var saved = AssetDatabase.LoadAssetAtPath<AnimationClip>(prefix + ".anim");
        if (!saved)
        {
            saved = Object.Instantiate(clip);
            AssetDatabase.CreateAsset(saved, prefix + ".anim");
        }
        else
            EditorUtility.CopySerialized(clip, saved);

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(prefix + ".controller");
        if (!controller)
            controller = AnimatorController.CreateAnimatorControllerAtPath(prefix + ".controller");

        var machine = controller.layers[0].stateMachine;
        foreach (var state in machine.states)
            machine.RemoveState(state.state);

        var created = machine.AddState((string)source["state"]["name"]);
        created.motion = saved;
        created.speed = (float)source["state"]["speed"];
        created.cycleOffset = (float)source["state"]["cycleOffset"];
        created.writeDefaultValues = (bool)source["state"]["writeDefaultValues"];
        machine.defaultState = created;
        EditorUtility.SetDirty(saved);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
    }

    /// <summary>Reads an original source vector without rounding.</summary>
    /// <param name="value">Native original vector fields.</param>
    /// <returns>The original decoded vector.</returns>
    private static Vector3 Vector(JToken value)
    {
        return new Vector3((float)value["x"], (float)value["y"], (float)value["z"]);
    }

    /// <summary>Rejects drift in the original controller and clip evidence before native authoring.</summary>
    /// <param name="path">Original source artifact.</param>
    /// <param name="expected">Reviewed source SHA256.</param>
    private static void VerifyHash(string path, string expected)
    {
        using (var sha = SHA256.Create())
        {
            string actual = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)))
                .Replace("-", string.Empty).ToLowerInvariant();
            if (actual != expected)
                throw new InvalidDataException("Original particle animation source hash changed: " + path);
        }
    }
}
