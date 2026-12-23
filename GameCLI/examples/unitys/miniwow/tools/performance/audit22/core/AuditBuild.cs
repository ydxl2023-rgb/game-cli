using System;
using System.IO;
using Oathx.Core;
using Oathx.Bundle.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Disposable Windows harness using the product bundle pipeline.</summary>
[InitializeOnLoad]
public static class AuditBuild
{
    static AuditBuild()
    {
        if (SessionState.GetBool("auditRun", false))
            EditorApplication.update += Check;
    }

    private static void Check()
    {
        if (SessionState.GetBool("auditExit", false) && !EditorApplication.isPlaying)
            EditorApplication.Exit(0);
    }

    public static void Play()
    {
        Guard();
        SessionState.SetBool("auditRun", true);
        EditorSceneManager.OpenScene("Assets/Scenes/App.unity");
        var assembly=typeof(Editor).Assembly;
        var view=EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
        try
        {
        var groupType=assembly.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(ScriptableSingleton<>).MakeGenericType(groupType).GetProperty("instance",
            System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public).GetValue(null);
        var group=groupType.GetProperty("currentGroup").GetValue(sizes);
        int count=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);
        for(int i=0;i<count;i++)
        {
            var size=group.GetType().GetMethod("GetGameViewSize").Invoke(group,new object[]{i});
            if((int)size.GetType().GetProperty("width").GetValue(size)!=1080 ||
                (int)size.GetType().GetProperty("height").GetValue(size)!=1920)continue;
            view.GetType().GetMethod("SizeSelectionCallback").Invoke(view,new object[]{i,null});
            break;
        }
        }
        catch(Exception error) { Debug.LogWarning("Audit viewport fallback "+error); }
        view.Focus();
        string path=Path.Combine(Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR"),"edit.snap");
        Unity.Profiling.Memory.MemoryProfiler.TakeSnapshot(path,(file,ok)=>{
            Debug.Log("Audit edit snapshot "+ok);
            EditorApplication.update+=StartPlay;
        },Unity.Profiling.Memory.CaptureFlags.ManagedObjects|Unity.Profiling.Memory.CaptureFlags.NativeObjects);
    }

    private static int ticks;
    private static void StartPlay()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || ++ticks < 15) return;
        EditorApplication.update -= StartPlay;
        Debug.Log("Audit Play request");
        EditorApplication.isPlaying=true;
    }

    private static void Guard()
    {
        if (Application.dataPath != "D:/mwperf22/client/Assets" || PlayerSettings.companyName != "MWPerfIsolated22")
            throw new InvalidOperationException();
    }

    public static void Build()
    {
        Guard();
        string root = "D:/mwperf22/";
        foreach (string group in new[]{"Widgets","Scenes"})
            foreach (string path in AssetDatabase.GetSubFolders("Assets/Data/" + group))
                AssetImporter.GetAtPath(path).SetAssetBundleNameAndVariant("miniwow_" +
                    (group == "Widgets" ? "ui_" : "scene_") + Path.GetFileName(path).ToLowerInvariant(), "");
        var settings = JsonUtility.FromJson<BuildInfo>(File.ReadAllText("Assets/BuildInfo"));
        settings.buildTarget = BuildTarget.StandaloneWindows64;
        settings.outputDirectory = root + "winbundle";
        settings.onlyBundle = true;
        if (!File.Exists(root+"ready") && !BundleBuilderEditorUtility.BuildBundles(settings))
            throw new Exception("Bundle build failed");
        if (!File.Exists("Assets/StreamingAssets/miniwow_config") || !File.Exists("Assets/Resources/xbundlesheet.bytes"))
            throw new Exception("No bundle index");
        File.WriteAllText(root+"ready","ok");
        var cfg = AssetDatabase.LoadAssetAtPath<XAppConfigure>("Assets/Resources/XAppConfigure.asset");
        string json = EditorJsonUtility.ToJson(cfg);
        try
        {
            cfg.bundleSource = AppBundleSource.Bundle;
            cfg.cfgBundle = "miniwow_config";
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            foreach (var mode in Environment.GetEnvironmentVariable("AUDIT_BUILDS").Split(','))
            {
                var result = BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/App.unity","Assets/Scenes/Home.unity"},
                    root+mode+"/Audit.exe",settings.buildTarget,mode=="dev"?BuildOptions.Development:BuildOptions.None);
                if (result.summary.result != BuildResult.Succeeded)
                    throw new Exception("Player failed");
            }
        }
        finally
        {
            cfg = AssetDatabase.LoadAssetAtPath<XAppConfigure>("Assets/Resources/XAppConfigure.asset");
            EditorJsonUtility.FromJsonOverwrite(json,cfg);
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
        }
    }
}
