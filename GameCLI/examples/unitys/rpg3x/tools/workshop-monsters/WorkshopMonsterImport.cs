using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Avatar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Import the reviewed workshop FBX packages through Unity's model pipeline.
/// </summary>
[InitializeOnLoad]
public static class WorkshopMonsterImport
{
    /// <summary>Creature source packages outside the client.</summary>
    private const string source = "../art/MonsterWorkshop/Monsters/";

    /// <summary>Combat and appearance packages.</summary>
    private const string root = "Assets/Data/Monsters/";

    /// <summary>Explicit authoring request, ignored in play mode.</summary>
    private const string marker = "Library/WorkshopMonsterImport.request";

    /// <summary>One JSON result per invocation.</summary>
    private const string report = "Library/WorkshopMonsterImport.json";

    /// <summary>Attach the request poller once per domain.</summary>
    static WorkshopMonsterImport()
    {
        EditorApplication.update += Check;
    }

    /// <summary>Process only an explicit request from this project.</summary>
    private static void Check()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            EditorApplication.isUpdating || !File.Exists(marker))
            return;

        var request = File.ReadAllText(marker).Trim();
        File.Delete(marker);

        var result = new JObject();
        var rows = new JArray();
        result["rows"] = rows;

        try
        {
            if (request == "remove")
            {
                AssetDatabase.DeleteAsset("Assets/Editor/WorkshopMonsterImport.cs");
                result["removed"] = true;
            }
            else
            {
                var library = JArray.Parse(File.ReadAllText("../tools/workshop-monsters/roster.json"));
                var roster = library.Where(row => request == "all" || request.Split(' ').Contains((string)row["name"])).ToArray();
                if (roster.Length == 0 || library.Count != 30)
                    throw new InvalidDataException("Invalid roster or selection");

                foreach (var row in roster)
                {
                    var name = (string)row["name"];
                    Copy(name + "/" + name + ".fbx");

                    foreach (var clip in Manifest(name)["animations"])
                        Copy(name + "/" + (string)clip["file"]);
                }

                Copy("Shared/Texture/WorkshopPalette.png");
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                var material = Palette();

                foreach (var row in roster)
                {
                    var name = (string)row["name"];
                    var path = root + name + "/" + name;
                    var config = Manifest(name);
                    var model = ImportRig(path);
                    var clips = ImportClips(name, model.GetComponent<Animator>().avatar, config);
                    var controller = Override(path, clips);
                    rows.Add(CreatePrefab(row, path, model, material, controller, clips));
                }

                AssetDatabase.SaveAssets();
            }

            result["ok"] = true;
        }
        catch (Exception error)
        {
            result["error"] = error.ToString();
            Debug.LogException(error);
        }

        File.WriteAllText(report, result.ToString());
    }

    /// <summary>Read the Blender animation and mesh metadata.</summary>
    private static JObject Manifest(string name)
    {
        return JObject.Parse(File.ReadAllText(source + name + "/manifest.json"));
    }

    /// <summary>Stage the reviewed FBX or shared texture without replacing Unity metadata.</summary>
    private static void Copy(string relative)
    {
        var path = root + relative;
        Directory.CreateDirectory(Path.GetDirectoryName(path));

        if (!File.Exists(path) || !File.ReadAllBytes(source + relative).SequenceEqual(File.ReadAllBytes(path)))
            File.Copy(source + relative, path, true);
    }

    /// <summary>Keep the small palette lossless and use the same texture for normal and dissolve rendering.</summary>
    private static Material Palette()
    {
        const string image = root + "Shared/Texture/WorkshopPalette.png";
        const string path = root + "Shared/Materials/WorkshopPalette.mat";

        var importer = (TextureImporter)AssetImporter.GetAtPath(image);
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(image);
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_BaseMap", texture);
        material.SetTexture("_MainTex", texture);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", 0.08f);
        EditorUtility.SetDirty(material);

        return material;
    }

    /// <summary>Apply identical node paths and axes to the skin and the animation-only FBXs.</summary>
    private static ModelImporter Importer(string path)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importBlendShapes = false;
        importer.preserveHierarchy = true;
        importer.optimizeGameObjects = false;
        importer.weldVertices = false;
        importer.importTangents = ModelImporterTangents.None;
        importer.importNormals = ModelImporterNormals.Import;
        importer.isReadable = false;
        importer.animationCompression = ModelImporterAnimationCompression.Off;

        return importer;
    }

    /// <summary>Use the actual creature skeleton rather than a humanoid rig.</summary>
    private static GameObject ImportRig(string path)
    {
        var importer = Importer(path + ".fbx");
        importer.sourceAvatar = null;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = false;
        importer.SaveAndReimport();

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path + ".fbx");
        var animator = model.GetComponent<Animator>();
        if (!animator || !animator.avatar || !animator.avatar.isValid || animator.avatar.isHuman)
            throw new InvalidDataException("Invalid creature avatar " + path);

        return model;
    }

    /// <summary>Import the eight native motions and the common hit recovery gate.</summary>
    private static Dictionary<string, AnimationClip> ImportClips(string name, Avatar avatar, JObject manifest)
    {
        var clips = new Dictionary<string, AnimationClip>();
        foreach (var entry in manifest["animations"])
        {
            var path = root + name + "/" + (string)entry["file"];
            var motion = (string)entry["name"];
            var importer = Importer(path);
            importer.importAnimation = true;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = avatar;

            var clip = importer.defaultClipAnimations.Single();
            clip.name = motion;
            clip.loopTime = (bool)entry["loop"];
            clip.loopPose = false;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = true;
            clip.events = motion == "GetHit"
                ? new[] { AttackWindow(false), AttackWindow(true) }
                : Array.Empty<AnimationEvent>();
            importer.clipAnimations = new[] { clip };
            importer.SaveAndReimport();

            var asset = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(item => item.name == motion);
            float duration = ((int)entry["frames"][1] - (int)entry["frames"][0]) / (float)manifest["fps"];
            if (Mathf.Abs(asset.length - duration) > 0.001f || asset.isLooping != clip.loopTime)
                throw new InvalidDataException(path + " length " + asset.length + " expected " + duration);

            clips.Add(motion, asset);
        }

        return clips;
    }

    /// <summary>FBX events use normalized time.</summary>
    private static AnimationEvent AttackWindow(bool open)
    {
        return new AnimationEvent
        {
            time = open ? 0.8f : 0f,
            functionName = "AttackWindow",
            intParameter = open ? 1 : 0,
            messageOptions = SendMessageOptions.DontRequireReceiver
        };
    }

    /// <summary>Resolve every base motion so a creature cannot sample an unrelated hero animation.</summary>
    private static AnimatorOverrideController Override(string path, Dictionary<string, AnimationClip> clips)
    {
        var file = path + ".OverrideController";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(file);
        if (!controller)
        {
            var original = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Data/Art/Controller/ACHero.controller");
            controller = new AnimatorOverrideController(original);
            AssetDatabase.CreateAsset(controller, file);
        }

        var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        controller.GetOverrides(pairs);

        for (int i = 0; i < pairs.Count; i++)
        {
            var key = pairs[i].Key;
            var state = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(key)).Split('@').Last();
            var motion = state switch
            {
                "Attack1" => "Attack01",
                "Attack2" => "Attack02",
                "Run" or "Charge" or "Dash" => "Run",
                "Walk" or "WalkBack" => "Walk",
                "Dead" => "Die",
                "Hit" or "HeavyHit" or "BlockHit" => "GetHit",
                "Victory" => "Victory",
                _ => "Idle"
            };

            pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(key, clips[motion]);
        }

        controller.ApplyOverrides(pairs);
        EditorUtility.SetDirty(controller);

        return controller;
    }

    /// <summary>Bind the combat effect points to the existing named joints.</summary>
    private static void BindPoints(XAvatarActor avatar, Dictionary<string, Transform> bones)
    {
        var origin = avatar.transform;
        var chest = bones["Body"];
        var head = bones["Head"];

        Transform Point(string side, params string[] names)
        {
            foreach (var name in names)
            {
                if (bones.TryGetValue(name + side, out var joint))
                    return joint;
            }

            return chest;
        }

        var right = Point(".R", "Hand", "Claw", "FrontShin", "FrontLeg", "Wing", "Leg1");
        var left = Point(".L", "Hand", "Claw", "FrontShin", "FrontLeg", "Wing", "Leg1");
        var rightFoot = Point(".R", "RearShin", "RearLeg", "Leg4", "Leg3", "Leg1");
        var leftFoot = Point(".L", "RearShin", "RearLeg", "Leg4", "Leg3", "Leg1");

        avatar.AddBoneNogPoint("0", origin);
        avatar.AddBoneNogPoint("1", right);
        avatar.AddBoneNogPoint("2", left);
        avatar.AddBoneNogPoint("3", chest);
        avatar.AddBoneNogPoint("4", rightFoot);
        avatar.AddBoneNogPoint("5", leftFoot);
        avatar.AddBoneNogPoint("6", origin);
        avatar.AddBoneNogPoint("7", head);
        avatar.AddBoneNogPoint("8", chest);
        avatar.AddBoneNogPoint("9", right);
        avatar.AddBoneNogPoint("10", left);
        avatar.AddBoneNogPoint("11", rightFoot);
        avatar.AddBoneNogPoint("12", leftFoot);
        avatar.AddBoneNogPoint("26", chest);
        avatar.AddBoneNogPoint("40", left);
        avatar.AddBoneNogPoint("41", right);
        avatar.AddBoneNogPoint("43", bones.TryGetValue("Jaw", out var jaw) ? jaw : head);
    }

    /// <summary>Measure the vertex positions in the gameplay root's space, including FBX unit conversion.</summary>
    private static Vector3[] Bake(SkinnedMeshRenderer skin, Mesh mesh, Transform rootTransform)
    {
        skin.BakeMesh(mesh);
        // Unity's one-argument bake includes the renderer scale in its output.
        var matrix = rootTransform.worldToLocalMatrix *
            Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);

        return mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();
    }

    /// <summary>Prepare separate standard appearance and normalized combat prefabs without editing the active scene.</summary>
    private static JObject CreatePrefab(JToken row, string path, GameObject model, Material material,
        AnimatorOverrideController controller, Dictionary<string, AnimationClip> clips)
    {
        var name = (string)row["name"];
        var preview = EditorSceneManager.NewPreviewScene();
        var mesh = new Mesh();

        try
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, preview);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            var animator = instance.GetComponent<Animator>();
            animator.applyRootMotion = false;
            var skin = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
            skin.sharedMaterials = new[] { material };
            skin.quality = SkinQuality.Bone1;
            skin.updateWhenOffscreen = false;

            var nodes = instance.GetComponentsInChildren<Transform>(true);
            var bones = nodes.Where(node => node != instance.transform && node != skin.transform)
                .ToDictionary(node => node.name);
            if (bones["Head"].position.z < bones["Body"].position.z)
                instance.transform.Rotate(Vector3.up, 180f, Space.World);

            var actor = new GameObject(name);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(actor, preview);
            var reference = Bake(skin, mesh, actor.transform);
            var height = reference.Max(p => p.y) - reference.Min(p => p.y);
            var triangles = skin.sharedMesh.GetIndexCount(0) / 3;
            if (triangles != 2000 || height <= 0 || bones["Head"].position.z <= bones["Body"].position.z)
                throw new InvalidDataException("Invalid geometry or facing " + name);

            var folder = root + name + "/Prefabs";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder(root + name, "Prefabs");

            instance.name = name + " Standard";
            PrefabUtility.SaveAsPrefabAsset(instance, folder + "/" + instance.name + ".prefab", out var appearanceSaved);
            if (!appearanceSaved)
                throw new IOException("Cannot save appearance " + path);

            instance.name = "Model";
            instance.transform.SetParent(actor.transform, false);
            instance.transform.localScale *= 1.7f / height;
            animator.runtimeAnimatorController = controller;

            var avatar = actor.AddComponent<XAvatarActor>();
            avatar.cid = (int)row["id"];
            avatar.radius = (float)row["radius"];
            BindPoints(avatar, bones);

            var poses = new JObject();
            var locals = nodes.Select(t => (node: t, position: t.localPosition, rotation: t.localRotation, size: t.localScale)).ToArray();
            var bounds = skin.localBounds;
            var center = skin.rootBone ? skin.rootBone : skin.transform;
            foreach (var pair in clips)
            {
                var clip = pair.Value;
                var movement = 0f;
                Vector3[] start = null;
                for (int i = 0; i <= 8; i++)
                {
                    clip.SampleAnimation(instance, clip.length * i / 8f);
                    var vertices = Bake(skin, mesh, actor.transform);
                    start ??= vertices;
                    for (int j = 0; j < vertices.Length; j++)
                        movement = Mathf.Max(movement, Vector3.Distance(start[j], vertices[j]));

                    foreach (var vertex in vertices)
                        bounds.Encapsulate(center.InverseTransformPoint(actor.transform.TransformPoint(vertex)));
                }

                if (movement < 0.001f || float.IsNaN(movement) || float.IsInfinity(movement))
                    throw new InvalidDataException("No animated vertices " + name + "/" + pair.Key);

                poses[pair.Key] = movement;
            }

            foreach (var part in locals)
            {
                part.node.localPosition = part.position;
                part.node.localRotation = part.rotation;
                part.node.localScale = part.size;
            }

            bounds.Expand(bounds.size * 0.08f);
            skin.localBounds = bounds;
            PrefabUtility.SaveAsPrefabAsset(actor, path + ".prefab", out var saved);
            if (!saved)
                throw new IOException("Cannot save combat prefab " + path);

            return new JObject
            {
                ["name"] = name,
                ["id"] = avatar.cid,
                ["triangles"] = triangles,
                ["height"] = height,
                ["headZ"] = bones["Head"].position.z - bones["Body"].position.z,
                ["muzzle"] = avatar.GetBoneNogPoint("43").name,
                ["motion"] = poses,
                ["slots"] = new JArray(controller.animationClips.Select(item => item.name).Distinct())
            };
        }
        finally
        {
            Object.DestroyImmediate(mesh);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }
}

