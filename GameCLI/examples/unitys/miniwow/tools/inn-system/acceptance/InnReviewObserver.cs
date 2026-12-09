using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using Oathx.Core;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>External read observations for independently replayed inn acceptance.</summary>
public static class InnReviewObserver
{
    /// <summary>Owned trace file outside the product Assets directory.</summary>
    private static StreamWriter trace;

    /// <summary>Next read sample time; it does not control product time.</summary>
    private static double nextSample;

    /// <summary>One captured actual route notification retained only by the external stale-callback test.</summary>
    private static InnHeroArrived retiredArrival;

    /// <summary>Captures the actual current helper reference for a declared late-notification boundary.</summary>
    /// <param name="heroId">Real currently walking visit owner.</param>
    /// <returns>Captured visit and phase, without firing or completing the route.</returns>
    public static string CaptureRouteNotification(int heroId)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var visit = home.village.CaptureInnVisits().Single(value => value.heroId == heroId);
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        var village = typeof(HomeRuntime).GetField("village", flags).GetValue(runtime);
        var owner = typeof(HomeVillageRuntime).GetField("inn", flags).GetValue(village);
        var routes = (IDictionary)typeof(HomeInnRuntime).GetField("routes", flags).GetValue(owner);
        if (!routes.Contains(heroId) || visit.startTicks != 0)
            throw new InvalidOperationException("Capture only a real owned unpaid route.");

        retiredArrival = new InnHeroArrived { heroId = heroId, visitId = visit.visitId, phase = visit.phase };
        var property = typeof(InnHeroArrived).GetProperty("routeOwner");
        if (property == null)
            throw new InvalidOperationException("Candidate has not delivered its actual route-owner contract.");
        property.SetValue(retiredArrival, owner);

        return JsonConvert.SerializeObject(new { visit.heroId, visit.visitId, phase = visit.phase.ToString() });
    }

    /// <summary>Replays the single captured old-world notification through the normal event dispatcher.</summary>
    public static void ReplayRetiredRouteNotification()
    {
        if (retiredArrival == null)
            throw new InvalidOperationException("No actual route notification was captured.");

        XPluginUtility.FireEvent(retiredArrival);
    }

    /// <summary>Replays a declared closed-Home collection notification through its normal dispatcher.</summary>
    public static void ReplayClosedHomeIncomeNotification()
    {
        if (retiredArrival == null)
            throw new InvalidOperationException("Capture the real old Home owner before replaying its income notification.");

        XPluginUtility.FireEvent(new InnIncomeEntered { routeOwner = retiredArrival.routeOwner });
    }

    /// <summary>Installs one labelled pending-tax boundary during an actually paid service.</summary>
    /// <param name="heroId">Real current paid visitor who must keep service priority.</param>
    /// <returns>Declared receipt without crediting personal funds or fabricating a battle result.</returns>
    public static string InstallPaidTaxBoundary(int heroId)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var next = home.village.Snapshot();
        if (!next.inn.visits.TryGetValue(heroId, out var visit) || visit.phase != InnVisitPhase.Dining)
            throw new InvalidOperationException("This boundary requires an actually paid current diner.");

        var source = next.tax.entries.Values.First();
        var receipt = JObject.FromObject(source).ToObject<HomeHeroTaxSave>();
        receipt.receiptId = "declared-current-paid-inn-tax-" + heroId;
        receipt.eventId = "declared-current-paid-inn-tax-event";
        receipt.attemptId = "declared-current-paid-inn-tax-attempt";
        receipt.heroId = heroId;
        receipt.submitted = false;
        if (next.tax.entries.ContainsKey(receipt.receiptId))
            throw new InvalidOperationException("Never replace a retained pending-tax boundary.");

        next.tax.entries.Add(receipt.receiptId, receipt);
        typeof(HomeVillageEntity).GetMethod("Commit", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(home.village, new object[] { next });
        XPluginUtility.FireEvent(new HomeVillageChanged());

        return JsonConvert.SerializeObject(new { fixture = true, naturalSource = false, creditedPersonalGold = 0,
            duplicatedObservedPendingReceiptForPriorityOnly = true, receipt });
    }

    /// <summary>Restocks only declared future-region raw material for the isolated live pause/resume boundary.</summary>
    /// <param name="itemId">Configured future inn material, excluding real fish and every wallet.</param>
    /// <param name="amount">Explicit fixture quantity, one through ten.</param>
    /// <returns>Same-frame village observations around the aggregate Commit, labelled synthetic.</returns>
    public static string RestockDeclaredFutureMaterial(int itemId, int amount)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var inn = XEntityManager.GetSingleton().QueryEntity<InnEntity>();
        if (itemId == 77011 || amount < 1 || amount > 10
            || !inn.CaptureServices(home.village).Any(food => food.materialId == itemId))
            throw new ArgumentOutOfRangeException(nameof(itemId));

        string before = Snapshot();
        var next = home.village.Snapshot();
        next.items.TryGetValue(itemId, out long existing);
        next.items[itemId] = checked(existing + amount);
        typeof(HomeVillageEntity).GetMethod("Commit", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(home.village, new object[] { next });
        XPluginUtility.FireEvent(new HomeVillageChanged());

        return JsonConvert.SerializeObject(new { fixture = true, naturalSource = false, itemId, amount,
            before = JObject.Parse(before), after = JObject.Parse(Snapshot()) });
    }

    /// <summary>Serializes a truly paid first-food service into the supported old schema without economic edits.</summary>
    /// <param name="path">New ignored Library archive path.</param>
    /// <returns>Actual unchanged deadline and paid ledgers establishing legacy provenance.</returns>
    public static string CapturePaidLegacyArchive(string path)
    {
        string destination = Path.GetFullPath(path);
        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library"))
            + Path.DirectorySeparatorChar;
        if (!destination.StartsWith(library, StringComparison.OrdinalIgnoreCase) || File.Exists(destination))
            throw new InvalidOperationException("Use a new ignored Library legacy archive.");

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var saved = home.village.Snapshot();
        var visit = saved.inn.visits[saved.heroId];
        var food = home.village.buildings.GetService(60017);
        if (visit.phase != InnVisitPhase.Dining || visit.startTicks <= 0 || visit.productId != food.productId)
            throw new InvalidOperationException("Capture only an actually paid primary first-food meal.");

        var preferences = JObject.Parse(MiniwowChapterProbe.CapturePreferences());
        var village = JObject.FromObject(saved);
        village.Remove("inn");
        village["innRestEndTicks"] = visit.endTicks;
        preferences["home.homeentity.village"] = village.ToString(Formatting.None);
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        File.WriteAllText(destination, preferences.ToString());

        return JsonConvert.SerializeObject(new { fixture = "old-schema serialization of actual paid service",
            naturalDeadlineUnmodified = true, economicEdits = 0, visit.heroId, visit.productId,
            visit.visitId, visit.startTicks, visit.endTicks, saved.heroGold, saved.innRevenue, saved.innMeals,
            foodStock = saved.items[visit.productId], path = destination });
    }

    /// <summary>Exercises only the production coordinator's explicit independent lifecycle contract.</summary>
    /// <param name="systemId">Inn10007 or existing Explore10009 used for isolated production checks.</param>
    /// <param name="active">Whether the configured system is requested active.</param>
    public static void RequestLifecycle(int systemId, bool active)
    {
        if (systemId != 10007 && systemId != 10009)
            throw new ArgumentOutOfRangeException(nameof(systemId));

        if (active)
            XPluginUtility.FireEvent(new SystemActive { id = systemId });
        else
            XPluginUtility.FireEvent(new SystemDetive { id = systemId });
    }

    /// <summary>Reads module activity without loading, reactivating or changing its entity state.</summary>
    /// <returns>Actual installed modules and their scheduling ownership.</returns>
    public static string Lifecycle()
    {
        var plugin = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
        var modules = (Dictionary<string, XEventModule>)typeof(XEventDispatcher)
            .GetField("modules", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(plugin);
        modules.TryGetValue(nameof(InnSystem), out var inn);
        modules.TryGetValue(nameof(ExploreSystem), out var explore);

        return JsonConvert.SerializeObject(new { inn = inn != null && inn.IsActive(),
            explore = explore != null && explore.IsActive(),
            innClock = inn != null && typeof(InnSystem).GetField("meals", BindingFlags.Instance
                | BindingFlags.NonPublic).GetValue(inn) != null,
            exploreClock = explore != null && typeof(ExploreSystem).GetField("clock", BindingFlags.Instance
                | BindingFlags.NonPublic).GetValue(explore) != null, frame = Time.frameCount });
    }

    /// <summary>Reads committed village fields and actual world identities without advancing business.</summary>
    /// <returns>One actual state observation; no synthetic arrivals, balances or stamina.</returns>
    public static string Snapshot()
    {
        var manager = XEntityManager.GetSingleton();
        if (!manager.TryGetEntity(nameof(HomeEntity), out var value))
            return JsonConvert.SerializeObject(new { present = false, frame = Time.frameCount });

        var home = (HomeEntity)value;
        if (!home || home.village == null)
            return JsonConvert.SerializeObject(new { present = false, frame = Time.frameCount });

        var saved = home.village.Snapshot();
        var explore = JObject.FromObject(saved.explore);
        if (explore["randomEvents"] is JObject events)
            foreach (var entry in events.Properties())
                ((JObject)entry.Value).Remove("assembly");

        int[] identities = saved.recruit.heroes.Concat(new[] { saved.heroId }).Distinct().OrderBy(id => id).ToArray();
        var actors = identities.Select(id =>
        {
            int actorId = id == saved.heroId ? home.village.configuration.ActorID
                : Config.Excel.recruitHeroConfig[id].ActorID;
            var actor = home.FindActor(actorId);
            var shapes = UnityEngine.Object.FindObjectsOfType<ActorShape>(true).Where(shape =>
                actor && ReferenceEquals(typeof(ActorShape).GetField("actor", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(shape), actor)).Select(shape =>
            {
                var animation = (SkeletonAnimation)typeof(ActorShape)
                    .GetField("animationView", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(shape);
                var track = animation && animation.AnimationState != null ? animation.AnimationState.GetCurrent(0) : null;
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
                present = (bool)actor,
                phase = actor ? actor.phase.ToString() : null,
                position = actor ? Vector(actor.position) : null,
                moveSpeed = actor ? actor.moveSpeed : 0,
                routeSpeedMultiplier = actor ? actor.routeSpeedMultiplier : 0,
                arrivals = actor ? actor.arrivals : 0,
                shapes
            };
        }).ToArray();
        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();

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
            acceptsInput = scene && scene.GetComponent<HomeSceneInput>().AcceptsInput(),
            saved.heroId,
            saved.heroGold,
            saved.heroGoldById,
            saved.items,
            saved.buildings,
            saved.receipts,
            saved.energyPercent,
            saved.healthPercent,
            saved.recovery,
            saved.healingEndTicks,
            saved.hospitalRevenue,
            saved.innRestEndTicks,
            saved.innCrafts,
            saved.innMeals,
            saved.innRevenue,
            saved.inn,
            visits = saved.inn == null ? null : saved.inn.visits.Values.Select(visit => new
            {
                visit.heroId,
                visit.visitId,
                phase = visit.phase.ToString(),
                waitReason = visit.waitReason.ToString(),
                visit.startTicks,
                visit.endTicks,
                visit.productId,
                visit.recoveryPercent,
                visit.recoveredPower,
                visit.powerCapacity
            }).ToArray(),
            explore,
            tax = JObject.FromObject(saved.tax),
            blacksmith = JObject.FromObject(saved.blacksmith),
            actors,
            feedback = Feedback()
        });
    }

    /// <summary>Reads independent world floats and scene-owned route counts for lifecycle evidence.</summary>
    /// <returns>Current native presentations; no animation or service clock is advanced.</returns>
    public static object Feedback()
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var views = UnityEngine.Object.FindObjectsOfType<HomeInnWorldView>(true).Select(view =>
        {
            var floats = (IEnumerable)typeof(HomeInnWorldView).GetField("floats", flags).GetValue(view);
            var values = floats.Cast<object>().Select(value =>
            {
                var type = value.GetType();
                var caption = (HomeEquipmentPurchaseCaption)type.GetField("caption", BindingFlags.Instance
                    | BindingFlags.Public).GetValue(value);
                var animation = (AnimationClip)type.GetField("animation", BindingFlags.Instance
                    | BindingFlags.Public).GetValue(value);
                var mount = (Transform)type.GetField("mount", BindingFlags.Instance
                    | BindingFlags.Public).GetValue(value);

                return new
                {
                    instance = caption.GetInstanceID(),
                    active = caption.gameObject.activeInHierarchy,
                    elapsed = type.GetField("elapsed", BindingFlags.Instance | BindingFlags.Public).GetValue(value),
                    duration = animation.length,
                    animation = animation.name,
                    mount = mount.name,
                    position = Vector(mount.position),
                    texts = caption.GetComponentsInChildren<Text>(true).Select(text => new { text.name, text.text })
                        .ToArray()
                };
            }).ToArray();

            var visuals = (IDictionary)typeof(HomeInnWorldView).GetField("visuals", flags).GetValue(view);
            var speeches = visuals.Keys.Cast<int>().Select(heroId =>
            {
                var visual = visuals[heroId];
                var type = visual.GetType();
                var caption = (HomeEquipmentPurchaseCaption)type.GetField("speech", BindingFlags.Instance
                    | BindingFlags.Public).GetValue(visual);

                return new { heroId,
                    visitId = type.GetField("visitId", BindingFlags.Instance | BindingFlags.Public).GetValue(visual),
                    active = caption.gameObject.activeInHierarchy,
                    position = Vector(caption.transform.position),
                    texts = caption.GetComponentsInChildren<Text>(true).Select(text => new { text.name, text.text }).ToArray() };
            }).ToArray();

            return new { instance = view.GetInstanceID(), active = view.gameObject.activeInHierarchy,
                floats = values, speeches };
        }).ToArray();
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        var village = runtime == null ? null : typeof(HomeRuntime).GetField("village", flags).GetValue(runtime);
        var inn = village == null ? null : typeof(HomeVillageRuntime).GetField("inn", flags).GetValue(village);
        var routes = inn == null ? null : (IDictionary)typeof(HomeInnRuntime).GetField("routes", flags).GetValue(inn);
        var exits = inn == null ? null : (HashSet<string>)typeof(HomeInnRuntime).GetField("exits", flags).GetValue(inn);

        return new { views, routeCount = routes == null ? 0 : routes.Count,
            routeHeroes = routes == null ? Array.Empty<int>() : routes.Keys.Cast<int>().ToArray(),
            exitCount = exits == null ? 0 : exits.Count, exits = exits == null ? Array.Empty<string>() : exits.ToArray() };
    }

    /// <summary>Reads serialized inn scene mounts without changing them.</summary>
    /// <returns>Native mount names, identity, positions and visibility.</returns>
    public static string WorldBindings()
    {
        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        if (!scene)
            return JsonConvert.SerializeObject(new { present = false });

        var fields = typeof(HomeScene).GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .Where(field => typeof(Transform).IsAssignableFrom(field.FieldType)
                && (field.Name.IndexOf("inn", StringComparison.OrdinalIgnoreCase) >= 0
                    || field.Name.IndexOf("rest", StringComparison.OrdinalIgnoreCase) >= 0
                    || field.Name.IndexOf("hotel", StringComparison.OrdinalIgnoreCase) >= 0))
            .Select(field =>
            {
                var mount = (Transform)field.GetValue(scene);

                return new
                {
                    field = field.Name,
                    instance = mount ? mount.GetInstanceID() : 0,
                    name = mount ? mount.name : null,
                    position = mount ? Vector(mount.position) : null
                };
            }).ToArray();

        return JsonConvert.SerializeObject(new { present = true, fields });
    }

    /// <summary>Clicks the actual bound material or food cell for one stable product identity.</summary>
    /// <param name="productId">Actual product identity displayed by the current page.</param>
    /// <param name="material">Whether to click the raw-material list rather than the detail-selection list.</param>
    /// <returns>One native pointer decision with full same-frame ledgers before and after.</returns>
    public static string ClickRecipe(int productId, bool material)
    {
        var page = UnityEngine.Object.FindObjectsOfType<UIInn>().Single();
        var model = (material ? page.vm.Materials : page.vm.Products).Find(item => item.productId == productId);
        var cell = page.GetComponentsInChildren<UIInnItem>(true).Single(item => ReferenceEquals(item.vm, model));
        var button = cell.GetComponentsInChildren<Button>(true).Single();

        return ClickButton(button, "recipe-" + productId + (material ? "-material" : "-product"));
    }

    /// <summary>Clicks one actual page control with same-frame inn ledgers.</summary>
    /// <param name="typeName">Current authored page component.</param>
    /// <param name="buttonName">Exact authored button name.</param>
    /// <returns>Native raycast and one ordinary pointer delivery.</returns>
    public static string ClickPage(string typeName, string buttonName)
    {
        var page = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>()
            .Single(value => value.GetType().Name == typeName && value.gameObject.activeInHierarchy);
        var button = page.GetComponentsInChildren<Button>()
            .Single(value => value.name == buttonName && value.gameObject.activeInHierarchy);

        return ClickButton(button, typeName + "-" + buttonName);
    }

    /// <summary>Clicks the actual bound selector row for one real owned hero.</summary>
    /// <param name="heroId">Actual owner identity, independent of list position.</param>
    /// <param name="buttonName">Real authored RestClick or CancelClick button name.</param>
    /// <returns>One native pointer decision, without directly dispatching a business request.</returns>
    public static string ClickHero(int heroId, string buttonName)
    {
        var page = UnityEngine.Object.FindObjectsOfType<UIInn>().Single();
        var model = page.vm.Heroes.Find(item => item.heroId == heroId);
        var cell = page.GetComponentsInChildren<UIInnHero>(true).Single(item => ReferenceEquals(item.vm, model));
        var button = cell.GetComponentsInChildren<Button>(true).Single(item => item.name == buttonName);

        return ClickButton(button, "hero-" + heroId + "-" + buttonName);
    }

    /// <summary>Reads actual cell identities, resources and text without inferring them from list order.</summary>
    /// <returns>Current bound recipe and hero cell projections, including hidden native cells.</returns>
    public static string Cells()
    {
        var page = UnityEngine.Object.FindObjectsOfType<UIInn>().Single();
        var recipes = page.GetComponentsInChildren<UIInnItem>(true).Where(cell => cell.vm).Select(cell => new
        {
            cell.vm.productId,
            material = page.vm.Materials.Exists(model => ReferenceEquals(model, cell.vm)),
            active = cell.gameObject.activeInHierarchy,
            instance = cell.GetInstanceID(),
            texts = cell.GetComponentsInChildren<Text>(true).Select(text => new { text.name, text.text }).ToArray(),
            images = cell.GetComponentsInChildren<Image>(true).Select(image => new
            {
                image.name,
                sprite = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null
            }).ToArray()
        }).ToArray();
        var heroes = page.GetComponentsInChildren<UIInnHero>(true).Where(cell => cell.vm).Select(cell => new
        {
            cell.vm.heroId,
            selector = page.vm.Heroes.Exists(model => ReferenceEquals(model, cell.vm)),
            active = cell.gameObject.activeInHierarchy,
            instance = cell.GetInstanceID(),
            texts = cell.GetComponentsInChildren<Text>(true).Select(text => new { text.name, text.text }).ToArray(),
            images = cell.GetComponentsInChildren<Image>(true).Select(image => new
            {
                image.name,
                sprite = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null
            }).ToArray()
        }).ToArray();
        var diners = page.GetComponentsInChildren<UIInnDiner>(true).Where(cell => cell.vm).Select(cell => new
        {
            cell.vm.heroId,
            active = cell.gameObject.activeInHierarchy,
            instance = cell.GetInstanceID(),
            texts = cell.GetComponentsInChildren<Text>(true).Select(text => new { text.name, text.text }).ToArray(),
            images = cell.GetComponentsInChildren<Image>(true).Select(value => new
            {
                value.name,
                sprite = value.sprite ? AssetDatabase.GetAssetPath(value.sprite) : null
            }).ToArray(),
            progress = cell.GetComponentsInChildren<Slider>(true).Select(value => value.value).ToArray()
        }).ToArray();

        return JsonConvert.SerializeObject(new { frame = Time.frameCount, recipes, heroes, diners,
            page.vm.ProductName, page.vm.Detail, page.vm.ProductStock, page.vm.MaterialStock });
    }

    /// <summary>Reads physical page geometry and actual three-layer Spine identities for viewport review.</summary>
    /// <returns>Native active controls/text/Spine bounds; no layout property is changed.</returns>
    public static string Geometry()
    {
        var page = UnityEngine.Object.FindObjectsOfType<UIInn>().Single();
        var canvas = page.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Func<RectTransform, object> bounds = rectangle =>
        {
            var corners = new Vector3[4];
            rectangle.GetWorldCorners(corners);
            var screen = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();

            return new { name = rectangle.name, minimum = new[] { screen.Min(point => point.x), screen.Min(point => point.y) },
                maximum = new[] { screen.Max(point => point.x), screen.Max(point => point.y) } };
        };

        return JsonConvert.SerializeObject(new { frame = Time.frameCount, width = Screen.width, height = Screen.height,
            root = bounds((RectTransform)page.transform),
            controls = page.GetComponentsInChildren<Button>().Select(button => new { button.name,
                interactable = button.IsInteractable(), bounds = bounds((RectTransform)button.transform) }).ToArray(),
            texts = page.GetComponentsInChildren<Text>().Select(text => new { text.name, text.text,
                text.fontSize, text.preferredWidth, text.preferredHeight, bounds = bounds(text.rectTransform) }).ToArray(),
            spines = page.GetComponentsInChildren<SkeletonGraphic>(true).Select(spine => new { spine.name,
                active = spine.gameObject.activeInHierarchy, culled = spine.canvasRenderer.cull,
                skeleton = spine.skeletonDataAsset ? AssetDatabase.GetAssetPath(spine.skeletonDataAsset) : null,
                bounds = bounds(spine.rectTransform) }).ToArray() });
    }

    /// <summary>Starts a read-only frame sampler in this test's ignored evidence directory.</summary>
    /// <param name="path">New JSONL path under the product Library.</param>
    /// <returns>Whether a trace was installed without replacing another one.</returns>
    public static bool BeginTrace(string path)
    {
        string fullPath = Path.GetFullPath(path);
        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library"))
            + Path.DirectorySeparatorChar;
        if (trace != null || !fullPath.StartsWith(library, StringComparison.OrdinalIgnoreCase) || File.Exists(fullPath))
            return false;

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
        trace = new StreamWriter(new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read));
        trace.AutoFlush = true;
        nextSample = 0;
        EditorApplication.update += OnSample;
        AssemblyReloadEvents.beforeAssemblyReload += EndTrace;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        OnSample();

        return true;
    }

    /// <summary>Stops and flushes the external sampler before product or domain teardown.</summary>
    public static void EndTrace()
    {
        EditorApplication.update -= OnSample;
        AssemblyReloadEvents.beforeAssemblyReload -= EndTrace;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        if (trace != null)
            trace.Dispose();
        trace = null;
    }

    /// <summary>Reads a position without exposing mutable Unity objects.</summary>
    /// <param name="position">Current native position.</param>
    /// <returns>Three actual coordinate values.</returns>
    private static float[] Vector(Vector3 position)
    {
        return new[] { position.x, position.y, position.z };
    }

    /// <summary>Delivers a single pointer only when the requested real control owns the first raycast.</summary>
    /// <param name="button">Current authored button belonging to a bound Widget.</param>
    /// <param name="identity">Stable business identity documented by the independent case.</param>
    /// <returns>Real hit ownership and exactly one delivered click, or a nonmutating rejection.</returns>
    private static string ClickButton(Button button, string identity)
    {
        var rect = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = point,
            button = PointerEventData.InputButton.Left
        };

        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        bool accepted = button.IsActive() && button.IsInteractable() && hits.Count > 0
            && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject;
        string before = Snapshot();
        if (accepted)
        {
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        return JsonConvert.SerializeObject(new
        {
            identity,
            accepted,
            frame = Time.frameCount,
            button = button.name,
            point = new[] { point.x, point.y },
            hits = hits.Select(hit => new
            {
                hit.gameObject.name,
                handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject)?.name
            }).ToArray(),
            before = JObject.Parse(before),
            after = JObject.Parse(Snapshot())
        });
    }

    /// <summary>Samples actual frames only, without changing product clocks or callbacks.</summary>
    private static void OnSample()
    {
        if (trace == null || EditorApplication.timeSinceStartup < nextSample)
            return;

        nextSample = EditorApplication.timeSinceStartup + .05;
        trace.WriteLine(Snapshot());
    }

    /// <summary>Releases the sampler when the real Play session exits.</summary>
    /// <param name="state">Actual Editor lifecycle notification.</param>
    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode)
            EndTrace();
    }
}
