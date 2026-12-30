using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>Imports the reduced treant and verifies its native animation package.</summary>
[InitializeOnLoad]
public static class TreantAssetSetup
{
    /// <summary>Independent package destination.</summary>
    private const string destination = "Assets/Data/Monsters/Treant";

    /// <summary>Explicit editor authoring request.</summary>
    private const string marker = "Library/TreantAssets.request";

    /// <summary>Register the existing editor request mechanism.</summary>
    static TreantAssetSetup()
    {
        EditorApplication.update += Check;
    }

    /// <summary>Import the reduced geometry and all twelve native clips.</summary>
    [MenuItem("Tools/Treant/Import low polygon package")]
    public static void Build()
    {
        var modelRoot = Path.GetFullPath("../models/treant");
        var manifest = JObject.Parse(File.ReadAllText(Path.Combine(modelRoot, "manifest.json")));
        var package = Path.Combine(modelRoot, "fbx/Treant");
        foreach (var source in Directory.GetFiles(package, "*", SearchOption.AllDirectories))
        {
            if (source.EndsWith(".meta"))
                continue;
            var relative = source.Substring(package.Length + 1).Replace('\\', '/');
            var target = destination + "/" + relative;
            CreateFolder(Path.GetDirectoryName(target).Replace('\\', '/'));
            File.Copy(source, target, true);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var modelPath = destination + "/Treant.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.sourceAvatar = null;
        importer.importAnimation = false;
        importer.SaveAndReimport();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        var settings = importer.humanDescription;
        settings.human = ((JObject)manifest["humanoid"]).Properties().Select(item => new HumanBone
        {
            humanName = item.Name,
            boneName = (string)item.Value,
            limit = new HumanLimit { useDefaultValues = true }
        }).ToArray();
        settings.skeleton = model.GetComponentsInChildren<Transform>(true).Select(item => new SkeletonBone
        {
            name = item.name,
            position = item.localPosition,
            rotation = item.localRotation,
            scale = item.localScale
        }).ToArray();
        settings.upperArmTwist = 0.5f;
        settings.lowerArmTwist = 0.5f;
        settings.upperLegTwist = 0.5f;
        settings.lowerLegTwist = 0.5f;
        settings.armStretch = 0.05f;
        settings.legStretch = 0.05f;
        settings.hasTranslationDoF = true;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.humanDescription = settings;
        importer.importAnimation = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importCameras = false;
        importer.importLights = false;
        importer.optimizeGameObjects = false;
        importer.isReadable = true;
        importer.skinWeights = ModelImporterSkinWeights.Custom;
        importer.maxBonesPerVertex = 4;
        importer.minBoneWeight = 0;
        importer.SaveAndReimport();
        var avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().Single();
        if (!avatar.isValid || !avatar.isHuman)
            throw new InvalidOperationException("Treant humanoid Avatar is invalid.");

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var texturePath in Directory.GetFiles(destination + "/Texture", "*.png"))
        {
            var textureImporter = (TextureImporter)AssetImporter.GetAtPath(texturePath.Replace('\\', '/'));
            textureImporter.alphaSource = TextureImporterAlphaSource.None;
            textureImporter.SaveAndReimport();
        }
        CreateFolder(destination + "/Materials");
        foreach (var textureName in new[] { "monster08_tex", "monster08A_tex", "monster08R_tex", "monster08Y_tex" })
        {
            var materialPath = destination + "/Materials/" + textureName + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
                destination + "/Texture/" + textureName + ".png"));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0);
            material.SetFloat("_Metallic", 0);
            EditorUtility.SetDirty(material);
        }
        model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        var mask = new AvatarMask();
        mask.AddTransformPath(model.transform, true);
        for (var part = 0; part < (int)AvatarMaskBodyPart.LastBodyPart; part++)
            mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)part, true);
        var maskPath = destination + "/Treant.mask";
        var existingMask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
        if (existingMask)
        {
            EditorUtility.CopySerialized(mask, existingMask);
            UnityEngine.Object.DestroyImmediate(mask);
            mask = existingMask;
        }
        else
            AssetDatabase.CreateAsset(mask, maskPath);

        foreach (var row in manifest["clips"])
        {
            var path = destination + "/" + (string)row["file"];
            var animationImporter = (ModelImporter)AssetImporter.GetAtPath(path);
            animationImporter.animationType = ModelImporterAnimationType.Human;
            animationImporter.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            animationImporter.sourceAvatar = avatar;
            animationImporter.importAnimation = true;
            animationImporter.importCameras = false;
            animationImporter.importLights = false;
            animationImporter.materialImportMode = ModelImporterMaterialImportMode.None;
            animationImporter.optimizeGameObjects = false;
            animationImporter.animationCompression = ModelImporterAnimationCompression.Off;
            var clip = animationImporter.defaultClipAnimations.Single();
            clip.name = (string)row["name"];
            clip.firstFrame = (float)row["unityFirstFrame"];
            clip.lastFrame = (float)row["unityLastFrame"];
            clip.loopTime = (bool)row["loop"];
            clip.loopPose = false;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = true;
            clip.maskType = ClipAnimationMaskType.CopyFromOther;
            clip.maskSource = mask;
            clip.events = Array.Empty<AnimationEvent>();
            animationImporter.clipAnimations = new[] { clip };
            animationImporter.SaveAndReimport();
        }
        var preview = EditorSceneManager.NewPreviewScene();
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, preview);
        try
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(destination + "/Materials/monster08_tex.mat");
            foreach (var renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                renderer.sharedMaterials = new[] { material };
                renderer.quality = SkinQuality.Bone4;
                renderer.updateWhenOffscreen = true;
            }
            instance.name = "Treant";
            var animator = instance.GetComponent<Animator>();
            animator.avatar = avatar;
            animator.applyRootMotion = false;
            PrefabUtility.SaveAsPrefabAsset(instance, destination + "/Treant.prefab");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(instance);
            EditorSceneManager.ClosePreviewScene(preview);
        }
        AssetDatabase.SaveAssets();
        Validate(manifest, modelRoot);
    }

    /// <summary>Consume only an explicit request while the editor is idle.</summary>
    private static void Check()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(marker))
            return;
        File.Delete(marker);
        try
        {
            Build();
        }
        catch (Exception error)
        {
            File.WriteAllText("../models/treant/validation/unity-validation.json",
                JsonConvert.SerializeObject(new { passed = false, error = error.ToString() }, Formatting.Indented));
            Debug.LogException(error);
        }
    }

    /// <summary>Verify all imported clips through actual animated skin deformation.</summary>
    /// <param name="manifest">Native clip and geometry inventory.</param>
    /// <param name="modelRoot">Authoring package folder.</param>
    private static void Validate(JObject manifest, string modelRoot)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(destination + "/Treant.prefab");
        var preview = EditorSceneManager.NewPreviewScene();
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
        var mesh = new Mesh();
        var results = new JArray();
        try
        {
            var animator = instance.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var renderer = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
            var skeletonNames = manifest["boneNames"].Select(item => (string)item).ToArray();
            var transforms = instance.GetComponentsInChildren<Transform>(true);
            if (skeletonNames.Any(name => !transforms.Any(item => item.name == name)))
                throw new InvalidOperationException("A native skeleton bone is missing.");
            var triangles = renderer.sharedMesh.triangles.Length / 3;
            if (triangles > 2000 || triangles != (int)manifest["triangles"]
                || renderer.bones.Any(bone => !bone) || !animator.avatar.isValid)
                throw new InvalidOperationException("Invalid geometry, skin or Avatar.");
            foreach (var row in manifest["clips"])
            {
                var clipPath = destination + "/" + (string)row["file"];
                var clip = AssetDatabase.LoadAllAssetsAtPath(clipPath).OfType<AnimationClip>()
                    .Single(item => !item.name.StartsWith("__preview__"));
                var clipImporter = (ModelImporter)AssetImporter.GetAtPath(clipPath);
                if (clip.empty || !clip.humanMotion || clipImporter.sourceAvatar != animator.avatar
                    || Math.Abs(clip.length - (float)row["unityDuration"]) > 0.035f)
                    throw new InvalidOperationException("Invalid animation: " + clipPath);
                var graph = PlayableGraph.Create("TreantValidation");
                Vector3[] first = null;
                var displacement = 0f;
                var maximumDistance = 0f;
                try
                {
                    graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var playable = AnimationClipPlayable.Create(graph, clip);
                    var output = AnimationPlayableOutput.Create(graph, "Treant", animator);
                    output.SetSourcePlayable(playable);
                    graph.Play();
                    foreach (var fraction in new[] { 0f, 0.25f, 0.5f, 0.75f, 0.99f })
                    {
                        playable.SetTime(clip.length * fraction);
                        graph.Evaluate(0);
                        renderer.BakeMesh(mesh, true);
                        var vertices = mesh.vertices;
                        for (var index = 0; index < vertices.Length; index++)
                        {
                            var vertex = vertices[index];
                            if (float.IsNaN(vertex.x) || float.IsNaN(vertex.y) || float.IsNaN(vertex.z)
                                || float.IsInfinity(vertex.x) || float.IsInfinity(vertex.y)
                                || float.IsInfinity(vertex.z))
                                throw new InvalidOperationException("Invalid animated vertex: " + clip.name);
                            var worldVertex = renderer.transform.TransformPoint(vertex);
                            maximumDistance = Mathf.Max(maximumDistance, worldVertex.magnitude);
                            if (first != null)
                                displacement = Mathf.Max(displacement, Vector3.Distance(first[index], worldVertex));
                            vertices[index] = worldVertex;
                        }
                        if (first == null)
                            first = vertices;
                        if (fraction == 0.5f && results.Count < 3)
                            RenderPose(renderer, mesh, Path.Combine(modelRoot,
                                "validation/unity-" + clip.name + ".png"));
                    }
                }
                finally
                {
                    graph.Destroy();
                }
                if (maximumDistance > 10 || displacement < 0.00001f)
                    throw new InvalidOperationException("Static or exploded animation: " + clip.name
                        + ", distance=" + maximumDistance + ", displacement=" + displacement);
                results.Add(JObject.FromObject(new
                {
                    name = clip.name, clip.length, samples = 5, displacement, maximumDistance
                }));
            }
            File.WriteAllText(Path.Combine(modelRoot, "validation/unity-validation.json"),
                JsonConvert.SerializeObject(new
                {
                    passed = true, destination, triangles, avatarValid = animator.avatar.isValid,
                    humanoid = animator.avatar.isHuman, skeletonBones = skeletonNames.Length,
                    skinBones = renderer.bones.Length,
                    actions = results.Count, samples = results.Count * 5, clips = results
                }, Formatting.Indented));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mesh);
            UnityEngine.Object.DestroyImmediate(instance);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    /// <summary>Render a baked animated pose without touching the user's open scene.</summary>
    /// <param name="source">Animated renderer providing its world transform.</param>
    /// <param name="mesh">Baked mesh for this pose.</param>
    /// <param name="path">Preview output path.</param>
    private static void RenderPose(SkinnedMeshRenderer source, Mesh mesh, string path)
    {
        var utility = new PreviewRenderUtility();
        var model = new GameObject("TreantPose");
        model.transform.position = source.transform.position;
        model.transform.rotation = source.transform.rotation;
        model.transform.localScale = source.transform.lossyScale;
        model.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = model.AddComponent<MeshRenderer>();
        var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        material.SetTexture("_BaseMap", source.sharedMaterial.GetTexture("_BaseMap"));
        renderer.sharedMaterials = new[] { material };
        utility.AddSingleGO(model);
        try
        {
            var bounds = renderer.bounds;
            utility.camera.orthographic = true;
            utility.camera.orthographicSize = bounds.size.magnitude * 0.55f;
            utility.camera.nearClipPlane = 0.01f;
            utility.camera.farClipPlane = 100;
            utility.camera.clearFlags = CameraClearFlags.SolidColor;
            utility.camera.backgroundColor = new Color(0.12f, 0.13f, 0.15f);
            utility.camera.transform.position = bounds.center + new Vector3(3, 1, -5);
            utility.camera.transform.LookAt(bounds.center);
            utility.ambientColor = new Color(0.5f, 0.5f, 0.5f);
            utility.lights[0].intensity = 1.2f;
            utility.lights[0].transform.rotation = Quaternion.Euler(40, 30, 0);
            utility.lights[1].intensity = 0.8f;
            utility.lights[1].transform.rotation = Quaternion.Euler(30, 210, 0);
            utility.BeginStaticPreview(new Rect(0, 0, 640, 640));
            utility.camera.Render();
            var image = utility.EndStaticPreview();
            File.WriteAllBytes(path, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }
        finally
        {
            utility.Cleanup();
            UnityEngine.Object.DestroyImmediate(material);
        }
    }

    /// <summary>Create new resource folders through AssetDatabase.</summary>
    /// <param name="path">Target folder under Assets.</param>
    private static void CreateFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        CreateFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
