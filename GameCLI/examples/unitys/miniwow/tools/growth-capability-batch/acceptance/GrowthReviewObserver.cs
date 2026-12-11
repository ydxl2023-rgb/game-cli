using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>External independent read observations for the frozen growth candidate.</summary>
public static class GrowthReviewObserver
{
    /// <summary>Sends the existing normal Return only inside a genuinely observed precommit execution window.</summary>
    /// <returns>One actual return with its same-frame business baseline, or a read-only not-ready observation.</returns>
    public static string ReturnWhileExecuting()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var saved = home.village.Snapshot();
        int identity = saved.heroId;
        long observedAt = DateTime.UtcNow.Ticks;
        if (!saved.explore.dispatches.TryGetValue(identity, out var dispatch)
            || dispatch.phase != ExploreDispatchPhase.Executing
            || dispatch.endTicks - observedAt < 50 * TimeSpan.TicksPerMillisecond)
            return JsonConvert.SerializeObject(new { accepted = false, frame = Time.frameCount });
        string before = Snapshot();
        bool accepted = MiniwowSessionProbe.Return();
        return JsonConvert.SerializeObject(new { accepted, before = JObject.Parse(before),
            normalReturnContract = "MiniwowSessionProbe.Return / ReturnToLogin",
            phaseAtReturn = dispatch.phase.ToString(), deadlineAtReturn = dispatch.endTicks,
            observedUtcTicks = observedAt,
            preferencesImmediatelyAfter = JObject.Parse(MiniwowChapterProbe.CapturePreferences()) });
    }

    /// <summary>Replays a recorded world-departure payload against the actual current product owner.</summary>
    /// <param name="heroId">Observed original hero.</param>
    /// <param name="dispatchId">Observed retired route identity.</param>
    /// <returns>Actual rejection and exact live/persisted nonmutation; no positive arrival is manufactured.</returns>
    public static string RejectRecordedDeparture(int heroId, string dispatchId)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        string before = JsonConvert.SerializeObject(home.village.Snapshot());
        string preferences = MiniwowChapterProbe.CapturePreferences();
        bool accepted = home.village.ArriveDispatch(explore, heroId, dispatchId, ExploreDispatchPhase.Departing);
        return JsonConvert.SerializeObject(new { accepted,
            liveUnchanged = before == JsonConvert.SerializeObject(home.village.Snapshot()),
            preferencesUnchanged = preferences == MiniwowChapterProbe.CapturePreferences() });
    }

    /// <summary>Reads only actual scoped backdrop fields; no acceptance protocol is added to the product.</summary>
    /// <returns>Current owners, pending capture, native surfaces, assignment and borrowed parent states.</returns>
    public static string Backdrops()
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var owners = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
            .Where(value => value.GetType().Name == "GrowthPopupBackdrop").Select(value =>
            {
                Func<string, object> read = name => value.GetType().GetField(name, flags).GetValue(value);
                var surface = (RenderTexture)read("surface");
                var parentCanvas = (Canvas)read("parentCanvas");
                var parentRaycaster = (GraphicRaycaster)read("parentRaycaster");
                var snapshot = (RawImage)read("snapshot");
                var shade = (RectTransform)read("shade");
                var presentation = (CanvasGroup)read("presentation");
                return new
                {
                    instance = value.GetInstanceID(), value.name,
                    active = value.gameObject.activeInHierarchy,
                    pending = read("capture") != null,
                    ready = (bool)read("ready"), borrowed = (bool)read("borrowed"),
                    surface = surface ? surface.GetInstanceID() : 0,
                    surfaceName = surface ? surface.name : null,
                    width = surface ? surface.width : 0, height = surface ? surface.height : 0,
                    surfaceCreated = surface && surface.IsCreated(),
                    assigned = surface && snapshot.texture == surface,
                    snapshotBounds = Bounds(snapshot.rectTransform),
                    shadeBounds = Bounds(shade),
                    parentCanvas = parentCanvas ? parentCanvas.GetInstanceID() : 0,
                    parentCanvasEnabled = parentCanvas && parentCanvas.enabled,
                    parentRaycaster = parentRaycaster ? parentRaycaster.GetInstanceID() : 0,
                    parentRaycasterEnabled = parentRaycaster && parentRaycaster.enabled,
                    originalCanvasEnabled = (bool)read("canvasEnabled"),
                    originalRaycasterEnabled = (bool)read("raycasterEnabled"),
                    presentation.alpha, presentation.interactable, presentation.blocksRaycasts
                };
            }).ToArray();
        var surfaces = Resources.FindObjectsOfTypeAll<RenderTexture>()
            .Where(value => value.name.StartsWith("GrowthPopupBackdrop_", StringComparison.Ordinal))
            .Select(value => new { instance = value.GetInstanceID(), value.name,
                value.width, value.height, created = value.IsCreated() }).ToArray();
        return JsonConvert.SerializeObject(new { frame = Time.frameCount, owners, surfaces });
    }

    /// <summary>Hashes real static surface pixels using the existing ReadPixels and restored-active-target pattern.</summary>
    /// <param name="pageType">Actual affected page component currently owning the native backdrop.</param>
    /// <returns>Frame, native surface identity and digest; temporary read resources are released.</returns>
    public static string BackdropPixels(string pageType)
    {
        var page = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>()
            .Single(value => value.GetType().Name == pageType);
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var owner = page.GetType().GetField("backdrop", flags).GetValue(page) as MonoBehaviour;
        var surface = (RenderTexture)owner.GetType().GetField("surface", flags).GetValue(owner);
        if (!surface || !surface.IsCreated())
            throw new InvalidOperationException("The actual popup surface is not ready for a pixel observation.");
        var previous = RenderTexture.active;
        var pixels = new Texture2D(surface.width, surface.height, TextureFormat.RGBA32, false);
        string digest;
        try
        {
            RenderTexture.active = surface;
            pixels.ReadPixels(new Rect(0, 0, surface.width, surface.height), 0, 0);
            pixels.Apply(false, false);
            using (var hash = SHA256.Create())
                digest = BitConverter.ToString(hash.ComputeHash(pixels.GetRawTextureData()))
                    .Replace("-", "").ToLowerInvariant();
        }
        finally
        {
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(pixels);
        }

        return JsonConvert.SerializeObject(new { frame = Time.frameCount,
            surface = surface.GetInstanceID(), surface.width, surface.height, sha256 = digest,
            activeTargetRestored = RenderTexture.active == previous });
    }

    /// <summary>Corrects the legacy external geometry reader to use the product's actual resident guide target.</summary>
    /// <param name="buildingId">Existing resident identity, without a tax-specific path or radius.</param>
    /// <returns>Original pointer geometry plus current native target and complete product route.</returns>
    public static string Navigation(int buildingId)
    {
        var result = JObject.Parse(PartyReviewObserver.Navigation(buildingId));
        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var residents = (HomeNpcSelection[])typeof(HomeScene).GetField("npcSelections", flags).GetValue(scene);
        var resident = residents.Single(value => value.Matches(buildingId));
        var destination = resident.GetNavigationPosition();
        if (!NavMesh.SamplePosition(destination, out var ground, 3f, NavMesh.AllAreas))
            throw new InvalidOperationException("Actual resident guide has no sampled native ground.");
        var camera = (Camera)typeof(HomeScene).GetField("sceneCamera", flags).GetValue(scene);
        var screen = camera.WorldToScreenPoint(destination);
        result["legacyVolumeDiagnosticTarget"] = result["target"].DeepClone();
        result["target"] = JArray.FromObject(new[] { ground.position.x, ground.position.y, ground.position.z });
        result["targetScreen"] = JArray.FromObject(new[] { screen.x, screen.y, screen.z });
        result["route"] = JArray.FromObject(scene.CalculateResidentRoute(buildingId)
            .Select(point => new[] { point.x, point.y, point.z }));
        result["navigationSource"] = "HomeNpcSelection.GetNavigationPosition / HomeScene.CalculateResidentRoute";
        return result.ToString();
    }

    /// <summary>Reads actual page-owned upgrade stages and render targets without changing their lifecycle.</summary>
    /// <returns>Scene owners, native allocation identities and actual emitter completion.</returns>
    public static string Effects()
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var owners = Resources.FindObjectsOfTypeAll<BuildingUpgradeEffect>()
            .Where(value => !EditorUtility.IsPersistent(value)).Select(value =>
            {
                var stage = (GameObject)typeof(BuildingUpgradeEffect).GetField("stage", flags).GetValue(value);
                var surface = (RenderTexture)typeof(BuildingUpgradeEffect).GetField("surface", flags).GetValue(value);
                return new
                {
                    instance = value.GetInstanceID(), value.name,
                    active = value.gameObject.activeInHierarchy,
                    stage = stage ? stage.GetInstanceID() : 0,
                    surface = surface ? surface.GetInstanceID() : 0,
                    surfaceCreated = surface && surface.IsCreated(),
                    aliveEmitters = stage ? stage.GetComponentsInChildren<ParticleSystem>(true)
                        .Count(emitter => emitter.IsAlive(true)) : 0
                };
            }).ToArray();
        var stages = UnityEngine.Object.FindObjectsOfType<Transform>(true)
            .Where(value => value.name == nameof(BuildingUpgradeEffect) && value.parent == null)
            .Select(value => value.gameObject.GetInstanceID()).ToArray();
        return JsonConvert.SerializeObject(new { frame = Time.frameCount, owners, stages });
    }

    /// <summary>Reads the actual committed aggregate without changing product state.</summary>
    /// <returns>Detached business fields and native frame identity.</returns>
    public static string Snapshot()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!home)
            return JsonConvert.SerializeObject(new { present = false, frame = Time.frameCount });

        var saved = home.village.Snapshot();
        var explore = JObject.FromObject(saved.explore);
        var events = explore["randomEvents"] as JObject;
        if (events != null)
            foreach (var entry in events.Properties())
                ((JObject)entry.Value).Remove("assembly");

        return JsonConvert.SerializeObject(new
        {
            present = true,
            frame = Time.frameCount,
            time = Time.timeAsDouble,
            utc = DateTime.UtcNow,
            utcTicks = DateTime.UtcNow.Ticks,
            width = Screen.width,
            height = Screen.height,
            paused = EditorApplication.isPaused,
            saved.items,
            saved.buildings,
            saved.settlementLevel,
            saved.passedStages,
            saved.receipts,
            saved.heroId,
            saved.heroGold,
            saved.heroGoldById,
            saved.energyPercent,
            saved.healthPercent,
            saved.hospitalRevenue,
            saved.healingEndTicks,
            saved.recovery,
            hospitalService = JObject.FromObject(home.village.service),
            blacksmith = JObject.FromObject(saved.blacksmith),
            explore,
            tasks = tasks ? tasks.GetTasks().Select(task => new
            {
                id = task.configuration.ID,
                task.progress,
                status = task.status.ToString()
            }).ToArray() : null
        });
    }

    /// <summary>Reads current authored page geometry and top raycasts without invoking callbacks.</summary>
    /// <param name="typeName">Exact frozen component type name, supplied by the independent case.</param>
    /// <returns>Actual active instances, text, button hit ownership and canvas configuration.</returns>
    public static string Page(string typeName)
    {
        var pages = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
            .Where(value => value.GetType().Name == typeName);
        var rows = pages.Select(page => new
        {
            type = page.GetType().Name,
            instance = page.GetInstanceID(),
            active = page.gameObject.activeInHierarchy,
            texts = page.GetComponentsInChildren<Text>(true).Select(text => new
            {
                text.name,
                text.text,
                active = text.gameObject.activeInHierarchy,
                text.fontSize,
                font = text.font ? text.font.name : null,
                text.resizeTextForBestFit,
                text.resizeTextMinSize,
                text.resizeTextMaxSize,
                generatedFontSize = text.cachedTextGenerator.fontSizeUsedForBestFit,
                generatedVisibleCharacters = text.cachedTextGenerator.characterCountVisible,
                generatedLines = text.cachedTextGenerator.lineCount,
                text.preferredHeight,
                text.preferredWidth,
                bounds = Bounds(text.rectTransform),
                rect = new[] { text.rectTransform.rect.width, text.rectTransform.rect.height }
            }).ToArray(),
            buttons = page.GetComponentsInChildren<Button>(true).Select(ButtonEvidence).ToArray()
        }).ToArray();

        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            width = Screen.width,
            height = Screen.height,
            pages = rows,
            scalers = UnityEngine.Object.FindObjectsOfType<CanvasScaler>(true).Select(scaler => new
            {
                scaler.name,
                active = scaler.gameObject.activeInHierarchy,
                mode = scaler.uiScaleMode.ToString(),
                matchMode = scaler.screenMatchMode.ToString(),
                reference = new[] { scaler.referenceResolution.x, scaler.referenceResolution.y },
                match = scaler.matchWidthOrHeight
            }).ToArray()
        });
    }

    /// <summary>Delivers one pointer to an actual named button at an explicit point in its rectangle.</summary>
    /// <param name="typeName">Frozen component owning the real control.</param>
    /// <param name="buttonName">Exact authored native button name.</param>
    /// <param name="x">Normalized horizontal point within the actual button.</param>
    /// <param name="y">Normalized vertical point within the actual button.</param>
    /// <returns>Actual top-raycast decision and one delivered intent; rejected intents are not retried.</returns>
    public static string Click(string typeName, string buttonName, float x, float y)
    {
        var page = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>()
            .Single(value => value.GetType().Name == typeName && value.gameObject.activeInHierarchy);
        var button = page.GetComponentsInChildren<Button>()
            .Single(value => value.name == buttonName && value.gameObject.activeInHierarchy);
        var rect = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var local = new Vector2(Mathf.Lerp(rect.rect.xMin, rect.rect.xMax, x),
            Mathf.Lerp(rect.rect.yMin, rect.rect.yMax, y));
        var point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(local));
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = point,
            button = PointerEventData.InputButton.Left
        };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        bool accepted = button.IsActive() && button.IsInteractable() && hits.Count > 0
            && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject;
        bool login = typeName == nameof(UILogin);
        string before = login ? MiniwowSessionProbe.Snapshot() : Snapshot();
        if (accepted)
        {
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        return JsonConvert.SerializeObject(new
        {
            accepted,
            typeName,
            buttonName,
            normalized = new[] { x, y },
            point = new[] { point.x, point.y },
            foremost = hits.Count > 0 ? hits[0].gameObject.name : null,
            before = JObject.Parse(before),
            after = JObject.Parse(login ? MiniwowSessionProbe.Snapshot() : Snapshot())
        });
    }

    /// <summary>Reads the real center pointer without delivering an intent.</summary>
    /// <param name="button">Existing authored native button.</param>
    /// <returns>Eligibility and top event-handler ownership.</returns>
    private static object ButtonEvidence(Button button)
    {
        var rect = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
        var hits = new List<RaycastResult>();
        if (EventSystem.current)
        {
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = point,
                button = PointerEventData.InputButton.Left
            };
            EventSystem.current.RaycastAll(pointer, hits);
        }

        bool owns = hits.Count > 0
            && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject;

        return new
        {
            button.name,
            active = button.gameObject.activeInHierarchy,
            interactable = button.IsInteractable(),
            rawInteractable = button.interactable,
            canvasGroups = button.GetComponentsInParent<CanvasGroup>(true).Select(group => new
            {
                group.name,
                active = group.gameObject.activeInHierarchy,
                group.enabled,
                group.interactable,
                group.blocksRaycasts,
                group.ignoreParentGroups,
                group.alpha
            }).ToArray(),
            point = new[] { point.x, point.y },
            bounds = Bounds(rect),
            top = hits.Count > 0 ? hits[0].gameObject.name : null,
            ownsTopRaycast = owns
        };
    }

    /// <summary>Reads the actual screen-space corners of one native rectangle.</summary>
    /// <param name="rect">Existing authored rectangle.</param>
    /// <returns>Detached screen bounds and normalized layout anchors.</returns>
    private static object Bounds(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var canvas = rect.GetComponentInParent<Canvas>();
        var camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var points = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();

        return new
        {
            minimum = new[] { points.Min(point => point.x), points.Min(point => point.y) },
            maximum = new[] { points.Max(point => point.x), points.Max(point => point.y) },
            anchorMin = new[] { rect.anchorMin.x, rect.anchorMin.y },
            anchorMax = new[] { rect.anchorMax.x, rect.anchorMax.y }
        };
    }
}
