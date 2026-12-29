using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Render;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Additive chapter with a borrowed camera and separate party views.</summary>
public sealed class LevelDisplayWorld : DisplayWorld
{
    private readonly HomeDisplayWorld home;
    private readonly HomeCamera controller;
    private readonly Camera camera;
    /// <summary>Only restore village objects that were active at departure.</summary>
    private readonly List<GameObject> suspended = new List<GameObject>();

    /// <summary>Scene owning the shared camera and village controls.</summary>
    private Scene village;
    private Scene scene;
    private GameObject root;
    internal Transform fieldRoot => root.transform;
    private Vector3 previousPosition;
    private Quaternion previousRotation;
    private Transform chief;

    /// <summary>Chief rig used by field gathering.</summary>
    internal Transform chiefView
    {
        get
        {
            return chief;
        }
    }

    /// <summary>Cached once per additive chapter, including later encounters.</summary>
    internal LevelPlant[] plants { get; private set; }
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
        string path = LevelGround.ScenePath(map.chapter);
        if (!Application.CanStreamedLevelBeLoaded(path) || SceneManager.GetSceneByPath(path).isLoaded)
        {
            Fail(new InvalidOperationException($"Chapter is missing from Build Settings or already loaded: {path}"));

            return;
        }

        var loading = SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
        loading.completed += operation =>
        {
            var loaded = SceneManager.GetSceneByPath(path);
            if (state != DisplayWorldState.Loading)
            {
                if (loaded.isLoaded)
                    SceneManager.UnloadSceneAsync(loaded);

                return;
            }

            try
            {
                scene = loaded;
                root = scene.GetRootGameObjects().Single(item => item.name == scene.name);
                plants = root.GetComponentsInChildren<LevelPlant>();
                var spark = home.pickupSpark;
                foreach (var plant in plants)
                {
                    if (plant.isActiveAndEnabled)
                        plant.ShowSpark(spark);
                }

                var shape = home.CloneShape(data.actorId, root.transform);
                AddShape(data.actorId, shape);
                chief = shape.transform;
                chief.position = LevelGround.Position(map.SpawnPoint());
                InstallBattlePresentation(shape.battlePresentation, shape.battleResources);
                Enter();
                SetState(DisplayWorldState.Ready);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        };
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
        home.AttachExpeditionHud(combatHud);
        controller.enabled = false;
        village = controller.gameObject.scene;
        SceneManager.SetActiveScene(scene);
        Suspend(home.actorRoot);
        foreach (var item in village.GetRootGameObjects())
        {
            if (item == camera.transform.root.gameObject)
            {
                foreach (var view in item.GetComponentsInChildren<Renderer>())
                {
                    if (view.transform != camera.transform)
                        Suspend(view.gameObject);
                }
            }
            else if (!item.GetComponent<HomeSceneBindings>() && (item.GetComponent<Terrain>()
                || item.GetComponent<Light>() || item.GetComponentInChildren<Renderer>()))
                Suspend(item);
        }

        camera.transform.rotation = Quaternion.Euler(48, 0, 0);
        Follow();
    }

    /// <summary>Stop animation, particles and rendering together while away.</summary>
    /// <param name="item">Village presentation subtree.</param>
    private void Suspend(GameObject item)
    {
        if (item.activeSelf)
        {
            suspended.Add(item);
            item.SetActive(false);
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

    internal void Activate(Dictionary<int, LevelMonster> roster)
    {
        foreach (var pair in roster)
        {
            var unit = pair.Value;
            var shape = CreateShape(unit.characterId);
            shape.transform.localScale *= unit.scalePercent * 0.01f;
            var position = LevelGround.Position(unit.point);
            var heading = LevelGround.Position(unit.watchPoint) - position;
            shape.SetPosition(position);
            if (heading != Vector3.zero)
                shape.SetEulerAngles(Quaternion.LookRotation(heading).eulerAngles);
            BindShape(pair.Key, shape);
        }
    }

    protected override ActorShape CreateShape(int actorType)
    {
        return ShapePool.GetSingleton().Rent(home.GetMonsterTemplate(Math.Abs(actorType)), root.transform);
    }

    protected override void OnShutdown()
    {
        if (entered)
        {
            if (village.isLoaded)
                SceneManager.SetActiveScene(village);

            foreach (var item in suspended)
            {
                if (item)
                    item.SetActive(true);
            }

            suspended.Clear();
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

        base.OnShutdown();
    }
}
