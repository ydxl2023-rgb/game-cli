using System.IO;
using Newtonsoft.Json;
using Oathx.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Packages Bundle startup settings while preserving the editor's Local workflow.</summary>
[InitializeOnLoad]
public sealed class MiniwowAndroidBuildProcessor : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    /// <summary>Existing product application configuration.</summary>
    private const string configurePath = "Assets/Resources/XAppConfigure.asset";

    /// <summary>Persistent recovery data for successful, failed, or interrupted builds.</summary>
    private const string backupPath = "Library/miniwow-android-configure-backup.json";

    /// <summary>Runs before ordinary build processors.</summary>
    public int callbackOrder
    { get { return -1000; } }

    /// <summary>Restores editor settings after failed builds as well as successful builds.</summary>
    static MiniwowAndroidBuildProcessor()
    {
        EditorApplication.update += RestoreWhenIdle;
    }

    /// <summary>Validates package resources and temporarily selects the existing Bundle loader.</summary>
    /// <param name="report">Current player build.</param>
    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android)
            return;

        MiniwowAndroidBuildSetup.RequireIdentity();
        MiniwowAndroidBuildSetup.RestoreDebugSigning();
        if (!File.Exists("Assets/StreamingAssets/" + MiniwowAndroidBuildSetup.configBundle)
            || !File.Exists("Assets/Resources/xbundlesheet.bytes"))
            throw new BuildFailedException("Build Android bundles through AssetBundle/Open before the player.");

        XAppConfigure configure = AssetDatabase.LoadAssetAtPath<XAppConfigure>(configurePath);
        File.WriteAllText(backupPath, EditorJsonUtility.ToJson(configure));
        configure.bundleSource = AppBundleSource.Bundle;
        configure.cfgBundle = MiniwowAndroidBuildSetup.configBundle;
        configure.hotfix = false;
        EditorUtility.SetDirty(configure);
        AssetDatabase.SaveAssets();
    }

    /// <summary>Restores the original editor configuration after player serialization.</summary>
    /// <param name="report">Completed player build.</param>
    public void OnPostprocessBuild(BuildReport report)
    {
        RestoreConfigure();
        EditorApplication.delayCall += RecordLatestReport;
    }

    /// <summary>Records the final report after Unity has finished all postprocessing callbacks.</summary>
    public static void RecordLatestReport()
    {
        BuildReport report = BuildReport.GetLatestReport();
        File.WriteAllText("../tools/android-build/build-report.json", JsonConvert.SerializeObject(new {
            result = report.summary.result.ToString(),
            platform = report.summary.platform.ToString(),
            outputPath = report.summary.outputPath,
            totalErrors = report.summary.totalErrors,
            totalWarnings = report.summary.totalWarnings,
            totalSize = report.summary.totalSize,
            totalSeconds = report.summary.totalTime.TotalSeconds
        }, Formatting.Indented));

    }

    /// <summary>Recovers the original configuration when a failed build skips postprocessing.</summary>
    private static void RestoreWhenIdle()
    {
        if (!BuildPipeline.isBuildingPlayer && !EditorApplication.isCompiling && !EditorApplication.isUpdating
            && !EditorApplication.isPlayingOrWillChangePlaymode && File.Exists(backupPath))
            RestoreConfigure();
    }

    /// <summary>Restores only the original configuration object and keeps its Unity identity.</summary>
    private static void RestoreConfigure()
    {
        if (File.Exists(backupPath))
        {
            XAppConfigure configure = AssetDatabase.LoadAssetAtPath<XAppConfigure>(configurePath);
            EditorJsonUtility.FromJsonOverwrite(File.ReadAllText(backupPath), configure);
            EditorUtility.SetDirty(configure);
            AssetDatabase.SaveAssets();
            File.Delete(backupPath);
        }
    }
}
