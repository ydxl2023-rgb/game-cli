using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

/// <summary>Authors Home facility stations and publishes their transforms to the existing configuration pipeline.</summary>
public sealed class FacilityNpcEditorWindow : EditorWindow
{
    /// <summary>Configured Home scene.</summary>
    private const string scenePath = "Assets/Scenes/Home.unity";

    /// <summary>Owned transient appearance previews.</summary>
    private readonly List<GameObject> previews = new List<GameObject>();

    /// <summary>Whether Scene-view character previews are visible.</summary>
    private bool showPreview = true;

    /// <summary>Current publication process.</summary>
    private Process publishing;

    /// <summary>Last editor operation result.</summary>
    private string message = "创建站位点后，在 Scene 中用 W 移动、E 旋转。";

    /// <summary>Scrollable facility selection list.</summary>
    private Vector2 scroll;

    /// <summary>Open the authoring window.</summary>
    [MenuItem("Rpg3x/Home/NPC 站位编辑器")]
    public static void Open()
    {
        GetWindow<FacilityNpcEditorWindow>("NPC 站位");
    }

    /// <summary>Find every saved station in Home, including inactive editor-only objects.</summary>
    /// <returns>The stations currently loaded in the Home scene.</returns>
    public static FacilityNpcAnchor[] GetAnchors()
    {
        var scene = SceneManager.GetSceneByPath(scenePath);
        if (!scene.isLoaded)
            return Array.Empty<FacilityNpcAnchor>();

        return scene.GetRootGameObjects().SelectMany(root =>
            root.GetComponentsInChildren<FacilityNpcAnchor>(true)).OrderBy(anchor => anchor.id).ToArray();
    }

    /// <summary>Create missing stations without overwriting positions already edited by the user.</summary>
    public void CreateAnchors()
    {
        var scene = SceneManager.GetSceneByPath(scenePath);
        if (!scene.isLoaded)
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

        foreach (var facility in ReadFacilities().Values)
        {
            var parts = facility.ScenePath.Split(new[] { '/' }, 2);
            var building = scene.GetRootGameObjects().Single(root => root.name == parts[0])
                .transform.Find(parts[1]);
            var existing = building.Find("NpcAnchor");
            if (existing)
                continue;

            var node = new GameObject("NpcAnchor");
            Undo.RegisterCreatedObjectUndo(node, "Create NPC station");
            node.tag = "EditorOnly";
            node.transform.SetParent(building, false);
            var anchor = node.AddComponent<FacilityNpcAnchor>();
            RestoreAnchor(anchor, facility);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        RefreshPreviews();
        message = "站位点已就绪。选择建筑下的 NpcAnchor，调整后点击同步到配置。";
    }

    /// <summary>Publish all station transforms through the product-owned spreadsheet exporter.</summary>
    /// <returns>Whether configuration and scene were saved successfully.</returns>
    public async Task<bool> Synchronize()
    {
        if (publishing != null || EditorApplication.isPlayingOrWillChangePlaymode)
            return false;

        var anchors = GetAnchors();
        var facilities = ReadFacilities();
        if (anchors.Length != facilities.Count || anchors.Select(anchor => anchor.id).Distinct().Count() != facilities.Count
            || anchors.Any(anchor => !facilities.ContainsKey(anchor.id)))
        {
            message = "站位点缺失或 ID 重复，请先创建缺失的站位点。";
            return false;
        }

        if (anchors.Any(anchor => Mathf.Abs(Mathf.DeltaAngle(anchor.transform.eulerAngles.x, 0f)) > 0.01f
            || Mathf.Abs(Mathf.DeltaAngle(anchor.transform.eulerAngles.z, 0f)) > 0.01f
            || Vector3.Distance(anchor.transform.lossyScale, Vector3.one) > 0.01f))
        {
            message = "站位点只支持 Y 轴朝向，世界缩放应为 1；请不要倾斜或缩放站位点。";
            return false;
        }

        var project = Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
        var input = Path.GetFullPath("Library/FacilityNpcPoints.json");
        var snapshot = CaptureStations();
        if (!EditorSceneManager.SaveScene(SceneManager.GetSceneByPath(scenePath)))
        {
            message = "Home 场景保存失败，未修改配置。";
            return false;
        }

        File.WriteAllText(input, snapshot);

        EditorApplication.LockReloadAssemblies();
        try
        {
            publishing = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "dotnet",
                    Arguments = "run --project \"" + Path.Combine(project, "tools/facility-points/facility-points.csproj")
                        + "\" -- --project \"" + project + "\" --input \"" + input + "\"",
                    WorkingDirectory = project,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                }
            };
            message = "正在同步配置…";
            publishing.Start();
            var output = publishing.StandardOutput.ReadToEndAsync();
            var error = publishing.StandardError.ReadToEndAsync();
            await Task.Run(() => publishing.WaitForExit());
            var log = await output + Environment.NewLine + await error;
            File.WriteAllText("Library/FacilityNpcSync.log", log);
            if (publishing.ExitCode != 0)
                throw new InvalidOperationException(log);

            if (EditorApplication.isPlayingOrWillChangePlaymode || !SceneManager.GetSceneByPath(scenePath).isLoaded
                || snapshot != CaptureStations())
            {
                message = "已同步点击时的位置；场景随后发生变化，请返回编辑模式并再次同步新调整。";
                return false;
            }

            message = "同步完成：场景、Excel 源表和运行配置已保存。重新进入 Home 生效。";
            return true;
        }
        catch (Exception error)
        {
            message = "同步失败：" + error.Message;
            Debug.LogException(error);
            return false;
        }
        finally
        {
            publishing?.Dispose();
            publishing = null;
            EditorApplication.UnlockReloadAssemblies();
            AssetDatabase.Refresh();
            Repaint();
        }
    }

    /// <summary>Install transient preview and play-mode lifecycle hooks.</summary>
    private void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += BeginCamera;
        RenderPipelineManager.endCameraRendering += EndCamera;
        EditorApplication.playModeStateChanged += OnPlayMode;
        Undo.undoRedoPerformed += RefreshPreviews;
        RefreshPreviews();
    }

    /// <summary>Release preview instances and callbacks when the window closes or scripts reload.</summary>
    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= BeginCamera;
        RenderPipelineManager.endCameraRendering -= EndCamera;
        EditorApplication.playModeStateChanged -= OnPlayMode;
        Undo.undoRedoPerformed -= RefreshPreviews;
        ClearPreviews();
    }

    /// <summary>Draw the direct scene-editing workflow.</summary>
    private void OnGUI()
    {
        EditorGUILayout.HelpBox(message, MessageType.Info);
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || publishing != null))
        {
            if (GUILayout.Button("打开 Home / 创建缺失站位点"))
                CreateAnchors();

            EditorGUI.BeginChangeCheck();
            showPreview = EditorGUILayout.Toggle("显示 NPC 预览（仅 Scene）", showPreview);
            if (EditorGUI.EndChangeCheck())
                RefreshPreviews();

            if (GUILayout.Button("刷新 NPC 预览"))
                RefreshPreviews();

            var facilities = ReadFacilities();
            var language = JsonConvert.DeserializeObject<Config.LanguageConfig>(
                File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes"));
            var anchors = GetAnchors();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var facility in facilities.Values.OrderBy(value => value.ID))
            {
                var anchor = anchors.FirstOrDefault(value => value.id == facility.ID);
                var name = language.data[int.Parse(facility.Name)];
                var npc = language.data[int.Parse(facility.NpcName)];
                var label = facility.ID + " · " + name + " · " + npc;

                if (!anchor)
                    label += "（创建站位）";

                if (GUILayout.Button(label))
                {
                    if (!anchor)
                    {
                        CreateAnchors();
                        anchor = GetAnchors().Single(value => value.id == facility.ID);
                    }

                    Selection.activeGameObject = anchor.gameObject;
                    SceneView.lastActiveSceneView?.Frame(new Bounds(anchor.transform.position, Vector3.one * 10f), false);
                }
            }

            EditorGUILayout.EndScrollView();

            if (GUILayout.Button("将选中站位还原为配置值") && Selection.activeGameObject)
            {
                var anchor = Selection.activeGameObject.GetComponent<FacilityNpcAnchor>();
                if (anchor)
                {
                    Undo.RecordObjects(new Object[] { anchor, anchor.transform }, "Restore NPC station");
                    RestoreAnchor(anchor, ReadFacilities()[anchor.id]);
                    EditorSceneManager.MarkSceneDirty(anchor.gameObject.scene);
                }
            }

            if (GUILayout.Button("同步全部站位到配置并保存场景"))
                _ = Synchronize();
        }
    }

    /// <summary>Read editor data without initializing gameplay systems.</summary>
    /// <returns>Exported facility definitions.</returns>
    private static Dictionary<int, Config.Facility> ReadFacilities()
    {
        return JsonConvert.DeserializeObject<Config.FacilityConfig>(
            File.ReadAllText("Assets/Data/Jsons/Excels/FacilityConfig.bytes")).data;
    }

    /// <summary>Capture the world-space values used by both publication and its completion check.</summary>
    /// <returns>The current ordered station payload.</returns>
    private static string CaptureStations()
    {
        return JsonConvert.SerializeObject(GetAnchors().Select(anchor => new
        {
            id = anchor.id,
            x = anchor.transform.position.x,
            y = anchor.transform.position.y,
            z = anchor.transform.position.z,
            yaw = anchor.transform.eulerAngles.y,
            radius = anchor.radius
        }), Formatting.Indented);
    }

    /// <summary>Restore the configured world transform, unaffected by the building parent scale.</summary>
    /// <param name="anchor">Editor station.</param>
    /// <param name="facility">Exported definition.</param>
    private static void RestoreAnchor(FacilityNpcAnchor anchor, Config.Facility facility)
    {
        anchor.Configure(facility.ID, facility.Radius);
        anchor.transform.position = new Vector3(facility.X, facility.Y, facility.Z);
        anchor.transform.rotation = Quaternion.Euler(0f, facility.Yaw, 0f);
        var scale = anchor.transform.parent.lossyScale;
        anchor.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
    }

    /// <summary>Rebuild temporary appearances from current character definitions.</summary>
    private void RefreshPreviews()
    {
        ClearPreviews();
        if (showPreview && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            var facilities = ReadFacilities();
            foreach (var anchor in GetAnchors())
            {
                var characterId = facilities[anchor.id].NpcCharacterId;

                if (characterId != 0)
                    previews.Add(FacilityNpcPreview.Create(characterId, anchor.transform));
            }
        }

        SetPreviewVisibility(false);
        SceneView.RepaintAll();
    }

    /// <summary>Remove every transient appearance owned by this window.</summary>
    private void ClearPreviews()
    {
        foreach (var preview in previews)
            FacilityNpcPreview.Destroy(preview);

        previews.Clear();
    }

    /// <summary>Enable previews only for Scene camera rendering.</summary>
    /// <param name="context">Render pipeline context.</param>
    /// <param name="camera">Camera about to render.</param>
    private void BeginCamera(ScriptableRenderContext context, Camera camera)
    {
        SetPreviewVisibility(camera.cameraType == CameraType.SceneView && !Application.isPlaying);
    }

    /// <summary>Restore the default invisible state after camera rendering.</summary>
    /// <param name="context">Render pipeline context.</param>
    /// <param name="camera">Completed camera.</param>
    private void EndCamera(ScriptableRenderContext context, Camera camera)
    {
        SetPreviewVisibility(false);
    }

    /// <summary>Apply transient renderer visibility without changing authoring node activation.</summary>
    /// <param name="visible">Whether the current Scene camera should see previews.</param>
    private void SetPreviewVisibility(bool visible)
    {
        foreach (var preview in previews.Where(value => value))
        {
            foreach (var renderer in preview.GetComponentsInChildren<Renderer>())
                renderer.enabled = visible;
        }
    }

    /// <summary>Keep previews out of gameplay and recreate them when returning to Edit Mode.</summary>
    /// <param name="state">Unity play-mode transition.</param>
    private void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode)
            ClearPreviews();
        else if (state == PlayModeStateChange.EnteredEditMode)
            RefreshPreviews();
    }
}
