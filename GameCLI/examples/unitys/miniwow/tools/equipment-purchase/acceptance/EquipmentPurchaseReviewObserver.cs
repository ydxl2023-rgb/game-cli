using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>External real-frame observations and native pointers, with no economy or movement writes.</summary>
public static class EquipmentPurchaseReviewObserver
{
    /// <summary>Existing fields read only for independent evidence.</summary>
    private const BindingFlags fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>Actual product member path, configured only after reading the frozen owner implementation.</summary>
    private static string ownerPath;

    /// <summary>Output owned by this diagnostic sampler, never a player preference or product save.</summary>
    private static StreamWriter trace;

    /// <summary>Last sampled real frame, preventing duplicate editor callbacks from inflating observations.</summary>
    private static int lastFrame = -1;

    /// <summary>Number of actual frames retained in this finite evidence segment.</summary>
    private static int samples;

    /// <summary>Optional one-shot Editor pause requested for a real observed half-second boundary.</summary>
    private static int pauseHero;

    /// <summary>Actual route collection to observe; this does not install a route or a business timer.</summary>
    private static string pauseRouteKind;

    /// <summary>Minimum existing arrival clock value at which the external reviewer requests an Editor pause.</summary>
    private static float pauseMinimum;

    /// <summary>Retains the actual reason and observed fields for the most recent diagnostic pause.</summary>
    private static object pauseObservation;

    /// <summary>Reads an explicit actual field path; this never installs a replacement owner or lifecycle.</summary>
    /// <param name="path">Frozen implementation path beginning with runtime, home or village.</param>
    public static void ConfigureOwner(string path)
    {
        ownerPath = path;
    }

    /// <summary>Arms one finite pause using an existing owner field, without advancing simulation time.</summary>
    /// <param name="heroId">Actual reserved hero.</param>
    /// <param name="kind">Purchase or tax route already owned by Home.</param>
    /// <param name="minimum">Actual arrival clock threshold strictly below the original commit delay.</param>
    public static void ArmArrivalPause(int heroId, string kind, float minimum)
    {
        if (heroId <= 0 || (kind != "purchase" && kind != "tax") || minimum < 0 || minimum >= .5f)
            throw new ArgumentException("Choose an actual hero and a real arrival window below half a second.");

        pauseHero = heroId;
        pauseRouteKind = kind;
        pauseMinimum = minimum;
        pauseObservation = null;
    }

    /// <summary>Pauses only after a real Returning actor has moved along its installed native route.</summary>
    /// <param name="heroId">Actual dispatch and prospective buyer identity.</param>
    public static void ArmWorldReturnPause(int heroId)
    {
        if (heroId <= 0)
            throw new ArgumentException("Choose an actual dispatch hero.");

        pauseHero = heroId;
        pauseRouteKind = "returning";
        pauseObservation = null;
    }

    /// <summary>Resumes the Editor after a documented observation, without manually ticking product owners.</summary>
    public static void ResumeEditor()
    {
        pauseHero = 0;
        EditorApplication.isPaused = false;
    }

    /// <summary>Begins bounded evidence capture in ignored Library, without advancing any product clock.</summary>
    /// <param name="path">New JSONL output file under this client's Library.</param>
    public static void Start(string path)
    {
        if (trace != null)
            throw new InvalidOperationException("Stop the existing sampler before starting another segment.");

        string target = Path.GetFullPath(path);
        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library"))
            + Path.DirectorySeparatorChar;
        if (!target.StartsWith(library, StringComparison.OrdinalIgnoreCase) || File.Exists(target))
            throw new InvalidOperationException("Use one new evidence file in this client's ignored Library.");

        Directory.CreateDirectory(Path.GetDirectoryName(target));
        trace = new StreamWriter(new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.Read));
        samples = 0;
        lastFrame = -1;
        EditorApplication.update += Sample;
        AssemblyReloadEvents.beforeAssemblyReload += Stop;
        Sample();
    }

    /// <summary>Releases only external evidence listeners and flushes the actual frame trace.</summary>
    public static void Stop()
    {
        pauseHero = 0;
        EditorApplication.update -= Sample;
        AssemblyReloadEvents.beforeAssemblyReload -= Stop;
        if (trace == null)
            return;

        trace.WriteLine(JsonConvert.SerializeObject(new { samplerStopped = true, frame = Time.frameCount, samples }));
        trace.Dispose();
        trace = null;
    }

    /// <summary>Captures the authoritative economic projection, real actors, native points and actual owner fields.</summary>
    /// <returns>Detached observations; missing owner configuration explicitly remains unverified.</returns>
    public static string Snapshot()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        if (!home)
            return JsonConvert.SerializeObject(new { frame = Time.frameCount, homePresent = false });

        var saved = (HomeVillageSave)typeof(HomeVillageEntity).GetField("state", fields).GetValue(home.village);
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var capturePurchases = typeof(BlacksmithEntity).GetMethod("CapturePurchases", fields);
        object purchases = forge && capturePurchases != null ? capturePurchases.Invoke(forge, null) : null;
        var actors = (IDictionary)typeof(HomeEntity).GetField("actors", fields).GetValue(home);
        var actorRows = new List<object>();
        foreach (DictionaryEntry entry in actors)
        {
            var actor = (ActorEntity)entry.Value;
            var route = (Vector3[])typeof(ActorEntity).GetField("route", fields).GetValue(actor);
            actorRows.Add(new
            {
                actor.actorId, actor.configId, actor.destinationId, phase = actor.phase.ToString(),
                position = Vector(actor.position), direction = Vector(actor.direction), actor.moveSpeed, actor.arrivals,
                configuredBaseSpeed = ReadMember(actor, "baseMoveSpeed"),
                route = route?.Select(Vector).ToArray(),
                waypoint = typeof(ActorEntity).GetField("waypoint", fields).GetValue(actor)
            });
        }

        object owner = null;
        object villageRuntime = runtime ? ReadMember(runtime, "village") : null;
        object dispatchOwner = villageRuntime == null ? null : ReadMember(villageRuntime, "dispatch");
        var dispatchRoutes = new Dictionary<string, object>();
        if (dispatchOwner != null)
            foreach (DictionaryEntry entry in (IDictionary)ReadMember(dispatchOwner, "routes"))
                dispatchRoutes[entry.Key.ToString()] = new { dispatchId = ReadMember(entry.Value, "dispatchId"),
                    phase = ReadMember(entry.Value, "phase").ToString() };
        if (!string.IsNullOrEmpty(ownerPath))
        {
            string[] names = ownerPath.Split('.');
            owner = names[0] == "runtime" ? (object)runtime : names[0] == "home" ? (object)home : home.village;
            foreach (string name in names.Skip(1))
                owner = owner == null ? null : ReadMember(owner, name);
        }

        var points = UnityEngine.Object.FindObjectsOfType<Transform>(true)
            .Where(value => value.name == "Point_60002" && value.gameObject.scene.IsValid());
        var shapes = UnityEngine.Object.FindObjectsOfType<ActorShape>(true);
        var decorations = UnityEngine.Object.FindObjectsOfType<Graphic>(true).Where(value =>
            value.name.IndexOf("coin", StringComparison.OrdinalIgnoreCase) >= 0
            || value.name.IndexOf("gold", StringComparison.OrdinalIgnoreCase) >= 0
            || value.name.IndexOf("bubble", StringComparison.OrdinalIgnoreCase) >= 0
            || value.GetType().Name.IndexOf("Purchase", StringComparison.OrdinalIgnoreCase) >= 0);

        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount, gameTime = Time.timeAsDouble, realTime = Time.realtimeSinceStartupAsDouble,
            deltaTime = Time.deltaTime, width = Screen.width, height = Screen.height,
            editorPaused = EditorApplication.isPaused, pauseObservation,
            homePresent = true, runtime = runtime ? runtime.GetInstanceID() : 0,
            runtimePhase = runtime ? runtime.GetCurrentState()?.state.ToString() : null,
            ownerPath, actualOwnerFields = Describe(owner, 0), ownerContractRead = !string.IsNullOrEmpty(ownerPath),
            actualDispatchOwnerFields = Describe(dispatchOwner, 0),
            actualDispatchRoutes = dispatchRoutes,
            purchases = purchases == null ? null : JToken.FromObject(purchases),
            purchaseContractRead = capturePurchases != null,
            purchaseViews = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
                .Where(value => value.GetType().Name == "HomeEquipmentPurchaseView")
                .Select(value => new
                {
                    instance = value.GetInstanceID(), active = value.gameObject.activeInHierarchy,
                    fields = new[] { "blacksmithTitlePoint", "bubbleTemplate", "coinTemplate", "moneyTemplate",
                        "moneyAnimation", "coinCount", "coinInterval", "coinDuration", "bubbleSeconds", "moneyDelay",
                        "attributesTemplate", "resultTemplate", "resultHeroIds", "resultHeroPoints", "equipment",
                        "attributesSeconds", "resultSeconds", "visuals", "results" }
                        .ToDictionary(name => name, name => Describe(ReadMember(value, name), 0))
                }).ToArray(),
            economy = new
            {
                saved.heroId, saved.heroGold, saved.heroGoldById, saved.items,
                blacksmith = JObject.FromObject(saved.blacksmith), tax = JObject.FromObject(saved.tax), saved.receipts
            },
            dispatches = saved.explore.dispatches,
            exploreCounts = saved.explore.counts,
            services = new { saved.recovery, saved.innRestEndTicks, saved.healthPercent, saved.energyPercent },
            tasks = tasks ? tasks.GetTasks().Select(task => new
                { id = task.configuration.ID, task.progress, status = task.status.ToString() }).ToArray() : null,
            actors = actorRows,
            counterPoints = points.Select(value => new
                { value.name, scene = value.gameObject.scene.name, position = Vector(value.position) }).ToArray(),
            shapes = shapes.Select(DescribeShape).ToArray(),
            diagnosticGraphics = decorations.Select(value => new
                { instance = value.GetInstanceID(), value.name, type = value.GetType().Name,
                    active = value.gameObject.activeInHierarchy, position = Vector(value.transform.position) }).ToArray()
        });
    }

    /// <summary>Delivers one real button pointer only when its center owns the current top raycast.</summary>
    /// <param name="ownerType">Actual authored component type, with exactly one active instance.</param>
    /// <param name="buttonName">Exact native button name read from the frozen hierarchy.</param>
    /// <returns>Accepted pointer and before/after observations; ambiguous results must never be blindly retried.</returns>
    public static string Click(string ownerType, string buttonName)
    {
        var owner = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>()
            .Single(value => value.GetType().Name == ownerType && value.gameObject.activeInHierarchy);
        var button = owner.GetComponentsInChildren<Button>()
            .Single(value => value.name == buttonName && value.gameObject.activeInHierarchy);
        return ClickActual(button);
    }

    /// <summary>Clicks the actual owned hero row, resolving its stable ID from the existing VM.</summary>
    /// <param name="heroId">Actually owned recipient ID.</param>
    /// <returns>Actual row pointer evidence, without setting the VM or entity selection directly.</returns>
    public static string ClickHero(int heroId)
    {
        var row = UnityEngine.Object.FindObjectsOfType<UIBlacksmithHero>()
            .Single(value => ((VMBlacksmithHero)value.GetVM()).heroId == heroId);
        return ClickActual(row.GetComponentsInChildren<Button>().Single(value => value.IsActive()));
    }

    /// <summary>Clicks the real existing equipment entry selected by instance identity.</summary>
    /// <param name="equipmentId">Original current shelf instance.</param>
    /// <returns>Actual shelf pointer evidence; no equipment is created or transferred by this helper.</returns>
    public static string ClickEquipment(long equipmentId)
    {
        var row = UnityEngine.Object.FindObjectsOfType<UIBlacksmithEntry>().Single(value =>
            ((VMBlacksmithEntry)value.GetVM()).identity == equipmentId && ((VMBlacksmithEntry)value.GetVM()).shelf);
        return ClickActual(row.GetComponentsInChildren<Button>().Single(value => value.IsActive()));
    }

    /// <summary>Clicks a real recipe row without changing its identity or VM directly.</summary>
    /// <param name="recipeId">Original product recipe definition.</param>
    /// <returns>Top-raycast decision and actual before/after observations.</returns>
    public static string ClickRecipe(int recipeId)
    {
        var row = UnityEngine.Object.FindObjectsOfType<UIBlacksmithEntry>().Single(value =>
            ((VMBlacksmithEntry)value.GetVM()).identity == recipeId && !((VMBlacksmithEntry)value.GetVM()).shelf);
        return ClickActual(row.GetComponentsInChildren<Button>().Single(value => value.IsActive()));
    }

    /// <summary>Delivers two explicit native pointers so the real actor remains visible during the route.</summary>
    /// <returns>Both top-raycast decisions; a failed or ambiguous confirmation is never repeated here.</returns>
    public static string ConfirmAndClose()
    {
        var confirm = JObject.Parse(Click("UIBlacksmithConfirm", "ConfirmClick"));
        JToken close = confirm.Value<bool>("accepted")
            ? JObject.Parse(Click("UIBlacksmith", "CloseClick")) : null;
        return JsonConvert.SerializeObject(new { confirm, close });
    }

    /// <summary>Reads a known actual field or simple property without invoking a business method.</summary>
    /// <param name="owner">The actual product object, never a replacement fixture.</param>
    /// <param name="name">Member name verified against the frozen source.</param>
    /// <returns>The existing value, or an explicit missing-member failure.</returns>
    private static object ReadMember(object owner, string name)
    {
        for (var type = owner.GetType(); type != null; type = type.BaseType)
        {
            var field = type.GetField(name, fields | BindingFlags.DeclaredOnly);
            if (field != null)
                return field.GetValue(owner);

            var property = type.GetProperty(name, fields | BindingFlags.DeclaredOnly);
            if (property != null && property.GetIndexParameters().Length == 0)
                return property.GetValue(owner);
        }

        throw new MissingMemberException(owner.GetType().FullName, name);
    }

    /// <summary>Reads the installed Spine track and all real playback multipliers without changing animation.</summary>
    /// <param name="shape">The existing projection already bound to its logical actor.</param>
    /// <returns>Actual animation, clocks and visibility; these are not inferred from movement speed.</returns>
    private static object DescribeShape(ActorShape shape)
    {
        var animation = (SkeletonAnimation)ReadMember(shape, "animationView");
        var state = animation ? animation.AnimationState : null;
        var track = state?.GetCurrent(0);
        return new
        {
            instance = shape.GetInstanceID(), shape.name, active = shape.gameObject.activeInHierarchy,
            boundActor = ReadMember(shape, "actor") is ActorEntity actor ? actor.actorId : 0,
            position = Vector(shape.transform.position), state = shape.GetCurrentState()?.state.ToString(),
            animation = track?.Animation.Name, trackTime = track?.TrackTime,
            componentTimeScale = animation ? animation.timeScale : 0,
            stateTimeScale = state?.TimeScale, trackTimeScale = track?.TimeScale,
            modelActive = animation && animation.gameObject.activeInHierarchy, shapeEnabled = shape.enabled,
            rendererEnabled = animation && animation.GetComponent<MeshRenderer>().enabled
        };
    }

    /// <summary>Detaches bounded scalar fields of the real owner instead of mirroring its lifecycle.</summary>
    /// <param name="value">Actual live value to detach.</param>
    /// <param name="depth">Diagnostic recursion bound.</param>
    /// <returns>Scalar evidence only, with Unity objects represented by instance identity.</returns>
    private static object Describe(object value, int depth)
    {
        if (value == null)
            return null;
        var type = value.GetType();
        if (type.IsPrimitive || value is string || value is decimal)
            return value;
        if (type.IsEnum)
            return value.ToString();
        if (value is Vector3 vector)
            return Vector(vector);
        if (value is RectTransform rect)
            return new { type = type.Name, instance = rect.GetInstanceID(), rect.name,
                active = rect.gameObject.activeInHierarchy, position = Vector(rect.position),
                anchoredPosition = Vector(rect.anchoredPosition), size = Vector(rect.rect.size) };
        if (value is Transform transform)
            return new { type = type.Name, instance = transform.GetInstanceID(), transform.name,
                active = transform.gameObject.activeInHierarchy, position = Vector(transform.position) };
        if (value is Component component)
            return new { type = type.Name, instance = component.GetInstanceID(), component.name,
                active = component.gameObject.activeInHierarchy, position = Vector(component.transform.position),
                texts = type.Name == "HomeEquipmentPurchaseCaption" || type.Name == "HomeEquipmentPurchaseResult"
                    ? component.GetComponentsInChildren<Text>(true).Select(text => new
                        { text.name, text.text, active = text.gameObject.activeInHierarchy,
                            bounds = Bounds(text.rectTransform), text.fontSize, text.preferredHeight,
                            actualRectHeight = text.rectTransform.rect.height }).ToArray() : null };
        if (value is UnityEngine.Object native)
            return new { type = type.Name, instance = native ? native.GetInstanceID() : 0 };
        if (depth > 3)
            return new { truncatedType = type.FullName };
        if (value is IDictionary dictionary)
        {
            var rows = new Dictionary<string, object>();
            foreach (DictionaryEntry item in dictionary)
                rows[item.Key.ToString()] = Describe(item.Value, depth + 1);
            return rows;
        }
        if (value is IEnumerable enumerable)
            return enumerable.Cast<object>().Take(32).Select(item => Describe(item, depth + 1)).ToArray();

        return type.GetFields(fields).Where(field => !field.IsStatic)
            .ToDictionary(field => field.Name, field => Describe(field.GetValue(value), depth + 1));
    }

    /// <summary>Emits one bounded native pointer and its unchanged diagnostic observations.</summary>
    /// <param name="button">Actual authored button read from the current hierarchy.</param>
    /// <returns>One pointer delivery and economic snapshots.</returns>
    private static string ClickActual(Button button)
    {
        string before = Snapshot();
        var rect = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
        var pointer = new PointerEventData(EventSystem.current) { position = point, button = PointerEventData.InputButton.Left };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        bool accepted = button.IsActive() && button.IsInteractable() && hits.Count > 0
            && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject;
        if (accepted)
        {
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        return JsonConvert.SerializeObject(new { accepted, button = button.name, point = Vector(point),
            foremost = hits.Count > 0 ? hits[0].gameObject.name : null,
            before = JObject.Parse(before), after = JObject.Parse(Snapshot()) });
    }

    /// <summary>Reads each actual game frame once and stops only the diagnostic after a finite budget or error.</summary>
    private static void Sample()
    {
        if (trace == null || Time.frameCount == lastFrame)
            return;
        if (!EditorApplication.isPlaying || samples >= 6000)
        {
            Stop();
            return;
        }

        try
        {
            lastFrame = Time.frameCount;
            string snapshot = Snapshot();
            trace.WriteLine(snapshot);
            trace.Flush();
            samples++;
            if (pauseHero != 0)
            {
                var observed = JObject.Parse(snapshot);
                if (pauseRouteKind == "returning")
                {
                    var dispatch = observed["dispatches"]?[pauseHero.ToString()];
                    var world = ((JObject)observed["actualDispatchRoutes"]).Properties().FirstOrDefault(item =>
                        item.Value.Value<string>("phase") == "Returning"
                        && item.Value.Value<string>("dispatchId") == dispatch?.Value<string>("dispatchId"));
                    var actor = world == null ? null : observed["actors"].FirstOrDefault(item =>
                        item.Value<int>("actorId") == int.Parse(world.Name));
                    var routePoints = actor?["route"] as JArray;
                    if (dispatch?.Value<int>("phase") == 5 && actor?.Value<string>("phase") == "Moving"
                        && routePoints != null && routePoints.Count > 1
                        && Vector3.Distance(new Vector3((float)actor["position"][0], (float)actor["position"][1],
                            (float)actor["position"][2]), new Vector3((float)routePoints[0][0],
                            (float)routePoints[0][1], (float)routePoints[0][2])) > .2f)
                    {
                        pauseObservation = new { heroId = pauseHero, kind = pauseRouteKind,
                            frame = Time.frameCount, dispatch = dispatch.DeepClone(), worldRoute = world.Value.DeepClone(),
                            actor = actor.DeepClone() };
                        pauseHero = 0;
                        EditorApplication.isPaused = true;
                        trace.WriteLine(JsonConvert.SerializeObject(new { reviewPause = pauseObservation, paused = true }));
                        trace.Flush();
                    }
                    return;
                }
                var actual = observed["actualOwnerFields"];
                var routes = pauseRouteKind == "tax" ? actual?["tax"]?["routes"] : actual?["routes"];
                var route = routes?[pauseHero.ToString()];
                if (route?["arrivedSeconds"] != null && route.Value<float>("arrivedSeconds") >= pauseMinimum
                    && route.Value<bool>("arrived"))
                {
                    float seconds = route.Value<float>("arrivedSeconds");
                    pauseObservation = new { heroId = pauseHero, kind = pauseRouteKind,
                        frame = Time.frameCount, actualOwnerSeconds = seconds, windowMissed = seconds >= .5f,
                        route = route.DeepClone() };
                    pauseHero = 0;
                    if (seconds < .5f)
                        EditorApplication.isPaused = true;
                    trace.WriteLine(JsonConvert.SerializeObject(new { reviewPause = pauseObservation,
                        paused = EditorApplication.isPaused }));
                    trace.Flush();
                }
            }
        }
        catch (Exception error)
        {
            trace.WriteLine(JsonConvert.SerializeObject(new { samplerError = error.ToString(), frame = Time.frameCount }));
            Stop();
        }
    }

    /// <summary>Copies a vector to scalar diagnostic values.</summary>
    /// <param name="value">The original vector.</param>
    /// <returns>Detached coordinates.</returns>
    private static float[] Vector(Vector3 value)
    {
        return new[] { value.x, value.y, value.z };
    }

    /// <summary>Reads actual screen corners of an authored native rectangle.</summary>
    /// <param name="rect">Existing UI rectangle.</param>
    /// <returns>Screen-space bounds used only for independent geometry checks.</returns>
    private static object Bounds(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var canvas = rect.GetComponentInParent<Canvas>();
        var camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var points = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();
        return new { minimum = new[] { points.Min(point => point.x), points.Min(point => point.y) },
            maximum = new[] { points.Max(point => point.x), points.Max(point => point.y) } };
    }
}
