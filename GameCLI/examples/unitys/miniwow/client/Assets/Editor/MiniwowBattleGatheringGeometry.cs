using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Measures original camp anchors and native model sizes without entering Play or reading saves.</summary>
[InitializeOnLoad]
public static class MiniwowBattleGatheringGeometry
{
    /// <summary>Explicit editor-only inspection request.</summary>
    private const string request = "Library/MW024/gather-geometry.request";

    /// <summary>Registers the edit-mode measurement worker.</summary>
    static MiniwowBattleGatheringGeometry()
    {
        EditorApplication.update += InspectRequested;
    }

    /// <summary>Runs only after an explicit request while runtime code is stopped.</summary>
    private static void InspectRequested()
    {
        if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode
            || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        string operation = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            if (operation == "motion")
                InspectMotion();
            else
                Inspect();
        }
        catch (Exception error)
        {
            File.WriteAllText("Library/MW024/gather-geometry.error", error.ToString());
            Debug.LogException(error);
        }
    }

    /// <summary>Projects original points and model meshes through the reference camera and navigation.</summary>
    private static void Inspect()
    {
        var document = JObject.Parse(File.ReadAllText("../tools/main-scene/scene.json"));
        var nodes = document["nodes"].Cast<JObject>().ToDictionary(node => (string)node["id"]);
        var root = new GameObject("BattleGatheringGeometryRoot");
        var navigation = AssetDatabase.LoadAssetAtPath<NavMeshData>(
            "Assets/Data/Scenes/Town/OriginalTownNavigation.asset");
        NavMeshDataInstance registration = NavMesh.AddNavMeshData(navigation);
        try
        {
            var cameraObject = new GameObject("ReferenceCampCamera");
            cameraObject.transform.SetParent(root.transform, false);
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.aspect = 720f / 1600f;
            camera.fieldOfView = (float)nodes["668"]["camera"]["field of view"];
            camera.nearClipPlane = .3f;
            camera.farClipPlane = 260f;
            camera.transform.rotation = WorldMatrix(nodes["668"], nodes).rotation;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.cullingMask = 1 << 29;
            Vector3 focus = new Vector3(30.45072f, 91.77188f, 65.66465f);
            Vector3 forward = camera.transform.forward;
            Vector3 handle = focus - forward * (focus.y / forward.y);
            var navigationSource = JObject.Parse(File.ReadAllText(
                "../extracted-resources/assets/data/scenes/building_sdc/building_sdc/navmesh-mesh.asset.json"));
            var filter = new NavMeshQueryFilter {
                agentTypeID = (int)navigationSource["m_AgentTypeID"],
                areaMask = NavMesh.AllAreas
            };

            var records = new List<object>();
            int[] models = { 20029, 20033, 20025 };
            for (int index = 0; index < models.Length; index++)
            {
                var node = nodes.Values.Single(value => (string)value["name"] == "GatherPoint" + (index + 1));
                Vector3 target = WorldMatrix(node, nodes).MultiplyPoint3x4(Vector3.zero) + Vector3.right * 1.5f;
                if (!NavMesh.SamplePosition(target, out var ground, 3f, filter))
                    throw new InvalidOperationException("Reference gathering point is outside the recovered navigation.");

                var shapeObject = new GameObject("NativeHero" + models[index]);
                shapeObject.layer = 29;
                shapeObject.transform.SetParent(root.transform, false);
                shapeObject.transform.SetPositionAndRotation(ground.position, Quaternion.Euler(30f, -135f, 0f));
                float nativeScale = 1.65f * (models[index] == 20025 ? 1.053f : 1f);
                shapeObject.transform.localScale = Vector3.one * nativeScale;
                var data = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(
                    "Assets/Data/Scenes/Town/Spine/hero_" + models[index] + "/Skeleton.asset");
                var shape = SkeletonAnimation.AddToGameObject(shapeObject, data);
                shape.AnimationState.SetAnimation(0, ActorAnimationNames.idle, true);
                shape.Update(.25f);
                shape.LateUpdate();
                var renderer = shape.GetComponent<MeshRenderer>();
                renderer.sortingOrder = index;
                var healthTemplate = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Data/Scenes/FirstBattle/Health/GatheringHealth.prefab");
                if (healthTemplate)
                {
                    var health = UnityEngine.Object.Instantiate(healthTemplate, root.transform, false);
                    health.transform.SetPositionAndRotation(ground.position + Vector3.down * .1f,
                        Quaternion.Euler(30f, -135f, 0f));
                    health.transform.localScale = Vector3.one * 1.65f;
                    foreach (var child in health.GetComponentsInChildren<Transform>())
                        child.gameObject.layer = 29;
                    health.GetComponent<BattleGatheringHealth>().Show(1f);
                }
                foreach (float zoom in new[] { 160f, 145f })
                {
                    camera.transform.position = handle - forward * zoom;
                    Bounds bounds = renderer.bounds;
                    Vector2 minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
                    Vector2 maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
                    for (int corner = 0; corner < 8; corner++)
                    {
                        Vector3 point = bounds.center + Vector3.Scale(bounds.extents, new Vector3(
                            (corner & 1) == 0 ? -1 : 1,
                            (corner & 2) == 0 ? -1 : 1,
                            (corner & 4) == 0 ? -1 : 1));
                        Vector2 projected = Project(camera, point);
                        minimum = Vector2.Min(minimum, projected);
                        maximum = Vector2.Max(maximum, projected);
                    }

                    records.Add(new {
                        model = models[index],
                        zoom,
                        nativeScale,
                        target = Coordinates(target),
                        ground = Coordinates(ground.position),
                        foot = Coordinates(Project(camera, ground.position)),
                        health = Coordinates(Project(camera, ground.position + Vector3.down * .1f)),
                        meshMinimum = Coordinates(minimum),
                        meshMaximum = Coordinates(maximum)
                    });
                }
            }

            camera.transform.position = handle - forward * 145f;
            var texture = new RenderTexture(720, 1600, 16, RenderTextureFormat.ARGB32);
            var image = new Texture2D(720, 1600, TextureFormat.RGBA32, false);
            RenderTexture previous = RenderTexture.active;
            try
            {
                camera.targetTexture = texture;
                camera.Render();
                RenderTexture.active = texture;
                image.ReadPixels(new Rect(0, 0, 720, 1600), 0, 0);
                image.Apply();
                File.WriteAllBytes("Library/MW024/gather-native-models.png", image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(image);
                UnityEngine.Object.DestroyImmediate(texture);
            }

            File.WriteAllText("Library/MW024/gather-geometry.json", JsonConvert.SerializeObject(
                records, Formatting.Indented, new JsonSerializerSettings { ReferenceLoopHandling = ReferenceLoopHandling.Ignore }));
        }
        finally
        {
            registration.Remove();
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    /// <summary>Reads the neutral source hierarchy without opening or saving a Unity scene.</summary>
    /// <param name="node">Original transform record.</param>
    /// <param name="nodes">Original scene hierarchy.</param>
    /// <returns>Recovered world transformation.</returns>
    private static Matrix4x4 WorldMatrix(JObject node, Dictionary<string, JObject> nodes)
    {
        var rotation = node["rotation"];
        var local = Matrix4x4.TRS(Vector(node["position"]), new Quaternion(
            (float)rotation["x"], (float)rotation["y"], (float)rotation["z"], (float)rotation["w"]),
            Vector(node["scale"]));
        string parent = (string)node["parent"];

        return nodes.TryGetValue(parent, out var owner) ? WorldMatrix(owner, nodes) * local : local;
    }

    /// <summary>Converts a neutral vector to Unity coordinates.</summary>
    /// <param name="value">Original vector components.</param>
    /// <returns>Recovered vector.</returns>
    private static Vector3 Vector(JToken value)
    {
        return new Vector3((float)value["x"], (float)value["y"], (float)value["z"]);
    }

    /// <summary>Projects into the reference 720-by-1600 top-left pixel frame.</summary>
    /// <param name="camera">Original camera pose and lens.</param>
    /// <param name="point">World point.</param>
    /// <returns>Native screen pixel coordinates.</returns>
    private static Vector2 Project(Camera camera, Vector3 point)
    {
        Vector3 viewport = camera.WorldToViewportPoint(point);

        return new Vector2(viewport.x * 720f, (1f - viewport.y) * 1600f);
    }

    /// <summary>Keeps evidence vectors detached from Unity's recursively computed properties.</summary>
    /// <param name="value">World position.</param>
    /// <returns>Only the recorded coordinate components.</returns>
    private static object Coordinates(Vector3 value)
    {
        return new { value.x, value.y, value.z };
    }

    /// <summary>Keeps evidence screen vectors limited to their two actual components.</summary>
    /// <param name="value">Native pixel coordinates.</param>
    /// <returns>Only the recorded coordinate components.</returns>
    private static object Coordinates(Vector2 value)
    {
        return new { value.x, value.y };
    }

    /// <summary>Exercises the actual native deployment view in edit mode without starting account systems.</summary>
    private static void InspectMotion()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        string before = RegistryFingerprint();
        var fields = typeof(Config.Excel).GetFields().Where(field => field.IsPublic && field.IsStatic
            && field.IsInitOnly).ToDictionary(field => field, field => field.GetValue(null));
        var root = new GameObject("BattleGatheringMotionPreview") { hideFlags = HideFlags.HideAndDontSave };
        var cameraObject = new GameObject("ReadOnlyCampCamera");
        cameraObject.transform.SetParent(root.transform, false);
        var camera = cameraObject.AddComponent<Camera>();
        camera.enabled = false;
        camera.aspect = 720f / 1600f;
        camera.fieldOfView = 25f;
        camera.nearClipPlane = .3f;
        camera.farClipPlane = 260f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.clear;
        camera.cullingMask = 1;
        var target = new RenderTexture(720, 1600, 16, RenderTextureFormat.ARGB32);
        var pixels = new Texture2D(720, 1600, TextureFormat.RGBA32, false);
        camera.targetTexture = target;
        var navigation = AssetDatabase.LoadAssetAtPath<NavMeshData>(
            "Assets/Data/Scenes/Town/OriginalTownNavigation.asset");
        NavMeshDataInstance registration = NavMesh.AddNavMeshData(navigation);
        BattlePassageView passage = null;
        HeroEntity[] party = null;
        var evidence = new List<object>();
        string directory = "Library/MW024/Motion/" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(directory);
        try
        {
            var configuration = Directory.GetFiles("Assets/Data/Jsons/Excels", "*.bytes")
                .Select(AssetDatabase.LoadAssetAtPath<TextAsset>).Cast<UnityEngine.Object>().ToArray();
            var loader = typeof(GamePlugin).GetMethod("ReadConfigFiles", flags);
            bool loaded = (bool)loader.Invoke(new GamePlugin(), new object[] { typeof(GamePlugin).Assembly, configuration });
            if (!loaded)
                throw new InvalidOperationException("The product's actual configuration loader rejected the preview.");

            party = Config.Excel.fightLaneConfig.Values.Where(lane => lane.StageID == 101001)
                .OrderBy(lane => lane.Lane).Select(lane => new HeroEntity(new HomeVillageSave {
                    heroId = lane.HeroID,
                    healthPercent = 100
                })).ToArray();
            var report = FightResolver.Resolve(101001, party);
            var source = JObject.Parse(File.ReadAllText("../tools/main-scene/scene.json"));
            var nodes = source["nodes"].Cast<JObject>().ToDictionary(node => (string)node["id"]);
            camera.transform.rotation = WorldMatrix(nodes["668"], nodes).rotation;
            Vector3 forward = camera.transform.forward;
            Vector3 focus = new Vector3(30.45072f, 91.77188f, 65.66465f);
            Vector3 handle = focus - forward * (focus.y / forward.y);
            camera.transform.position = handle - forward * 160f;
            Vector3 Point(string name)
            {
                var node = nodes.Values.Single(value => (string)value["name"] == name);

                return WorldMatrix(node, nodes).MultiplyPoint3x4(Vector3.zero);
            }

            var context = new BattleGatheringSceneAvailable {
                camera = camera,
                points = Enumerable.Range(1, 3).Select(index => Point("GatherPoint" + index)).ToArray(),
                entrance = Point("BattlePoint"),
                transfer = Point("TransferPoint"),
                caster = WorldMatrix(nodes["707"], nodes),
                screenFocus = Point("ScreenFocus"),
                readyCameraPosition = handle - forward * 145f
            };

            var canvasObject = new GameObject("PreviewCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(root.transform, false);
            canvasObject.layer = 5;
            var template = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Battle/UIFight.prefab");
            var hud = UnityEngine.Object.Instantiate(template, canvasObject.transform, false);
            var screen = hud.GetComponent<UIFight>();
            passage = (BattlePassageView)typeof(UIFight).GetField("passage", flags).GetValue(screen);
            bool ready = false;
            typeof(UIFight).GetMethod("Assemble", flags).Invoke(screen,
                new object[] { report, (Action)(() => { }), (Action)(() => ready = true), context });
            var models = (SkeletonAnimation[])typeof(BattleGatheringView).GetField("marchers", flags).GetValue(passage.GetComponent<BattleGatheringView>());
            var mage = (SkeletonAnimation)typeof(BattleGatheringView).GetField("mage", flags).GetValue(passage.GetComponent<BattleGatheringView>());
            var heads = (RectTransform[])typeof(BattleGatheringView).GetField("gatheringHeads", flags).GetValue(passage.GetComponent<BattleGatheringView>());
            var tick = typeof(BattlePassageView).GetMethod("TickGather", flags);
            float elapsed = 0;
            bool departed = false;
            float nextCapture = 0;
            const float delta = 1f / 60f;
            for (int frame = 0; frame < 600; frame++)
            {
                elapsed += delta;
                float zoom = ready ? 145f : 160f;
                float speed = ready ? .75f : 1f;
                camera.transform.position = Vector3.Lerp(camera.transform.position,
                    handle - forward * zoom, speed * 5f * delta);
                if (ready && !departed && elapsed >= 4f)
                {
                    typeof(BattlePassageView).GetMethod("Depart", flags).Invoke(passage, null);
                    departed = true;
                }
                bool complete = (bool)tick.Invoke(passage, new object[] { delta });
                mage.Update(delta);
                mage.LateUpdate();
                foreach (var model in models)
                {
                    model.Update(delta);
                    model.LateUpdate();
                }
                if (elapsed >= nextCapture || complete)
                {
                    nextCapture += .25f;
                    camera.Render();
                    RenderTexture previous = RenderTexture.active;
                    try
                    {
                        RenderTexture.active = target;
                        pixels.ReadPixels(new Rect(0, 0, 720, 1600), 0, 0);
                        pixels.Apply();
                        string file = frame.ToString("D4") + ".png";
                        File.WriteAllBytes(directory + "/" + file, pixels.EncodeToPNG());
                        evidence.Add(new {
                            elapsed,
                            file,
                            ready,
                            departed,
                            complete,
                            portalVisible = (UnityEngine.Object)typeof(BattleGatheringView).GetField("portalEffect", flags).GetValue(passage.GetComponent<BattleGatheringView>()) != null,
                            casterAnimation = mage.AnimationState.GetCurrent(0).Animation.Name,
                            casterTrackTime = mage.AnimationState.GetCurrent(0).TrackTime,
                            casterClipDuration = mage.AnimationState.GetCurrent(0).Animation.Duration,
                            portalLeadIn = (float)typeof(BattleGatheringView).GetField("portalLeadIn", flags).GetValue(passage.GetComponent<BattleGatheringView>()),
                            headScales = heads.Select(head => head.localScale.x).ToArray(),
                            actors = models.Select(model => new {
                                source = model.skeletonDataAsset.skeletonJSON.name,
                                position = Coordinates(model.transform.parent.position),
                                active = model.transform.parent.gameObject.activeSelf,
                                animation = model.AnimationState.GetCurrent(0).Animation.Name
                            }).ToArray()
                        });
                    }
                    finally
                    {
                        RenderTexture.active = previous;
                    }
                }
                if (complete)
                    break;
            }
            if (!ready || !departed)
                throw new InvalidOperationException("Native preview did not reach the actual ready and depart states.");
        }
        finally
        {
            if (passage)
            {
                foreach (string field in new[] { "portalEffect", "nativeGathering", "irisMaterial" })
                {
                    var owned = (UnityEngine.Object)typeof(BattlePassageView).GetField(field, flags).GetValue(passage);
                    if (owned is Component component)
                        UnityEngine.Object.DestroyImmediate(component.gameObject);
                    else if (owned)
                        UnityEngine.Object.DestroyImmediate(owned);
                }
            }
            registration.Remove();
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(pixels);
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(root);
            if (party != null)
                foreach (var hero in party)
                    hero.Destroy();
            foreach (var entry in fields)
                entry.Key.SetValue(null, entry.Value);
            string after = RegistryFingerprint();
            File.WriteAllText(directory + "/evidence.json", JsonConvert.SerializeObject(new {
                mode = "edit-mode-native-presentation-only",
                registryBefore = before,
                registryAfter = after,
                evidence
            }, Formatting.Indented));
            File.WriteAllText("Library/MW024/gather-motion-result.txt", directory);
            if (before != after)
                throw new InvalidOperationException("Read-only editor preview changed the native preference fields.");
        }
    }

    /// <summary>Hashes native preference bytes without invoking PlayerPrefs or account lifecycle code.</summary>
    /// <returns>Stable native-value hashes for the three protected fields.</returns>
    private static string RegistryFingerprint()
    {
        using (var registry = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
            @"Software\Unity\UnityEditor\DefaultCompany\Miniwow", false))
        using (var sha = SHA256.Create())
        {
            var result = new List<object>();
            foreach (string name in new[] { "home.homeentity.village_h2293210690",
                "home.homeentity.opening_h2535396298", "task.taskcollectionentity.chapterid_h666833084" })
            {
                object value = registry?.GetValue(name);
                byte[] bytes = value is byte[] data ? data : value is int number
                    ? BitConverter.GetBytes(number) : Array.Empty<byte>();
                result.Add(new { name, hash = BitConverter.ToString(sha.ComputeHash(bytes)), present = value != null });
            }

            return JsonConvert.SerializeObject(result);
        }
    }
}
