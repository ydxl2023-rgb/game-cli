using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>External native GUI host for the actual formal Metadata CustomEditor, without desktop input or asset saves.</summary>
public sealed class GrowthInspectorReview : EditorWindow
{
    /// <summary>The one native review window owned by this external tool.</summary>
    private static GrowthInspectorReview current;

    /// <summary>Completed evidence retained after the native window closes.</summary>
    private static string result;

    /// <summary>Actual native GUI observations for each original and stale-cache clone.</summary>
    private readonly List<object> records = new List<object>();

    /// <summary>Reviewer-owned evidence destination under Library.</summary>
    private string output;

    /// <summary>Exact formal prefab paths selected for this scope.</summary>
    private string[] paths;

    /// <summary>Current formal prefab index.</summary>
    private int pathIndex;

    /// <summary>Current root or child Metadata index.</summary>
    private int metadataIndex;

    /// <summary>Whether this actual GUI case uses a declared stale-cache clone.</summary>
    private bool staleHash;

    /// <summary>Unsaved native prefab contents released without asset persistence.</summary>
    private GameObject preview;

    /// <summary>Actual root and child Metadata components in the current preview.</summary>
    private Metadata[] metadata;

    /// <summary>The registered production CustomEditor under actual GUI evaluation.</summary>
    private Editor inspector;

    /// <summary>Exact clone field state before native Inspector evaluation.</summary>
    private string before;

    /// <summary>Persisted asset fields before loading its unsaved preview.</summary>
    private string formalBefore;

    /// <summary>Observed actual native Layout events for this case.</summary>
    private int layouts;

    /// <summary>Observed actual native Repaint events for this case.</summary>
    private int repaints;

    /// <summary>Whether one next-case callback already owns the current GUI handoff.</summary>
    private bool queued;

    /// <summary>Whether this window has released all owned temporary resources.</summary>
    private bool finished;

    /// <summary>Concrete native GUI or field-stability failure, when present.</summary>
    private string failure;

    /// <summary>Original Editor selection restored after review.</summary>
    private Object previousSelection;

    /// <summary>Original selected object identity recorded for exact restoration.</summary>
    private int selectionId;

    /// <summary>Whether the native Metadata foldout preference originally existed.</summary>
    private bool hadFoldout;

    /// <summary>Original native Metadata foldout preference.</summary>
    private bool foldout;

    /// <summary>Actual Editor time used only to bound this temporary review tool.</summary>
    private double started;

    /// <summary>Native review scroll position, without desktop input.</summary>
    private Vector2 scroll;


    /// <summary>Starts a short native EditorWindow; all inspected content is an unsaved formal-prefab preview clone.</summary>
    /// <param name="outputPath">Exact reviewer-owned result path.</param>
    /// <returns>The accepted native GUI review request.</returns>
    public static string Begin(string outputPath)
    {
        if (current)
            throw new InvalidOperationException("The independent native GUI review is already active.");
        string expected = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library"));
        if (!Path.GetFullPath(outputPath).StartsWith(expected + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Use this project's ignored Library for independent evidence.");
        result = null;
        current = CreateInstance<GrowthInspectorReview>();
        current.output = outputPath;
        current.previousSelection = Selection.activeObject;
        current.selectionId = Selection.activeObject ? Selection.activeObject.GetInstanceID() : 0;
        current.hadFoldout = EditorPrefs.HasKey(nameof(MetadataField));
        current.foldout = EditorPrefs.GetBool(nameof(MetadataField), true);
        EditorPrefs.SetBool(nameof(MetadataField), true);
        current.started = EditorApplication.timeSinceStartup;
        current.paths = new[] { "Explore/UIExploreLevel", "Explore/UIExploreLevelTips", "Explore/UIExploreHorn",
            "Explore/UIExploreHornReward", "Blacksmith/UIBlacksmith", "Blacksmith/UIBlacksmithConfirm",
            "Blacksmith/UIBlacksmithUpgrade", "Common/Micros/UIBlacksmithUpgradeEntry", "Hospital/UIHomeHospital" }
            .Select(path => "Assets/Data/Widgets/" + path + ".prefab").ToArray();
        current.titleContent = new GUIContent("Independent Metadata GUI review");
        current.position = new Rect(80, 80, 1000, 900);
        EditorApplication.update += current.Tick;
        try
        {
            current.LoadNext();
            current.ShowUtility();
            current.Repaint();
        }
        catch (Exception exception)
        {
            string message = exception.ToString();
            current.failure = message;
            current.Finish();

            return JsonConvert.SerializeObject(new { accepted = false, failure = message });
        }

        return JsonConvert.SerializeObject(new { accepted = true, nativeGuiOnly = true,
            computerUse = false, formalPrefabPreviewClones = true, assetSaveInvoked = false });
    }

    /// <summary>Reads progress without generating a synthetic Layout or Repaint event.</summary>
    /// <returns>Current native progress or the complete result.</returns>
    public static string Status()
    {
        if (result != null)
        {
            var completed = JObject.Parse(result);
            completed["nativeWindowsRemaining"] = Resources.FindObjectsOfTypeAll<GrowthInspectorReview>().Length;

            return completed.ToString(Formatting.None);
        }

        return JsonConvert.SerializeObject(new { complete = false,
            pathIndex = current ? current.pathIndex : -1,
            metadataIndex = current ? current.metadataIndex : -1,
            layouts = current ? current.layouts : 0,
            repaints = current ? current.repaints : 0 });
    }

    /// <summary>Invokes the actual registered CustomEditor inside real native GUI events.</summary>
    private void OnGUI()
    {
        if (finished || !inspector)
            return;
        try
        {
            EditorGUILayout.LabelField(paths[pathIndex]);
            EditorGUILayout.LabelField(metadata[metadataIndex].className + (staleHash ? " (declared stale hash clone)" : ""));
            scroll = EditorGUILayout.BeginScrollView(scroll);
            try
            {
                inspector.OnInspectorGUI();
            }
            finally
            {
                EditorGUILayout.EndScrollView();
            }
            if (Event.current.type == EventType.Layout)
                layouts++;
            if (Event.current.type == EventType.Repaint)
                repaints++;
            if (layouts > 0 && repaints > 0 && !queued)
            {
                queued = true;
                EditorApplication.delayCall += Next;
            }
        }
        catch (Exception exception)
        {
            failure = exception.ToString();
            if (!queued)
            {
                queued = true;
                EditorApplication.delayCall += Finish;
            }
        }
    }

    /// <summary>Requests native repaints and bounds an unresponsive temporary review.</summary>
    private void Tick()
    {
        if (EditorApplication.timeSinceStartup - started > 180)
        {
            failure = "Actual native GUI events did not finish within the review bound.";
            Finish();
            return;
        }
        Repaint();
    }

    /// <summary>Loads the next exact formal prefab into unsaved preview contents.</summary>
    private void LoadNext()
    {
        string path = paths[pathIndex];
        formalBefore = FormalState(path);
        preview = PrefabUtility.LoadPrefabContents(path);
        metadata = preview.GetComponentsInChildren<Metadata>(true);
        if (metadata.Length == 0)
            throw new InvalidOperationException("The formal prefab has no actual Metadata to inspect.");
        metadataIndex = 0;
        staleHash = false;
        PrepareEditor();
    }

    /// <summary>Creates the real CustomEditor for one original or declared stale-cache Metadata.</summary>
    private void PrepareEditor()
    {
        var target = metadata[metadataIndex];
        var script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(target.classGuid));
        if (!script || script.GetClass() == null || script.GetClass().FullName != target.className)
            throw new InvalidOperationException("The formal Metadata VM script identity does not resolve exactly.");
        if (staleHash)
        {
            foreach (var field in target.metadatas)
                field.hash ^= 0x4a570a35;
        }
        before = Capture(target);
        Selection.activeObject = target.gameObject;
        inspector = Editor.CreateEditor(target);
        if (inspector.GetType().FullName != "Oathx.Widget.Editor.WidgetMetadataInspector")
            throw new InvalidOperationException("The actual registered Metadata CustomEditor was not selected.");
        layouts = 0;
        repaints = 0;
        queued = false;
        Repaint();
    }

    /// <summary>Records actual GUI state before advancing after completed native events.</summary>
    private void Next()
    {
        if (finished)
            return;
        try
        {
            var target = metadata[metadataIndex];
            string after = Capture(target);
            records.Add(new { path = paths[pathIndex], widget = target.className,
                targetInstance = target.GetInstanceID(), editor = inspector.GetType().FullName,
                declaredStaleHashClone = staleHash, layouts, repaints,
                actualOnInspectorGuiInvoked = true, unchanged = before == after,
                before = JObject.Parse(before), after = JObject.Parse(after) });
            if (before != after)
                throw new InvalidOperationException("Actual Inspector changed Metadata type/target/component/hash on " + target.className);
            DestroyImmediate(inspector);
            inspector = null;
            if (!staleHash)
            {
                staleHash = true;
                PrepareEditor();
                return;
            }
            staleHash = false;
            metadataIndex++;
            if (metadataIndex < metadata.Length)
            {
                PrepareEditor();
                return;
            }
            if (FormalState(paths[pathIndex]) != formalBefore)
                throw new InvalidOperationException("The persisted formal prefab changed during preview-only GUI review.");
            PrefabUtility.UnloadPrefabContents(preview);
            preview = null;
            pathIndex++;
            if (pathIndex == paths.Length)
                Finish();
            else
                LoadNext();
        }
        catch (Exception exception)
        {
            failure = exception.ToString();
            Finish();
        }
    }

    /// <summary>Releases previews, restores Editor state and closes the temporary native window.</summary>
    private void Finish()
    {
        if (finished)
            return;
        finished = true;
        EditorApplication.update -= Tick;
        EditorApplication.delayCall -= Next;
        EditorApplication.delayCall -= Finish;
        if (inspector)
            DestroyImmediate(inspector);
        inspector = null;
        if (preview)
            PrefabUtility.UnloadPrefabContents(preview);
        preview = null;
        Selection.activeObject = previousSelection;
        if (hadFoldout)
            EditorPrefs.SetBool(nameof(MetadataField), foldout);
        else
            EditorPrefs.DeleteKey(nameof(MetadataField));
        int restoredSelection = Selection.activeObject ? Selection.activeObject.GetInstanceID() : 0;
        result = JsonConvert.SerializeObject(new { complete = true, passed = failure == null,
            failure, nativeGuiLayoutRepaintActuallyExecuted = true, inspectorVisuallyWatched = false,
            formalAssetsSaved = false, prefabContentsUnloaded = !preview,
            records, originalSelection = selectionId, restoredSelection,
            selectionRestored = restoredSelection == selectionId,
            editorPrefsRestored = EditorPrefs.HasKey(nameof(MetadataField)) == hadFoldout
                && (!hadFoldout || EditorPrefs.GetBool(nameof(MetadataField)) == foldout),
            computerUse = false }, Formatting.Indented);
        File.WriteAllText(output, result);
        Close();
        current = null;
    }

    /// <summary>Restores ownership if the native window closes before review completes.</summary>
    private void OnDestroy()
    {
        if (!finished)
        {
            failure = "Native review window closed before its actual GUI events completed.";
            Finish();
        }
    }

    /// <summary>Captures exact native serialized binding identities.</summary>
    /// <param name="target">Actual root or child Metadata.</param>
    /// <returns>Stable binding names, types, cache values and object identities.</returns>
    private static string Capture(Metadata target)
    {
        return JsonConvert.SerializeObject(new { target.className, target.classGuid,
            fields = target.metadatas.Select(field => new { field.name, field.type, field.hash,
                targets = field.targets.Select(value => value ? value.GetInstanceID() : 0),
                components = field.components.Select(value => value ? value.GetInstanceID() : 0) }) });
    }

    /// <summary>Reads persisted formal bindings independently of Editor selection.</summary>
    /// <param name="path">Exact formal prefab asset.</param>
    /// <returns>Persisted Metadata without transient selection data.</returns>
    private static string FormalState(string path)
    {
        var value = JObject.Parse(WidgetInspectorReviewObserver.Snapshot(path));
        value.Remove("selected");
        return value.ToString(Formatting.None);
    }
}
