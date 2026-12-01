using System;
using System.IO;
using System.Reflection;
using Oathx.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Installs the frozen Studio delivery through controlled Unity asset operations.</summary>
public static class Rpg3xIntegration
{
    /// <summary>Schedule the file installation after leaving Play Mode.</summary>
    public static void QueueInstall()
    {
        EditorApplication.playModeStateChanged += OnInstallModeChanged;
        EditorApplication.isPlaying = false;
    }

    /// <summary>Schedule scene integration after leaving Play Mode.</summary>
    public static void QueueConfigure()
    {
        EditorApplication.playModeStateChanged += OnConfigureModeChanged;
        EditorApplication.isPlaying = false;
    }

    /// <summary>Import paired source assets and generated configuration in one transaction.</summary>
    public static void InstallFiles()
    {
        VerifyIdentity();
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string run = Path.GetFullPath(Path.Combine(project, "../runs/20261201-launch-login"));
        AssetDatabase.StartAssetEditing();
        try
        {
            CopyTree(Path.Combine(run, "stage/Assets"), Application.dataPath);
            CopyTree(Path.Combine(run, "materials/unity/Assets"), Application.dataPath);
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        // The main page is generated from the project design, not the archived source prefab.
        AssetDatabase.DeleteAsset("Assets/Data/Widgets/SVLogin/SVLogin.prefab");
        AssetDatabase.Refresh();
        Debug.Log("Rpg3x Studio delivery files installed.");
    }

    /// <summary>Connect the generated Launch to the existing application entry.</summary>
    public static void Configure()
    {
        VerifyIdentity();
        EditorSceneManager.OpenScene("Assets/Scenes/App.unity");
        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name == "Launch" || root.name == "Login")
                UnityEngine.Object.DestroyImmediate(root);
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Launch/Launch.prefab");
        var launch = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var app = UnityEngine.Object.FindObjectOfType<XApp>();
        var serialized = new SerializedObject(app);
        serialized.FindProperty("launcher").objectReferenceValue = launch.GetComponent<XLauncher>();
        serialized.ApplyModifiedPropertiesWithoutUndo();

        foreach (var scaler in UnityEngine.Object.FindObjectsOfType<CanvasScaler>(true))
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
        }

        var config = AssetDatabase.LoadAssetAtPath<XAppConfigure>("Assets/Resources/XAppConfigure.asset");
        config.cfgBundle = "Assets/Data/Jsons/Excels";
        EditorUtility.SetDirty(config);
        PlayerSettings.defaultScreenWidth = 1080;
        PlayerSettings.defaultScreenHeight = 1920;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Rpg3x Launch/Login scene configured.");
    }

    /// <summary>Select the standard template resolution for repeatable previews.</summary>
    public static void SetGameView()
    {
        Assembly assembly = typeof(Editor).Assembly;
        Type sizesType = assembly.GetType("UnityEditor.GameViewSizes");
        Type singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        object sizes = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
        object group = sizesType.GetMethod("GetGroup").Invoke(sizes, new object[] { 0 });
        Type groupType = group.GetType();
        int count = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
        Type sizeType = assembly.GetType("UnityEditor.GameViewSize");
        Type kindType = assembly.GetType("UnityEditor.GameViewSizeType");
        object size = Activator.CreateInstance(sizeType,
            new object[] { Enum.ToObject(kindType, 1), 1080, 1920, "Rpg3x Portrait" });
        groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });

        Type viewType = assembly.GetType("UnityEditor.GameView");
        EditorWindow view = EditorWindow.GetWindow(viewType);
        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        viewType.GetProperty("selectedSizeIndex", flags).SetValue(view, count);
        view.Repaint();
    }

    /// <summary>Install only after the editor has fully stopped the previous runtime.</summary>
    /// <param name="state">Editor lifecycle state.</param>
    private static void OnInstallModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.playModeStateChanged -= OnInstallModeChanged;
            InstallFiles();
        }
    }

    /// <summary>Configure only after the editor has fully stopped the previous runtime.</summary>
    /// <param name="state">Editor lifecycle state.</param>
    private static void OnConfigureModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.playModeStateChanged -= OnConfigureModeChanged;
            Configure();
        }
    }

    /// <summary>Copy an approved staging directory while AssetDatabase refresh is suspended.</summary>
    /// <param name="source">Frozen source directory.</param>
    /// <param name="target">Destination asset directory.</param>
    private static void CopyTree(string source, string target)
    {
        foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            string destination = Path.Combine(target, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            File.Copy(file, destination, true);
        }
    }

    /// <summary>Prevent this installer from operating on another project.</summary>
    private static void VerifyIdentity()
    {
        string identity = File.ReadAllText("ProjectSettings/GameCLIProject.json");
        if (!identity.Contains("p-5ad999ec-60a7-4ffe-865d-68eee8a5c6c9")
            || !identity.Contains("f07967e6-d02e-446b-a1da-374ec97b101c"))
            throw new InvalidOperationException("Unexpected Unity project identity.");
    }
}

