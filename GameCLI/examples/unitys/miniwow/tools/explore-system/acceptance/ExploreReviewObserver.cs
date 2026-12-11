using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using Spine.Unity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Adds actual exploration and sanctuary evidence to the existing hospital pointer and trace tools.</summary>
public static class ExploreReviewObserver
{
    /// <summary>Finite observer-owned gesture state; never installed on the product's camera or save.</summary>
    private static bool bigMapDragging;

    /// <summary>Original native gesture evidence returned after all ten real frames have released the pointer.</summary>
    private static object bigMapDragResult;

    /// <summary>Reads current native continent focus and actual drag limits without moving the map.</summary>
    /// <returns>Actual page, camera and stage/area projections with explicit vector fields.</returns>
    public static string BigMapNative()
    {
        var map = UnityEngine.Object.FindObjectOfType<ExploreBigMapView>();
        if (!map)
            return JsonConvert.SerializeObject(new { frame = Time.frameCount, present = false });

        var camera = (Camera)Field(map, "mapCamera");
        var destination = (Vector3)Field(map, "destination");
        var stages = (ExploreStageSnapshot[])Field(map, "stageStates");
        var areas = (ExploreAreaSnapshot[])Field(map, "areaStates");
        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount, present = true, instance = map.GetInstanceID(),
            focusedStage = (int)Field(map, "focusedStage"),
            minimumY = (float)Field(map, "minimumY"), maximumY = (float)Field(map, "maximumY"),
            cameraPosition = new[] { camera.transform.localPosition.x, camera.transform.localPosition.y,
                camera.transform.localPosition.z },
            destination = new[] { destination.x, destination.y, destination.z },
            stages = stages.Select(stage => new { stage.configId, stage.visible, stage.unlocked, stage.current }),
            areas = areas.Select(area => new { area.configId, area.stageId, area.visible, area.unlocked,
                area.current, area.levelId, area.level, area.requiredBattleId, area.unlockTicks })
        });
    }

    /// <summary>Begins one ordinary finite native map drag, following the existing stage-list gesture tool.</summary>
    /// <param name="direction">Positive drags towards later continents; negative towards earlier continents.</param>
    /// <returns>Whether the actual top raycast routes drag events to the active map and a gesture began.</returns>
    public static bool BeginBigMapDrag(int direction)
    {
        if (bigMapDragging || direction == 0)
            return false;

        var map = UnityEngine.Object.FindObjectOfType<ExploreBigMapView>();
        if (!map)
            return false;

        var start = Vector2.zero;
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = start, pressPosition = start, pointerId = -1,
            button = PointerEventData.InputButton.Left
        };
        var hits = new List<RaycastResult>();
        var probes = new List<object>();
        bool found = false;
        foreach (float y in direction > 0 ? new[] { .7f, .6f, .5f } : new[] { .3f, .4f, .5f })
        {
            foreach (float x in new[] { .1f, .3f, .5f, .7f, .9f })
            {
                start = new Vector2(Screen.width * x, Screen.height * y);
                pointer.position = start;
                pointer.pressPosition = start;
                hits.Clear();
                EventSystem.current.RaycastAll(pointer, hits);
                var handler = hits.Count == 0 ? null
                    : ExecuteEvents.GetEventHandler<IDragHandler>(hits[0].gameObject);
                probes.Add(new
                {
                    point = new[] { start.x, start.y },
                    top = hits.Count == 0 ? null : Hierarchy(hits[0].gameObject.transform),
                    dragHandler = handler ? Hierarchy(handler.transform) : null
                });
                if (handler != map.gameObject)
                    continue;

                found = true;

                break;
            }
            if (found)
                break;
        }
        if (!found)
        {
            bigMapDragResult = new { started = false, readinessProbes = probes };

            return false;
        }

        pointer.pointerPressRaycast = hits[0];
        pointer.pointerDrag = map.gameObject;
        bigMapDragging = true;
        bigMapDragResult = null;
        XCoroutine.Run(DragBigMap(map, pointer, start, direction, probes));

        return true;
    }

    /// <summary>Reads the completed ordinary map gesture, or null while its real frames are still advancing.</summary>
    /// <returns>Actual before/after map observations and delivered pointer coordinates.</returns>
    public static string BigMapDragResult()
    {
        return JsonConvert.SerializeObject(bigMapDragResult);
    }

    /// <summary>Delivers native pointer begin, ten frame-separated drags and release without camera assignments.</summary>
    /// <param name="map">Actual top-raycast drag owner.</param>
    /// <param name="pointer">Real raycast-derived pointer and press camera.</param>
    /// <param name="start">Actual screen start inside the native map.</param>
    /// <param name="direction">Requested ordinary vertical gesture direction.</param>
    /// <returns>The finite existing coroutine pattern.</returns>
    private static IEnumerator DragBigMap(ExploreBigMapView map, PointerEventData pointer,
        Vector2 start, int direction, List<object> probes)
    {
        string before = BigMapNative();
        Vector2 end = start + Vector2.down * Math.Sign(direction) * Screen.height * .35f;
        int frameBefore = Time.frameCount;
        ExecuteEvents.Execute(map.gameObject, pointer, ExecuteEvents.initializePotentialDrag);
        ExecuteEvents.Execute(map.gameObject, pointer, ExecuteEvents.beginDragHandler);
        for (int index = 1; index <= 10; index++)
        {
            Vector2 next = Vector2.Lerp(start, end, index / 10f);
            pointer.delta = next - pointer.position;
            pointer.position = next;
            ExecuteEvents.Execute(map.gameObject, pointer, ExecuteEvents.dragHandler);

            yield return null;
        }
        ExecuteEvents.Execute(map.gameObject, pointer, ExecuteEvents.endDragHandler);
        bigMapDragResult = new
        {
            frameBefore, frameAfter = Time.frameCount, direction, readinessProbes = probes,
            start = new[] { start.x, start.y }, end = new[] { end.x, end.y },
            before = JObject.Parse(before), after = JObject.Parse(BigMapNative()),
            directCameraOrSaveAssignments = false
        };
        bigMapDragging = false;
    }

    /// <summary>External observer-owned scratch block; never installed onto a product renderer.</summary>
    private static MaterialPropertyBlock observedGhostProperties;

    /// <summary>Actual old payload retained only for an explicitly declared stale-notification rejection test.</summary>
    private static ExploreDispatchArrived retiredExploreArrival;

    /// <summary>Requests an existing configured module's ordinary lifecycle through the resident coordinator.</summary>
    /// <param name="systemId">Actual Explore10009, Hospital10006, Inn10007 or Graveyard10013 module.</param>
    /// <param name="active">Whether to activate or normally unload that owner.</param>
    public static void RequestLifecycle(int systemId, bool active)
    {
        if (systemId != 10009 && systemId != 10006 && systemId != 10007 && systemId != 10013)
            throw new ArgumentOutOfRangeException(nameof(systemId));

        if (active)
            XPluginUtility.FireEvent(new SystemActive { id = systemId });
        else
            XPluginUtility.FireEvent(new SystemDetive { id = systemId });
    }

    /// <summary>Observes actual module clocks, attachment gates and world-route object identities without rebuilding them.</summary>
    /// <returns>Current owned handles and native actor endpoints, suitable for before/after lifecycle comparison.</returns>
    public static string Lifecycle()
    {
        var plugin = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        var explore = plugin.QuerySystem<ExploreSystem>();
        var graveyard = plugin.QuerySystem<GraveyardSystem>();
        var village = runtime ? Field(runtime, "village") : null;
        var dispatch = village == null ? null : Field(village, "dispatch");
        var routes = dispatch == null ? null : (System.Collections.IDictionary)Field(dispatch, "routes");
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var projected = new List<object>();
        if (routes != null)
            foreach (System.Collections.DictionaryEntry item in routes)
            {
                var actor = home.FindActor((int)item.Key);
                var type = item.Value.GetType();
                projected.Add(new
                {
                    actorId = item.Key,
                    routeIdentity = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(item.Value),
                    dispatchId = type.GetProperty("dispatchId").GetValue(item.Value),
                    phase = type.GetProperty("phase").GetValue(item.Value).ToString(),
                    destination = Vector((Vector3)type.GetProperty("destination").GetValue(item.Value)),
                    actualPosition = Vector(actor.position), actorPhase = actor.phase.ToString(),
                    waypoint = Field(actor, "waypoint"), actualCorners = ((Vector3[])Field(actor, "route")).Select(Vector)
                });
            }
        object clock = explore == null ? null : Field(explore, "clock");

        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            exploreActive = explore != null && explore.IsActive(),
            graveyardActive = graveyard != null && graveyard.IsActive(),
            exploreClockIdentity = clock == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(clock),
            explorationAttached = village != null && (bool)Field(village, "explorationAttached"),
            graveyardAttached = village != null && (bool)Field(village, "graveyardAttached"),
            dispatchOwnerIdentity = dispatch == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(dispatch),
            worldRoutes = projected,
            transfer = Vector(new Vector3(Config.Excel.exploreDispatchSettingConfig[1].TransferX,
                Config.Excel.exploreDispatchSettingConfig[1].TransferY, Config.Excel.exploreDispatchSettingConfig[1].TransferZ)),
            actualHandleObservationOnly = true
        });
    }

    /// <summary>Retains a real in-progress world route without emitting any completion.</summary>
    /// <param name="actorId">Actual bound actor whose route is still present.</param>
    /// <returns>Exact owner, journey and phase provenance for the later declared stale replay.</returns>
    public static string RetainExploreArrival(int actorId)
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        var village = Field(runtime, "village");
        var owner = (HomeExploreDispatchRuntime)Field(village, "dispatch");
        var routes = (System.Collections.IDictionary)Field(owner, "routes");
        if (!routes.Contains(actorId))
            throw new InvalidOperationException("Retain only a current actual world route.");

        object route = routes[actorId];
        var type = route.GetType();
        int heroId = Config.Excel.exploreDispatchHeroConfig.Values.Single(row => row.ActorID == actorId).ID;
        retiredExploreArrival = new ExploreDispatchArrived
        {
            routeOwner = owner, heroId = heroId,
            dispatchId = (string)type.GetProperty("dispatchId").GetValue(route),
            phase = (ExploreDispatchPhase)type.GetProperty("phase").GetValue(route)
        };

        return JsonConvert.SerializeObject(new { actorId, heroId, retiredExploreArrival.dispatchId,
            phase = retiredExploreArrival.phase.ToString(), lifecycle = JObject.Parse(Lifecycle()),
            actualRouteCaptured = true, positiveArrivalEmitted = false });
    }

    /// <summary>Replays a captured old route only as an explicitly declared rejection boundary.</summary>
    /// <returns>Same-frame complete aggregate and physical route evidence; never labelled a natural late callback.</returns>
    public static string ReplayRetiredExploreArrival()
    {
        if (retiredExploreArrival == null)
            throw new InvalidOperationException("No actual route has been retained.");

        int frameBefore = Time.frameCount;
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        string fullSavedBefore = JsonConvert.SerializeObject(home.village.Snapshot());
        string typedBefore = MiniwowChapterProbe.CapturePreferences();
        string before = Snapshot();
        string routeBefore = Lifecycle();
        XPluginUtility.FireEvent(retiredExploreArrival);
        string fullSavedAfter = JsonConvert.SerializeObject(home.village.Snapshot());
        string typedAfter = MiniwowChapterProbe.CapturePreferences();

        return JsonConvert.SerializeObject(new { declaredStalePayloadReplay = true,
            naturalAsynchronousProducerClaimed = false, before = JObject.Parse(before), after = JObject.Parse(Snapshot()),
            fullSavedBefore = JObject.Parse(fullSavedBefore), fullSavedAfter = JObject.Parse(fullSavedAfter),
            typedBefore = JObject.Parse(typedBefore), typedAfter = JObject.Parse(typedAfter),
            fullSavedExactlyUnchanged = string.Equals(fullSavedBefore, fullSavedAfter, StringComparison.Ordinal),
            typedExactlyUnchanged = string.Equals(typedBefore, typedAfter, StringComparison.Ordinal),
            frameBefore, frameAfter = Time.frameCount,
            routeBefore = JObject.Parse(routeBefore), routeAfter = JObject.Parse(Lifecycle()) });
    }

    /// <summary>Captures full ledgers plus actual original-unit health and the current native exploration view.</summary>
    /// <returns>One same-frame observation without advancing any rule.</returns>
    public static string Snapshot()
    {
        var value = JObject.Parse(HospitalReviewObserver.Snapshot());
        var manager = XEntityManager.GetSingleton();
        if (!manager.TryGetEntity(nameof(HomeEntity), out var found))
            return value.ToString(Formatting.None);

        var home = (HomeEntity)found;
        if (!home || home.village == null)
            return value.ToString(Formatting.None);

        var saved = home.village.Snapshot();
        value["explorationReview"] = JObject.Parse(ExploreState(saved));
        value["healthUnit"] = "original-attribute-integer-hp";
        value["visits"] = JArray.FromObject(saved.hospital.visits.Values.Select(visit => new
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
            recoveredHealthUnit = visit.recoveredHealthUnit.ToString(),
            healthUnit = visit.recoveredHealthUnit == HospitalRecoveryUnit.LegacyPercent
                ? "legacy-percentage-points" : "original-attribute-integer-hp",
            healthCapacity = visit.recoveredHealthUnit == HospitalRecoveryUnit.LegacyPercent
                ? 100 : HeroEntity.ReadMaxHealth(saved, visit.heroId)
        }).ToArray());
        return value.ToString(Formatting.None);
    }

    /// <summary>Wraps one existing bound native pointer in complete same-frame village and persisted observations.</summary>
    /// <param name="kind">Existing area, hero, preview or revival native control kind.</param>
    /// <param name="identity">Actual bound configuration or hero identity.</param>
    /// <returns>The unchanged pointer contract plus full original ledgers, without a second business request.</returns>
    public static string BoundControlWhole(string kind, int identity)
    {
        int frameBefore = Time.frameCount;
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        string before = JsonConvert.SerializeObject(home.village.Snapshot());
        string typedBefore = MiniwowChapterProbe.CapturePreferences();
        string pointer = BoundControl(kind, identity, true);
        string after = JsonConvert.SerializeObject(home.village.Snapshot());
        string typedAfter = MiniwowChapterProbe.CapturePreferences();

        return JsonConvert.SerializeObject(new
        {
            frameBefore, frameAfter = Time.frameCount, pointer = JObject.Parse(pointer),
            fullSavedBefore = JObject.Parse(before), fullSavedAfter = JObject.Parse(after),
            typedBefore = JObject.Parse(typedBefore), typedAfter = JObject.Parse(typedAfter)
        });
    }

    /// <summary>Reads real running sanctuary bubble geometry and renderer values, excluding the inactive template.</summary>
    /// <returns>Actual visit identities, screenspace bounds, canvas visibility and progress without driving the view.</returns>
    public static string SanctuaryBubbleVisuals()
    {
        var saved = XEntityManager.GetSingleton().QueryEntity<HomeEntity>().village.Snapshot();
        return JsonConvert.SerializeObject(UnityEngine.Object.FindObjectsOfType<HomeGraveyardWorldView>(true).Select(view =>
        {
            var canvas = (Canvas)Field(view, "canvas");
            var bubbles = (Dictionary<int, HomeGraveyardBubble>)Field(view, "bubbles");
            return new
            {
                frame = Time.frameCount, active = view.gameObject.activeInHierarchy,
                canvasPresent = canvas != null, canvasEnabled = canvas && canvas.enabled,
                canvasRenderMode = canvas ? canvas.renderMode.ToString() : null,
                rows = bubbles.Select(pair =>
                {
                    saved.graveyard.visits.TryGetValue(pair.Key, out var visit);
                    var bubble = pair.Value;
                    var camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                    return new
                    {
                        heroId = pair.Key, visitId = visit?.visitId, phase = visit?.phase.ToString(),
                        actualHealth = HeroEntity.ReadHealth(saved, pair.Key),
                        startTicks = visit?.startTicks, endTicks = visit?.endTicks,
                        bubbleInstance = bubble.GetInstanceID(), active = bubble.gameObject.activeInHierarchy,
                        groups = bubble.GetComponentsInParent<CanvasGroup>(true).Select(group => new
                        {
                            group.name, group.alpha, group.interactable, group.blocksRaycasts, group.ignoreParentGroups
                        }).ToArray(),
                        graphics = bubble.GetComponentsInChildren<Graphic>(true).Select(graphic =>
                        {
                            var corners = new Vector3[4];
                            graphic.rectTransform.GetWorldCorners(corners);
                            var image = graphic as Image;
                            var text = graphic as Text;
                            var material = graphic.canvasRenderer.materialCount > 0
                                ? graphic.canvasRenderer.GetMaterial(0) : graphic.material;
                            return new
                            {
                                graphic.name, graphic.enabled, active = graphic.gameObject.activeInHierarchy,
                                type = graphic.GetType().Name, text = text ? text.text : null,
                                color = new[] { graphic.color.r, graphic.color.g, graphic.color.b, graphic.color.a },
                                inheritedAlpha = graphic.canvasRenderer.GetInheritedAlpha(), graphic.canvasRenderer.cull,
                                rect = new[] { graphic.rectTransform.rect.width, graphic.rectTransform.rect.height },
                                screen = corners.Select(corner =>
                                {
                                    var point = RectTransformUtility.WorldToScreenPoint(camera, corner);
                                    return new[] { point.x, point.y };
                                }).ToArray(),
                                sprite = image && image.sprite ? image.sprite.name : null,
                                fillAmount = image ? (float?)image.fillAmount : null,
                                fillMethod = image ? image.fillMethod.ToString() : null,
                                material = material ? material.name : null,
                                shader = material && material.shader ? material.shader.name : null
                            };
                        }).ToArray()
                    };
                }).ToArray(),
                templateExcluded = true, geometryOnlyNotVisibleAcceptance = true
            };
        }));
    }

    /// <summary>Normally unloads one owner only while an observed paid or revival identity still runs before its deadline.</summary>
    /// <param name="owner">hospital, inn or graveyard.</param>
    /// <param name="heroId">Actual owned patient.</param>
    /// <param name="visitId">Actual observed identity, never manufactured by this observer.</param>
    /// <returns>An attempted lifecycle request or an expired guard, with complete same-frame original ledgers.</returns>
    public static string TryDetachRunningService(string owner, int heroId, string visitId)
    {
        int module = owner == "hospital" ? 10006 : owner == "inn" ? 10007 : owner == "graveyard" ? 10013 : 0;
        if (module == 0)
            throw new ArgumentOutOfRangeException(nameof(owner));

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        int frameBefore = Time.frameCount;
        string before = JsonConvert.SerializeObject(home.village.Snapshot());
        string typedBefore = MiniwowChapterProbe.CapturePreferences();
        var target = JObject.Parse(before)[owner]?["visits"]?[heroId.ToString()];
        bool guardMatched = target != null && (string)target["visitId"] == visitId
            && (int)target["phase"] == (owner == "graveyard" ? 2 : 3)
            && (long)target["endTicks"] > DateTime.UtcNow.Ticks
            && (owner == "graveyard" || (long)target["paidGold"] > 0);
        if (guardMatched)
            RequestLifecycle(module, false);
        string after = JsonConvert.SerializeObject(home.village.Snapshot());
        string typedAfter = MiniwowChapterProbe.CapturePreferences();

        return JsonConvert.SerializeObject(new
        {
            owner, heroId, visitId, module, guardMatched, attempted = guardMatched,
            frameBefore, frameAfter = Time.frameCount,
            fullSavedBefore = JObject.Parse(before), fullSavedAfter = JObject.Parse(after),
            typedBefore = JObject.Parse(typedBefore), typedAfter = JObject.Parse(typedAfter),
            request = "existing SystemDetive only; no arrival, service advancement or deadline mutation",
            wholeSystemAccepted = false
        });
    }

    /// <summary>Reads actual fixed-map caption backing, clip state and image material without sampling animation.</summary>
    /// <returns>Native text, final rendered alpha, source sprite and clip state for the existing map cells.</returns>
    public static string MapCaptionVisuals()
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        return JsonConvert.SerializeObject(UnityEngine.Object.FindObjectsOfType<BattleMapCellView>(true).Select(cell =>
        {
            var backing = (RectTransform)typeof(BattleMapCellView).GetField("stageBacking", flags).GetValue(cell);
            var caption = (Text)typeof(BattleMapCellView).GetField("stageName", flags).GetValue(cell);
            var motion = (Animation)typeof(BattleMapCellView).GetField("motion", flags).GetValue(cell);
            return new
            {
                instance = cell.GetInstanceID(), cell.name, active = cell.gameObject.activeInHierarchy,
                caption = caption ? caption.text : null,
                elapsed = (float)typeof(BattleMapCellView).GetField("elapsed", flags).GetValue(cell),
                idleStarted = (bool)typeof(BattleMapCellView).GetField("idleStarted", flags).GetValue(cell),
                playing = motion && motion.isPlaying,
                clips = motion ? motion.Cast<AnimationState>().Select(state => new
                {
                    state.name, state.enabled, state.time, state.normalizedTime, state.weight, state.speed
                }).ToArray() : null,
                texts = cell.GetComponentsInChildren<Text>(true).Select(text =>
                {
                    var corners = new Vector3[4];
                    text.rectTransform.GetWorldCorners(corners);
                    var canvas = text.canvas ? text.canvas.rootCanvas : null;
                    return new
                    {
                        text.name, text.text, active = text.gameObject.activeInHierarchy,
                        instance = text.GetInstanceID(),
                        rect = new[] { text.rectTransform.rect.width, text.rectTransform.rect.height },
                        color = new[] { text.color.r, text.color.g, text.color.b, text.color.a },
                        inheritedAlpha = text.canvasRenderer.GetInheritedAlpha(), text.canvasRenderer.cull,
                        screen = corners.Select(corner =>
                        {
                            var point = RectTransformUtility.WorldToScreenPoint(canvas ? canvas.worldCamera : null, corner);
                            return new[] { point.x, point.y };
                        }).ToArray()
                    };
                }).ToArray(),
                images = cell.GetComponentsInChildren<Image>(true).Select(graphic =>
                {
                    var material = graphic.materialForRendering;
                    var corners = new Vector3[4];
                    graphic.rectTransform.GetWorldCorners(corners);
                    var canvas = graphic.canvas ? graphic.canvas.rootCanvas : null;
                    return new
                    {
                        graphic.name, active = graphic.gameObject.activeInHierarchy,
                        rect = new[] { graphic.rectTransform.rect.width, graphic.rectTransform.rect.height },
                        screen = corners.Select(corner =>
                        {
                            var point = RectTransformUtility.WorldToScreenPoint(canvas ? canvas.worldCamera : null, corner);
                            return new[] { point.x, point.y };
                        }).ToArray(),
                        color = new[] { graphic.color.r, graphic.color.g, graphic.color.b, graphic.color.a },
                        inheritedAlpha = graphic.canvasRenderer.GetInheritedAlpha(), graphic.canvasRenderer.cull,
                        sprite = graphic.sprite ? graphic.sprite.name : null,
                        texture = graphic.mainTexture ? graphic.mainTexture.name : null,
                        material = material ? material.name : null,
                        shader = material && material.shader ? material.shader.name : null
                    };
                }).ToArray()
            };
        }));
    }

    /// <summary>Wraps the existing native page pointer in complete same-frame village and typed observations.</summary>
    /// <param name="typeName">Actual active widget type.</param>
    /// <param name="buttonName">Actual authored button name.</param>
    /// <returns>The original pointer result and both whole ledgers, without manufacturing a UI request.</returns>
    public static string ClickPageWhole(string typeName, string buttonName)
    {
        int frameBefore = Time.frameCount;
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        string fullSavedBefore = JsonConvert.SerializeObject(home.village.Snapshot());
        string typedBefore = MiniwowChapterProbe.CapturePreferences();
        string pointer = ClickPage(typeName, buttonName);
        string fullSavedAfter = JsonConvert.SerializeObject(home.village.Snapshot());
        string typedAfter = MiniwowChapterProbe.CapturePreferences();

        return JsonConvert.SerializeObject(new
        {
            frameBefore, frameAfter = Time.frameCount, pointer = JObject.Parse(pointer),
            fullSavedBefore = JObject.Parse(fullSavedBefore), fullSavedAfter = JObject.Parse(fullSavedAfter),
            typedBefore = JObject.Parse(typedBefore), typedAfter = JObject.Parse(typedAfter)
        });
    }

    /// <summary>Displays the actual already-receipted saved report as a declared compatibility boundary.</summary>
    /// <returns>Same-call full ledgers and the actual public runtime handoff, without new resolution.</returns>
    public static string BeginSavedReportCompatibility()
    {
        var manager = RuntimeManager.GetSingleton();
        if (manager.QueryRuntime<FightRuntime>()
            || UnityEngine.Object.FindObjectsOfType<FightRuntime>(true).Length != 0)
            throw new InvalidOperationException("An existing or retiring fight must finish before compatibility playback.");

        var homeRuntime = manager.QueryRuntime<HomeRuntime>();
        if (!homeRuntime || !homeRuntime.IsReady())
            throw new InvalidOperationException("The actual Home scene is not ready.");

        var ui = UISystem.GetSingleton();
        if (!ui.TryGetWidget<UIBattleEntry>(out var map) || !map.gameObject.activeInHierarchy)
            throw new InvalidOperationException("Open the actual map normally before this declared boundary.");

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var saved = home.village.Snapshot();
        var report = saved.lastFight;
        if (report == null || report.mode != FightMode.Fixed || string.IsNullOrWhiteSpace(report.attemptId))
            throw new InvalidOperationException("A real fixed saved report is required.");

        bool supported = report.ruleVersion == 2
            && (report.formatVersion == 3 || report.formatVersion == 4 || report.formatVersion == 5)
            || report.ruleVersion == 3 && report.formatVersion == 5;
        if (!supported || report.formation.Count != 3 || report.formation.Any(lane => lane.encounters.Count == 0))
            throw new InvalidOperationException("Only the indexed actual old fixed reports are in this scope.");
        bool originalFightReceiptPresent = saved.fightReceipts.Contains(report.attemptId);
        bool originalAssemblyReceiptPresent = saved.assemblies.TryGetValue(report.stageId, out var assemblies)
            && assemblies.Contains(report.attemptId);
        bool actualLegacyFormat3 = report.ruleVersion == 2 && report.formatVersion == 3;
        if (!originalFightReceiptPresent || !actualLegacyFormat3 && !originalAssemblyReceiptPresent)
            throw new InvalidOperationException("An original fight receipt is required; formats4/5 also require assembly.");

        int frameBefore = Time.frameCount;
        string fullSavedBefore = JsonConvert.SerializeObject(saved);
        string typedBefore = MiniwowChapterProbe.CapturePreferences();
        string sourceReport = JsonConvert.SerializeObject(report);
        FightRuntime runtime = null;
        string startupException = null;
        try
        {
            ui.CloseWidget(new Type[] { typeof(UIBattleEntry), typeof(UIBattleDeployment) }, immediate: true);
            runtime = manager.CreateRuntime<FightRuntime>();
            runtime.Prepare(report);
        }
        catch (Exception error)
        {
            startupException = error.ToString();
        }

        int frameAfter = Time.frameCount;
        string fullSavedAfter = JsonConvert.SerializeObject(home.village.Snapshot());
        string typedAfter = MiniwowChapterProbe.CapturePreferences();
        bool registered = runtime && ReferenceEquals(runtime, manager.QueryRuntime<FightRuntime>());
        string preparedReport = registered ? PartyReviewObserver.Report() : null;
        return JsonConvert.SerializeObject(new
        {
            declaration = "actual already-receipted saved.lastFight compatibility presentation boundary",
            sourceKind = "actual current village Snapshot.lastFight; no archive installation by this method",
            sourceReport,
            originalFightReceiptPresent,
            originalAssemblyReceiptPresent,
            missingAssemblyLegacyBoundary = actualLegacyFormat3 && !originalAssemblyReceiptPresent,
            report.attemptId,
            report.stageId,
            report.ruleVersion,
            report.formatVersion,
            frameBefore,
            frameAfter,
            sameFrame = frameBefore == frameAfter,
            fullSavedBefore,
            fullSavedAfter,
            typedBefore,
            typedAfter,
            fullSavedExactlyUnchanged = string.Equals(fullSavedBefore, fullSavedAfter, StringComparison.Ordinal),
            typedExactlyUnchanged = string.Equals(typedBefore, typedAfter, StringComparison.Ordinal),
            started = startupException == null && registered,
            startupException,
            runtimeInstance = registered ? runtime.GetInstanceID() : 0,
            runtimeState = registered ? runtime.GetCurrentState().state.ToString() : null,
            preparedReport,
            preparedReportExactlyEqualsOriginal = string.Equals(sourceReport, preparedReport, StringComparison.Ordinal),
            resolveRequested = false,
            gatherRequested = false,
            receiptInjected = false,
            dynamicPlaybackAccepted = false,
            wholeSystemAccepted = false
        });
    }

    /// <summary>Wraps the existing real deployment-card pointer in one complete same-frame ledger observation.</summary>
    /// <param name="heroId">Actual bound owned card identity.</param>
    /// <returns>Original pointer result, complete live aggregate and persisted typed values on both sides.</returns>
    public static string ClickDeploymentHeroWhole(int heroId)
    {
        int frameBefore = Time.frameCount;
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        string fullSavedBefore = JsonConvert.SerializeObject(home.village.Snapshot());
        string typedBefore = MiniwowChapterProbe.CapturePreferences();
        string pointer = PartyReviewObserver.ClickDeploymentHero(heroId);
        string fullSavedAfter = JsonConvert.SerializeObject(home.village.Snapshot());
        string typedAfter = MiniwowChapterProbe.CapturePreferences();

        return JsonConvert.SerializeObject(new
        {
            frameBefore, frameAfter = Time.frameCount, pointer = JObject.Parse(pointer),
            fullSavedBefore = JObject.Parse(fullSavedBefore), fullSavedAfter = JObject.Parse(fullSavedAfter),
            typedBefore = JObject.Parse(typedBefore), typedAfter = JObject.Parse(typedAfter)
        });
    }

    /// <summary>Submits a negative deployment boundary only while the exact actual owner still excludes the hero.</summary>
    /// <param name="heroId">Actual owned hero intended by the external negative test.</param>
    /// <param name="expectedOwner">Explicit dead, graveyard, hospital or inn observation category.</param>
    /// <param name="expectedVisitId">Observed actual visit identity, or empty for the zero-health boundary.</param>
    /// <returns>A same-frame rejection or an unattempted expired guard, with complete live and persisted ledgers.</returns>
    public static string TryRejectDeploymentOwner(int heroId, string expectedOwner, string expectedVisitId)
    {
        int frameBefore = Time.frameCount;
        var entities = XEntityManager.GetSingleton();
        var home = entities.QueryEntity<HomeEntity>();
        var before = home.village.Snapshot();
        bool owned = home.village.heroes.Contains(heroId);
        bool ownerMatches;
        if (expectedOwner == "dead")
            ownerMatches = owned && HeroEntity.ReadHealth(before, heroId) == 0;
        else if (expectedOwner == "graveyard")
            ownerMatches = GraveyardEntity.IsVisiting(before, heroId)
                && before.graveyard.visits[heroId].visitId == expectedVisitId;
        else if (expectedOwner == "hospital")
            ownerMatches = before.hospital != null && HospitalEntity.IsServing(before, heroId)
                && before.hospital.visits[heroId].visitId == expectedVisitId;
        else if (expectedOwner == "inn")
            ownerMatches = InnEntity.IsServing(before, heroId)
                && before.inn.visits[heroId].visitId == expectedVisitId;
        else
            throw new ArgumentOutOfRangeException(nameof(expectedOwner));

        bool guardMatched = owned && ownerMatches
            && !BattleDeploymentEntity.IsEligible(before, home.village.heroes.Find(heroId));
        string typedBefore = MiniwowChapterProbe.CapturePreferences();
        string result = null;
        if (guardMatched)
            result = home.village.ExecuteDeployment(entities.QueryEntity<BattleEntryEntity>(), heroId, true).ToString();

        var after = home.village.Snapshot();
        string typedAfter = MiniwowChapterProbe.CapturePreferences();

        return JsonConvert.SerializeObject(new
        {
            attempted = guardMatched, guardMatched, expectedOwner, expectedVisitId, result, before, after,
            typedBefore = JObject.Parse(typedBefore), typedAfter = JObject.Parse(typedAfter),
            frameBefore, frameAfter = Time.frameCount
        });
    }

    /// <summary>Reads actual detail rectangles and native screen bounds to distinguish capture from layout failures.</summary>
    /// <returns>Existing hierarchy geometry without adjusting any transform, camera or renderer.</returns>
    public static string DetailGeometry()
    {
        var views = UnityEngine.Object.FindObjectsOfType<ExploreEventDetailView>(true).Select(view => new
        {
            path = Hierarchy(view.transform),
            active = view.gameObject.activeInHierarchy,
            skeletonMeshes = view.GetComponentsInChildren<SkeletonGraphic>(true).Select(SkeletonMesh).ToArray(),
            rectangles = view.GetComponentsInChildren<RectTransform>(true).Select(rect =>
            {
                var canvas = rect.GetComponentInParent<Canvas>();
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);

                return new
                {
                    path = Hierarchy(rect),
                    active = rect.gameObject.activeInHierarchy,
                    rect = new[] { rect.rect.x, rect.rect.y, rect.rect.width, rect.rect.height },
                    anchorMin = new[] { rect.anchorMin.x, rect.anchorMin.y },
                    anchorMax = new[] { rect.anchorMax.x, rect.anchorMax.y },
                    pivot = new[] { rect.pivot.x, rect.pivot.y },
                    anchoredPosition = new[] { rect.anchoredPosition.x, rect.anchoredPosition.y },
                    localScale = Vector(rect.localScale),
                    lossyScale = Vector(rect.lossyScale),
                    localRotation = Vector(rect.localEulerAngles),
                    worldRotation = Vector(rect.eulerAngles),
                    world = corners.Select(Vector).ToArray(),
                    screen = corners.Select(corner =>
                    {
                        Vector2 point = RectTransformUtility.WorldToScreenPoint(canvas ? canvas.worldCamera : null, corner);

                        return new[] { point.x, point.y };
                    }).ToArray()
                };
            }).ToArray()
        }).ToArray();

        var cameras = UnityEngine.Object.FindObjectsOfType<Camera>(true).Select(camera => new
        {
            path = Hierarchy(camera.transform), camera.enabled, camera.orthographic, camera.orthographicSize,
            position = Vector(camera.transform.position), rotation = Vector(camera.transform.eulerAngles),
            rect = new[] { camera.rect.x, camera.rect.y, camera.rect.width, camera.rect.height },
            target = camera.targetTexture ? new[] { camera.targetTexture.width, camera.targetTexture.height } : null
        }).ToArray();
        var canvases = UnityEngine.Object.FindObjectsOfType<Canvas>(true).Select(canvas => new
        {
            path = Hierarchy(canvas.transform), renderMode = canvas.renderMode.ToString(), canvas.scaleFactor,
            camera = canvas.worldCamera ? Hierarchy(canvas.worldCamera.transform) : null
        }).ToArray();

        return JsonConvert.SerializeObject(new { frame = Time.frameCount, width = Screen.width, height = Screen.height,
            views, cameras, canvases });
    }

    /// <summary>Reads actual root, content and ancestor rectangles for an explicitly selected existing page.</summary>
    /// <param name="typeName">Exact existing Widget component type.</param>
    /// <returns>Native transforms and screen bounds without applying layout or input.</returns>
    public static string PageRoots(string typeName)
    {
        var page = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
            .Single(item => item.GetType().Name == typeName);
        var rectangles = page.GetComponentsInChildren<RectTransform>(true).Where(rect =>
            rect == page.transform || rect.name == "SourceCanvas" || rect.name == "Panel" || rect.name == "Repair"
            || rect.name == "SafeArea" || rect.name == "OriginalBuildingPanel" || rect.name == "OriginalCommonPopup"
            || rect.name == "Info" || rect.name == "Close" || rect.name == "HeroList"
            || rect.name == "CloseClick" || rect.name == "GrowthSnapshot" || rect.name == "OriginalShade"
            || rect.name == "AreaMounts" || rect.name == "WorldMapSurface"
            || rect.name == "SourceBackground" || rect.name == "BlurBG").ToList();
        Transform parent = page.transform.parent;
        while (parent)
        {
            if (parent is RectTransform rectangle)
                rectangles.Add(rectangle);
            parent = parent.parent;
        }

        return JsonConvert.SerializeObject(new { frame = Time.frameCount, width = Screen.width, height = Screen.height,
            rectangles = rectangles.Select(rect =>
            {
                var canvas = rect.GetComponentInParent<Canvas>();
                Camera camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                var image = rect.GetComponent<RawImage>();

                return new { path = Hierarchy(rect), active = rect.gameObject.activeInHierarchy,
                    rect = new[] { rect.rect.x, rect.rect.y, rect.rect.width, rect.rect.height },
                    anchoredPosition = new[] { rect.anchoredPosition.x, rect.anchoredPosition.y },
                    anchorMin = new[] { rect.anchorMin.x, rect.anchorMin.y },
                    anchorMax = new[] { rect.anchorMax.x, rect.anchorMax.y }, pivot = new[] { rect.pivot.x, rect.pivot.y },
                    localPosition = Vector(rect.localPosition), worldPosition = Vector(rect.position),
                    localRotation = Vector(rect.localEulerAngles), lossyScale = Vector(rect.lossyScale),
                    rawImage = image ? new
                    {
                        instance = image.GetInstanceID(), textureInstance = image.texture ? image.texture.GetInstanceID() : 0,
                        textureWidth = image.texture ? image.texture.width : 0,
                        textureHeight = image.texture ? image.texture.height : 0,
                        uvRect = new[] { image.uvRect.x, image.uvRect.y, image.uvRect.width, image.uvRect.height }
                    } : null,
                    screen = corners.Select(corner =>
                    {
                        Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corner);

                        return new[] { point.x, point.y };
                    }).ToArray() };
            }).ToArray() });
    }

    /// <summary>Observes existing Spine and CanvasRenderer geometry without rebuilding or assigning a mesh.</summary>
    /// <param name="graphic">Actual source-model graphic.</param>
    /// <returns>Native mesh, alpha, material and texture evidence with explicit texture-read API limits.</returns>
    private static object SkeletonMesh(SkeletonGraphic graphic)
    {
        var renderer = graphic.canvasRenderer;
        var skeleton = graphic.Skeleton;
        var track = graphic.IsValid ? graphic.AnimationState.GetCurrent(0) : null;
        var canvas = graphic.canvas;
        Camera camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Mesh last = graphic.IsValid ? graphic.GetLastMesh() : null;
        Mesh assigned = renderer.GetMesh();
        var material = renderer.materialCount > 0 ? renderer.GetMaterial(0) : null;
        var authored = (Material)typeof(Graphic).GetField("m_Material", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(graphic);

        return new
        {
            path = Hierarchy(graphic.transform), instance = graphic.GetInstanceID(), graphic.enabled,
            active = graphic.gameObject.activeInHierarchy, graphic.IsValid, graphic.MeshScale,
            graphic.allowMultipleCanvasRenderers,
            color = new[] { graphic.color.r, graphic.color.g, graphic.color.b, graphic.color.a },
            skeletonAlpha = skeleton == null ? 0 : skeleton.A,
            skeletonScale = skeleton == null ? null : new[] { skeleton.ScaleX, skeleton.ScaleY },
            rootBoneScale = skeleton == null ? null : new[] { skeleton.RootBone.ScaleX, skeleton.RootBone.ScaleY },
            dataAssetScale = graphic.skeletonDataAsset ? graphic.skeletonDataAsset.scale : 0,
            dataAssetName = graphic.skeletonDataAsset ? graphic.skeletonDataAsset.name : null,
            animation = track == null ? null : track.Animation.Name, time = track == null ? 0 : track.TrackTime,
            renderer.cull, renderer.cullTransparentMesh, renderer.hasRectClipping, renderer.materialCount,
            inheritedAlpha = renderer.GetInheritedAlpha(),
            rendererColor = new[] { renderer.GetColor().r, renderer.GetColor().g, renderer.GetColor().b, renderer.GetColor().a },
            authoredMaterial = MeshMaterial(authored), actualCanvasRendererMaterial = MeshMaterial(material),
            actualGraphicMainTexture = Texture(graphic.mainTexture),
            canvasRendererSeparateTextureHasPublicReadApi = false,
            separateNativeTextureNotClaimedAsDirectlyRead = true,
            lastMesh = MeshGeometry(last, graphic.transform, camera),
            assignedCanvasMesh = MeshGeometry(assigned, graphic.transform, camera),
            sameLastAndAssignedMesh = ReferenceEquals(last, assigned),
            multipleUsedTextures = graphic.TexturesMultipleCanvasRenderers.Select(Texture).ToArray(),
            multipleRenderers = graphic.canvasRenderers.Select(item => new
            {
                path = Hierarchy(item.transform), item.cull, item.cullTransparentMesh,
                alpha = item.GetInheritedAlpha(), item.materialCount,
                material = MeshMaterial(item.materialCount > 0 ? item.GetMaterial(0) : null),
                mesh = MeshGeometry(item.GetMesh(), item.transform, camera)
            }).ToArray(),
            meshRebuildMaterialAssignmentOrProductStateWritePerformed = false
        };
    }

    /// <summary>Projects existing mesh vertices into actual world and screen domains without creating or modifying native meshes.</summary>
    /// <param name="mesh">Existing renderer mesh.</param>
    /// <param name="mount">Its actual transform.</param>
    /// <param name="camera">Actual UI projection camera, or null for Overlay.</param>
    /// <returns>Bounds, vertex alpha and UV diagnostics, with no vector computed-property serialization.</returns>
    private static object MeshGeometry(Mesh mesh, Transform mount, Camera camera)
    {
        if (!mesh)
            return null;

        Vector3[] vertices = mesh.vertices;
        Vector3[] world = vertices.Select(mount.TransformPoint).ToArray();
        Vector2[] screen = world.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();
        Color32[] colors = mesh.colors32;
        Vector2[] uv = mesh.uv;

        return new
        {
            instance = mesh.GetInstanceID(), mesh.name, mesh.vertexCount, mesh.subMeshCount,
            localCenter = Vector(mesh.bounds.center), localSize = Vector(mesh.bounds.size),
            worldMin = world.Length == 0 ? null : new[] { world.Min(v => v.x), world.Min(v => v.y), world.Min(v => v.z) },
            worldMax = world.Length == 0 ? null : new[] { world.Max(v => v.x), world.Max(v => v.y), world.Max(v => v.z) },
            screenBounds = screen.Length == 0 ? null
                : new[] { screen.Min(v => v.x), screen.Min(v => v.y), screen.Max(v => v.x), screen.Max(v => v.y) },
            colorCount = colors.Length, minimumVertexAlpha = colors.Length == 0 ? -1 : colors.Min(v => (int)v.a),
            maximumVertexAlpha = colors.Length == 0 ? -1 : colors.Max(v => (int)v.a),
            uvCount = uv.Length, uvBounds = uv.Length == 0 ? null
                : new[] { uv.Min(v => v.x), uv.Min(v => v.y), uv.Max(v => v.x), uv.Max(v => v.y) }
        };
    }

    /// <summary>Reads an existing material and its main texture without invoking a material-instancing property.</summary>
    /// <param name="material">Actual assigned or authored material.</param>
    /// <returns>Actual shared identity, render queue and texture projection.</returns>
    private static object MeshMaterial(Material material)
    {
        return material ? new { instance = material.GetInstanceID(), material.name,
            shader = material.shader ? material.shader.name : null, material.renderQueue,
            mainTexture = Texture(material.mainTexture) } : null;
    }

    /// <summary>Reads actual texture identity and dimensions.</summary>
    /// <param name="texture">Actual texture already owned by the product.</param>
    /// <returns>Native identity and dimensions without readback, upload or allocation.</returns>
    private static object Texture(Texture texture)
    {
        return texture ? new { instance = texture.GetInstanceID(), texture.name, texture.width, texture.height } : null;
    }

    /// <summary>Provides the same extra projection for the existing external 50ms trace sampler.</summary>
    /// <param name="saved">Its already detached same-frame source.</param>
    /// <returns>Current actual region, health, map states and visible native models.</returns>
    public static string ExploreState(HomeVillageSave saved)
    {
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        long now = DateTime.UtcNow.Ticks;
        var heroes = saved.recruit.heroes.Concat(new[] { saved.heroId }).Where(id => id > 0).Distinct()
            .Select(id => new
            {
                heroId = id,
                actualHealth = HeroEntity.ReadHealth(saved, id),
                maximum = HeroEntity.ReadMaxHealth(saved, id),
                displayPercent = HeroEntity.ReadHealthPercent(saved, id)
            }).ToArray();
        var map = explore.CaptureMapHeroes(saved, now).Select(hero => new
        {
            hero.heroId,
            hero.areaId,
            hero.dispatchId,
            hero.eventId,
            phase = hero.phase.ToString(),
            state = hero.state.ToString(),
            hero.startedTicks,
            hero.endTicks,
            hero.remainingSeconds,
            position = new[] { hero.position.x, hero.position.y },
            hero.health,
            hero.maxHealth,
            hero.stamina,
            hero.staminaCapacity,
            hunting = hero.hunting == null ? null : new
            {
                hero.hunting.receiptId,
                hero.hunting.monsterId,
                hero.hunting.healthBefore,
                hero.hunting.healthAfter,
                hero.hunting.maxHealth,
                hero.hunting.healthInput,
                hero.hunting.healthOutput,
                hero.hunting.report.won,
                hero.hunting.report.ruleVersion,
                hero.hunting.report.formatVersion
            }
        }).ToArray();
        var areas = explore.ReadAreas(saved, now).Select(area => new
        {
            area.configId,
            area.stageId,
            area.visible,
            area.unlocked,
            area.current,
            area.passed,
            area.viewed,
            area.levelId,
            area.level,
            area.requiredBattleId,
            area.requiredServerDay,
            area.unlockTicks
        }).ToArray();
        var details = UnityEngine.Object.FindObjectsOfType<ExploreEventDetailView>(true).Select(view => new
        {
            instance = view.GetInstanceID(),
            active = view.gameObject.activeInHierarchy,
            displayedArea = Field(view, "displayedArea"),
            displayedEvent = Field(view, "displayedEvent"),
            current = MapHero(Field(view, "current") as ExploreMapHeroSnapshot),
            hero = Skeleton(Field(view, "hero") as SkeletonGraphic),
            eventModel = Skeleton(Field(view, "eventModel") as SkeletonGraphic),
            smoke = Skeleton(Field(view, "battleSmoke") as SkeletonGraphic),
            health = Slider(Field(view, "heroHealth") as UnityEngine.UI.Slider),
            monsterHealth = Slider(Field(view, "monsterHealth") as UnityEngine.UI.Slider),
            scenePresent = (bool)(Field(view, "scene") as GameObject),
            deathFeedbackPresent = (bool)(Field(view, "deathFeedback") as GameObject),
            renderTexturePresent = (bool)(Field(view, "target") as RenderTexture)
        }).ToArray();

        return JsonConvert.SerializeObject(new
        {
            currentArea = explore.ReadCurrentArea(saved),
            serverDay = explore.ReadServerDay(saved, now),
            saved.explore.createdDayTicks,
            heroes,
            map,
            areas,
            graveyardVisits = saved.graveyard.visits.Values.Select(visit => new
            {
                visit.heroId,
                visit.visitId,
                phase = visit.phase.ToString(),
                visit.startTicks,
                visit.endTicks,
                visit.completedTicks,
                visit.paidGold,
                visit.restoredHealth
            }).ToArray(),
            detailViews = details,
            nativeSanctuary = UnityEngine.Object.FindObjectsOfType<HomeGraveyardWorldView>(true).Select(view => new
            {
                instance = view.GetInstanceID(),
                active = view.gameObject.activeInHierarchy,
                point = Vector((Field(view, "graveyardPoint") as Transform).position),
                rebirthPoints = (Field(view, "rebirthPoints") as Transform[]).Select(point => Vector(point.position)),
                bubbleCount = view.GetComponentsInChildren<HomeGraveyardBubble>(true).Length,
                ghosts = ((HomeGraveyardGhost[])Field(view, "ghosts")).Select(ghost => Ghost(ghost, saved)).ToArray()
            }).ToArray(),
            rewardPreview = JObject.Parse(PreviewCells()),
            mapResources = JObject.Parse(MapResources())
        });
    }

    /// <summary>Reads native map background/detail resources and the actual advancing original cloud transition.</summary>
    /// <returns>Small same-frame readiness evidence without requesting selection or changing any camera.</returns>
    public static string MapResources()
    {
        var pages = UnityEngine.Object.FindObjectsOfType<UIBattleEntry>(true).Select(page =>
        {
            int areaId = page.DisplayedArea();
            Config.Excel.exploreAreaConfig.TryGetValue(areaId, out var definition);
            var background = (Image)Field(page, "areaBackground");
            var roster = (BattleMapRosterView)Field(page, "mapRoster");
            var detail = (ExploreEventDetailView)Field(roster, "eventDetail");
            string backgroundSource = background.sprite ? UnityEditor.AssetDatabase.GetAssetPath(background.sprite) : null;
            string detailSource = null;
            if (definition != null)
            {
                var ids = (int[])Field(detail, "areaIds");
                var sources = (GameObject[])Field(detail, "scenes");
                detailSource = UnityEditor.AssetDatabase.GetAssetPath(sources[Array.IndexOf(ids, areaId)]);
            }
            bool backgroundReady = definition != null && background.sprite && backgroundSource == definition.MapPath;
            bool detailReady = definition != null && roster.IsDetailReady(areaId) && detailSource == definition.DetailScene;

            return new
            {
                instance = page.GetInstanceID(),
                active = page.gameObject.activeInHierarchy,
                displayedArea = areaId,
                backgroundSource,
                expectedBackground = definition == null ? null : definition.MapPath,
                backgroundSprite = background.sprite ? background.sprite.name : null,
                backgroundReady,
                detailSource,
                expectedDetailScene = definition == null ? null : definition.DetailScene,
                detailReady,
                pendingViewAcknowledgement = (int)Field(page, "pendingAreaView"),
                ready = backgroundReady && detailReady
            };
        }).ToArray();

        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            pages,
            clouds = UnityEngine.Object.FindObjectsOfType<UIExploreCloud>(true).Select(cloud => new
            {
                instance = cloud.GetInstanceID(),
                active = cloud.gameObject.activeInHierarchy,
                elapsed = (float)Field(cloud, "elapsed"),
                coveredCallbackPending = Field(cloud, "covered") != null,
                graphic = Skeleton((SkeletonGraphic)Field(cloud, "clouds"))
            }).ToArray()
        });
    }

    /// <summary>Reads actual reusable preview child models, native Metadata and synchronized components.</summary>
    /// <returns>Actual Ref projections; no claim that a parent Metadata validation covers these children.</returns>
    public static string PreviewCells()
    {
        var rows = UnityEngine.Object.FindObjectsOfType<UIExplorePreviewItem>(true).Select(view =>
        {
            var metadata = view.GetComponent<Oathx.Widget.Metadata>();
            var properties = (System.Collections.ICollection)typeof(Oathx.Widget.UIWidget<VMExplorePreviewItem>)
                .GetField("propertys", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);

            return new
            {
                instance = view.GetInstanceID(),
                path = Hierarchy(view.transform),
                active = view.gameObject.activeInHierarchy,
                vmPresent = (bool)view.vm,
                vmType = view.vm ? view.vm.GetType().FullName : null,
                itemId = view.vm ? view.vm.itemId : 0,
                icon = view.vm ? view.vm.Icon : null,
                frame = view.vm ? view.vm.Frame : null,
                tier = view.vm ? view.vm.Tier : null,
                selectDelegateBound = view.vm && view.vm.SelectClick != null,
                actualRefPropertyCount = properties.Count,
                metadataClass = metadata ? metadata.className : null,
                metadataGuid = metadata ? metadata.classGuid : null,
                metadata = metadata ? metadata.metadatas.Select(field => new
                {
                    field.name,
                    field.type,
                    components = field.components == null ? null : field.components.Select(component => new
                    {
                        present = (bool)component,
                        instance = component ? component.GetInstanceID() : 0,
                        type = component ? component.GetType().FullName : null,
                        path = component ? Hierarchy(component.transform) : null
                    }).ToArray()
                }).ToArray() : null,
                labels = view.GetComponentsInChildren<Text>(true).Select(label => new
                    { path = Hierarchy(label.transform), label.text, active = label.gameObject.activeInHierarchy }).ToArray(),
                images = view.GetComponentsInChildren<Image>(true).Select(icon => new
                    { path = Hierarchy(icon.transform), sprite = icon.sprite ? icon.sprite.name : null,
                        source = icon.sprite ? UnityEditor.AssetDatabase.GetAssetPath(icon.sprite) : null }).ToArray()
            };
        }).ToArray();

        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            pages = UnityEngine.Object.FindObjectsOfType<UIExploreRewardPreview>(true).Select(page => new
            {
                instance = page.GetInstanceID(),
                active = page.gameObject.activeInHierarchy,
                areaId = page.ReadArea(),
                vmPresent = (bool)page.vm,
                itemCount = page.vm && page.vm.Rewards != null ? page.vm.Rewards.Count : -1,
                tipVisible = page.vm && page.vm.ItemTipVisible,
                tipName = page.vm ? page.vm.ItemTipName : null,
                tipOwned = page.vm ? page.vm.ItemTipCount : null
            }).ToArray(),
            rows,
            actualPointerStillRequired = true,
            parentValidationNotSubstitutedForChildRef = true
        });
    }

    /// <summary>Delivers one existing pointer and retains current actual-HP ledgers on each side.</summary>
    /// <param name="typeName">Actual current Widget type.</param>
    /// <param name="buttonName">Actual native button name.</param>
    /// <returns>Same-frame real top-raycast delivery and full observations.</returns>
    public static string ClickPage(string typeName, string buttonName)
    {
        string before = Snapshot();
        string pointer = GrowthReviewObserver.Click(typeName, buttonName, .5f, .5f);

        return JsonConvert.SerializeObject(new { before = JObject.Parse(before), pointer = JObject.Parse(pointer),
            after = JObject.Parse(Snapshot()) });
    }

    /// <summary>Finds a bound region or revival control by the identity displayed in its actual component.</summary>
    /// <param name="kind">area, revival or preview.</param>
    /// <param name="identity">Actual original region or hero ID.</param>
    /// <param name="click">Whether to send exactly one pointer after checking the real top hit.</param>
    /// <returns>Eligibility, exact native hit, and same-frame original-unit ledgers.</returns>
    public static string BoundControl(string kind, int identity, bool click)
    {
        Button button;
        if (kind == "area")
        {
            var mount = UnityEngine.Object.FindObjectsOfType<ExploreBigMapAreaView>()
                .Single(view => ((ExploreAreaSnapshot)Field(view, "area")).configId == identity);
            button = mount.GetComponentsInChildren<Button>().Single();
        }
        else if (kind == "revival")
        {
            var row = UnityEngine.Object.FindObjectsOfType<UIGraveyardHero>()
                .SingleOrDefault(view => view.vm && view.vm.heroId == identity);
            if (!row)
                return JsonConvert.SerializeObject(new { kind, identity, accepted = false, delivered = false,
                    actualNativeBindingPresent = false, frame = Time.frameCount });

            button = row.GetComponentsInChildren<Button>(true).Single();
        }
        else if (kind == "hero")
        {
            var roster = UnityEngine.Object.FindObjectsOfType<BattleMapRosterView>().Single();
            var explorers = (ExploreMapHeroSnapshot[])Field(roster, "explorers");
            int slot = Array.FindIndex(explorers, item => item.heroId == identity);
            if (slot < 0)
                return JsonConvert.SerializeObject(new { kind, identity, accepted = false, delivered = false,
                    actualNativeBindingPresent = false, frame = Time.frameCount });

            var groups = (GameObject[])Field(roster, "occupied");
            button = groups[slot].GetComponentsInChildren<Button>(true).Single();
        }
        else if (kind == "preview")
        {
            var row = UnityEngine.Object.FindObjectsOfType<UIExplorePreviewItem>()
                .Single(view => view.vm && view.vm.itemId == identity);
            button = row.GetComponentsInChildren<Button>().Single();
        }
        else
            throw new ArgumentOutOfRangeException(nameof(kind));

        var pointer = JObject.FromObject(typeof(HospitalReviewObserver).GetMethod("Pointer",
            BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { button }));
        string before = Snapshot();
        bool accepted = pointer.Value<bool>("active") && pointer.Value<bool>("interactable")
            && pointer.Value<bool>("ownsTopRaycast");
        if (click && accepted)
        {
            var point = pointer["point"].ToObject<float[]>();
            var input = new PointerEventData(EventSystem.current)
            {
                position = new Vector2(point[0], point[1]),
                button = PointerEventData.InputButton.Left
            };
            ExecuteEvents.Execute(button.gameObject, input, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, input, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, input, ExecuteEvents.pointerClickHandler);
        }

        return JsonConvert.SerializeObject(new { kind, identity, accepted, delivered = click && accepted,
            pointer, before = JObject.Parse(before), after = JObject.Parse(Snapshot()) });
    }

    /// <summary>Reads the original sanctuary entrance using the same existing real-pointer navigation schema.</summary>
    /// <returns>Actual source route and camera basis without moving a player or acknowledging arrival.</returns>
    public static string SanctuaryNavigation()
    {
        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var camera = (Camera)Field(scene, "sceneCamera");
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var player = home.FindActor(scene.GetPlayerId());
        var destination = scene.GetGraveyardView().GetNavigationPosition();
        var route = scene.CalculateResidentRoute(60005);
        if (route.Length == 0)
            throw new InvalidOperationException("The actual sanctuary entrance has no complete native route.");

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

        return JsonConvert.SerializeObject(new { buildingId = 60005, player = Vector(player.position),
            target = Vector(route[route.Length - 1]), targetScreen = Vector(camera.WorldToScreenPoint(destination)),
            route = route.Select(Vector), right = Vector(Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized),
            forward = Vector(Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized),
            horizontalScale = config.HorizontalScale, moveSpeed = config.MoveSpeed, freePointers = free,
            input = scene.GetComponent<HomeSceneInput>().AcceptsInput(),
            navigationSource = "actual HomeGraveyardWorldView / HomeScene.CalculateResidentRoute(60005)" });
    }

    /// <summary>Reads only an existing presentation member; absent fields fail visibly as tool incompatibility.</summary>
    /// <param name="owner">Actual existing owner.</param>
    /// <param name="name">Exact source-verified field.</param>
    /// <returns>Observed value without modification.</returns>
    private static object Field(object owner, string name)
    {
        return owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
    }

    /// <summary>Copies every actual map-snapshot field without reflecting Unity Vector2 computed properties.</summary>
    /// <param name="hero">Current presentation input, which can be absent while its page loads.</param>
    /// <returns>Scalar coordinates and the unchanged frozen hunting input/report.</returns>
    private static object MapHero(ExploreMapHeroSnapshot hero)
    {
        if (hero == null)
            return null;

        return new
        {
            hero.heroId,
            hero.areaId,
            position = new[] { hero.position.x, hero.position.y },
            state = hero.state.ToString(),
            hero.stamina,
            hero.staminaCapacity,
            hero.dispatchId,
            hero.eventId,
            phase = hero.phase.ToString(),
            hero.startedTicks,
            hero.endTicks,
            hero.remainingSeconds,
            hero.health,
            hero.maxHealth,
            hero.hunting
        };
    }

    /// <summary>Reads each explicitly authored ghost's actual renderer, overrides and renderer property block.</summary>
    /// <param name="ghost">Current serialized sanctuary ghost entry, never discovered by actor instance guesses.</param>
    /// <param name="saved">The same detached authoritative health snapshot used by this observation.</param>
    /// <returns>Material/shader identities and actual Ghost value without material or health writes.</returns>
    private static object Ghost(HomeGraveyardGhost ghost, HomeVillageSave saved)
    {
        int heroId = (int)Field(ghost, "heroId");
        var skeleton = (SkeletonRenderer)Field(ghost, "skeleton");
        var renderer = skeleton.GetComponent<MeshRenderer>();
        var shader = (Shader)Field(ghost, "ghostShader");
        var owned = (IDictionary<Material, Material>)Field(ghost, "replacements");
        if (observedGhostProperties == null)
            observedGhostProperties = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(observedGhostProperties);

        return new
        {
            heroId,
            actualHealth = HeroEntity.ReadHealth(saved, heroId),
            maximum = HeroEntity.ReadMaxHealth(saved, heroId),
            ghostInstance = ghost.GetInstanceID(),
            skeletonInstance = skeleton.GetInstanceID(),
            rendererInstance = renderer.GetInstanceID(),
            active = renderer.gameObject.activeInHierarchy,
            renderer.enabled,
            rendererPath = Hierarchy(renderer.transform),
            authoredGhostShader = shader.name,
            actualRendererMaterials = renderer.sharedMaterials.Select(Material).ToArray(),
            rendererPropertyBlockEmpty = observedGhostProperties.isEmpty,
            rendererPropertyBlockGhost = observedGhostProperties.GetFloat("_Ghost"),
            customMaterialOverrideCount = skeleton.CustomMaterialOverride.Count,
            customMaterialOverrides = skeleton.CustomMaterialOverride.Select(pair => new
                { original = Material(pair.Key), replacement = Material(pair.Value) }).ToArray(),
            replacementsOwnedByThisGhostCount = owned.Count,
            replacementsOwnedByThisGhost = owned.Select(pair => new
                { original = Material(pair.Key), replacement = Material(pair.Value) }).ToArray(),
            sharedMaterialInstancesWereNotRequestedOrCloned = true,
            propertyBlockWasReadOnlyNeverInstalled = true
        };
    }

    /// <summary>Copies actual shared material identity without invoking Renderer.material or cloning anything.</summary>
    /// <param name="material">An actual current shared material or explicit override value.</param>
    /// <returns>Names and instance identities only.</returns>
    private static object Material(Material material)
    {
        return new { present = (bool)material, instance = material ? material.GetInstanceID() : 0,
            name = material ? material.name : null, shader = material && material.shader ? material.shader.name : null,
            shaderInstance = material && material.shader ? material.shader.GetInstanceID() : 0 };
    }

    /// <summary>Reads the exact native hierarchy for source-reference and top-raycast evidence.</summary>
    /// <param name="value">An observed native target.</param>
    /// <returns>Current absolute hierarchy path.</returns>
    private static string Hierarchy(Transform value)
    {
        string path = value.name;
        while (value.parent)
        {
            value = value.parent;
            path = value.name + "/" + path;
        }

        return path;
    }

    /// <summary>Captures source skeleton identity and actual advancing track time.</summary>
    /// <param name="graphic">Existing original renderer.</param>
    /// <returns>Visible state and actual current animation.</returns>
    private static object Skeleton(SkeletonGraphic graphic)
    {
        if (!graphic)
            return null;

        var track = graphic.AnimationState.GetCurrent(0);

        return new { instance = graphic.GetInstanceID(), active = graphic.gameObject.activeInHierarchy,
            asset = graphic.skeletonDataAsset.name, animation = track == null ? null : track.Animation.Name,
            time = track == null ? 0 : track.TrackTime, position = Vector(graphic.transform.position) };
    }

    /// <summary>Captures a real authored blood bar without setting its value.</summary>
    /// <param name="slider">Existing native bar.</param>
    /// <returns>Actual normalized domain and visible amount.</returns>
    private static object Slider(UnityEngine.UI.Slider slider)
    {
        return slider ? new { active = slider.gameObject.activeInHierarchy, slider.value,
            slider.minValue, slider.maxValue } : null;
    }

    /// <summary>Copies coordinates into JSON-friendly values.</summary>
    /// <param name="value">Observed world point.</param>
    /// <returns>Three actual coordinates.</returns>
    private static float[] Vector(Vector3 value)
    {
        return new[] { value.x, value.y, value.z };
    }
}
