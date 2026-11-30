using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Restores the source campfire particles through native editor serialization.</summary>
[InitializeOnLoad]
public static class MiniwowCampfireSetup
{
    /// <summary>Explicit request for restoring the campfire.</summary>
    private const string request = "../tools/campfire/install.request";

    /// <summary>Product-owned campfire assets.</summary>
    private const string folder = "Assets/Data/Scenes/Home/Campfire";

    /// <summary>Registers the edit-time restoration worker.</summary>
    static MiniwowCampfireSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Restores only the missing effects under the existing source scene anchor.</summary>
    public static void Install()
    {
        var configuration = JsonConvert.DeserializeObject<Config.SceneConfig>(
            File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"));
        string path = configuration.data[Config.Excel.SCENE_HOME].Path;
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        try
        {
            var anchor = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Single(node => node.name == "e_scene_gouhuo_1");
            var source = JObject.Parse(File.ReadAllText("../tools/campfire/source.json"));
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            foreach (var node in source["nodes"])
                RestoreNode(anchor, node);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText("../tools/campfire/result.json", Inspect(anchor));
            Capture(anchor);
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Reports imported values and live emission without changing gameplay state.</summary>
    /// <returns>The current campfire particle state.</returns>
    public static string Inspect()
    {
        var anchor = GameObject.Find("e_scene_gouhuo_1").transform;

        return Inspect(anchor);
    }

    /// <summary>Renders the installed effect with the scene camera without moving actors.</summary>
    /// <param name="anchor">Installed campfire anchor.</param>
    private static void Capture(Transform anchor)
    {
        var camera = anchor.gameObject.scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<HomeSceneCamera>(true))
            .Single().GetComponent<Camera>();
        Vector3 position = camera.transform.position;
        var priorTarget = camera.targetTexture;
        var priorActive = RenderTexture.active;
        var target = new RenderTexture(1080, 1920, 24);
        var image = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
        try
        {
            foreach (var particles in anchor.GetComponentsInChildren<ParticleSystem>())
                particles.Simulate(2.5f, false, true);

            float depth = camera.WorldToViewportPoint(anchor.position).z;
            Vector3 center = camera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, depth));
            camera.transform.position += anchor.position - center;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0f, 0f, 1080f, 1920f), 0, 0);
            image.Apply();
            File.WriteAllBytes("../tools/campfire/native-preview.png", image.EncodeToPNG());
        }
        finally
        {
            camera.transform.position = position;
            camera.targetTexture = priorTarget;
            RenderTexture.active = priorActive;
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    /// <summary>Processes an explicit request outside Play mode.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        File.Delete(request);
        try
        {
            Install();
        }
        catch (Exception exception)
        {
            File.WriteAllText("../tools/campfire/result.json", exception.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Restores source transforms and all serialized particle modules.</summary>
    /// <param name="anchor">Existing source campfire anchor.</param>
    /// <param name="node">Recovered particle and material evidence.</param>
    private static void RestoreNode(Transform anchor, JToken node)
    {
        string name = (string)node["name"];
        var child = anchor.Find(name);
        if (!child)
        {
            child = new GameObject(name).transform;
            child.SetParent(anchor, false);
        }

        var transform = node["transform"];
        child.localPosition = transform["m_LocalPosition"].ToObject<Vector3>();
        child.localRotation = transform["m_LocalRotation"].ToObject<Quaternion>();
        child.localScale = transform["m_LocalScale"].ToObject<Vector3>();
        var particles = child.GetComponent<ParticleSystem>();
        if (!particles)
            particles = child.gameObject.AddComponent<ParticleSystem>();

        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        RestoreParticles(particles, node["particles"]);
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = ImportMaterial(node);
        renderer.alignment = (ParticleSystemRenderSpace)(int)node["renderer"]["m_RenderAlignment"];
        renderer.maxParticleSize = (float)node["renderer"]["m_MaxParticleSize"];
        renderer.sortingOrder = (int)node["renderer"]["m_SortingOrder"];
    }

    /// <summary>Maps the source particle modules to the current native particle API.</summary>
    /// <param name="particles">Owned particle component.</param>
    /// <param name="data">Source serialized modules.</param>
    private static void RestoreParticles(ParticleSystem particles, JToken data)
    {
        var initial = data["InitialModule"];
        var main = particles.main;
        main.duration = (float)data["lengthInSec"];
        main.loop = (bool)data["looping"];
        main.prewarm = (bool)data["prewarm"];
        main.playOnAwake = (bool)data["playOnAwake"];
        main.simulationSpace = (int)data["moveWithTransform"] == 1
            ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
        main.scalingMode = (ParticleSystemScalingMode)(int)data["scalingMode"];
        main.startLifetime = Curve(initial["startLifetime"]);
        main.startSpeed = Curve(initial["startSpeed"]);
        main.startSize3D = (bool)initial["size3D"];
        main.startSizeX = Curve(initial["startSize"]);
        main.startSizeY = Curve(initial["startSizeY"]);
        main.startSizeZ = Curve(initial["startSizeZ"]);
        main.startRotation = Curve(initial["startRotation"]);
        main.startColor = initial["startColor"]["maxColor"].ToObject<Color>();
        main.gravityModifier = Curve(initial["gravityModifier"]);
        main.maxParticles = (int)initial["maxNumParticles"];
        var shape = particles.shape;
        shape.enabled = (bool)data["ShapeModule"]["enabled"];
        var emission = particles.emission;
        emission.enabled = (bool)data["EmissionModule"]["enabled"];
        emission.rateOverTime = Curve(data["EmissionModule"]["rateOverTime"]);
        emission.SetBursts(data["EmissionModule"]["m_Bursts"].Select(burst =>
            new ParticleSystem.Burst((float)burst["time"], Curve(burst["countCurve"]),
                (int)burst["cycleCount"], (float)burst["repeatInterval"])).ToArray());
        var sheet = particles.textureSheetAnimation;
        sheet.enabled = (bool)data["UVModule"]["enabled"];
        sheet.numTilesX = (int)data["UVModule"]["tilesX"];
        sheet.numTilesY = (int)data["UVModule"]["tilesY"];
        sheet.frameOverTime = Curve(data["UVModule"]["frameOverTime"]);
        sheet.cycleCount = (int)data["UVModule"]["cycles"];
        var size = particles.sizeOverLifetime;
        size.enabled = (bool)data["SizeModule"]["enabled"];
        if (size.enabled)
            size.size = Curve(data["SizeModule"]["curve"]);

        var rotation = particles.rotationOverLifetime;
        rotation.enabled = (bool)data["RotationModule"]["enabled"];
        if (rotation.enabled)
            rotation.z = Curve(data["RotationModule"]["curve"]);

        var color = particles.colorOverLifetime;
        color.enabled = (bool)data["ColorModule"]["enabled"];
        if (color.enabled)
        {
            var source = data["ColorModule"]["gradient"]["maxGradient"];
            var colors = Enumerable.Range(0, (int)source["m_NumColorKeys"])
                .Select(index => new GradientColorKey(source["key" + index].ToObject<Color>(),
                    (float)source["ctime" + index] / 65535f)).ToArray();
            var alphas = Enumerable.Range(0, (int)source["m_NumAlphaKeys"])
                .Select(index => new GradientAlphaKey((float)source["key" + index]["a"],
                    (float)source["atime" + index] / 65535f)).ToArray();
            var gradient = new Gradient();
            gradient.SetKeys(colors, alphas);
            color.color = gradient;
        }
    }

    /// <summary>Preserves source constants, ranges and authored curve tangents.</summary>
    /// <param name="source">Original serialized curve.</param>
    /// <returns>The equivalent native curve.</returns>
    private static ParticleSystem.MinMaxCurve Curve(JToken source)
    {
        switch ((int)source["minMaxState"])
        {
            case 0:
                return new ParticleSystem.MinMaxCurve((float)source["scalar"]);
            case 3:
                return new ParticleSystem.MinMaxCurve((float)source["minScalar"], (float)source["scalar"]);
            case 1:
                var keys = source["maxCurve"]["m_Curve"].Select(key =>
                    new Keyframe((float)key["time"], (float)key["value"],
                        (float)key["inSlope"], (float)key["outSlope"],
                        (float)key["inWeight"], (float)key["outWeight"]) {
                        weightedMode = (WeightedMode)(int)key["weightedMode"]
                    }).ToArray();

                return new ParticleSystem.MinMaxCurve((float)source["scalar"], new AnimationCurve(keys));
            default:
                throw new InvalidDataException("Unsupported source particle curve: " + source["minMaxState"]);
        }
    }

    /// <summary>Imports original texture pixels and the source alpha blend settings.</summary>
    /// <param name="node">Recovered particle material evidence.</param>
    /// <returns>The product-owned compatible material.</returns>
    private static Material ImportMaterial(JToken node)
    {
        string texturePath = folder + "/" + Path.GetFileName((string)node["texture"]);
        File.Copy("../" + (string)node["texture"], texturePath, true);
        AssetDatabase.ImportAsset(texturePath);
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.textureType = TextureImporterType.Default;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        string materialPath = folder + "/" + (string)node["name"] + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (!material)
        {
            material = new Material(Shader.Find("Miniwow/RecoveredScene"));
            AssetDatabase.CreateAsset(material, materialPath);
        }

        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        material.color = node["color"].ToObject<Color>();
        material.SetFloat("_SrcBlend", (float)node["floats"]["_BlendModeSrc"]);
        material.SetFloat("_DstBlend", (float)node["floats"]["_BlendModeDst"]);
        material.SetFloat("_ZWrite", (float)node["floats"]["_ZWriteMode"]);
        material.SetFloat("_Cull", (float)node["floats"]["_CullMode"]);
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(material);

        return material;
    }

    /// <summary>Reports the native particle modules for verification.</summary>
    /// <param name="anchor">Recovered campfire scene anchor.</param>
    /// <returns>Serialized native particle evidence.</returns>
    private static string Inspect(Transform anchor)
    {
        var effects = anchor.GetComponentsInChildren<ParticleSystem>(true).Select(particles => new {
            name = particles.name,
            active = particles.gameObject.activeInHierarchy,
            playing = particles.isPlaying,
            count = particles.particleCount,
            loop = particles.main.loop,
            lifetime = particles.main.startLifetime.constantMax,
            size = particles.main.startSizeX.constantMax,
            height = particles.main.startSizeY.constantMax,
            emission = particles.emission.rateOverTime.constant,
            tiles = new[] { particles.textureSheetAnimation.numTilesX, particles.textureSheetAnimation.numTilesY }
        });

        return JsonConvert.SerializeObject(effects, Formatting.Indented);
    }
}
