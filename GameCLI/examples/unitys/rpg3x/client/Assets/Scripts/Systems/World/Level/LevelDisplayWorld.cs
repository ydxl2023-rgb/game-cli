using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Render;
using Oathx.Bundle.Assets;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Generated stage with a borrowed camera and separate party views.</summary>
public sealed class LevelDisplayWorld : DisplayWorld
{
    private readonly HomeDisplayWorld home;
    private readonly HomeCamera controller;
    private readonly Camera camera;
    private readonly List<Renderer> hidden = new List<Renderer>();
    private readonly List<Behaviour> disabled = new List<Behaviour>();
    private readonly Dictionary<int, int> scales = new Dictionary<int, int>();
    private Scene scene;
    private GameObject root;
    private Mesh ground;
    private Material material;
    private Texture2D palette;
    private Vector3 previousPosition;
    private Quaternion previousRotation;
    private Transform chief;
    private bool entered;
    private CameraClearFlags flags;
    private Color background;

    public LevelDisplayWorld(HomeDisplayWorld source, HomeCamera view)
    {
        home = source;
        controller = view;
        camera = view.GetComponent<Camera>();
        combatHud.camera = camera;
    }

    protected override void OnStartup()
    {
        var data = (LevelWorldConfigure)configure;
        var map = data.level;
        var keys = map.terrain.objects.Select(LevelEnvironment.Key).Distinct().ToArray();
        var paths = keys.Select(LevelEnvironment.Path).Append(LevelEnvironment.shared).ToArray();
        XRes.LoadMultiAsync<Object>(paths, assets =>
        {
            if (state != DisplayWorldState.Loading)
                return;

            try
            {
                scene = SceneManager.CreateScene($"Level{map.chapter:000}{map.number:00}");
                root = new GameObject("LevelMap");
                SceneManager.MoveGameObjectToScene(root, scene);
                var shape = home.CloneShape(data.actorId, root.transform);
                AddShape(data.actorId, shape);
                chief = shape.transform;
                chief.position = LevelGround.Position(map.terrain.start);
                InstallBattlePresentation(shape.battlePresentation, shape.battleResources);
                Build(map, keys, assets);
                Enter();
                SetState(DisplayWorldState.Ready);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        });
    }

    private void Build(LevelMap map, string[] keys, Object[] assets)
    {
        ground = LevelGround.Build(map, out palette);
        LevelGround.PreviewShadows(map, palette, false);
        material = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
        material.SetTexture("_BaseMap", palette);
        material.SetFloat("_Smoothness", 0);
        material.SetColor("_BaseColor", new Color(0.81f, 0.81f, 0.81f));
        root.AddComponent<MeshFilter>().sharedMesh = ground;
        root.AddComponent<MeshRenderer>().sharedMaterial = material;
        var shared = (Material)assets[keys.Length];
        var meshes = keys.Select((key, i) => (key, mesh: (Mesh)assets[i])).ToDictionary(x => x.key, x => x.mesh);
        foreach (var item in map.terrain.objects)
        {
            string key = LevelEnvironment.Key(item);
            var mesh = meshes[key];
            var node = new GameObject(key);
            node.transform.SetParent(root.transform, false);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            node.AddComponent<MeshRenderer>().sharedMaterial = shared;
            LevelEnvironment.Place(node, mesh, item);
        }

        var sun = new GameObject("LevelSun").AddComponent<Light>();
        sun.transform.SetParent(root.transform, false);
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(52, -30, 0);
        sun.intensity = 1.15f;
    }

    private void Enter()
    {
        flags = camera.clearFlags;
        background = camera.backgroundColor;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.12f, 0.23f, 0.29f);
        previousPosition = camera.transform.position;
        previousRotation = camera.transform.rotation;
        entered = true;
        home.combatHud.SetVisible(false);
        controller.enabled = false;
        foreach (var item in controller.gameObject.scene.GetRootGameObjects())
        {
            foreach (var terrain in item.GetComponentsInChildren<Terrain>())
                Disable(terrain);

            foreach (var light in item.GetComponentsInChildren<Light>())
                Disable(light);

            foreach (var view in item.GetComponentsInChildren<Renderer>())
            {
                if (view.forceRenderingOff)
                    continue;

                view.forceRenderingOff = true;
                hidden.Add(view);
            }
        }

        camera.transform.rotation = Quaternion.Euler(48, 0, 0);
        Follow();
    }

    private void Disable(Behaviour view)
    {
        if (view.enabled)
        {
            disabled.Add(view);
            view.enabled = false;
        }
    }

    private void Follow()
    {
        var target = chief.position + Vector3.forward * 5;
        target.z = Mathf.Clamp(target.z, 15, ((LevelWorldConfigure)configure).level.terrain.height * 0.5f - 22);
        camera.transform.position = target - camera.transform.forward * 95;
    }

    public bool Project(Vector2 screen, out Vector3 point)
    {
        var ray = camera.ScreenPointToRay(screen);
        bool hit = new Plane(Vector3.up, 0).Raycast(ray, out float distance);
        point = ray.GetPoint(distance);
        return hit;
    }

    public override void Update(float deltaTime, float interpolation)
    {
        base.Update(deltaTime, interpolation);
        Follow();
    }

    public void SetScales(Dictionary<int, int> sizes)
    {
        foreach (var pair in sizes)
            scales.Add(pair.Key, pair.Value);
    }

    public override void Apply(FightFrame frame)
    {
        base.Apply(frame);
        if (scales.Count == 0)
            return;

        foreach (var pair in scales.ToArray())
        {
            if (TryGetView(pair.Key, out var view))
            {
                view.localScale *= pair.Value * 0.01f;
                scales.Remove(pair.Key);
            }
        }
    }

    protected override ActorShape CreateShape(int actorType)
    {
        return ShapePool.GetSingleton().Rent(home.GetMonsterTemplate(Math.Abs(actorType)), root.transform);
    }

    protected override void OnShutdown()
    {
        foreach (var view in hidden)
        {
            if (view)
                view.forceRenderingOff = false;
        }

        foreach (var view in disabled)
        {
            if (view)
                view.enabled = true;
        }

        if (entered)
        {
            home.combatHud.SetVisible(true);
            camera.transform.SetPositionAndRotation(previousPosition, previousRotation);
            camera.clearFlags = flags;
            camera.backgroundColor = background;
            controller.enabled = true;
        }

        if (root)
            root.SetActive(false);

        if (scene.IsValid())
            SceneManager.UnloadSceneAsync(scene);

        Object.Destroy(ground);
        Object.Destroy(material);
        Object.Destroy(palette);
        base.OnShutdown();
    }
}
