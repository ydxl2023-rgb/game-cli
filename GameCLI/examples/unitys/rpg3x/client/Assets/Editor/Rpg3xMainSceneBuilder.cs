using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>Imports the approved Blender export and assembles an independent world scene.</summary>
[InitializeOnLoad]
public static class Rpg3xMainSceneBuilder
{
    /// <summary>Scene asset authored by this importer.</summary>
    private const string scenePath = "Assets/Scenes/Home.unity";

    /// <summary>Export root containing FBX assets and the measured layout.</summary>
    private const string modelRoot = "Assets/Models/Miniwow";

    /// <summary>Register a one-shot editor request without changing normal startup.</summary>
    static Rpg3xMainSceneBuilder()
    {
        EditorApplication.delayCall += SynchronizeBuildScene;
        EditorApplication.delayCall += ProcessRequest;
    }

    /// <summary>Create or explicitly rebuild the world scene from exported source measurements.</summary>
    [MenuItem("Rpg3x/Build Home Scene From Blender")]
    public static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/Data/Terrain/HomeTerrain.asset"))
            throw new InvalidOperationException(
                "Home uses Unity Terrain. Edit Home directly or use Rpg3x/Home/Rebuild Navigation.");

        JObject identity = JObject.Parse(File.ReadAllText("ProjectSettings/GameCLIProject.json"));
        if ((string)identity["unityProjectId"] != "f07967e6-d02e-446b-a1da-374ec97b101c")
            throw new InvalidOperationException("Unexpected Unity project identity.");
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("World authoring requires Edit Mode.");
        for (int index = 0; index < SceneManager.sceneCount; index++)
        {
            if (SceneManager.GetSceneAt(index).isDirty)
                throw new InvalidOperationException("Save the modified scene before rebuilding Main.");
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        JObject layout = JObject.Parse(File.ReadAllText(modelRoot + "/scene-layout.json"));
        Dictionary<string, Material> materials = CreateMaterials((JArray)layout["materials"]);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject world = new GameObject("MainWorld");
        Dictionary<string, Transform> groups = new Dictionary<string, Transform>();
        JArray checks = new JArray();
        float maxBoundsError = 0f;
        foreach (JObject record in (JArray)layout["models"])
        {
            string path = (string)record["file"];
            ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = false;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            GameObject imported = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            foreach (Renderer renderer in imported.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material original in renderer.sharedMaterials)
                {
                    string key = Regex.Replace(original.name, @"\.\d+$", "");
                    if (!materials.TryGetValue(key, out Material replacement))
                        throw new InvalidOperationException("Unmapped FBX material: " + original.name);
                    importer.AddRemap(
                        new AssetImporter.SourceAssetIdentifier(typeof(Material), original.name), replacement);
                }
            }
            importer.SaveAndReimport();
            imported = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(imported, scene);
            instance.name = (string)record["name"];
            string category = (string)record["category"];
            if (!groups.TryGetValue(category, out Transform group))
            {
                group = new GameObject(category).transform;
                group.SetParent(world.transform, false);
                groups.Add(category, group);
            }
            instance.transform.SetParent(group, false);
            instance.transform.position = ReadVector(record["position"]);
            Quaternion importedRotation = instance.transform.rotation;
            Vector3 expectedMin = ReadVector(record["min"]);
            Vector3 expectedMax = ReadVector(record["max"]);
            float normalError = BoundsError(instance, expectedMin, expectedMax);
            instance.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * importedRotation;
            float rotatedError = BoundsError(instance, expectedMin, expectedMax);
            if (normalError < rotatedError)
                instance.transform.rotation = importedRotation;
            float error = Mathf.Min(normalError, rotatedError);
            maxBoundsError = Mathf.Max(maxBoundsError, error);
            if (error > 0.005f)
                throw new InvalidOperationException("FBX transform mismatch: " + instance.name + " error=" + error);
            checks.Add(new JObject { ["model"] = path, ["boundsError"] = error });
        }

        CreateCamera((JObject)layout["camera"]);
        GameObject sunObject = new GameObject("Sun", typeof(Light));
        Light sun = sunObject.GetComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.2f;
        sun.color = new Color(1f, 0.95f, 0.87f);
        sun.shadows = LightShadows.Soft;
        sunObject.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.52f, 0.57f, 0.64f);
        RenderSettings.fog = false;
        GameObject spawn = new GameObject("PlayerSpawn");
        spawn.transform.position = new Vector3(-23.907209f, 0.1613922f, 14.11279f);
        EditorSceneManager.SaveScene(scene, scenePath);
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(item => item.path == scenePath))
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        string run = "../runs/20261201-main-scene";
        Directory.CreateDirectory(run);

        JObject result = new JObject
        {
            ["scene"] = scenePath,
            ["fbxCount"] = checks.Count,
            ["materialCount"] = materials.Count,
            ["maxWorldBoundsError"] = maxBoundsError,
            ["models"] = checks,
            ["scope"] = "Visual world scene only; existing App/Login entry is preserved.",
            ["navigation"] = "No new navigation bake or decorative obstacle colliders."
        };

        File.WriteAllText(run + "/unity-import-report.json", result.ToString());
        Debug.Log("Main scene created: " + checks.Count + " independent FBX instances.");
    }

    /// <summary>Refresh shared surface assets without recreating the scene or its instances.</summary>
    [MenuItem("Rpg3x/Refresh Home Scene Materials")]
    public static void RefreshMaterials()
    {
        JObject layout = JObject.Parse(File.ReadAllText(modelRoot + "/scene-layout.json"));
        CreateMaterials((JArray)layout["materials"]);
        AssetDatabase.SaveAssets();
    }

    /// <summary>Capture the main camera at an exact delivery resolution during runtime verification.</summary>
    /// <param name="width">Output pixel width.</param>
    /// <param name="height">Output pixel height.</param>
    /// <param name="name">Evidence image filename without its extension.</param>
    public static void CapturePreview(int width, int height, string name)
    {
        Camera camera = Camera.main;
        RenderTexture target = new RenderTexture(width, height, 24);
        RenderTexture previous = RenderTexture.active;
        RenderTexture previousTarget = camera.targetTexture;
        float previousSize = camera.orthographicSize;
        Texture2D image = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            camera.orthographicSize = 42.5f / ((float)width / height);
            camera.targetTexture = target;

            UniversalRenderPipeline.SingleCameraRequest request = new UniversalRenderPipeline.SingleCameraRequest
            {
                destination = target
            };

            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes("../runs/20261201-main-scene/" + Path.GetFileName(name) + ".png", image.EncodeToPNG());
        }
        finally
        {
            camera.orthographicSize = previousSize;
            camera.targetTexture = previousTarget;
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(image);
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    /// <summary>Keep an existing build entry attached to the authored scene after an asset rename.</summary>
    private static void SynchronizeBuildScene()
    {
        string guid = AssetDatabase.AssetPathToGUID(scenePath);
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        bool changed = false;
        foreach (EditorBuildSettingsScene scene in scenes)
        {
            if (!string.IsNullOrEmpty(guid) && scene.guid.ToString() == guid && scene.path != scenePath)
            {
                scene.path = scenePath;
                changed = true;
            }
        }
        if (changed)
            EditorBuildSettings.scenes = scenes;
    }

    /// <summary>Consume only an explicitly created local build request.</summary>
    private static void ProcessRequest()
    {
        string request = "Library/MiniwowScene.request";
        if (!File.Exists(request))
            return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += ProcessRequest;

            return;
        }
        File.Delete(request);
        try
        {
            Build();
        }
        catch (Exception exception)
        {
            Directory.CreateDirectory("../runs/20261201-main-scene");
            File.WriteAllText("../runs/20261201-main-scene/failure.txt", exception.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Create shared URP materials with explicit surface and texture settings.</summary>
    /// <param name="definitions">Materials measured in the Blender export.</param>
    /// <returns>The source-name material lookup.</returns>
    private static Dictionary<string, Material> CreateMaterials(JArray definitions)
    {
        string folder = modelRoot + "/Materials";
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Dictionary<string, Material> result = new Dictionary<string, Material>();
        foreach (JObject definition in definitions)
        {
            string name = (string)definition["name"];
            bool unlit = (bool)definition["unlit"];
            Shader shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("Required URP shader is unavailable.");
            string path = folder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            JArray rgba = (JArray)definition["color"];
            Color color = new Color((float)rgba[0], (float)rgba[1], (float)rgba[2], (float)rgba[3]);
            material.SetColor("_BaseColor", unlit ? Color.white : color.gamma);
            material.SetFloat("_Cull", (float)CullMode.Off);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", 1f - (float)definition["roughness"]);
            string texture = (string)definition["texture"];
            if (!string.IsNullOrEmpty(texture))
            {
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", 0.5f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.SetOverrideTag("RenderType", "TransparentCutout");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(material);
            result.Add(name, material);
        }

        return result;
    }

    /// <summary>Restore the gameplay camera when explicitly rebuilding the world.</summary>
    /// <param name="definition">Measured Blender camera basis and framing.</param>
    private static void CreateCamera(JObject definition)
    {
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        Rpg3xHomeSetup.ConfigureCamera(camera);
    }

    /// <summary>Read an explicit Unity-coordinate vector from the export.</summary>
    /// <param name="value">Three coordinate values.</param>
    /// <returns>The converted vector.</returns>
    private static Vector3 ReadVector(JToken value)
    {
        return new Vector3((float)value[0], (float)value[1], (float)value[2]);
    }

    /// <summary>Compare the instantiated mesh envelope against the approved Blender envelope.</summary>
    /// <param name="instance">Imported model instance.</param>
    /// <param name="expectedMin">Expected world minimum.</param>
    /// <param name="expectedMax">Expected world maximum.</param>
    /// <returns>The largest coordinate error.</returns>
    private static float BoundsError(GameObject instance, Vector3 expectedMin, Vector3 expectedMax)
    {
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        Vector3 minError = bounds.min - expectedMin;
        Vector3 maxError = bounds.max - expectedMax;

        return Mathf.Max(Mathf.Abs(minError.x), Mathf.Abs(minError.y), Mathf.Abs(minError.z),
            Mathf.Abs(maxError.x), Mathf.Abs(maxError.y), Mathf.Abs(maxError.z));
    }
}
