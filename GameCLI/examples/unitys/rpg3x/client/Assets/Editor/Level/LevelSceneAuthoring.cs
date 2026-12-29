using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Oathx.MapGen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>Seed an editable chapter once, then read its saved layout for subsequent bakes.</summary>
internal static class LevelSceneAuthoring
{
    /// <summary>Seed the first saved layout without overwriting an existing chapter.</summary>
    /// <param name="id">Chapter number.</param>
    internal static void Create(int id)
    {
        string path = LevelGround.ScenePath(id);
        if (File.Exists(path))
            throw new IOException("章节场景已经存在，请打开编辑。");

        var data = LevelMapGenWindow.Export(id);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            SceneManager.MoveGameObjectToScene(root, scene);
            Populate(root.transform, data);
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new IOException("无法保存 " + path);
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }

        Register(id);
    }

    /// <summary>Enable the chapter in Build Settings without changing other entries.</summary>
    /// <param name="id">Chapter number.</param>
    internal static void Register(int id)
    {
        string path = LevelGround.ScenePath(id);
        var scenes = EditorBuildSettings.scenes.ToList();
        var entry = scenes.Find(item => item.path == path);
        if (entry == null)
            scenes.Add(new EditorBuildSettingsScene(path, true));
        else if (!entry.enabled)
            entry.enabled = true;
        else
            return;

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    /// <summary>Read the open layout or temporarily load a saved chapter.</summary>
    /// <param name="plan">Chapter terrain and encounter definitions.</param>
    /// <returns>A validated route for every stage.</returns>
    internal static LevelRoute Read(LevelRegionPlan plan)
    {
        string path = LevelGround.ScenePath(plan.chapter);
        if (!File.Exists(path))
            return plan.Build();

        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return LevelRoute.Load(plan.chapter);

        var scene = SceneManager.GetSceneByPath(path);
        bool temporary = !scene.isLoaded;
        if (temporary)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        try
        {
            var root = scene.GetRootGameObjects().Single(node => node.name == scene.name).transform;

            return Bake(plan, root);
        }
        finally
        {
            if (temporary)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Focus the requested stage in its editable scene.</summary>
    /// <param name="id">Chapter number.</param>
    /// <param name="stage">Stage number or zero for the full chapter.</param>
    internal static void Open(int id, int stage = 0)
    {
        StageUtility.GoToMainStage();
        string path = LevelGround.ScenePath(id);
        var scene = SceneManager.GetSceneByPath(path);
        if (!scene.isLoaded)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            scene = EditorSceneManager.OpenScene(path);
        }

        var root = scene.GetRootGameObjects().Single(node => node.name == scene.name).transform;
        var center = stage == 0 ? new Vector3(64, 0, 64) : root.Find($"MonsterPoints/{stage:00}").GetChild(0).position;
        var view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
        view.LookAt(center, Quaternion.Euler(stage == 0 ? 80 : 53, 0, 0), stage == 0 ? 94 : 17, true, true);
        view.Repaint();
    }

    /// <summary>Pick actual saved transforms with the regular scene move tool.</summary>
    /// <param name="id">Chapter number.</param>
    internal static void DrawPoints(int id)
    {
        var scene = SceneManager.GetSceneByPath(LevelGround.ScenePath(id));
        if (!scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        var root = scene.GetRootGameObjects().FirstOrDefault(node => node.name == scene.name);
        if (!root)
            return;

        var spawn = root.transform.Find("SpawnPoints");
        var enemies = root.transform.Find("MonsterPoints");
        if (!spawn || !enemies)
            return;

        using (new Handles.DrawingScope(Color.cyan))
        {
            foreach (Transform node in spawn)
            {
                DrawPoint(node, .55f);
                Handles.Label(node.position + Vector3.up, node.name == "Start" ? "出生点" : "入口 " + node.name);
            }
        }

        using (new Handles.DrawingScope(Color.red))
        {
            foreach (Transform group in enemies)
            {
                foreach (Transform node in group)
                {
                    bool boss = node.name == "Boss";
                    DrawPoint(node, boss || node.name == "Elite" ? .8f : .38f);
                    if (boss)
                        Handles.Label(node.position + Vector3.up, "☠ BOSS");
                }
            }
        }
    }

    /// <summary>Select the authored transform when its marker is clicked.</summary>
    /// <param name="node">Scene transform.</param>
    /// <param name="radius">Marker radius in world units.</param>
    private static void DrawPoint(Transform node, float radius)
    {
        var point = node.position + Vector3.up * .1f;
        if (Handles.Button(point, Quaternion.identity, radius, radius, Handles.SphereHandleCap))
            Selection.activeTransform = node;
    }

    /// <summary>Add a node in the same additive scene as its parent.</summary>
    /// <param name="parent">Parent in the chapter scene.</param>
    /// <param name="name">Hierarchy name or relative path.</param>
    /// <returns>The newly attached transform.</returns>
    private static Transform Child(Transform parent, string name)
    {
        var node = new GameObject(name);
        SceneManager.MoveGameObjectToScene(node, parent.gameObject.scene);
        node.transform.SetParent(parent, false);

        return node.transform;
    }

    /// <summary>Bind static art with baked contact shadows.</summary>
    /// <param name="node">Scene transform.</param>
    /// <param name="mesh">Shared model mesh.</param>
    /// <param name="material">Shared surface material.</param>
    private static void Attach(Transform node, Mesh mesh, Material material)
    {
        node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = node.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(node.gameObject, StaticEditorFlags.BatchingStatic);
    }

    /// <summary>Build the initial chapter hierarchy from the original plan.</summary>
    /// <param name="root">Chapter root.</param>
    /// <param name="data">Generated route and initial placements.</param>
    private static void Populate(Transform root, LevelRoute data)
    {
        int chapter = data.stages[0].chapter;
        string folder = Path.GetDirectoryName(LevelRoute.PathFor(chapter)).Replace('\\', '/');
        var ground = AssetDatabase.LoadAssetAtPath<Mesh>(folder + "/Ground.asset");
        if (!ground)
        {
            ground = LevelGround.Plane(data.terrain);
            AssetDatabase.CreateAsset(ground, folder + "/Ground.asset");
        }

        var surface = AssetDatabase.LoadAssetAtPath<Material>(folder + "/Ground.mat");
        if (!surface)
        {
            surface = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
            surface.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LevelGround.TexturePath(chapter)));
            surface.SetFloat("_Smoothness", 0);
            surface.SetColor("_BaseColor", new Color(.81f, .81f, .81f));
            AssetDatabase.CreateAsset(surface, folder + "/Ground.mat");
        }

        Attach(Child(root, "Ground"), ground, surface);
        Attach(Child(root, "Walls"), AssetDatabase.LoadAssetAtPath<Mesh>(LevelGround.WallPath(chapter)),
            AssetDatabase.LoadAssetAtPath<Material>(LevelEnvironment.shared));
        var buildings = Child(root, "Buildings");
        var trees = Child(root, "Trees");
        var decor = Child(root, "Decorations");
        foreach (var item in data.terrain.objects)
        {
            string key = LevelEnvironment.Key(item);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(LevelEnvironment.Path(key));
            var group = item.kind == "Tree" ? trees :
                item.kind == "Stone" || item.kind == "Barrel" || item.kind == "Crate" || item.kind == "Logs" ||
                item.kind == "Fire" || item.kind == "Bush" || item.kind == "Chest" ? decor : buildings;
            var node = Child(group, Path.GetFileName(key));
            Attach(node, mesh, AssetDatabase.LoadAssetAtPath<Material>(LevelEnvironment.MaterialPath(key)));
            LevelEnvironment.Place(node.gameObject, mesh, item);
        }

        var sun = Child(root, "LevelSun").gameObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(52, -30, 0);
        sun.intensity = 1.15f;
        var spawn = Child(root, "SpawnPoints");
        var enemies = Child(root, "MonsterPoints");
        spawn.tag = enemies.tag = "EditorOnly";
        Child(spawn, "Start").position = LevelGround.Position(data.terrain.start);
        foreach (var stage in data.stages)
        {
            var camp = stage.camps[0];
            string key = stage.number.ToString("00");
            Child(spawn, key).position = LevelGround.Position(camp.entry);
            var group = Child(enemies, key);
            for (int i = 0; i < camp.monsters.Count; i++)
            {
                var unit = camp.monsters[i];
                string name = unit.rank == 4 ? "Boss" : unit.rank == 3 ? "Elite" : $"Guard_{i + 1:00}";
                Child(group, name).position = LevelGround.Position(unit.point);
            }
        }
    }

    /// <summary>Locate the half-unit navigation cell below a marker.</summary>
    /// <param name="position">World position.</param>
    /// <returns>The containing grid cell.</returns>
    private static MapPoint Cell(Vector3 position)
    {
        if (position.x < 0 || position.x >= 128 || position.z < 0 || position.z >= 128)
            throw new InvalidDataException($"超出章节范围 {position}");

        return new MapPoint(Mathf.FloorToInt(position.x * 2), Mathf.FloorToInt(position.z * 2));
    }

    /// <summary>Read a saved marker in top-down plan coordinates.</summary>
    /// <param name="root">Chapter root.</param>
    /// <param name="name">Hierarchy name or relative path.</param>
    /// <returns>The center of the authored cell in design units.</returns>
    private static int[] Marker(Transform root, string name)
    {
        var node = root.Find(name);
        if (!node || !node.gameObject.activeInHierarchy)
            throw new InvalidDataException("缺少点位 " + name);

        var point = Cell(node.position);

        return new[] { point.x * 5 + 2, (255 - point.z) * 5 + 2 };
    }

    /// <summary>Rebuild footprints and encounter positions from the edited hierarchy.</summary>
    /// <param name="plan">Chapter terrain and encounter definitions.</param>
    /// <param name="root">Chapter root.</param>
    /// <returns>Validated navigation and spawn data.</returns>
    private static LevelRoute Bake(LevelRegionPlan plan, Transform root)
    {
        foreach (string key in new[] { "Ground", "Walls" })
        {
            var node = root.Find(key);
            if (!node || !node.gameObject.activeInHierarchy || node.localToWorldMatrix != Matrix4x4.identity)
                throw new InvalidDataException(key + " 为章节固定图层，请在源配置中调整地面和城墙。");
        }

        plan.start = Marker(root, "SpawnPoints/Start");
        for (int i = 0; i < plan.stages.Length; i++)
        {
            var stage = plan.stages[i];
            string key = (i + 1).ToString("00");
            stage.entry = Marker(root, "SpawnPoints/" + key);
            string group = "MonsterPoints/" + key + "/";
            for (int j = 0; j < stage.points.Length; j++)
                stage.points[j] = Marker(root, group + $"Guard_{j + 1:00}");

            if (stage.elite != null)
                stage.elite = Marker(root, group + "Elite");

            if (stage.boss != null)
                stage.boss = Marker(root, group + "Boss");
        }

        var ground = root.Find("Ground");
        var walls = root.Find("Walls");
        var cover = root.Find("GroundCover");
        var models = LevelEnvironment.ModelIndex();
        var objects = new List<MapPlacement>();
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.transform == ground || filter.transform == walls)
                continue;

            if ((cover && filter.transform.IsChildOf(cover)) || filter.transform.parent.TryGetComponent<LevelPlant>(out _))
                continue;

            var mesh = filter.sharedMesh;
            if (!mesh || !models.TryGetValue(AssetDatabase.GetAssetPath(mesh), out var model))
                throw new InvalidDataException("未登记的关卡模型 " + filter.name);

            var bounds = mesh.bounds;
            var scale = filter.transform.lossyScale;
            float size = Mathf.Max(bounds.size.x * Mathf.Abs(scale.x), bounds.size.z * Mathf.Abs(scale.z));
            objects.Add(new MapPlacement
            {
                kind = model.kind,
                variant = model.variant,
                point = Cell(filter.TryGetComponent<LevelPlant>(out _) ? filter.transform.position : filter.transform.TransformPoint(bounds.center)),
                radius = Mathf.Max(1, Mathf.RoundToInt(size / .94f)),
                yaw = Mathf.RoundToInt(Mathf.DeltaAngle(0, filter.transform.eulerAngles.y))
            });
        }

        plan.props = objects.Select(item => new LevelRegionPlan.Landmark
        {
            kind = item.kind, x = item.point.x * 5 + 2, y = (255 - item.point.z) * 5 + 2,
            radius = item.radius, yaw = item.yaw
        }).ToArray();

        var route = plan.Build(objects);
        foreach (var plant in root.GetComponentsInChildren<LevelPlant>())
            route.harvests.Add(plant.cell, plant.resourceId);

        return route;
    }
}
