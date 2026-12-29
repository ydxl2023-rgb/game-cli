using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Oathx.MapGen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Isolated Scene view stage. Opening a generated level never edits the user's scene.</summary>
public sealed class LevelPreviewStage : PreviewSceneStage
{
    private LevelMap level;
    private Material surface;
    private Mesh ground;
    private Mesh walls;
    private Texture2D palette;
    private GameObject content;

    /// <summary>Open a preview or switch the current stage to a different slot.</summary>
    public static LevelPreviewStage Show(LevelMap map)
    {
        var stage = StageUtility.GetCurrentStage() as LevelPreviewStage;
        if (!stage)
        {
            stage = CreateInstance<LevelPreviewStage>();
            StageUtility.GoToStage(stage, true);
        }

        stage.Build(map);
        stage.Frame(-1);
        return stage;
    }

    protected override GUIContent CreateHeaderContent()
    {
        return new GUIContent("MapGen · 关卡预览");
    }

    protected override void OnCloseStage()
    {
        Release();
        base.OnCloseStage();
    }

    private void Release()
    {
        if (content)
            DestroyImmediate(content);
        if (surface)
            DestroyImmediate(surface);
        if (palette)
            DestroyImmediate(palette);
        if (walls)
            DestroyImmediate(walls);
        if (ground)
            DestroyImmediate(ground);
    }

    /// <summary>Inspect a camp or fit the whole route in the Scene view.</summary>
    public void Frame(int index)
    {
        var view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
        bool detail = index >= 0;
        var center = detail ? LevelGround.Position(level.camps[index].center)
            : new Vector3(level.terrain.width * 0.25f, 0, level.terrain.height * 0.25f);
        view.sceneLighting = false;
        view.LookAt(center, detail ? Quaternion.Euler(43, 32, 0) : Quaternion.Euler(72, 0, 0),
            detail ? 14f : level.terrain.height * 0.35f, true, true);
        view.Repaint();
    }

    private GameObject Node(string label, Transform parent)
    {
        var node = new GameObject(label);
        SceneManager.MoveGameObjectToScene(node, scene);
        node.transform.SetParent(parent, false);
        return node;
    }

    private void Build(LevelMap map)
    {
        Release();
        level = map;
        content = Node($"Level {map.chapter}-{map.number:00}", null);
        var plan = LevelRegionPlan.Load(map.chapter);
        ground = LevelGround.Plane(map.terrain);
        palette = new LevelLandscape().Bake(plan, map);
        walls = new LevelWallMesh().Build(plan);
        LevelEnvironment.AttachWalls(Node("Ramparts", content.transform), walls,
            AssetDatabase.LoadAssetAtPath<Material>(LevelEnvironment.shared));
        surface = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
        surface.SetTexture("_BaseMap", palette);
        surface.SetFloat("_Smoothness", 0);
        surface.SetColor("_BaseColor", new Color(0.81f, 0.81f, 0.81f));
        content.AddComponent<MeshFilter>().sharedMesh = ground;
        content.AddComponent<MeshRenderer>().sharedMaterial = surface;
        var decor = Node("Environment", content.transform);
        foreach (var item in map.terrain.objects)
        {
            string key = LevelEnvironment.Key(item);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(LevelEnvironment.Path(key));
            if (!mesh)
                throw new System.IO.FileNotFoundException(key);

            var node = Node(key, decor.transform);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            node.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(LevelEnvironment.MaterialPath(key));
            LevelEnvironment.Place(node, mesh, item);
        }

        var file = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Data/Jsons/Excels/CharacterConfig.bytes");
        var characters = JsonConvert.DeserializeObject<Config.CharacterConfig>(file.text).data;
        Node("Spawn", content.transform).transform.position = LevelGround.Position(map.terrain.start);
        foreach (var camp in map.camps)
        {
            var group = Node("Camp " + (map.camps.IndexOf(camp) + 1), content.transform);
            group.transform.position = LevelGround.Position(camp.center);
            foreach (var actor in camp.monsters)
            {
                var config = characters[actor.characterId];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(config.Skeleton);
                var unit = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                unit.name = $"{actor.characterId} · {prefab.name}";
                unit.transform.SetParent(group.transform, false);
                unit.transform.position = LevelGround.Position(actor.point);
                unit.transform.localScale = Vector3.one * (float)config.Scale * actor.scalePercent / 100f;
                unit.transform.forward = actor.rank > 0 || actor.point.DistanceSquared(camp.center) == 0 ? Vector3.back : (group.transform.position - unit.transform.position).normalized;
            }
        }
    }

    /// <summary>Optional route overlays in Scene view only.</summary>
    public void DrawRoutes()
    {
        if (!content)
            return;

        using (new Handles.DrawingScope(new Color(0.5f, 1f, 0.85f)))
        {
            var origin = LevelGround.Position(level.terrain.start);
            Handles.DrawWireDisc(origin, Vector3.up, 2f);
            Handles.Label(origin + Vector3.up, "出生点");
            foreach (var camp in level.camps)
            {
                using (new Handles.DrawingScope(Color.red))
                {
                    foreach (var unit in camp.monsters)
                    {
                        var pos = LevelGround.Position(unit.point) + Vector3.up * 2;
                        Handles.DrawSolidDisc(pos, Vector3.up, unit.rank == 0 ? .55f : 1.15f);
                        if (unit.rank == 4)
                            Handles.Label(pos, "☠ BOSS");
                    }
                }

                foreach (var actor in camp.monsters.Where(unit => unit.patrol.Count > 0))
                {
                    var points = actor.patrol.Prepend(actor.point).Select(LevelGround.Position).ToArray();
                    Handles.DrawAAPolyLine(3f, points);
                }
            }
        }
    }
}
