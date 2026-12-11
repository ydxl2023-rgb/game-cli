using System;
using System.IO;
using Oathx.Bundle.Editor;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

/// <summary>Configures the existing Oathx window for an offline Android development package.</summary>
[InitializeOnLoad]
public static class MiniwowAndroidBuildSetup
{
    /// <summary>Explicit editor operation requested by the installation workflow.</summary>
    private const string requestPath = "Library/miniwow-android-build.request";

    /// <summary>Evidence written after each requested operation.</summary>
    private const string resultPath = "../tools/android-build/result.json";

    /// <summary>Bundle containing the generated product tables.</summary>
    public const string configBundle = "miniwow_config";

    /// <summary>Registers the same request mechanism used by other Miniwow setup tools.</summary>
    static MiniwowAndroidBuildSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Consumes explicit operations only while the editor is idle.</summary>
    private static void Poll()
    {
        if (!File.Exists(requestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        string operation = File.ReadAllText(requestPath).Trim();
        File.Delete(requestPath);

        try
        {
            RequireIdentity();
            if (operation == "configure")
                Configure();
            else if (operation == "build")
                BuildFromSavedSettings();
            else if (operation == "inspect")
                MiniwowAndroidBuildProcessor.RecordLatestReport();
            else
                throw new InvalidOperationException("Unknown Android build operation: " + operation);

            File.WriteAllText(resultPath, "{\"ok\":true,\"operation\":\"" + operation + "\"}");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            File.WriteAllText(resultPath, JsonUtility.ToJson(new Failure { message = exception.ToString() }));
        }
    }

    /// <summary>Applies project settings and writes the BuildInfo consumed by AssetBundle/Open.</summary>
    [MenuItem("GameCLI/Android/Configure Oathx Build Window")]
    public static void Configure()
    {
        RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("Configure Android in Edit Mode before building.");

        RequireFile("D:/Android/android-sdk/platform-tools/adb.exe");
        RequireFile("D:/Android/android-ndk-r23b/source.properties");
        RequireFile("D:/Android/jdk-11.0.2/bin/java.exe");

        AndroidExternalToolsSettings.sdkRootPath = "D:/Android/android-sdk";
        AndroidExternalToolsSettings.ndkRootPath = "D:/Android/android-ndk-r23b";
        AndroidExternalToolsSettings.jdkRootPath = "D:/Android/jdk-11.0.2";
        EditorPrefs.SetBool("SdkUseEmbedded", false);
        EditorPrefs.SetBool("NdkUseEmbedded", false);
        EditorPrefs.SetBool("JdkUseEmbedded", false);

        PlayerSettings.companyName = "GameCLI";
        PlayerSettings.productName = "Miniwow";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.gamecli.miniwow");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
        PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android,
            PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone));
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.bundleVersionCode = 1;
        ApplyDebugSigning();
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

        AssignBundle("Assets/Data/Jsons", configBundle);
        AssignBundle("Assets/Data/Config", "miniwow_settings");
        AssignChildBundles("Assets/Data/Widgets", "miniwow_ui_");
        AssignChildBundles("Assets/Data/Scenes", "miniwow_scene_");

        var settings = new BuildInfo {
            buildTarget = BuildTarget.Android,
            appVersion = 1,
            channel = NewChannel.Development,
            paralleVersion = 0,
            aotVersion = 1,
            srcVersion = 1,
            resVersion = 1,
            options = BuildAssetBundleOptions.ChunkBasedCompression,
            development = true,
            connectProfiler = false,
            allowDebugging = false,
            clearFolders = false,
            copyToStreaming = true,
            useBundle = true,
            buildAppBundle = false,
            onlyBundle = false,
            zipHotfixPackage = false
        };

        settings.outputDirectory = settings.buildTarget + "/" + settings.GetAOTVersion();
        File.WriteAllText("Assets/BuildInfo", JsonUtility.ToJson(settings, true));
        AssetDatabase.ImportAsset("Assets/BuildInfo");
        AssetDatabase.SaveAssets();
        BundleEditor window = EditorWindow.GetWindow<BundleEditor>();
        window.OnEnable();
        window.Show();
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android
            && !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            throw new BuildFailedException("Unity could not switch to the Android build target.");

        Debug.Log("MINIWOW_ANDROID_CONFIGURED: use AssetBundle/Open, Build tab.");
    }

    /// <summary>Checks the verified project identity before modifying product assets.</summary>
    public static void RequireIdentity()
    {
        string identity = File.ReadAllText("ProjectSettings/GameCLIProject.json");
        if (!identity.Contains("p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3")
            || !identity.Contains("83c29c9f-21c1-4597-9691-6707ca146fa7"))
            throw new InvalidOperationException("Unexpected Unity project identity.");
    }

    /// <summary>Uses a separate JDK 11 compatible development certificate.</summary>
    public static void ApplyDebugSigning()
    {
        string keystore = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".android/miniwow-debug.keystore").Replace('\\', '/');
        RequireFile(keystore);
        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = keystore;
        PlayerSettings.Android.keystorePass = "android";
        PlayerSettings.Android.keyaliasName = "androiddebugkey";
        PlayerSettings.Android.keyaliasPass = "android";
    }

    /// <summary>Restores the nonpersistent password only for this project's development certificate.</summary>
    public static void RestoreDebugSigning()
    {
        string keystore = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".android/miniwow-debug.keystore").Replace('\\', '/');
        if (string.Equals(PlayerSettings.Android.keystoreName, keystore, StringComparison.OrdinalIgnoreCase))
            ApplyDebugSigning();
    }

    /// <summary>Runs the exact entry point used by the existing Oathx Build button.</summary>
    private static void BuildFromSavedSettings()
    {
        BuildInfo settings = JsonUtility.FromJson<BuildInfo>(File.ReadAllText("Assets/BuildInfo"));
        if (!BundleBuilderEditorUtility.BuildBundles(settings))
            throw new BuildFailedException("Oathx bundle build did not complete.");

        MiniwowAndroidBuildProcessor.RecordLatestReport();
        string extension = settings.buildAppBundle ? ".aab" : ".apk";
        string installer = Path.Combine(settings.outputDirectory, "install", settings.GetVersion() + extension);
        if (!settings.onlyBundle && (!File.Exists(installer) || new FileInfo(installer).Length == 0))
            throw new BuildFailedException("The Oathx build did not produce an installer: " + installer);
    }

    /// <summary>Assigns one independent bundle per product resource directory.</summary>
    /// <param name="parent">Product directory containing resource groups.</param>
    /// <param name="prefix">Bundle prefix for those groups.</param>
    private static void AssignChildBundles(string parent, string prefix)
    {
        foreach (string directory in AssetDatabase.GetSubFolders(parent))
            AssignBundle(directory, prefix + Path.GetFileName(directory).ToLowerInvariant());
    }

    /// <summary>Assigns the importer label inherited by every asset under a product directory.</summary>
    /// <param name="path">Existing Unity asset directory.</param>
    /// <param name="name">Stable Oathx resource bundle name.</param>
    private static void AssignBundle(string path, string name)
    {
        AssetImporter importer = AssetImporter.GetAtPath(path);
        if (!importer)
            throw new InvalidOperationException("Missing product bundle directory: " + path);

        importer.SetAssetBundleNameAndVariant(name, string.Empty);
    }

    /// <summary>Rejects incomplete local Android tool installations.</summary>
    /// <param name="path">Required tool installation file.</param>
    private static void RequireFile(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("Android build prerequisite is missing.", path);
    }

    /// <summary>Serializes operation failures without claiming that a build succeeded.</summary>
    [Serializable]
    private sealed class Failure
    {
        /// <summary>Whether the requested operation completed.</summary>
        public bool ok;

        /// <summary>Full operation failure details.</summary>
        public string message;
    }
}
