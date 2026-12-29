using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Preview and publish a complete region plan from the project's chapter sources.</summary>
public sealed class LevelMapGenWindow : EditorWindow
{
    private int chapter = 1;
    private LevelRoute route;
    private Vector2 scroll;
    private string message;
    private bool markers = true;

    [MenuItem("Rpg3x/MapGen")]
    public static void Open()
    {
        GetWindow<LevelMapGenWindow>("章节地图");
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += Draw;
        Reload(previewOnly: true);
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= Draw;
    }

    private void Draw(SceneView view)
    {
        if (markers && StageUtility.GetCurrentStage() is LevelPreviewStage stage)
            stage.DrawRoutes();
        else if (markers)
            LevelSceneAuthoring.DrawPoints(chapter);
    }

    /// <summary>Restore the published preview without opening scenes during editor layout restoration.</summary>
    /// <param name="previewOnly">Read only the exported route when Unity restores this window.</param>
    private void Reload(bool previewOnly = false)
    {
        route = null;
        message = null;
        try
        {
            if (previewOnly)
            {
                if (File.Exists(LevelRoute.PathFor(chapter)))
                    route = LevelRoute.Load(chapter);
            }
            else
                route = LevelSceneAuthoring.Read(LevelRegionPlan.Load(chapter));
        }
        catch (Exception error)
        {
            message = error.Message;
        }
    }

    private void OnGUI()
    {
        EditorGUI.BeginChangeCheck();
        chapter = EditorGUILayout.DelayedIntField("章节", chapter);
        if (EditorGUI.EndChangeCheck())
            Reload();

        EditorGUILayout.LabelField(LevelRegionPlan.Source(chapter));
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("定位源文件"))
                EditorUtility.RevealInFinder(Path.GetFullPath(LevelRegionPlan.Source(chapter)));

            if (GUILayout.Button("刷新布局"))
                Reload();

            if (GUILayout.Button("返回场景") && StageUtility.GetCurrentStage() is LevelPreviewStage)
                StageUtility.GoToMainStage();
        }

        bool exists = File.Exists(LevelGround.ScenePath(chapter));
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button(exists ? "打开章节场景" : "生成章节场景"))
            {
                try
                {
                    if (!exists)
                        LevelSceneAuthoring.Create(chapter);

                    LevelSceneAuthoring.Open(chapter);
                    Reload();
                }
                catch (Exception error)
                {
                    message = error.Message;
                }
            }

            if (exists && GUILayout.Button("保存场景、烘焙寻路并导出整章"))
            {
                try
                {
                    var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(LevelGround.ScenePath(chapter));
                    if (scene.isLoaded && scene.isDirty && !EditorSceneManager.SaveScene(scene))
                        throw new IOException("无法保存章节场景。");

                    route = Export(chapter);
                    LevelSceneAuthoring.Register(chapter);
                    message = "已导出 " + LevelRoute.PathFor(chapter);
                }
                catch (Exception error)
                {
                    message = error.Message;
                }
            }
        }

        if (!string.IsNullOrEmpty(message))
            EditorGUILayout.HelpBox(message, MessageType.Info);

        if (route != null)
        {
            EditorGUILayout.LabelField($"{route.stages[0].chapterName} · 128 × 128 · {route.stages.Sum(x => x.EnemyCount())} 个刷怪点");
            markers = EditorGUILayout.Toggle("显示点位", markers);
            if (GUILayout.Button(exists ? "定位整章" : "预览整章"))
            {
                if (exists && !EditorApplication.isPlayingOrWillChangePlaymode)
                    LevelSceneAuthoring.Open(chapter);
                else if (!EditorApplication.isPlayingOrWillChangePlaymode)
                    LevelPreviewStage.Show(route.Preview());
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var stage in route.stages)
            {
                if (GUILayout.Button($"{stage.number:00}   {stage.regionName} · {stage.roomName}   × {stage.EnemyCount()}"))
                {
                    if (exists && !EditorApplication.isPlayingOrWillChangePlaymode)
                        LevelSceneAuthoring.Open(chapter, stage.number);
                    else if (!EditorApplication.isPlayingOrWillChangePlaymode)
                        LevelPreviewStage.Show(route.Preview()).Frame(stage.number - 1);
                }
            }

            EditorGUILayout.EndScrollView();
        }
    }

    public static LevelRoute Export(int id)
    {
        var plan = LevelRegionPlan.Load(id);
        var data = LevelSceneAuthoring.Read(plan);
        if (data.thumbnail != null)
        {
            var importer = AssetImporter.GetAtPath(LevelGround.OverviewPath(id)) as TextureImporter;
            if (!importer)
                throw new InvalidDataException("缺少章节设计图 Overview.png");

            importer.GetSourceTextureWidthAndHeight(out data.thumbnail.width, out data.thumbnail.height);
            var frame = data.thumbnail.frame;
            if (frame.Length != 4 || frame[2] <= 0 || frame[2] != frame[3]
                || frame[0] + frame[2] > data.thumbnail.width || frame[1] + frame[3] > data.thumbnail.height
                || data.thumbnail.labels.Length != data.stages.Count
                || data.thumbnail.labels.Any(pair => pair.Length != 2 || pair.Any(v => v < 0 || v > 1280)))
                throw new InvalidDataException("请核对章节缩略图、地图裁切范围和关卡标签。");
        }

        var tasks = JsonConvert.DeserializeObject<Config.TaskConfig>(
            File.ReadAllText("Assets/Data/Jsons/Excels/TaskConfig.bytes")).data;
        var rules = tasks.Values.Where(item => item.Condition == "Expedition")
            .Select(item => JsonConvert.DeserializeObject<TaskParameters>(item.Parameters))
            .Where(rule => rule.levelChapter == id);
        if (rules.Any(rule => rule.levelNumber > data.stages.Count))
            throw new InvalidDataException("已有远征任务引用了更高关卡，请先调整任务表。");

        foreach (string key in data.terrain.objects.Select(LevelEnvironment.Key).Distinct())
        {
            if (!AssetDatabase.LoadAssetAtPath<Mesh>(LevelEnvironment.Path(key)) ||
                !AssetDatabase.LoadAssetAtPath<Material>(LevelEnvironment.MaterialPath(key)))
                throw new InvalidDataException("缺少模型或材质 " + key);
        }

        var characters = JsonConvert.DeserializeObject<Config.CharacterConfig>(
            File.ReadAllText("Assets/Data/Jsons/Excels/CharacterConfig.bytes")).data;
        foreach (int monster in data.Preview().camps.SelectMany(x => x.monsters).Select(x => x.characterId).Distinct())
        {
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(characters[monster].Skeleton))
                throw new InvalidDataException("缺少角色预制 " + monster);
        }

        string path = LevelRoute.PathFor(id);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        new LevelLandscape().Export(plan, data.Preview());
        File.WriteAllText(path, JsonConvert.SerializeObject(data));
        AssetDatabase.ImportAsset(path);

        return data;
    }
}
