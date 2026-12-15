using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Process = System.Diagnostics.Process;
using Stopwatch = System.Diagnostics.Stopwatch;

/// <summary>Runs one cancellable UGUI pointer observation in the external Editor review assembly.</summary>
public sealed class MiniwowPointerProbe
{
    /// <summary>Only one click can be awaiting its target in this play session.</summary>
    private static MiniwowPointerProbe current;

    /// <summary>Consumed command keys prevent delayed requests from replaying an earlier action.</summary>
    private static readonly HashSet<string> used = new HashSet<string>();

    /// <summary>Unmodified selection and input options supplied by the runner.</summary>
    private readonly JObject request;

    /// <summary>Detached status, dispatch stages and measurements for the runner.</summary>
    private readonly JObject result;

    /// <summary>Real time since accepting the request, independent of game speed.</summary>
    private readonly Stopwatch clock = Stopwatch.StartNew();

    /// <summary>Accumulated main thread cost, excluding waits between frames.</summary>
    private readonly Stopwatch work = new Stopwatch();

    /// <summary>Maximum wait in seconds for a stable, reachable control.</summary>
    private readonly double timeout;

    /// <summary>Handle to the original recorder for this request, never rebound during a wait.</summary>
    private Process recorder;

    /// <summary>Last frame inspected by this request.</summary>
    private int frame = -1;

    /// <summary>Visible button identity locked at first valid hit.</summary>
    private int locked;

    /// <summary>First geometry sample in the current run of stable frames.</summary>
    private Rect bounds;

    /// <summary>Current stability window on the observer clock.</summary>
    private double stableSince;

    /// <summary>Previous top hit, used to reject an unstable pointer surface.</summary>
    private int surface;

    /// <summary>Wheel events delivered for this request.</summary>
    private int wheels;

    /// <summary>Last measured layout of the clipped row to avoid repeating an ineffective wheel event.</summary>
    private float? scrolledFrom;

    /// <summary>Records command identity without interpreting an input event as a business result.</summary>
    /// <param name="options">Runner options for this single request.</param>
    private MiniwowPointerProbe(JObject options)
    {
        request = options;
        timeout = options.Value<double>("timeout");
        result = new JObject
        {
            ["id"] = options["id"],
            ["name"] = options["name"],
            ["request"] = options,
            ["done"] = false,
            ["accepted"] = false,
            ["dispatched"] = false,
            ["events"] = new JArray(),
            ["phase"] = "waiting",
            ["reason"] = "initial",
            ["start"] = DateTime.UtcNow.Ticks,
            ["frequency"] = Stopwatch.Frequency
        };
    }

    /// <summary>Registers a single deadline-bounded request without blocking the Editor.</summary>
    /// <param name="json">JSON containing a unique id, target name, click flag and timeout.</param>
    /// <returns>Initial state or the existing result for an identical command.</returns>
    public static string Begin(string json)
    {
        var options = JObject.Parse(json);
        var id = options.Value<string>("id");
        var name = options.Value<string>("name");
        double timeout = options.Value<double>("timeout");
        if (string.IsNullOrWhiteSpace(id) || !(timeout > 0 && timeout <= 120)
            || options["click"]?.Type != JTokenType.Boolean || name == null
            || options["recorderPid"]?.Type != JTokenType.Integer || options.Value<int>("recorderPid") <= 0
            || (name.Length == 0 && string.IsNullOrEmpty(options.Value<string>("owner"))))
            throw new ArgumentException("Expected id, name or owner, click, recorderPid and timeout in (0,120].");

        if (current != null && JToken.DeepEquals(current.request, options))
            return Poll(id);
        if (current != null && !current.result.Value<bool>("done"))
            throw new InvalidOperationException("Finish or cancel the preceding pointer request.");
        if (!Application.isPlaying || EditorApplication.isPaused || !used.Add(id))
            throw new InvalidOperationException("Requires active Play Mode and an unused command id.");

        current = new MiniwowPointerProbe(options);
        EditorApplication.update += current.Update;
        EditorApplication.playModeStateChanged += current.OnPlayModeStateChanged;

        return Poll(id);
    }

    /// <summary>Reads the current request without dispatching an input or extending its deadline.</summary>
    /// <param name="id">Original action key.</param>
    /// <returns>Structured diagnostic measurements for this action.</returns>
    public static string Poll(string id)
    {
        if (current == null || current.request.Value<string>("id") != id)
            throw new InvalidOperationException("Unknown action. Reconcile before further input.");

        current.result["workMs"] = current.work.Elapsed.TotalMilliseconds;

        return current.result.ToString(Formatting.None);
    }

    /// <summary>Abandons a pending action, preserving an already delivered click.</summary>
    /// <param name="id">Original action key.</param>
    /// <returns>Terminal status including all input already dispatched.</returns>
    public static string Cancel(string id)
    {
        if (current != null && current.request.Value<string>("id") == id && !current.result.Value<bool>("done"))
            current.Finish("cancelled");

        return Poll(id);
    }

    /// <summary>Prevents pending input from crossing play sessions without a domain reload.</summary>
    /// <param name="state">Editor transition being reported.</param>
    private void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode)
            Finish("play-exit");
    }

    /// <summary>Checks the deadline even when no game frame advances.</summary>
    private void Update()
    {
        work.Start();
        try
        {
            if (!Application.isPlaying || EditorApplication.isPaused)
                Finish("inactive");
            else if (clock.Elapsed.TotalSeconds >= timeout)
                Finish("timeout");
            else if (!Recording())
                Finish("recorder-lost");
            else if (frame != Time.frameCount && EventSystem.current)
            {
                frame = Time.frameCount;
                Sample();
            }
        }
        catch (Exception error)
        {
            result["error"] = error.ToString();
            Finish("error");
        }
        finally
        {
            work.Stop();
        }
    }

    /// <summary>Checks the recorder independently of the runner's preceding IPC observation.</summary>
    /// <returns>Whether the same process is still alive.</returns>
    private bool Recording()
    {
        if (recorder == null)
        {
            try
            {
                recorder = Process.GetProcessById(request.Value<int>("recorderPid"));
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        return !recorder.HasExited;
    }

    /// <summary>Checks the ordinary navigation branch against the live finger and mask state.</summary>
    /// <returns>Whether a new guide prevents ordinary exploration input.</returns>
    /// <param name="button">Resolved target when available, including owner-only selectors.</param>
    private bool ConflictingGuide(Button button)
    {
        var name = request.Value<string>("name");
        if (name.Contains("/"))
            return false;

        bool ordinaryMap = request.Value<string>("owner") == "UIHomeEntry" && request.Value<long>("identity") == 401;
        if (!ordinaryMap && button && button.name == "OpenClick")
        {
            var entry = button.GetComponentInParent<UIHomeEntry>();
            ordinaryMap = entry && entry.vm && entry.vm.entryId == 401;
        }
        if (!ordinaryMap)
            return false;

        result["masks"] = UnityEngine.Object.FindObjectsOfType<TaskGuideMask>().Length;
        var fingers = UnityEngine.Object.FindObjectsOfType<TaskGuideTarget>().Where(VisibleFinger).ToArray();
        result["fingers"] = JArray.FromObject(fingers.Select(target => target.name));

        return result.Value<int>("masks") != 0 || fingers.Length != 0;
    }

    /// <summary>Reads one of the current battle view references in the isolated observer.</summary>
    /// <typeparam name="T">Declared type of the existing field.</typeparam>
    /// <param name="owner">Object holding the runtime reference.</param>
    /// <param name="name">Field declared by this owner.</param>
    /// <returns>The current field value without cloning combat history.</returns>
    private static T Read<T>(object owner, string name)
    {
        var field = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

        return (T)field.GetValue(owner);
    }

    /// <summary>Validates the current attempt and its exact live departure control.</summary>
    /// <param name="button">Button under the pointer in this frame.</param>
    /// <returns>Whether the requested paid or fixed attempt owns this ready button.</returns>
    private bool OwnsDeparture(Button button)
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var report = runtime ? Read<FightReport>(runtime, "report") : null;
        result["attemptId"] = report?.attemptId;
        result["eventId"] = report?.eventId;
        result["stageId"] = report?.stageId;
        result["attemptFrame"] = Time.frameCount;
        if (report == null || runtime.IsReady() || !Read<bool>(runtime, "gathered")
            || Read<bool>(runtime, "assemblyOnly") || string.IsNullOrWhiteSpace(report.attemptId)
            || request.Value<string>("attemptId") != report.attemptId)
            return false;

        var eventId = request.Value<string>("eventId");
        if (report.mode == FightMode.Fixed)
        {
            if (!string.IsNullOrEmpty(eventId) || !string.IsNullOrEmpty(report.eventId))
                return false;
        }
        else if (report.mode != FightMode.Random || string.IsNullOrWhiteSpace(eventId) || eventId != report.eventId)
            return false;

        var screen = Read<UIFight>(runtime, "screen");
        var passage = screen ? Read<BattlePassageView>(screen, "passage") : null;
        var view = passage ? Read<BattleGatheringView>(passage, "gathering") : null;
        if (!view || Read<Button>(view, "depart") != button || !Read<bool>(view, "ready")
            || Read<bool>(view, "departing"))
            return false;

        var deployed = Read<FightReport>(view, "deployedReport");

        return deployed != null && deployed.attemptId == report.attemptId && deployed.eventId == report.eventId
            && deployed.stageId == report.stageId && deployed.mode == report.mode;
    }

    /// <summary>Rejects stale navigation, transactions, or recording immediately before input.</summary>
    /// <param name="button">Live target under the current raycast.</param>
    /// <returns>Whether this action is still safe to deliver.</returns>
    private bool CanDeliver(Button button)
    {
        if (ConflictingGuide(button))
            Finish("guide-conflict");
        else if (button.name == "DepartClick" && !OwnsDeparture(button))
            Finish("departure-mismatch");
        else if (!Recording())
            Finish("recorder-lost");
        else
            return true;

        return false;
    }

    /// <summary>Finds the live binding and top handler in the same update that may dispatch the event.</summary>
    /// <returns>Whether this update reached the requested readiness or click.</returns>
    private bool Sample()
    {
        var top = UISystem.instance ? UISystem.instance.GetTopWidget() : null;
        result["top"] = top ? top.GetType().Name : "";
        result["masks"] = UnityEngine.Object.FindObjectsOfType<TaskGuideMask>().Length;
        if (ConflictingGuide(null))
        {
            Finish("guide-conflict");

            return false;
        }

        var expected = request.Value<string>("top");
        if (!string.IsNullOrEmpty(expected) && result.Value<string>("top") != expected)
        {
            Wait("wrong-page");

            return false;
        }

        var name = request.Value<string>("name");
        var guide = name.Contains("/") ? name : request.Value<string>("guide");
        TaskGuideTarget target = null;
        if (!string.IsNullOrEmpty(guide)
            && (!TaskGuideTarget.TryResolve(guide, out target) || !VisibleFinger(target) || !target.CanShow()))
        {
            Wait("guide-absent");

            return false;
        }

        Button selected = null;
        PointerEventData pointer = null;
        Rect geometry = default;
        Button clipped = null;
        int matches = 0;
        string reason = "missing";
        foreach (var item in Selectable.allSelectablesArray)
        {
            var button = item as Button;
            if (!button || !button.isActiveAndEnabled || (target && button.gameObject != target.gameObject)
                || (!name.Contains("/") && name.Length != 0 && button.name != name) || !Matches(button))
                continue;

            matches++;
            if (!button.IsInteractable())
            {
                reason = "disabled";
                continue;
            }

            var rect = (RectTransform)button.transform;
            var canvas = button.GetComponentInParent<Canvas>();
            if (!canvas || !canvas.isActiveAndEnabled)
                continue;

            var camera = CameraFor(canvas.rootCanvas);
            var local = rect.rect;
            var size = Rect.MinMaxRect(0, 0, Screen.width, Screen.height);
            var point = RectTransformUtility.WorldToScreenPoint(camera,
                rect.TransformPoint(local.min + Vector2.Scale(local.size, Offset())));
            var hit = Raycast(point);
            if (!selected)
                RecordHit(button, hit);
            if (!size.Contains(point) || !Owns(button, hit) || IsClipped(button))
            {
                reason = "blocked-or-clipped";
                clipped = button;
                continue;
            }

            if (selected)
            {
                Wait("ambiguous");

                return false;
            }

            selected = button;
            pointer = hit;
            geometry = Bounds(rect, camera);
        }

        result["matches"] = matches;
        if (!selected)
        {
            Wait(reason);
            bool scroll = request.Value<bool?>("scroll") ?? request.Value<bool>("click");
            if (locked == 0 && matches == 1 && clipped && scroll)
                Reveal(clipped);

            return false;
        }

        if (locked != 0 && locked != selected.GetInstanceID())
        {
            Finish("target-replaced");

            return false;
        }

        locked = selected.GetInstanceID();
        var hitId = pointer.pointerCurrentRaycast.gameObject.GetInstanceID();
        if (hitId != surface || (geometry.min - bounds.min).sqrMagnitude > .25f
            || (geometry.max - bounds.max).sqrMagnitude > .25f)
        {
            surface = hitId;
            bounds = geometry;
            stableSince = clock.Elapsed.TotalSeconds;
            result["reason"] = "moving";

            return false;
        }

        if (clock.Elapsed.TotalSeconds - stableSince < .08)
            return false;

        result["reason"] = "stable";
        if (clock.Elapsed.TotalSeconds >= timeout)
            Finish("timeout");
        else if (request.Value<bool>("click") && selected.name == "ChargeClick")
            Finish("payment-excluded");
        else if (!CanDeliver(selected))
            return false;
        else if (request.Value<bool>("click"))
            return Dispatch(selected, pointer);
        else
            Finish("ready", true);

        return result.Value<bool>("accepted");
    }

    /// <summary>Records a failed precondition without retrying any pointer press.</summary>
    /// <param name="reason">Most recent cause preventing dispatch.</param>
    private void Wait(string reason)
    {
        surface = 0;
        result["reason"] = reason;
        if (locked != 0 && (reason == "missing" || reason == "guide-absent"
            || reason == "ambiguous" || reason == "wrong-page"))
            Finish("target-lost");
    }

    /// <summary>Verifies the actual finger rather than just a registered target token.</summary>
    /// <param name="target">Live target found by the product guide registry.</param>
    /// <returns>Whether a visible finger is bound to this button.</returns>
    private static bool VisibleFinger(TaskGuideTarget target)
    {
        if (!target)
            return false;

        using var data = new SerializedObject(target);
        var finger = data.FindProperty("finger").objectReferenceValue as GameObject;

        return finger && finger.activeInHierarchy;
    }

    /// <summary>Checks the active view model values, never a cached row position.</summary>
    /// <param name="button">Live candidate.</param>
    /// <returns>Whether every requested owner and identity matches.</returns>
    private bool Matches(Button button)
    {
        string owner = request.Value<string>("owner");
        long identity = request.Value<long>("identity");
        long task = request.Value<long>("task");
        bool matchedOwner = string.IsNullOrEmpty(owner) && identity == 0;
        bool matchedTask = task == 0;
        if (matchedOwner && matchedTask)
            return true;

        foreach (var widget in button.GetComponentsInParent<IWidget>())
        {
            var model = widget.GetVM();
            if (!model)
                continue;

            if (widget.GetType().Name == owner && (identity == 0 || Key(model) == identity))
                matchedOwner = true;

            if (task == 0)
                continue;

            switch (button.name)
            {
                case "MaterialClick":
                    matchedTask |= model is VMBlacksmithMaterial material && material.itemId == task;
                    break;
                case "HeroRestClick":
                    matchedTask |= model is VMInnHero hero && hero.heroId == task;
                    break;
                default:
                    matchedTask |= model is VMChapterTaskRow row && row.taskId == task;
                    break;
            }
        }

        return matchedOwner && matchedTask;
    }

    /// <summary>Reads the authoritative key carried by a particular reusable widget model.</summary>
    /// <param name="model">Current binding of the requested owner.</param>
    /// <returns>Stable numeric identity or null for an unsupported model.</returns>
    private static long? Key(VM model)
    {
        switch (model)
        {
            case VMShopOffer offer: return offer.offerId;
            case VMMarketOffer market: return market.offerId;
            case VMHomeEntry entry: return entry.entryId;
            case VMChapterTaskRow row: return row.taskId;
            case VMGrowthTrialRow trial: return trial.taskId;
            case VMBattleStage stage: return stage.stageId;
            case VMBlacksmithMaterial material: return material.itemId;
            case VMBlacksmithEntry recipe: return recipe.identity;
            case VMBlacksmithHero buyer: return buyer.heroId;
            case VMDealItem item: return item.identity;
            case VMForgeStock stock: return stock.identity;
            case VMInnHero hero: return hero.heroId;
            case VMHospitalItem product: return product.productId;
            default: return null;
        }
    }

    /// <summary>Uses the runner's point inside the button or the real preview background corner.</summary>
    /// <returns>Normalized point in button space.</returns>
    private Vector2 Offset()
    {
        float center = request.Value<string>("name") == "PreviewClose" ? .12f : .5f;
        var offset = new Vector2(request.Value<float?>("u") ?? center, request.Value<float?>("v") ?? center);
        if (!(offset.x > 0 && offset.x < 1 && offset.y > 0 && offset.y < 1))
            throw new ArgumentOutOfRangeException("u/v");

        return offset;
    }

    /// <summary>Gets the projection used by the target root canvas.</summary>
    /// <param name="canvas">Root of the current binding.</param>
    /// <returns>Projection camera or null for overlay mode.</returns>
    private static Camera CameraFor(Canvas canvas)
    {
        return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
    }

    /// <summary>Measures both corners, including scale changes around a fixed center.</summary>
    /// <param name="rect">Live UGUI geometry.</param>
    /// <param name="camera">Projection camera.</param>
    /// <returns>Current screen rectangle.</returns>
    private static Rect Bounds(RectTransform rect, Camera camera)
    {
        var a = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.min));
        var b = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.max));

        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }

    /// <summary>Captures the first real EventSystem hit with the exact pointer position.</summary>
    /// <param name="point">Screen coordinates in the logical Game view.</param>
    /// <returns>Pointer with its current top raycast populated.</returns>
    private static PointerEventData Raycast(Vector2 point)
    {
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = point,
            pointerId = -1,
            button = PointerEventData.InputButton.Left
        };

        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count != 0)
            pointer.pointerCurrentRaycast = hits[0];

        return pointer;
    }

    /// <summary>Requires the top clickable handler and the down handler to belong to the button.</summary>
    /// <param name="button">Requested button.</param>
    /// <param name="pointer">Fresh screen hit.</param>
    /// <returns>Whether both UGUI handlers match the same live button.</returns>
    private static bool Owns(Button button, PointerEventData pointer)
    {
        var hit = pointer.pointerCurrentRaycast.gameObject;

        return hit && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit) == button.gameObject
            && ExecuteEvents.GetEventHandler<IPointerDownHandler>(hit) == button.gameObject;
    }

    /// <summary>Preserves actual hit diagnostics even for an obstructed target.</summary>
    /// <param name="button">Button selected by the current binding.</param>
    /// <param name="pointer">Actual tested position.</param>
    private void RecordHit(Button button, PointerEventData pointer)
    {
        var hit = pointer.pointerCurrentRaycast.gameObject;
        var handler = hit ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit) : null;
        result["sampleFrame"] = Time.frameCount;
        result["button"] = button.name;
        result["instance"] = button.GetInstanceID();
        result["hit"] = hit ? hit.name : "";
        result["handler"] = handler ? handler.name : "";
        result["hitId"] = hit ? hit.GetInstanceID() : 0;
        result["handlerId"] = handler ? handler.GetInstanceID() : 0;
        result["x"] = pointer.position.x;
        result["y"] = pointer.position.y;
        result["owners"] = JArray.FromObject(button.GetComponentsInParent<IWidget>().Select(widget => new
        {
            owner = widget.GetType().Name,
            identity = Key(widget.GetVM())
        }));
    }

    /// <summary>Requires the complete task row to fit, including both edges of its vertical clip.</summary>
    /// <param name="button">Candidate control on a chapter or daily row.</param>
    /// <returns>Whether a live task row is still outside its viewport.</returns>
    private bool IsClipped(Button button)
    {
        var row = button.GetComponentInParent<UIChapterTaskRow>();
        var daily = button.GetComponentInParent<UIDailyTaskRow>();
        var entry = row ? row.transform : daily ? daily.transform : null;
        if (!entry)
            return false;

        var list = entry.GetComponentInParent<ScrollRect>();
        if (!list || !list.vertical || !list.viewport)
            return false;

        var rect = (RectTransform)entry;
        var view = list.viewport;
        var a = view.InverseTransformPoint(rect.TransformPoint(rect.rect.min));
        var b = view.InverseTransformPoint(rect.TransformPoint(rect.rect.max));
        result["row"] = new JArray(a.y, b.y);
        result["clip"] = new JArray(view.rect.yMin, view.rect.yMax);

        return a.y < view.rect.yMin - 1 || b.y > view.rect.yMax + 1;
    }

    /// <summary>Moves a uniquely identified clipped row by a real wheel event on its own viewport.</summary>
    /// <param name="button">Currently bound button outside its vertically clipped viewport.</param>
    /// <returns>Whether the viewport accepted a wheel event.</returns>
    private bool Reveal(Button button)
    {
        var list = button.GetComponentInParent<ScrollRect>();
        if (!list || !list.vertical || !list.viewport || !list.isActiveAndEnabled || list.scrollSensitivity <= 0)
            return false;

        var view = list.viewport;
        var rect = (RectTransform)button.transform;
        Vector2 local = view.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
        if ((view.rect.Contains(local) && !IsClipped(button)) || clock.Elapsed.TotalSeconds >= timeout)
            return false;
        if (wheels >= 10)
        {
            Finish("scroll-limit");

            return false;
        }

        if (scrolledFrom.HasValue && Mathf.Abs(scrolledFrom.Value - local.y) < 1)
            return false;

        var camera = CameraFor(view.GetComponentInParent<Canvas>().rootCanvas);
        foreach (float u in new[] { .5f, .25f, .75f })
        {
            var point = view.rect.min + Vector2.Scale(view.rect.size, new Vector2(u, .5f));
            var pointer = Raycast(RectTransformUtility.WorldToScreenPoint(camera, view.TransformPoint(point)));
            var hit = pointer.pointerCurrentRaycast.gameObject;
            if (!hit || ExecuteEvents.GetEventHandler<IScrollHandler>(hit) != list.gameObject)
                continue;

            if (!CanDeliver(button))
                return false;

            float delta = (local.y - view.rect.center.y) / list.scrollSensitivity;
            pointer.scrollDelta = new Vector2(0, delta);
            scrolledFrom = local.y;
            wheels++;
            result["wheelCount"] = wheels;
            var wheel = Event("scroll");
            wheel["delta"] = delta;
            wheel["rowY"] = local.y;
            wheel["viewportMin"] = view.rect.yMin;
            wheel["viewportMax"] = view.rect.yMax;
            wheel["x"] = pointer.position.x;
            wheel["y"] = pointer.position.y;
            wheel["hit"] = hit.name;
            wheel["handler"] = list.name;
            wheel["owners"] = result["owners"].DeepClone();
            if (result["row"] != null)
                wheel["row"] = result["row"].DeepClone();

            wheel["accepted"] = ExecuteEvents.ExecuteHierarchy(hit, pointer, ExecuteEvents.scrollHandler)
                == list.gameObject;

            return wheel.Value<bool>("accepted");
        }

        return false;
    }

    /// <summary>Follows UGUI press and release, rechecking the release ray and binding before click.</summary>
    /// <param name="button">Unique stable button under the current ray.</param>
    /// <param name="pointer">Verified pointer with the original hit.</param>
    /// <returns>Whether UGUI handled this click after release.</returns>
    private bool Dispatch(Button button, PointerEventData pointer)
    {
        var hit = pointer.pointerCurrentRaycast.gameObject;
        pointer.pressPosition = pointer.position;
        pointer.pointerPressRaycast = pointer.pointerCurrentRaycast;
        pointer.eligibleForClick = true;
        var pressed = button.gameObject;
        var down = Event("down");

        try
        {
            result["dispatched"] = true;
            pressed = ExecuteEvents.ExecuteHierarchy(hit, pointer, ExecuteEvents.pointerDownHandler);
            pointer.pointerPress = pressed;
            pointer.rawPointerPress = hit;
            pointer.pointerClick = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit);
            pointer.clickTime = Time.unscaledTime;
            pointer.clickCount = 1;
            down["accepted"] = button && pointer.pointerPress == button.gameObject;
            pointer.pointerDrag = ExecuteEvents.GetEventHandler<IDragHandler>(hit);
            if (pointer.pointerDrag)
                ExecuteEvents.Execute(pointer.pointerDrag, pointer, ExecuteEvents.initializePotentialDrag);

            pointer.pointerCurrentRaycast = Raycast(pointer.position).pointerCurrentRaycast;
        }
        finally
        {
            var up = Event("up");
            up["accepted"] = ExecuteEvents.Execute(pressed, pointer, ExecuteEvents.pointerUpHandler);
            var release = pointer.pointerCurrentRaycast.gameObject;
            up["hit"] = release ? release.name : "";
            up["hitId"] = release ? release.GetInstanceID() : 0;
        }

        pointer.pointerCurrentRaycast = Raycast(pointer.position).pointerCurrentRaycast;
        if (!button || !down.Value<bool>("accepted") || !pointer.eligibleForClick
            || !button.isActiveAndEnabled || !button.IsInteractable() || !Matches(button)
            || !Owns(button, pointer) || IsClipped(button) || pointer.pointerClick != button.gameObject)
        {
            Finish("release-changed");

            return false;
        }

        if (!CanDeliver(button))
            return false;

        var click = Event("click");
        bool accepted = ExecuteEvents.Execute(pointer.pointerClick, pointer, ExecuteEvents.pointerClickHandler);
        click["accepted"] = accepted;
        pointer.eligibleForClick = false;
        pointer.pointerPress = null;
        pointer.rawPointerPress = null;
        pointer.pointerClick = null;
        pointer.pointerDrag = null;

        Finish(accepted ? "clicked" : "click-unhandled", accepted);

        return accepted;
    }

    /// <summary>Marks an input lifecycle event with both UTC and monotonic clocks.</summary>
    /// <param name="phase">Observed stage.</param>
    /// <returns>Stage entry for action-specific measurements.</returns>
    private JObject Event(string phase)
    {
        var value = new JObject
        {
            ["phase"] = phase,
            ["frame"] = Time.frameCount,
            ["stamp"] = DateTime.UtcNow.Ticks,
            ["ticks"] = Stopwatch.GetTimestamp()
        };

        ((JArray)result["events"]).Add(value);

        return value;
    }

    /// <summary>Releases all callbacks once and freezes this input result.</summary>
    /// <param name="phase">Terminal event.</param>
    /// <param name="accepted">Whether readiness or delivery was observed as requested.</param>
    private void Finish(string phase, bool accepted = false)
    {
        EditorApplication.update -= Update;
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        recorder?.Dispose();
        recorder = null;
        var now = DateTime.UtcNow;
        if (!accepted)
            result["reason"] = phase == "timeout" || phase == "target-lost" ? result["reason"] : phase;

        result["phase"] = phase;
        result["accepted"] = accepted;
        result["frame"] = Time.frameCount;
        result["stamp"] = phase == "clicked" ? result["events"].Last["stamp"].Value<long>() : now.Ticks;
        result["utc"] = now.ToString("O");
        result["elapsedMs"] = clock.Elapsed.TotalMilliseconds;
        result["done"] = true;
    }
}
