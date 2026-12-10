using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.AI;

/// <summary>External independent observations; never controls treatment or production clocks.</summary>
public static class HospitalReviewObserver
{
    /// <summary>Current ignored evidence stream, independent of all product ownership.</summary>
    private static StreamWriter trace;

    /// <summary>Next read-only sample time.</summary>
    private static double nextSample;

    /// <summary>One actual pending route payload retained solely for an explicitly retired-owner replay.</summary>
    private static HospitalHeroArrived retiredArrival;

    /// <summary>External observed visit history, retaining short zero-second stages without changing the product.</summary>
    private static readonly Dictionary<string, JObject> observedVisits = new Dictionary<string, JObject>();

    /// <summary>New ignored archive armed only to capture an actual primary paid service.</summary>
    private static string legacyCapturePath;

    /// <summary>Explicit external lifetime observations; these references are released after the boundary.</summary>
    private static readonly List<Tuple<IWidget, VM>> retainedWidgets = new List<Tuple<IWidget, VM>>();

    /// <summary>Retains current actual child bindings solely to inspect their later ordinary unbinding.</summary>
    /// <returns>Initial bindings and subscription counts, without changing any widget.</returns>
    public static string RetainWidgetBindings()
    {
        retainedWidgets.Clear();
        var page = UnityEngine.Object.FindObjectOfType<UIHospital>();
        foreach (var child in page.GetComponentsInChildren<IWidget>(true))
            if (child.GetVM() != null)
                retainedWidgets.Add(Tuple.Create(child, child.GetVM()));

        return ReadRetainedWidgetBindings();
    }

    /// <summary>Reads the old model's actual framework subscription after removal, close or reopening.</summary>
    /// <returns>Destroyed state, current binding, old VM subscription and real button listener counts.</returns>
    public static string ReadRetainedWidgetBindings()
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var eventField = typeof(VM).GetField("PropertyChanged", flags);
        return JsonConvert.SerializeObject(retainedWidgets.Select(pair => new
        {
            type = pair.Item1.GetType().Name,
            instance = pair.Item1.GetInstanceID(),
            destroyed = !pair.Item1,
            active = pair.Item1 && pair.Item1.gameObject.activeInHierarchy,
            stillBoundToOldModel = ReferenceEquals(pair.Item1.GetVM(), pair.Item2),
            currentModelIsNull = pair.Item1.GetVM() == null,
            oldModelSubscriptionCount = ((Delegate)eventField.GetValue(pair.Item2))?.GetInvocationList().Length ?? 0,
            oldPageLists = pair.Item2 is VMHospital pageModel
                ? new[] { pageModel.Products.Count, pageModel.Materials.Count, pageModel.Patients.Count } : null,
            oldPageProductionPending = pair.Item1 is UIHospital hospitalPage
                && typeof(UIHospital).GetField("production", flags).GetValue(hospitalPage) != null,
            oldPageFlightHandles = pair.Item1 is UIHospital flightPage
                ? ((IDictionary)typeof(UIHospital).GetField("materialFlights", flags).GetValue(flightPage)).Count : 0,
            buttonListeners = pair.Item1 ? pair.Item1.GetComponentsInChildren<Button>(true).Select(button => new
            {
                button.name,
                persistent = button.onClick.GetPersistentEventCount(),
                runtime = ((IList)typeof(UnityEngine.Events.UnityEventBase).GetField("m_Calls", flags)
                    .GetValue(button.onClick).GetType().GetField("m_RuntimeCalls", flags)
                    .GetValue(typeof(UnityEngine.Events.UnityEventBase).GetField("m_Calls", flags)
                        .GetValue(button.onClick))).Count
            }).ToArray() : null
        }).ToArray());
    }

    /// <summary>Releases only the independent observer's retained references.</summary>
    public static void ReleaseRetainedWidgetBindings()
    {
        retainedWidgets.Clear();
    }

    /// <summary>Captures actual committed hospital, wallet, health and world observations.</summary>
    /// <returns>One frame's detached evidence, without advancing business.</returns>
    public static string Snapshot()
    {
        var manager = XEntityManager.GetSingleton();
        if (!manager.TryGetEntity(nameof(HomeEntity), out var entity))
            return JsonConvert.SerializeObject(new { present = false, frame = Time.frameCount });

        var home = (HomeEntity)entity;
        if (!home || home.village == null)
            return JsonConvert.SerializeObject(new { present = false, frame = Time.frameCount });

        var saved = home.village.Snapshot();
        var detached = JObject.FromObject(saved);
        detached.Remove("lastFight");
        if (detached["explore"]?["randomEvents"] is JObject events)
            foreach (var entry in events.Properties())
                ((JObject)entry.Value).Remove("assembly");

        int[] identities = saved.recruit.heroes.Concat(new[] { saved.heroId }).Distinct().OrderBy(id => id).ToArray();
        var actors = identities.Where(id => id > 0).Select(id =>
        {
            int actorId = id == saved.heroId ? home.village.configuration.ActorID
                : Config.Excel.recruitHeroConfig[id].ActorID;
            var actor = home.FindActor(actorId);
            var shapes = UnityEngine.Object.FindObjectsOfType<ActorShape>(true).Where(shape =>
                actor && ReferenceEquals(typeof(ActorShape).GetField("actor", BindingFlags.Instance
                    | BindingFlags.NonPublic).GetValue(shape), actor)).Select(shape =>
            {
                var animation = (SkeletonAnimation)typeof(ActorShape).GetField("animationView",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(shape);
                var track = animation && animation.AnimationState != null
                    ? animation.AnimationState.GetCurrent(0) : null;
                var renderer = animation ? animation.GetComponent<MeshRenderer>() : null;

                return new
                {
                    instance = shape.GetInstanceID(),
                    active = shape.gameObject.activeInHierarchy,
                    visible = renderer && renderer.enabled,
                    position = Vector(shape.transform.position),
                    animation = track != null ? track.Animation.Name : null,
                    trackTime = track != null ? track.TrackTime : 0,
                    animationSpeed = animation && animation.AnimationState != null
                        ? animation.AnimationState.TimeScale : 0
                };
            }).ToArray();

            return new
            {
                heroId = id,
                actorId,
                health = HeroEntity.ReadHealth(saved, id),
                gold = home.village.ReadHeroGold(id),
                present = (bool)actor,
                phase = actor ? actor.phase.ToString() : null,
                position = actor ? Vector(actor.position) : null,
                moveSpeed = actor ? actor.moveSpeed : 0,
                routeSpeedMultiplier = actor ? actor.routeSpeedMultiplier : 0,
                arrivals = actor ? actor.arrivals : 0,
                shapes
            };
        }).ToArray();

        if (saved.hospital != null)
            foreach (var visit in saved.hospital.visits.Values)
            {
                var observed = JObject.FromObject(visit);
                observed["phase"] = visit.phase.ToString();
                observed["waitReason"] = visit.waitReason.ToString();
                observed["healthUnit"] = "integer-percent";
                observed["healthCapacity"] = 100;
                observedVisits[visit.visitId] = observed;
            }

        return JsonConvert.SerializeObject(new
        {
            present = true,
            frame = Time.frameCount,
            utcTicks = DateTime.UtcNow.Ticks,
            realtime = Time.realtimeSinceStartupAsDouble,
            paused = EditorApplication.isPaused,
            width = Screen.width,
            height = Screen.height,
            safeArea = new[] { Screen.safeArea.x, Screen.safeArea.y, Screen.safeArea.width, Screen.safeArea.height },
            saved = detached,
            uiPatients = CapturePatientCells(),
            visits = saved.hospital == null ? null : saved.hospital.visits.Values.Select(visit => new
            {
                visit.heroId,
                visit.visitId,
                phase = visit.phase.ToString(),
                waitReason = visit.waitReason.ToString(),
                visit.startTicks,
                visit.endTicks,
                visit.productId,
                visit.paidGold,
                visit.recoveryPercent,
                visit.recoveredHealth,
                healthUnit = "integer-percent",
                healthCapacity = 100
            }).ToArray(),
            actors,
            world = World(),
            observedVisitHistory = observedVisits.Values.ToArray()
        });
    }

    /// <summary>Reads the existing player route for the hospital's separate authored entrance.</summary>
    /// <param name="buildingId">Hospital60018 or an existing resident dependency.</param>
    /// <returns>The existing ordinary-pointer navigation schema, without moving any actor.</returns>
    public static string Navigation(int buildingId)
    {
        if (buildingId != 60018)
            return GrowthReviewObserver.Navigation(buildingId);

        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var camera = (Camera)typeof(HomeScene).GetField("sceneCamera", flags).GetValue(scene);
        var collider = (Component)typeof(HomeScene).GetField("hospitalCollider", flags).GetValue(scene);
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var player = home.FindActor(scene.GetPlayerId());
        Vector3 destination = collider.transform.position;
        if (!NavMesh.SamplePosition(destination, out var ground, 3f, NavMesh.AllAreas))
            throw new InvalidOperationException("The actual separate hospital entrance has no native ground.");

        var free = new List<float[]>();
        foreach (float x in new[] { .15f, .35f, .55f, .8f })
            foreach (float y in new[] { .3f, .5f, .7f, .85f })
            {
                var point = new Vector2(x * Screen.width, y * Screen.height);
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                if (hits.Count == 0)
                    free.Add(new[] { point.x, point.y });
            }
        var config = Config.Excel.propActorById(Config.Excel.ACTOR_TOWN_PLAYER);

        return JsonConvert.SerializeObject(new
        {
            buildingId,
            player = Vector(player.position),
            target = Vector(ground.position),
            targetScreen = Vector(camera.WorldToScreenPoint(destination)),
            route = scene.CalculateHospitalRoute().Select(Vector),
            right = Vector(Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized),
            forward = Vector(Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized),
            horizontalScale = config.HorizontalScale,
            moveSpeed = config.MoveSpeed,
            freePointers = free,
            input = scene.GetComponent<HomeSceneInput>().AcceptsInput(),
            navigationSource = "actual hospitalCollider / HomeScene.CalculateHospitalRoute"
        });
    }

    /// <summary>Reads scene helper ownership without invoking an arrival or changing routes.</summary>
    /// <returns>Actual helper type, route identities and feedback counts.</returns>
    public static object World()
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        if (!runtime)
            return new { present = false };

        var village = typeof(HomeRuntime).GetField("village", flags).GetValue(runtime);
        if (village == null)
            return new { present = false };

        var hospitalField = village.GetType().GetField("hospital", flags);
        var hospital = hospitalField == null ? null : hospitalField.GetValue(village);
        if (hospital == null)
            return new { present = false };

        var fields = new Dictionary<string, object>();
        foreach (var field in hospital.GetType().GetFields(flags))
        {
            var value = field.GetValue(hospital);
            if (value is IDictionary values)
                fields[field.Name] = values.Keys.Cast<object>().Select(key => new
                {
                    key = key.ToString(),
                    value = values[key] == null ? null : values[key].GetType().Name
                }).ToArray();
            else if (value is ICollection collection)
                fields[field.Name] = collection.Count;
        }

        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var view = scene ? scene.GetHospitalView() : null;
        var visibility = view ? view.GetComponent<CanvasGroup>() : null;
        var floats = view ? (IEnumerable)typeof(HomeHospitalWorldView).GetField("floats", flags).GetValue(view) : null;
        var feedback = new List<object>();
        if (floats != null)
            foreach (var visual in floats)
            {
                var type = visual.GetType();
                var caption = (Component)type.GetProperty("caption").GetValue(visual);
                var animation = (AnimationClip)type.GetProperty("animation").GetValue(visual);
                var mount = (Transform)type.GetProperty("mount").GetValue(visual);
                feedback.Add(new
                {
                    instance = caption ? caption.GetInstanceID() : 0,
                    active = caption && caption.gameObject.activeInHierarchy,
                    mount = mount ? mount.name : null,
                    mountPosition = mount ? Vector(mount.position) : null,
                    animation = animation ? animation.name : null,
                    length = animation ? animation.length : 0,
                    elapsed = type.GetProperty("elapsed").GetValue(visual),
                    texts = caption ? caption.GetComponentsInChildren<Text>(true)
                        .Select(text => new { text.name, text.text }).ToArray() : null
                });
            }

        return new { present = true, ownerType = hospital.GetType().Name, fields, feedback,
            visibility = CaptureVisibility(visibility),
            layers = scene ? new
            {
                hospital = CaptureVisibility(visibility),
                inn = CaptureVisibility(scene.GetInnView().GetComponent<CanvasGroup>()),
                equipment = CaptureVisibility(scene.GetPurchaseView().GetComponent<CanvasGroup>())
            } : null };
    }

    /// <summary>Reads a real native feedback root and its effective CanvasGroup parent chain.</summary>
    /// <param name="visibility">Actual existing authored group, never a replacement or injected root.</param>
    /// <returns>Null for an absent group; otherwise actual opacity and parent data.</returns>
    private static object CaptureVisibility(CanvasGroup visibility)
    {
        if (!visibility)
            return null;

        return new
        {
            instance = visibility.GetInstanceID(),
            visibility.name,
            visibility.alpha,
            visibility.enabled,
            visibility.ignoreParentGroups,
            active = visibility.gameObject.activeInHierarchy,
            parents = visibility.GetComponentsInParent<CanvasGroup>(true).Select(group => new
            {
                group.name, group.alpha, group.enabled, group.ignoreParentGroups,
                active = group.gameObject.activeInHierarchy
            }).ToArray()
        };
    }

    /// <summary>Wraps an existing native pointer tool with hospital-specific same-frame ledgers.</summary>
    /// <param name="typeName">Actual bound Widget type.</param>
    /// <param name="buttonName">Authored native button.</param>
    /// <returns>The existing top-raycast delivery plus complete before and after observations.</returns>
    public static string ClickPage(string typeName, string buttonName)
    {
        string before = Snapshot();
        string result = GrowthReviewObserver.Click(typeName, buttonName, .5f, .5f);

        return JsonConvert.SerializeObject(new
        {
            before = JObject.Parse(before),
            pointer = JObject.Parse(result),
            after = JObject.Parse(Snapshot())
        });
    }

    /// <summary>Reads one actual recipe card by its bound stable product identity.</summary>
    /// <param name="system">Hospital or the existing Inn dependency.</param>
    /// <param name="productId">Actual product represented by the card.</param>
    /// <param name="material">Whether to inspect the material production card.</param>
    /// <returns>Actual native hierarchy, active state and top raycast; no input is sent.</returns>
    public static string Recipe(string system, int productId, bool material)
    {
        var button = FindRecipe(system, productId, material);

        return JsonConvert.SerializeObject(Pointer(button));
    }

    /// <summary>Delivers one real pointer to a bound recipe, without using its VM delegate directly.</summary>
    /// <param name="system">Hospital or existing Inn dependency.</param>
    /// <param name="productId">Actual product identity.</param>
    /// <param name="material">Whether this is the material production input.</param>
    /// <returns>Same-frame complete ledgers and the native pointer result.</returns>
    public static string ClickRecipe(string system, int productId, bool material)
    {
        var button = FindRecipe(system, productId, material);
        var evidence = JObject.FromObject(Pointer(button));
        string before = Snapshot();
        bool accepted = evidence.Value<bool>("active") && evidence.Value<bool>("interactable")
            && evidence.Value<bool>("ownsTopRaycast");
        if (accepted)
        {
            var point = new Vector2(evidence["point"][0].Value<float>(), evidence["point"][1].Value<float>());
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = point,
                button = PointerEventData.InputButton.Left
            };

            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        return JsonConvert.SerializeObject(new
        {
            system,
            productId,
            material,
            before = JObject.Parse(before),
            pointer = new { accepted, evidence },
            after = JObject.Parse(Snapshot())
        });
    }

    /// <summary>Delivers two distinct real material controls in one frame to observe concurrent original flights.</summary>
    /// <param name="firstProductId">Actual first unlocked medicine.</param>
    /// <param name="secondProductId">Different actual unlocked medicine.</param>
    /// <returns>Two separate native pointer decisions and their true economic commits.</returns>
    public static string ClickRecipePair(int firstProductId, int secondProductId)
    {
        if (firstProductId == secondProductId)
            throw new InvalidOperationException("This boundary uses two distinct legal recipe intentions.");

        int frame = Time.frameCount;
        var first = JObject.Parse(ClickRecipe("Hospital", firstProductId, true));
        var second = JObject.Parse(ClickRecipe("Hospital", secondProductId, true));

        return JsonConvert.SerializeObject(new { frame, finalFrame = Time.frameCount, first, second,
            syntheticArrivalOrInventoryChange = false });
    }

    /// <summary>Closes the real page in the same frame as two legitimate flights to inspect ordinary interruption cleanup.</summary>
    /// <param name="firstProductId">First actual unlocked material.</param>
    /// <param name="secondProductId">Different actual unlocked material.</param>
    /// <returns>Real pointers, active old bindings and ordinary close without waiting out the flights.</returns>
    public static string ClickRecipePairAndClose(int firstProductId, int secondProductId)
    {
        var pair = JObject.Parse(ClickRecipePair(firstProductId, secondProductId));
        var retained = JArray.Parse(RetainWidgetBindings());
        var close = JObject.Parse(ClickPage(nameof(UIHospital), "CloseClick"));

        return JsonConvert.SerializeObject(new { pair, retained, close });
    }

    /// <summary>Reads actual foreground region mappings on live page instances after an explicit inset application.</summary>
    /// <returns>Original anchors and actual physical screen bounds; Screen.safeArea itself is never replaced.</returns>
    public static string SafeAreaGeometry()
    {
        var fields = BindingFlags.Instance | BindingFlags.NonPublic;
        var rows = UnityEngine.Object.FindObjectsOfType<SafeAreaLayout>().Select(layout => new
        {
            instance = layout.GetInstanceID(), name = layout.name,
            regions = ((IEnumerable)typeof(SafeAreaLayout).GetField("regions", fields).GetValue(layout))
                .Cast<object>().Select(region =>
                {
                    var target = (RectTransform)region.GetType().GetField("target", fields).GetValue(region);
                    var points = new Vector3[4];
                    target.GetWorldCorners(points);
                    var canvas = target.GetComponentInParent<Canvas>();
                    var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                    return new
                    {
                        target.name,
                        authoredMin = new[] { ((Vector2)region.GetType().GetField("minimum", fields).GetValue(region)).x,
                            ((Vector2)region.GetType().GetField("minimum", fields).GetValue(region)).y },
                        authoredMax = new[] { ((Vector2)region.GetType().GetField("maximum", fields).GetValue(region)).x,
                            ((Vector2)region.GetType().GetField("maximum", fields).GetValue(region)).y },
                        anchorMin = new[] { target.anchorMin.x, target.anchorMin.y },
                        anchorMax = new[] { target.anchorMax.x, target.anchorMax.y },
                        corners = points.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point))
                            .Select(point => new[] { point.x, point.y }).ToArray()
                    };
                }).ToArray()
        }).ToArray();
        return JsonConvert.SerializeObject(new { frame = Time.frameCount, width = Screen.width,
            height = Screen.height, actualScreenSafeArea = new[] { Screen.safeArea.x, Screen.safeArea.y, Screen.safeArea.width, Screen.safeArea.height }, layouts = rows });
    }

    /// <summary>Reads the current real shortage popup and native artwork after ordinary binding.</summary>
    /// <returns>Current material, model, image identities and original clamped panel geometry.</returns>
    public static string MaterialBubble()
    {
        var page = UnityEngine.Object.FindObjectsOfType<UIHospitalMaterialBubble>().Single();
        var fields = BindingFlags.Instance | BindingFlags.NonPublic;
        var panel = (RectTransform)typeof(UIHospitalMaterialBubble).GetField("panel", fields).GetValue(page);
        var safe = (RectTransform)typeof(UIHospitalMaterialBubble).GetField("safeViewport", fields).GetValue(page);
        var corner = new Vector3[4];
        panel.GetWorldCorners(corner);
        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount, instance = page.GetInstanceID(), width = Screen.width, height = Screen.height,
            materialId = (int)typeof(UIHospitalMaterialBubble).GetField("materialId", fields).GetValue(page),
            page.vm.ItemName, page.vm.ItemDescription, page.vm.ItemIcon, page.vm.QualityFrame,
            page.vm.ItemCount, page.vm.ItemLevel, page.vm.SourceVisible, page.vm.SourceText,
            page.vm.SourceInteractable,
            panelPosition = new[] { panel.anchoredPosition.x, panel.anchoredPosition.y },
            panelSize = new[] { panel.rect.width, panel.rect.height },
            safeRect = new[] { safe.rect.xMin, safe.rect.yMin, safe.rect.xMax, safe.rect.yMax },
            panelCornersInSafe = corner.Select(point => safe.InverseTransformPoint(point))
                .Select(point => new[] { point.x, point.y }).ToArray(),
            images = page.GetComponentsInChildren<Image>(true).Select(image => new
            {
                image.name, image.enabled, active = image.gameObject.activeInHierarchy,
                image.canvasRenderer.cull,
                sprite = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null
            }).ToArray()
        });
    }

    /// <summary>Retains the real popup for ordinary noncached close and delayed resource callback checks.</summary>
    /// <returns>Actual existing bindings; no view model or popup is constructed.</returns>
    public static string RetainMaterialBubble()
    {
        retainedWidgets.Clear();
        var page = UnityEngine.Object.FindObjectOfType<UIHospitalMaterialBubble>();
        foreach (var child in page.GetComponentsInChildren<IWidget>(true))
            if (child.GetVM() != null)
                retainedWidgets.Add(Tuple.Create(child, child.GetVM()));
        return ReadRetainedWidgetBindings();
    }

    /// <summary>Reads the real framework's pending callback entry without invoking or completing it.</summary>
    /// <param name="path">Exact existing original product artwork path.</param>
    /// <returns>Whether the shared original resource still owns pending consumers.</returns>
    public static bool MaterialResourcePending(string path)
    {
        var callbacks = (IDictionary)typeof(UIResourceManager).GetField("callbacks",
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(UIResourceManager.GetSingleton());
        return callbacks.Contains(path.ToLowerInvariant());
    }

    /// <summary>Checks the original merchant lock against a detached never-claimed task collection.</summary>
    /// <returns>Actual source rule decisions and full proof that live task receipts and village are untouched.</returns>
    public static string DetachedMerchantSourceLocked()
    {
        var manager = XEntityManager.GetSingleton();
        var home = manager.QueryEntity<HomeEntity>();
        var hospital = manager.QueryEntity<HospitalEntity>();
        var shop = manager.QueryEntity<ShopEntity>();
        var liveTasks = manager.QueryEntity<TaskCollectionEntity>();
        string before = JsonConvert.SerializeObject(home.village.Snapshot());
        string taskKey = (string)typeof(TaskCollectionEntity).GetField("storageKey", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        string taskBefore = PlayerPrefs.GetString(taskKey);
        int requiredTaskId = Config.Excel.shopSettingConfig[60019].RequiredTaskID;
        var detached = new TaskCollectionEntity();
        detached.Dispatch(requiredTaskId);
        bool locked = !hospital.CanNavigateMaterialSource(shop, detached, 77001);
        bool actualCurrent = hospital.CanNavigateMaterialSource(shop, liveTasks, 77001);
        return JsonConvert.SerializeObject(new { requiredTaskId, detachedStatus = detached.GetTask(requiredTaskId).status.ToString(),
            firstHerbSourceRefused = locked, currentRealSourceAvailable = actualCurrent,
            liveVillageExactlyUnchanged = before == JsonConvert.SerializeObject(home.village.Snapshot()),
            liveTaskPreferenceExactlyUnchanged = taskBefore == PlayerPrefs.GetString(taskKey),
            detachedOnly = true, naturalLockedHospitalPageClaimed = false });
    }

    /// <summary>Uses the actual underlined native source label, without guessing its authored button name.</summary>
    /// <returns>One ordinary top-raycast pointer and full same-frame ledgers.</returns>
    public static string ClickMaterialBubbleSource()
    {
        var page = UnityEngine.Object.FindObjectsOfType<UIHospitalMaterialBubble>().Single();
        var button = page.GetComponentsInChildren<Button>().Single(value => value.GetComponentsInChildren<Text>()
            .Any(text => text.text == page.vm.SourceText));
        string label = page.vm.SourceText;
        string buttonName = button.name;
        string before = Snapshot();
        var pointer = JObject.Parse(GrowthReviewObserver.Click(nameof(UIHospitalMaterialBubble), button.name, .5f, .5f));

        return JsonConvert.SerializeObject(new { actualSourceLabel = label,
            actualButtonName = buttonName, before = JObject.Parse(before), pointer,
            after = JObject.Parse(Snapshot()) });
    }

    /// <summary>Reads all current bound medicine/material cards with actual resource and clipping identities.</summary>
    /// <returns>Detached native list evidence, without refreshing or selecting any card.</returns>
    public static string Recipes()
    {
        var page = UnityEngine.Object.FindObjectsOfType<UIHospital>().Single();
        var cells = page.GetComponentsInChildren<UIHospitalItem>(true).Where(cell => cell.vm).Select(cell => new
        {
            cell.vm.productId,
            material = page.vm.Materials.Exists(model => ReferenceEquals(model, cell.vm)),
            active = cell.gameObject.activeInHierarchy,
            instance = cell.GetInstanceID(),
            pointer = Pointer(cell.GetComponentsInChildren<Button>(true).Single()),
            texts = cell.GetComponentsInChildren<Text>(true).Select(text => new { text.name, text.text }).ToArray(),
            images = cell.GetComponentsInChildren<Image>(true).Select(image => new
            {
                image.name,
                image.enabled,
                image.raycastTarget,
                image.canvasRenderer.cull,
                sprite = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null
            }).ToArray()
        }).ToArray();

        return JsonConvert.SerializeObject(new { frame = Time.frameCount, cells,
            page.vm.ProductName, page.vm.Detail, page.vm.ProductStock, page.vm.MaterialStock });
    }

    /// <summary>Changes only declared injury input for an already owned hero; never grants currency or inventory.</summary>
    /// <param name="heroId">Actual living owner to receive the explicitly labelled test injury.</param>
    /// <param name="health">Declared integer percentage points from zero through one hundred.</param>
    /// <returns>Same-frame full input diff evidence, without fabricating any arrival or treatment.</returns>
    public static string SetDeclaredHealth(int heroId, int health)
    {
        return SetDeclaredHealthGroup(new[] { heroId }, health);
    }

    /// <summary>Installs a same-frame group of explicitly declared injuries without any other gameplay edits.</summary>
    /// <param name="heroIds">Already owned real identities.</param>
    /// <param name="health">Declared integer health percentage.</param>
    /// <returns>Exact before and after ledgers with the synthetic input clearly identified.</returns>
    public static string SetDeclaredHealthGroup(int[] heroIds, int health)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var next = home.village.Snapshot();
        if (health < 0 || health > 100 || heroIds.Length == 0 || heroIds.Distinct().Count() != heroIds.Length
            || heroIds.Any(id => id != next.heroId && !next.recruit.heroes.Contains(id)))
            throw new ArgumentOutOfRangeException(nameof(heroIds));

        var before = JObject.FromObject(next);
        foreach (int heroId in heroIds)
            if (heroId == next.heroId)
                next.healthPercent = health;
            else
                next.recruit.health[heroId] = health;

        typeof(HomeVillageEntity).GetMethod("Commit", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(home.village, new object[] { next });
        XPluginUtility.FireEvent(new HomeVillageChanged());

        return JsonConvert.SerializeObject(new
        {
            declaredMinimalInjuryInput = true,
            naturalHuntingInjuryClaimed = false,
            heroIds,
            health,
            changedOnly = heroIds.Select(id => id == next.heroId ? "healthPercent" : "recruit.health[" + id + "]"),
            before,
            after = JObject.FromObject(home.village.Snapshot())
        });
    }

    /// <summary>Uses the CLI's supported scalar argument contract for one declared group health input.</summary>
    /// <param name="heroIds">Comma-separated already-owned identities; no ownership is added.</param>
    /// <param name="health">Declared integer health percentage.</param>
    /// <returns>The same one-commit full before/after diff as the typed group helper.</returns>
    public static string SetDeclaredHealthSet(string heroIds, int health)
    {
        return SetDeclaredHealthGroup(heroIds.Split(',').Select(int.Parse).ToArray(), health);
    }

    /// <summary>Exercises only an existing configured system's lifecycle, never an arrival or business result.</summary>
    /// <param name="systemId">Hospital10006 or existing Explore10009 dependency.</param>
    /// <param name="active">Requested normal lifecycle choice.</param>
    public static void RequestLifecycle(int systemId, bool active)
    {
        if (systemId != 10006 && systemId != 10009)
            throw new ArgumentOutOfRangeException(nameof(systemId));

        if (active)
            XPluginUtility.FireEvent(new SystemActive { id = systemId });
        else
            XPluginUtility.FireEvent(new SystemDetive { id = systemId });
    }

    /// <summary>Reads actual installed system activity and scheduling ownership without changing it.</summary>
    /// <returns>Hospital and exploration activity plus treatment clock ownership.</returns>
    public static string Lifecycle()
    {
        var plugin = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
        var modules = (Dictionary<string, XEventModule>)typeof(XEventDispatcher)
            .GetField("modules", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(plugin);
        modules.TryGetValue(nameof(HospitalSystem), out var hospital);
        modules.TryGetValue(nameof(ExploreSystem), out var explore);

        return JsonConvert.SerializeObject(new
        {
            hospital = hospital != null && hospital.IsActive(),
            explore = explore != null && explore.IsActive(),
            treatmentClock = hospital != null && typeof(HospitalSystem)
                .GetField("treatment", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(hospital) != null,
            frame = Time.frameCount
        });
    }

    /// <summary>Retains an actual unpaid route then requests ordinary system unloading in that same frame.</summary>
    /// <param name="heroId">Actual owner of the pending unpaid route.</param>
    /// <returns>Before and after observations; no positive arrival or business result is manufactured.</returns>
    public static string RetainAndUnload(int heroId)
    {
        string retained = RetainRoute(heroId);
        string before = Snapshot();
        RequestLifecycle(10006, false);

        return JsonConvert.SerializeObject(new
        {
            retained = JObject.Parse(retained),
            before = JObject.Parse(before),
            after = JObject.Parse(Snapshot()),
            lifecycle = JObject.Parse(Lifecycle())
        });
    }

    /// <summary>Captures the real bound route identity before cancellation without completing it.</summary>
    /// <param name="heroId">Actual owner of a current unpaid world route.</param>
    /// <returns>Captured identity and phase; no positive notification is emitted.</returns>
    public static string RetainRoute(int heroId)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var visit = home.village.CaptureHospitalVisits().Single(value => value.heroId == heroId);
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        var village = typeof(HomeRuntime).GetField("village", flags).GetValue(runtime);
        var owner = (HomeHospitalRuntime)village.GetType().GetField("hospital", flags).GetValue(village);
        var routes = (IDictionary)typeof(HomeHospitalRuntime).GetField("routes", flags).GetValue(owner);
        if (!routes.Contains(heroId) || visit.startTicks != 0)
            throw new InvalidOperationException("Retain only a current real unpaid route.");

        retiredArrival = new HospitalHeroArrived { routeOwner = owner, heroId = heroId,
            visitId = visit.visitId, phase = visit.phase, arrived = true };

        return JsonConvert.SerializeObject(new { heroId, visit.visitId, phase = visit.phase.ToString(),
            actualWorldOwnerCaptured = true, positiveArrivalEmitted = false });
    }

    /// <summary>Replays a captured old owner only after its actual route has been retired by the case.</summary>
    /// <returns>Actual before and after state; the product must reject the stale notification.</returns>
    public static string ReplayRetiredRoute()
    {
        if (retiredArrival == null)
            throw new InvalidOperationException("No actual route was retained.");

        string before = Snapshot();
        XPluginUtility.FireEvent(retiredArrival);

        return JsonConvert.SerializeObject(new { declaredStaleNotificationReplay = true,
            before = JObject.Parse(before), after = JObject.Parse(Snapshot()) });
    }

    /// <summary>Restocks only a declared future-region raw material for the explicit pause/resume boundary.</summary>
    /// <param name="materialId">One actual future hospital herb77002 through77006.</param>
    /// <param name="amount">Explicit one through ten fixture units.</param>
    /// <returns>Full same-frame before/after state, never labelled natural acquisition.</returns>
    public static string RestockDeclaredFutureMaterial(int materialId, int amount)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var hospital = XEntityManager.GetSingleton().QueryEntity<HospitalEntity>();
        if (materialId < 77002 || materialId > 77006 || amount < 1 || amount > 10
            || !hospital.CaptureServices(home.village).Any(item => item.materialId == materialId))
            throw new ArgumentOutOfRangeException(nameof(materialId));

        var next = home.village.Snapshot();
        var before = JObject.FromObject(next);
        next.items.TryGetValue(materialId, out long stock);
        next.items[materialId] = checked(stock + amount);
        typeof(HomeVillageEntity).GetMethod("Commit", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(home.village, new object[] { next });
        XPluginUtility.FireEvent(new HomeVillageChanged());

        return JsonConvert.SerializeObject(new { declaredFutureMaterialInput = true,
            naturalAcquisitionClaimed = false, materialId, amount, before,
            after = JObject.FromObject(home.village.Snapshot()) });
    }

    /// <summary>Reads actual patients, body paths and native countdown/progress bindings together.</summary>
    /// <returns>Current real cells and sprites without changing any binding or list.</returns>
    public static string Patients()
    {
        return JsonConvert.SerializeObject(new { frame = Time.frameCount, cells = CapturePatientCells(),
            business = JObject.Parse(Snapshot()) });
    }

    /// <summary>Copies current native patient bindings for each independent trace sample without recursively taking a snapshot.</summary>
    /// <returns>Actual live cell identities, resources and progress, or an empty list when the page is closed.</returns>
    private static object[] CapturePatientCells()
    {
        var page = UnityEngine.Object.FindObjectOfType<UIHospital>();
        if (!page)
            return Array.Empty<object>();

        return page.GetComponentsInChildren<UIHospitalPatient>(true).Where(cell => cell.vm).Select(cell => (object)new
        {
            cell.vm.heroId,
            cell.vm.Body,
            cell.vm.Countdown,
            cell.vm.Progress,
            active = cell.gameObject.activeInHierarchy,
            instance = cell.GetInstanceID(),
            position = Vector(cell.transform.position),
            anchoredPosition = new[] { ((RectTransform)cell.transform).anchoredPosition.x,
                ((RectTransform)cell.transform).anchoredPosition.y },
            anchorMin = new[] { ((RectTransform)cell.transform).anchorMin.x, ((RectTransform)cell.transform).anchorMin.y },
            anchorMax = new[] { ((RectTransform)cell.transform).anchorMax.x, ((RectTransform)cell.transform).anchorMax.y },
            roomSize = new[] { ((RectTransform)cell.transform.parent).rect.width,
                ((RectTransform)cell.transform.parent).rect.height },
            texts = cell.GetComponentsInChildren<Text>(true).Select(text => new { text.name, text.text }).ToArray(),
            images = cell.GetComponentsInChildren<Image>(true).Select(image => new
            {
                image.name,
                image.enabled,
                sprite = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null
            }).ToArray()
        }).ToArray();
    }

    /// <summary>Replays one already committed real collection receipt through the public aggregate boundary.</summary>
    /// <param name="receiptId">Actual receipt produced by the original world coin collection.</param>
    /// <returns>Actual rejection and exact same-frame ledger nonmutation.</returns>
    public static string RepeatActualCollection(string receiptId)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var saved = home.village.Snapshot();
        if (!saved.hospital.collectionReceipts.TryGetValue(receiptId, out long amount))
            throw new InvalidOperationException("Use an actually committed current collection receipt.");

        string before = JsonConvert.SerializeObject(saved);
        bool accepted = home.village.ReceiveHospitalIncome(tasks, amount, receiptId);
        string after = JsonConvert.SerializeObject(home.village.Snapshot());

        return JsonConvert.SerializeObject(new { actualReceiptReplay = true, receiptId, amount, accepted,
            liveExactlyUnchanged = before == after });
    }

    /// <summary>Captures an actually paid first-medicine service in supported legacy schema without economic edits.</summary>
    /// <param name="path">New ignored Library archive.</param>
    /// <returns>Real paid owner, deadline and balances establishing the legacy fixture provenance.</returns>
    public static string CapturePaidLegacy(string path)
    {
        string output = Path.GetFullPath(path);
        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library"))
            + Path.DirectorySeparatorChar;
        if (!output.StartsWith(library, StringComparison.OrdinalIgnoreCase) || File.Exists(output))
            throw new InvalidOperationException("Use a new ignored Library legacy archive.");

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var saved = home.village.Snapshot();
        var visit = saved.hospital.visits[saved.heroId];
        if (visit.phase != HospitalVisitPhase.Healing || visit.startTicks <= 0 || visit.paidGold <= 0
            || visit.productId != 77101 || saved.healingEndTicks != visit.endTicks)
            throw new InvalidOperationException("Capture only an actually paid primary first-medicine treatment.");

        var preferences = JObject.Parse(MiniwowChapterProbe.CapturePreferences());
        var village = JObject.FromObject(saved);
        village.Remove("hospital");
        preferences["home.homeentity.village"] = village.ToString(Formatting.None);
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        File.WriteAllText(output, preferences.ToString());

        return JsonConvert.SerializeObject(new
        {
            fixture = "old-schema serialization of actual paid treatment",
            actualDeadlineUnmodified = true,
            economicEdits = 0,
            visit.heroId,
            visit.visitId,
            visit.productId,
            visit.startTicks,
            visit.endTicks,
            saved.heroGold,
            saved.hospitalRevenue,
            saved.hospitalCollections,
            medicineStock = saved.items[visit.productId],
            output
        });
    }

    /// <summary>Arms one read-only capture so the short real paid interval is not missed by CLI polling.</summary>
    /// <param name="path">New ignored Library archive written only after actual payment is observed.</param>
    /// <returns>Whether a fresh capture was armed without editing gameplay.</returns>
    public static bool ArmPaidLegacyCapture(string path)
    {
        string output = Path.GetFullPath(path);
        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library"))
            + Path.DirectorySeparatorChar;
        if (legacyCapturePath != null || !output.StartsWith(library, StringComparison.OrdinalIgnoreCase)
            || File.Exists(output))
            return false;

        legacyCapturePath = output;

        return true;
    }

    /// <summary>Starts a read-only sampler under the ignored project Library.</summary>
    /// <param name="path">New evidence JSONL file, never an Assets or user archive path.</param>
    /// <returns>Whether a fresh sampler was installed.</returns>
    public static bool BeginTrace(string path)
    {
        string destination = Path.GetFullPath(path);
        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library"))
            + Path.DirectorySeparatorChar;
        if (trace != null || !destination.StartsWith(library, StringComparison.OrdinalIgnoreCase)
            || File.Exists(destination))
            return false;

        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        trace = new StreamWriter(new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.Read));
        trace.AutoFlush = true;
        nextSample = 0;
        observedVisits.Clear();
        EditorApplication.update += OnSample;
        AssemblyReloadEvents.beforeAssemblyReload += EndTrace;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        OnSample();

        return true;
    }

    /// <summary>Flushes and detaches the external observer before session or domain shutdown.</summary>
    public static void EndTrace()
    {
        EditorApplication.update -= OnSample;
        AssemblyReloadEvents.beforeAssemblyReload -= EndTrace;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        if (trace != null)
            trace.Dispose();
        trace = null;
        legacyCapturePath = null;
    }

    /// <summary>Copies actual coordinates into an immutable observation.</summary>
    /// <param name="position">Current scene or entity position.</param>
    /// <returns>Three observed values.</returns>
    private static float[] Vector(Vector3 position)
    {
        return new[] { position.x, position.y, position.z };
    }

    /// <summary>Finds an existing native recipe from the actual bound business identity.</summary>
    /// <param name="system">Exact dependency being inspected.</param>
    /// <param name="productId">Actual bound product.</param>
    /// <param name="material">Whether to inspect production rather than detail selection.</param>
    /// <returns>Authored native button, never a synthetic hit area.</returns>
    private static Button FindRecipe(string system, int productId, bool material)
    {
        if (system == "Hospital")
        {
            var page = UnityEngine.Object.FindObjectsOfType<UIHospital>().Single();
            var model = (material ? page.vm.Materials : page.vm.Products).Find(item => item.productId == productId);
            var cell = page.GetComponentsInChildren<UIHospitalItem>(true)
                .Single(item => ReferenceEquals(item.vm, model));

            return cell.GetComponentsInChildren<Button>(true).Single();
        }
        if (system == "Inn")
        {
            var page = UnityEngine.Object.FindObjectsOfType<UIInn>().Single();
            var model = (material ? page.vm.Materials : page.vm.Products).Find(item => item.productId == productId);
            var cell = page.GetComponentsInChildren<UIInnItem>(true).Single(item => ReferenceEquals(item.vm, model));

            return cell.GetComponentsInChildren<Button>(true).Single();
        }

        throw new ArgumentOutOfRangeException(nameof(system));
    }

    /// <summary>Reuses the existing native pointer/raycast mechanism on the selected real control.</summary>
    /// <param name="button">Actual button matched by its bound product identity.</param>
    /// <returns>Read-only native input eligibility and exact hierarchy.</returns>
    private static object Pointer(Button button)
    {
        var rectangle = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var point = RectTransformUtility.WorldToScreenPoint(camera, rectangle.TransformPoint(rectangle.rect.center));
        var pointer = new PointerEventData(EventSystem.current) { position = point };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        string path = button.name;
        var parent = button.transform.parent;
        while (parent)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }

        return new
        {
            frame = Time.frameCount,
            path,
            button = button.name,
            active = button.IsActive(),
            interactable = button.IsInteractable(),
            point = new[] { point.x, point.y },
            ownsTopRaycast = hits.Count > 0
                && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject,
            hits = hits.Select(hit => new
            {
                hit.gameObject.name,
                handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject)?.name
            }).ToArray()
        };
    }

    /// <summary>Reads actual advancing frames without modifying product time.</summary>
    private static void OnSample()
    {
        if (trace == null || EditorApplication.timeSinceStartup < nextSample)
            return;

        nextSample = EditorApplication.timeSinceStartup + .05;
        string snapshot = Snapshot();
        trace.WriteLine(snapshot);
        if (legacyCapturePath != null)
        {
            var observed = JObject.Parse(snapshot);
            int heroId = observed["saved"]?.Value<int>("heroId") ?? 0;
            var visits = observed["visits"] as JArray;
            if (visits != null && visits.Cast<JObject>().Any(visit => visit.Value<int>("heroId") == heroId
                && visit.Value<string>("phase") == "Healing" && visit.Value<int>("productId") == 77101
                && visit.Value<long>("paidGold") > 0))
            {
                string path = legacyCapturePath;
                legacyCapturePath = null;
                string captured = CapturePaidLegacy(path);
                File.WriteAllText(path + ".capture.json", captured);
            }
        }
    }

    /// <summary>Releases the observer with the real Editor lifecycle.</summary>
    /// <param name="state">Native lifecycle transition.</param>
    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode)
            EndTrace();
    }
}
