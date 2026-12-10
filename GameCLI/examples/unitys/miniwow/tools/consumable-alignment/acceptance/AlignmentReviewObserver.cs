using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Observes live recipe-list alignment and delivers bounded native pointer drags.</summary>
public static class AlignmentReviewObserver
{
    /// <summary>Completed finite pointer gesture evidence.</summary>
    private static string dragResult = "null";

    /// <summary>Schedules two lightweight native clicks after ordinary stable rendered frames.</summary>
    /// <param name="path">External Library evidence file.</param>
    /// <returns>Whether the external finite observation was scheduled, not whether it committed.</returns>
    public static bool StartHospitalPairClose(string path)
    {
        XCoroutine.Run(LightPair(path));

        return true;
    }

    /// <summary>Reads only the four actual inventories needed for these two real transactions.</summary>
    private static JObject PairItems()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();

        return JObject.FromObject(new Dictionary<string, long>
        {
            ["77001"] = home.village.Count(77001), ["77002"] = home.village.Count(77002),
            ["77101"] = home.village.Count(77101), ["77102"] = home.village.Count(77102)
        });
    }

    /// <summary>Uses the real bound cell and foremost pointer handler without invoking its VM delegate.</summary>
    private static JObject TapMaterial(int productId)
    {
        var page = UnityEngine.Object.FindObjectOfType<UIHospital>();
        var model = page.vm.Materials.Find(value => value.productId == productId);
        var cell = page.GetComponentsInChildren<UIHospitalItem>().Single(value => ReferenceEquals(value.vm, model));
        var button = cell.GetComponentsInChildren<Button>().Single();
        var evidence = JObject.FromObject(Pointer(button));
        bool accepted = evidence.Value<bool>("active") && evidence.Value<bool>("interactable")
            && evidence.Value<bool>("ownsTopRaycast");
        if (accepted)
        {
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = new Vector2(evidence["point"][0].Value<float>(), evidence["point"][1].Value<float>()),
                button = PointerEventData.InputButton.Left
            };

            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        return JObject.FromObject(new { productId, accepted, evidence });
    }

    /// <summary>Lets existing rendering settle, then records a small same-frame real transaction pair.</summary>
    private static IEnumerator LightPair(string path)
    {
        int stable = 0;
        int waited = 0;
        while (stable < 4 && waited < 180)
        {
            yield return null;
            waited++;
            stable = Time.unscaledDeltaTime < .05f ? stable + 1 : 0;
        }
        if (stable < 4)
            throw new InvalidOperationException("Native rendering did not reach four ordinary stable frames.");

        int frame = Time.frameCount;
        float delta = Time.unscaledDeltaTime;
        var before = PairItems();
        double began = Time.realtimeSinceStartupAsDouble;
        var first = TapMaterial(77101);
        var second = TapMaterial(77102);
        var record = new JObject
        {
            ["lightweightRealNativePair"] = true,
            ["stableFramesBeforePair"] = stable,
            ["waitedFrames"] = waited,
            ["frame"] = frame,
            ["deltaTimeAtCommit"] = delta,
            ["pairElapsedSeconds"] = Time.realtimeSinceStartupAsDouble - began,
            ["beforeItems"] = before,
            ["afterItems"] = PairItems(),
            ["firstPointer"] = first,
            ["secondPointer"] = second,
            ["flightsAtCommit"] = JArray.FromObject(FlightPositions()),
            ["retained"] = JArray.Parse(HospitalReviewObserver.RetainWidgetBindings())
        };

        yield return CloseHospitalPair(path, record);
    }

    /// <summary>Reads the real independent flight instances and their current original sprite binding.</summary>
    private static object[] FlightPositions()
    {
        var page = UnityEngine.Object.FindObjectOfType<UIHospital>();
        var target = (RectTransform)typeof(UIHospital).GetField("productionTarget",
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(page);

        return UnityEngine.Object.FindObjectsOfType<UIHospitalMaterialFlight>()
            .Where(flight => flight.vm).Select(flight =>
            {
                var material = page.vm.Materials.Find(value => value.Icon == flight.vm.Icon);
                Vector3 origin = material.sourcePosition;
                Vector3 direction = target.position - origin;
                Vector3 displacement = flight.transform.position - origin;
                float fraction = Vector3.Dot(displacement, direction) / direction.sqrMagnitude;

                return new
                {
                    instance = flight.GetInstanceID(), flight.vm.Icon, material.productId,
                    origin = new[] { origin.x, origin.y, origin.z },
                    target = new[] { target.position.x, target.position.y, target.position.z },
                    position = new[] { flight.transform.position.x, flight.transform.position.y,
                        flight.transform.position.z }, bounds = Rectangle((RectTransform)flight.transform),
                    alongOriginalTrajectory = fraction,
                    distanceFromOriginalTrajectory = Vector3.Distance(displacement, direction * fraction)
                };
            }).Cast<object>().ToArray();
    }

    /// <summary>Lets both original flights render briefly, then uses the real visible close button.</summary>
    private static IEnumerator CloseHospitalPair(string path, JObject record)
    {
        double began = Time.realtimeSinceStartupAsDouble;
        var frames = new JArray();
        while (Time.realtimeSinceStartupAsDouble - began < .2)
        {
            frames.Add(JObject.FromObject(new { frame = Time.frameCount, delta = Time.unscaledDeltaTime }));
            yield return null;
        }

        record["renderedFrameDeltas"] = frames;
        record["frameBeforeClose"] = Time.frameCount;
        record["elapsedBeforeClose"] = Time.realtimeSinceStartupAsDouble - began;
        record["flightsBeforeClose"] = JArray.FromObject(FlightPositions());
        record["close"] = JObject.Parse(HospitalReviewObserver.ClickPage("UIHospital", "CloseClick"));
        record["bindingsAfterClose"] = JArray.Parse(HospitalReviewObserver.ReadRetainedWidgetBindings());
        record["afterClose"] = JObject.Parse(HospitalReviewObserver.Snapshot());
        File.WriteAllText(path, record.ToString());
    }

    /// <summary>Reads actual cards and both native layout groups without changing the page.</summary>
    /// <param name="system">The actual Inn or Hospital page.</param>
    /// <returns>Screen-space rectangles, layout policies and active bound identities.</returns>
    public static string Geometry(string system)
    {
        var page = Page(system);
        var lists = page.GetComponentsInChildren<ScrollRect>(true)
            .Where(scroll => scroll.name == "Products" || scroll.name == "Materials")
            .Select(scroll => new
            {
                scroll.name,
                viewport = Rectangle(scroll.viewport),
                content = Rectangle(scroll.content),
                contentInstance = scroll.content.GetInstanceID(),
                scroll.horizontal,
                scroll.vertical,
                scroll.horizontalNormalizedPosition,
                viewportLayout = Layout(scroll.viewport.GetComponent<HorizontalLayoutGroup>()),
                contentLayout = Layout(scroll.content.GetComponent<HorizontalLayoutGroup>()),
                contentSizeFitter = scroll.content.GetComponent<ContentSizeFitter>() != null,
                templates = scroll.viewport.Cast<Transform>()
                    .Where(child => child.GetComponent<UIInnItem>() || child.GetComponent<UIHospitalItem>())
                    .Select(child => new
                    {
                        child.name,
                        active = child.gameObject.activeInHierarchy,
                        parent = child.parent.name,
                        ignoreLayout = child.GetComponent<LayoutElement>()
                            && child.GetComponent<LayoutElement>().ignoreLayout
                    }).ToArray(),
                cards = Cards(system, scroll).Select(cell => new
                {
                    productId = Identity(cell),
                    instance = cell.GetInstanceID(),
                    bounds = Rectangle((RectTransform)cell.transform),
                    sourcePosition = Source(cell),
                    button = Pointer(cell.GetComponentsInChildren<Button>(true).Single()),
                    texts = cell.GetComponentsInChildren<Text>(true).Select(text => new
                    {
                        text.name, text.text, active = text.gameObject.activeInHierarchy,
                        bounds = Rectangle(text.rectTransform)
                    }).ToArray(),
                    images = cell.GetComponentsInChildren<Image>(true).Select(image => new
                    {
                        image.name, image.enabled, active = image.gameObject.activeInHierarchy,
                        image.canvasRenderer.cull,
                        sprite = image.sprite ? image.sprite.name : null,
                        bounds = Rectangle(image.rectTransform)
                    }).ToArray()
                }).ToArray()
            }).ToArray();

        return JsonConvert.SerializeObject(new
        {
            system, frame = Time.frameCount, width = Screen.width, height = Screen.height, lists
        });
    }

    /// <summary>Finds one current bound button and records its top raycast.</summary>
    /// <param name="system">Inn or Hospital.</param>
    /// <param name="productId">Stable configured recipe identity.</param>
    /// <param name="material">Whether this is the raw-material list.</param>
    /// <returns>The actual button evidence.</returns>
    public static string Recipe(string system, int productId, bool material)
    {
        var scroll = Page(system).GetComponentsInChildren<ScrollRect>(true)
            .Single(value => value.name == (material ? "Materials" : "Products"));
        var cell = Cards(system, scroll).Single(value => Identity(value) == productId);

        return JsonConvert.SerializeObject(Pointer(cell.GetComponentsInChildren<Button>(true).Single()));
    }

    /// <summary>Begins one physical pointer drag on a real current list.</summary>
    /// <param name="system">Inn or Hospital.</param>
    /// <param name="listName">Existing Products or Materials ScrollRect.</param>
    /// <param name="forward">Whether to move toward the final card.</param>
    /// <returns>Whether the actual foremost handler accepted this native gesture.</returns>
    public static bool Scroll(string system, string listName, bool forward)
    {
        var scroll = Page(system).GetComponentsInChildren<ScrollRect>(true)
            .Single(value => value.name == listName);
        float[] bounds = Rectangle(scroll.viewport);
        var start = new Vector2(Mathf.Lerp(bounds[0], bounds[2], forward ? .8f : .2f),
            Mathf.Lerp(bounds[1], bounds[3], .5f));
        var end = start + Vector2.right * (bounds[2] - bounds[0]) * (forward ? -.6f : .6f);
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = start, pressPosition = start, pointerId = -1,
            button = PointerEventData.InputButton.Left, eligibleForClick = false
        };

        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count == 0 || ExecuteEvents.GetEventHandler<IDragHandler>(hits[0].gameObject) != scroll.gameObject)
            return false;

        pointer.pointerPressRaycast = hits[0];
        pointer.pointerCurrentRaycast = hits[0];
        pointer.pointerDrag = scroll.gameObject;
        var pressed = ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(scroll.gameObject, pointer, ExecuteEvents.initializePotentialDrag);
        ExecuteEvents.Execute(scroll.gameObject, pointer, ExecuteEvents.beginDragHandler);
        pointer.dragging = true;
        dragResult = "null";
        XCoroutine.Run(Drag(scroll, pointer, pressed, start, end));

        return true;
    }

    /// <summary>Reads the latest finite pointer gesture result.</summary>
    /// <returns>Actual frame and normalized-position observations.</returns>
    public static string ScrollResult()
    {
        return dragResult;
    }

    /// <summary>Moves the actual pointer over rendered frames without writing layout or scroll positions.</summary>
    private static IEnumerator Drag(ScrollRect scroll, PointerEventData pointer, GameObject pressed,
        Vector2 start, Vector2 end)
    {
        double began = Time.realtimeSinceStartupAsDouble;
        int first = Time.frameCount;
        float before = scroll.horizontalNormalizedPosition;
        while (scroll && Time.realtimeSinceStartupAsDouble - began < .4)
        {
            Vector2 next = Vector2.Lerp(start, end, (float)(Time.realtimeSinceStartupAsDouble - began) / .4f);
            pointer.delta = next - pointer.position;
            pointer.position = next;
            ExecuteEvents.Execute(scroll.gameObject, pointer, ExecuteEvents.dragHandler);
            yield return null;
        }
        pointer.delta = end - pointer.position;
        pointer.position = end;
        ExecuteEvents.Execute(scroll.gameObject, pointer, ExecuteEvents.dragHandler);
        ExecuteEvents.Execute(scroll.gameObject, pointer, ExecuteEvents.endDragHandler);
        if (pressed)
            ExecuteEvents.Execute(pressed, pointer, ExecuteEvents.pointerUpHandler);

        dragResult = JsonConvert.SerializeObject(new
        {
            firstFrame = first, finalFrame = Time.frameCount, before,
            after = scroll.horizontalNormalizedPosition,
            elapsed = Time.realtimeSinceStartupAsDouble - began,
            kind = "actual native pointer drag; no content or normalized-position writes"
        });
    }

    /// <summary>Finds the current real page by its actual Widget type.</summary>
    private static Component Page(string system)
    {
        if (system == "Inn")
            return UnityEngine.Object.FindObjectOfType<UIInn>();
        if (system == "Hospital")
            return UnityEngine.Object.FindObjectOfType<UIHospital>();

        throw new ArgumentOutOfRangeException(nameof(system));
    }

    /// <summary>Enumerates only active bound cloned cards under the actual content root.</summary>
    private static IEnumerable<Component> Cards(string system, ScrollRect scroll)
    {
        if (system == "Inn")
            return scroll.content.GetComponentsInChildren<UIInnItem>().Where(cell => cell.vm).Cast<Component>();

        return scroll.content.GetComponentsInChildren<UIHospitalItem>().Where(cell => cell.vm).Cast<Component>();
    }

    /// <summary>Reads the current stable product identity without invoking business code.</summary>
    private static int Identity(Component cell)
    {
        if (cell is UIInnItem inn)
            return inn.vm.productId;

        return ((UIHospitalItem)cell).vm.productId;
    }

    /// <summary>Reads the VM's real source position used by existing production feedback.</summary>
    private static float[] Source(Component cell)
    {
        Vector3 value = cell is UIInnItem inn ? inn.vm.sourcePosition : ((UIHospitalItem)cell).vm.sourcePosition;

        return new[] { value.x, value.y, value.z };
    }

    /// <summary>Reads layout policies instead of forcing or rebuilding them.</summary>
    private static object Layout(HorizontalLayoutGroup group)
    {
        if (!group)
            return null;

        return new
        {
            group.enabled, alignment = group.childAlignment.ToString(), group.spacing,
            group.childControlWidth, group.childControlHeight,
            group.childForceExpandWidth, group.childForceExpandHeight,
            padding = new[] { group.padding.left, group.padding.right, group.padding.top, group.padding.bottom }
        };
    }

    /// <summary>Reads physical rectangle bounds using the existing parent canvas camera.</summary>
    private static float[] Rectangle(RectTransform rectangle)
    {
        var canvas = rectangle.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var corners = new Vector3[4];
        rectangle.GetWorldCorners(corners);
        var points = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();

        return new[] { points.Min(point => point.x), points.Min(point => point.y),
            points.Max(point => point.x), points.Max(point => point.y) };
    }

    /// <summary>Reads active state and exact foremost click ownership at the real button center.</summary>
    private static object Pointer(Button button)
    {
        float[] bounds = Rectangle((RectTransform)button.transform);
        var point = new Vector2((bounds[0] + bounds[2]) / 2, (bounds[1] + bounds[3]) / 2);
        var pointer = new PointerEventData(EventSystem.current) { position = point };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);

        return new
        {
            active = button.gameObject.activeInHierarchy, interactable = button.IsInteractable(), bounds,
            point = new[] { point.x, point.y },
            ownsTopRaycast = hits.Count > 0
                && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject,
            top = hits.Count > 0 ? hits[0].gameObject.name : null
        };
    }
}
