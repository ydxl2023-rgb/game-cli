using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Oathx.MapGen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Chapter authoring, navigation inspection and explicit export.</summary>
public sealed class LevelMapGenWindow : EditorWindow
{
    private static readonly string[] layouts = { "林间直道", "曲折山路", "宝箱支路", "环形岔道", "首领要塞" };
    private static readonly string[] ranks = { "普通", "精英", "首领" };
    private LevelChapter chapter;
    private int selected;
    private int target = 1;
    private int batch = 1;
    private bool routes = true;
    private bool advanced;
    private bool dirty;
    private Vector2 scroll;
    private Vector2 listScroll;
    private Texture2D image;
    private string message;
    private MessageType severity;

    [MenuItem("Rpg3x/MapGen")]
    public static void Open()
    {
        var window = GetWindow<LevelMapGenWindow>("MapGen · 章节生成");
        window.minSize = new Vector2(770, 510);
        window.Show();
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += Overlay;
        chapter = File.Exists(LevelChapter.Folder(target) + "/Chapter.json") ? LevelChapter.Load(target) : new LevelChapter();
        Select(0);
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= Overlay;
        if (image)
            DestroyImmediate(image);

        ClosePreview();
    }

    private void Overlay(SceneView view)
    {
        if (routes && StageUtility.GetCurrentStage() is LevelPreviewStage stage)
            stage.DrawRoutes();
    }

    private static void ClosePreview()
    {
        if (StageUtility.GetCurrentStage() is LevelPreviewStage)
            StageUtility.GoToMainStage();
    }

    private void OnGUI()
    {
        if (chapter == null)
            return;

        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("MAPGEN", EditorStyles.boldLabel, GUILayout.Width(80));
                GUILayout.Label("章节", GUILayout.Width(34));
                target = Mathf.Clamp(EditorGUILayout.DelayedIntField(target, GUILayout.Width(55)), 1, 999);
                if (GUILayout.Button("打开 / 新建", EditorStyles.toolbarButton))
                    Run(Load);

                GUILayout.FlexibleSpace();
                if (GUILayout.Button("生成整章", EditorStyles.toolbarButton))
                    Run(Generate);
                if (GUILayout.Button("验证寻路", EditorStyles.toolbarButton))
                    Run(() => message = $"验证通过，{chapter.Validate()} 个目标可达");
                if (GUILayout.Button("导出章节", EditorStyles.toolbarButton))
                    Run(Export);
                if (GUILayout.Button("退出预览", EditorStyles.toolbarButton))
                    ClosePreview();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(248)))
                    Settings();

                using (new EditorGUILayout.VerticalScope(GUILayout.Width(202)))
                    Slots();

                using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true)))
                    Preview();
            }

            EditorGUILayout.HelpBox(message ?? "生成后选择关卡，在隔离的 Scene 视图预览。导出后保留锁定设置。", severity);
        }
    }

    private void Settings()
    {
        var s = chapter.settings;
        scroll = EditorGUILayout.BeginScrollView(scroll);
        float old = EditorGUIUtility.labelWidth;
        EditorGUIUtility.labelWidth = 93;
        EditorGUI.BeginChangeCheck();
        GUILayout.Label($"第 {s.chapter} 章", EditorStyles.boldLabel);
        s.chapterName = EditorGUILayout.TextField("章节名称", s.chapterName);
        s.theme = EditorGUILayout.Popup("地貌", s.theme, new[] { "林地", "秋原" });
        s.seed = EditorGUILayout.IntField("随机种子", s.seed);
        if (GUILayout.Button("随机种子"))
            s.seed = Guid.NewGuid().GetHashCode();

        s.count = EditorGUILayout.IntSlider("每章关数", s.count, 2, 30);
        s.interval = EditorGUILayout.IntSlider("卡点间隔", s.interval, 1, s.count);
        s.campCount = EditorGUILayout.IntSlider("基础营地", s.campCount, 2, 6);
        GUILayout.Space(8);
        GUILayout.Label("地图 · Unity 单位", EditorStyles.boldLabel);
        s.minWidth = EditorGUILayout.IntField("最小宽度", s.minWidth);
        s.maxWidth = EditorGUILayout.IntField("最大宽度", s.maxWidth);
        s.minLength = EditorGUILayout.IntField("最小长度", s.minLength);
        s.maxLength = EditorGUILayout.IntField("最大长度", s.maxLength);
        s.trees = EditorGUILayout.IntSlider("树木密度", s.trees, 0, 100);
        s.rocks = EditorGUILayout.IntSlider("岩石密度", s.rocks, 0, 100);
        s.structures = EditorGUILayout.IntSlider("营帐概率", s.structures, 0, 100);
        s.curvature = EditorGUILayout.IntSlider("弯曲幅度", s.curvature, 0, 48);
        GUILayout.Space(8);
        GUILayout.Label("怪物成长", EditorStyles.boldLabel);
        s.startLevel = Mathf.Max(1, EditorGUILayout.IntField("起始等级", s.startLevel));
        s.growth = EditorGUILayout.IntSlider("每关增幅 %", s.growth, 0, 30);
        s.elitePercent = EditorGUILayout.IntField("精英强度 %", s.elitePercent);
        s.bossPercent = EditorGUILayout.IntField("首领强度 %", s.bossPercent);
        advanced = EditorGUILayout.Foldout(advanced, "角色表编号");
        if (advanced)
        {
            s.guards = Pool("守卫", s.guards);
            s.elites = Pool("精英", s.elites);
            s.boss = EditorGUILayout.IntField("最终首领", s.boss);
        }

        if (EditorGUI.EndChangeCheck())
        {
            dirty = true;
            message = "参数已修改，请重新生成整章。锁定关卡保持原样。";
            severity = MessageType.Info;
        }

        EditorGUIUtility.labelWidth = old;
        GUILayout.Space(10);
        if (GUILayout.Button("生成整章", GUILayout.Height(30)))
            Run(Generate);

        GUILayout.Space(10);
        batch = EditorGUILayout.IntSlider("连续章节", batch, 1, 10);
        if (GUILayout.Button("生成并导出连续章节"))
            Run(Batch);

        EditorGUILayout.EndScrollView();
    }

    private static int[] Pool(string label, int[] values)
    {
        string raw = EditorGUILayout.DelayedTextField(label, string.Join(",", values));
        var parts = raw.Split(',');
        if (parts.All(value => int.TryParse(value, out int id) && id > 0))
            return parts.Select(int.Parse).ToArray();

        return values;
    }

    private void Slots()
    {
        GUILayout.Label("关卡                  营地       锁定", EditorStyles.boldLabel);
        listScroll = EditorGUILayout.BeginScrollView(listScroll);
        for (int i = 0; i < chapter.maps.Count; i++)
        {
            var map = chapter.maps[i];
            using (new EditorGUILayout.HorizontalScope())
            {
                string text = $"{map.chapter}-{map.number:00}   {ranks[map.rank]}       {map.camps.Count}";
                if (GUILayout.Toggle(selected == i, text, "Button", GUILayout.Height(27)) && i != selected)
                {
                    Select(i);
                    if (StageUtility.GetCurrentStage() is LevelPreviewStage)
                        Run(() => LevelPreviewStage.Show(map));
                }

                bool locked = chapter.locked.Contains(map.number);
                if (GUILayout.Toggle(locked, "", GUILayout.Width(22)) != locked)
                {
                    if (locked)
                        chapter.locked.Remove(map.number);
                    else
                        chapter.locked.Add(map.number);
                }
            }
        }

        EditorGUILayout.EndScrollView();
        using (new EditorGUI.DisabledScope(chapter.maps.Count == 0 || chapter.locked.Contains(selected + 1) || dirty))
        {
            if (GUILayout.Button("仅重抽当前关卡"))
                Run(Reroll);
        }
    }

    private void Preview()
    {
        if (chapter.maps.Count == 0)
        {
            EditorGUILayout.HelpBox("设置营地和难度后点击生成整章。", MessageType.Info);
            return;
        }

        var map = chapter.maps[selected];
        var data = map.terrain;
        GUILayout.Label($"{map.chapterName}   {map.chapter}-{map.number:00}   ·   {layouts[data.layout]}", EditorStyles.boldLabel);
        GUILayout.Label($"{data.width / 2} × {data.height / 2}   ·   Lv.{map.monsterLevel}   ·   强度 {map.difficultyPercent}%");
        GUILayout.Label($"怪物 {map.camps.Sum(c => c.monsters.Count)}    场景物件 {data.objects.Count}    种子 {data.seed}");
        var rect = GUILayoutUtility.GetRect(100, 100, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        EditorGUI.DrawRect(rect, new Color(0.08f, 0.11f, 0.13f));
        GUI.DrawTexture(rect, image, ScaleMode.ScaleToFit);

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Scene 全图", GUILayout.Height(26)))
                Run(() => LevelPreviewStage.Show(map));

            routes = GUILayout.Toggle(routes, "警戒圈 / 巡逻线");
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            for (int i = 0; i < map.camps.Count; i++)
            {
                int index = i;
                if (GUILayout.Button($"营地 {i + 1}"))
                    Run(() =>
                    {
                        var stage = StageUtility.GetCurrentStage() as LevelPreviewStage;
                        if (!stage)
                            stage = LevelPreviewStage.Show(map);

                        stage.Frame(index);
                    });
            }
        }
    }

    private void Select(int index)
    {
        selected = index;
        if (image)
            DestroyImmediate(image);
        if (chapter.maps.Count == 0)
            return;

        var data = chapter.maps[index].terrain;
        image = new Texture2D(data.width, data.height, TextureFormat.RGBA32, false);
        var cells = Convert.FromBase64String(data.cells);
        var colors = new Color32[] { new Color32(0, 0, 0, 0), new Color32(80, 144, 92, 255),
            new Color32(228, 202, 149, 255), new Color32(196, 154, 93, 255) };
        image.SetPixels32(cells.Select(value => value >= 128 ? new Color32(36, 76, 60, 255) : colors[value]).ToArray());
        void Dot(MapPoint point, Color color)
        {
            for (int i = -3; i <= 3; i++)
            {
                for (int j = -3; j <= 3; j++)
                {
                    if (i * i + j * j <= 10)
                        image.SetPixel(point.x + i, point.z + j, color);
                }
            }
        }

        Dot(data.start, Color.cyan);
        foreach (var camp in data.camps)
            Dot(camp, new Color(0.92f, 0.24f, 0.15f));
        image.Apply();
    }

    private void Load()
    {
        ClosePreview();
        chapter = LevelChapter.Load(target);
        dirty = false;
        Select(0);
        message = $"当前章节 {target}";
    }

    private void Generate()
    {
        chapter.Generate();
        dirty = false;
        Select(Math.Min(selected, chapter.maps.Count - 1));
        if (StageUtility.GetCurrentStage() is LevelPreviewStage)
            LevelPreviewStage.Show(chapter.maps[selected]);

        message = $"已生成 {chapter.maps.Count} 关，寻路验证通过。点击导出写入项目。";
    }

    private void Reroll()
    {
        var old = chapter.maps[selected];
        chapter.maps[selected] = LevelGenerator.Generate(chapter.settings, old.number, old.revision + 1);
        Select(selected);
        if (StageUtility.GetCurrentStage() is LevelPreviewStage)
            LevelPreviewStage.Show(chapter.maps[selected]);

        message = $"第 {old.number} 关已重新生成。";
    }

    private void Export()
    {
        if (dirty)
            throw new InvalidOperationException("参数已变更，请重新生成整章后导出。");

        chapter.Export();
        message = "已保存到 " + LevelChapter.Folder(chapter.settings.chapter);
    }

    private void Batch()
    {
        int first = chapter.settings.chapter;
        if (first + batch > 1000)
            throw new InvalidOperationException("章节编号不能超过 999。");

        if (!EditorUtility.DisplayDialog("批量导出", $"生成第 {first} 至 {first + batch - 1} 章，替换未锁定的关卡。", "生成", "取消"))
            return;

        var chapters = new List<LevelChapter>();
        for (int i = 0; i < batch; i++)
        {
            var item = i == 0 ? chapter : LevelChapter.Load(first + i);
            if (i != 0)
            {
                item.settings = JsonUtility.FromJson<LevelSettings>(JsonUtility.ToJson(chapter.settings));
                item.settings.chapter += i;
                item.settings.chapterName += " · " + (i + 1);
                item.settings.startLevel += i * item.settings.count;
            }

            item.Generate();
            item.Validate();
            chapters.Add(item);
        }

        foreach (var item in chapters)
            item.Export();

        dirty = false;
        Select(0);
        ClosePreview();
        message = $"已导出 {batch} 章，共 {batch * chapter.settings.count} 关。";
    }

    private void Run(Action action)
    {
        try
        {
            severity = MessageType.Info;
            action();
        }
        catch (Exception exception)
        {
            severity = MessageType.Error;
            message = exception.Message;
        }
    }
}
