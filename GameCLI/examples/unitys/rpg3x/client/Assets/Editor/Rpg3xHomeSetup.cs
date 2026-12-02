using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Authors the Home camera without rebuilding or moving the approved world geometry.</summary>
[InitializeOnLoad]
public static class Rpg3xHomeSetup
{
    /// <summary>Register an explicit one-shot authoring request.</summary>
    static Rpg3xHomeSetup()
    {
        EditorApplication.update += ProcessRequest;
    }

    /// <summary>Configure the Home camera and select App as the normal Play Mode entry.</summary>
    [MenuItem("Rpg3x/Configure Home Camera")]
    public static void Configure()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Home camera authoring requires Edit Mode.");

        for (int index = 0; index < SceneManager.sceneCount; index++)
        {
            if (SceneManager.GetSceneAt(index).isDirty)
                throw new InvalidOperationException("Save modified scenes before configuring the Home camera.");
        }

        string homePath = AssetDatabase.GUIDToAssetPath("bd8972bd7cfcc5c4889665dacf3913a0");
        Scene scene = EditorSceneManager.OpenScene(homePath, OpenSceneMode.Single);
        Camera camera = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Camera>(true)).Single();
        ConfigureCamera(camera);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        string appPath = AssetDatabase.GUIDToAssetPath("9cc22a46d753150469d6fd31221de411");
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(appPath, true),
            new EditorBuildSettingsScene(homePath, true)
        };
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(appPath);
        EditorSceneManager.OpenScene(appPath, OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("../runs/20261201-home-entry");
        File.WriteAllText("../runs/20261201-home-entry/camera-setup.json",
            "{\"configured\":true,\"pitch\":35,\"yaw\":-135,\"fov\":25,\"sourceDistance\":145.9}");
    }

    /// <summary>Apply the measured source camera to an authored or rebuilt Home scene.</summary>
    /// <param name="camera">The scene camera to configure.</param>
    public static void ConfigureCamera(Camera camera)
    {
        HomeCamera controller = camera.GetComponent<HomeCamera>();
        if (!controller)
            controller = camera.gameObject.AddComponent<HomeCamera>();

        controller.ResetView();
        camera.nearClipPlane = 0.3f;
        camera.farClipPlane = 200f;
        camera.allowHDR = false;
        camera.backgroundColor = new Color(0.07547f, 0.07547f, 0.07547f, 1f);
        AudioListener listener = camera.GetComponent<AudioListener>();
        if (listener)
            listener.enabled = false;
    }

    /// <summary>Consume a request only after imports and compilation have finished.</summary>
    private static void ProcessRequest()
    {
        string request = "Library/Rpg3xHomeCamera.request";
        if (!File.Exists(request))
            return;

        if (EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        File.Delete(request);
        Configure();
    }
}
