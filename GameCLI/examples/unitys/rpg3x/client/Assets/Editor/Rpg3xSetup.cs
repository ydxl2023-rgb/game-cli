using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using Oathx.Core;
using Oathx.Widget;

/// <summary>Creates the minimal rpg3x entry using Unity asset APIs.</summary>
public static class Rpg3xSetup
{
    /// <summary>Build and save the clean entry scene and configuration.</summary>
    public static void Build()
    {
        var generator = AssetImporter.GetAtPath("Assets/WidgetGenerator.dll") as PluginImporter;
        generator.SetCompatibleWithAnyPlatform(false);
        generator.SetCompatibleWithEditor(false);
        AssetDatabase.SetLabels(AssetDatabase.LoadMainAssetAtPath(generator.assetPath), new[] { "RoslynAnalyzer" });
        generator.SaveAndReimport();

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
        camera.tag = "MainCamera";
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.08f, 0.08f, 0.08f);
        var ui = new GameObject("UISystem", typeof(RectTransform), typeof(UISystem));

        foreach (string layer in System.Enum.GetNames(typeof(WidgetLayer)))
        {
            var root = new GameObject(layer, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            root.transform.SetParent(ui.transform, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        }
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var launch = new GameObject("Launch", typeof(RectTransform), typeof(Canvas), typeof(XLauncher));
        launch.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var launcher = launch.GetComponent<XLauncher>();
        var serialized = new SerializedObject(launcher);

        foreach (string field in new[] { "loading", "update" })
        {
            var panel = new GameObject(field, typeof(RectTransform));
            panel.transform.SetParent(launch.transform, false);
            serialized.FindProperty(field).objectReferenceValue = panel;
        }

        foreach (string field in new[] { "loadingText", "loadingPercent", "tip", "downloadText", "downloadPercent" })
        {
            var label = new GameObject(field, typeof(RectTransform), typeof(Text));
            label.transform.SetParent(launch.transform, false);
            serialized.FindProperty(field).objectReferenceValue = label.GetComponent<Text>();
        }

        foreach (string field in new[] { "fill", "handle" })
        {
            var rect = new GameObject(field, typeof(RectTransform));
            rect.transform.SetParent(launch.transform, false);
            serialized.FindProperty(field).objectReferenceValue = rect.transform;
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();


        var app = new GameObject("XApp", typeof(XApp)).GetComponent<XApp>();
        var appData = new SerializedObject(app);
        appData.FindProperty("launcher").objectReferenceValue = launcher;
        appData.FindProperty("mainCamera").objectReferenceValue = camera;
        appData.ApplyModifiedPropertiesWithoutUndo();

        var config = AssetDatabase.LoadAssetAtPath<XAppConfigure>("Assets/Resources/XAppConfigure.asset");
        bool create = !config;
        if (create)
            config = ScriptableObject.CreateInstance<XAppConfigure>();

        config.runtime = AppRuntime.Mono;
        config.bundleSource = AppBundleSource.Local;
        config.hotfix = false;
        config.clearLocalEntityArchiveOnStartup = false;
        config.syncEntityArchiveToRemote = false;
        config.plugins = new[] { "GamePlugin" };
        if (create)
            AssetDatabase.CreateAsset(config, "Assets/Resources/XAppConfigure.asset");
        else
            EditorUtility.SetDirty(config);


        EditorSceneManager.SaveScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene(), "Assets/Scenes/App.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/App.unity", true) };
        PlayerSettings.companyName = "Rpg3x";
        PlayerSettings.productName = "Rpg3x";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.rpg3x.client");
        PlayerSettings.SetScriptingDefineSymbolsForGroup(BuildTargetGroup.Standalone, "USE_OLD_TEXT");
        AssetDatabase.SaveAssets();
        Validate();
    }

    /// <summary>Validate the saved empty entry using Unity object references.</summary>
    public static void Validate()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/App.unity");
        int missing = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
        }

        var apps = Object.FindObjectsOfType<XApp>(true);
        var events = Object.FindObjectsOfType<EventSystem>(true);
        var interfaces = Object.FindObjectsOfType<UISystem>(true);
        if (missing != 0 || apps.Length != 1 || events.Length != 1 || interfaces.Length != 1)
            throw new System.InvalidOperationException("Invalid empty scene components.");

        var app = new SerializedObject(apps[0]);
        if (!app.FindProperty("launcher").objectReferenceValue || !app.FindProperty("mainCamera").objectReferenceValue)
            throw new System.InvalidOperationException("Missing entry references.");

        var config = AssetDatabase.LoadAssetAtPath<XAppConfigure>("Assets/Resources/XAppConfigure.asset");
        if (config.plugins.Length != 1 || config.plugins[0] != "GamePlugin" || config.hotfix
            || config.syncEntityArchiveToRemote || config.clearLocalEntityArchiveOnStartup)
            throw new System.InvalidOperationException("Invalid empty application configuration.");

        Debug.Log("Rpg3x validation passed: one XApp/UI/EventSystem, valid references, zero missing scripts.");
    }

}

