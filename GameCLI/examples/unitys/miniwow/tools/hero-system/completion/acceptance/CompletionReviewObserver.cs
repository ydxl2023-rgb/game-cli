using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Detached boundary calls and real glyph pointers for independent MW-070 evidence.</summary>
public static partial class CompletionReviewObserver
{

    /// <summary>Runs the actual rule on an explicitly detached input with no village Commit.</summary>
    /// <param name="path">Frozen declared fixture with its separate provenance.</param>
    /// <param name="operation">Prepare, Multiply, Refresh, Call, Acknowledge or Query.</param>
    /// <param name="now">Isolated UTC milliseconds; never changes the system clock.</param>
    /// <param name="receipt">Permanent retry identity.</param>
    /// <param name="value">Multiplier or refresh reason.</param>
    /// <param name="diamond">Whether the supplied call uses premium currency.</param>
    /// <returns>Exact fixture before and after, plus proof that live village stayed unchanged.</returns>
    public static string RecruitOperation(string path, string operation, long now, string receipt,
        int value, bool diamond)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            throw new InvalidOperationException("Home is unavailable for detached observation.");

        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        if (!recruit)
            throw new InvalidOperationException("Recruitment is unavailable for detached observation.");

        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!tasks)
            throw new InvalidOperationException("Tasks are unavailable for detached observation.");

        string liveBefore = JsonConvert.SerializeObject(home.village.Snapshot());
        var input = ReadInput(path);
        string before = JsonConvert.SerializeObject(input);
        var step = Config.Excel.recruitStepConfig.Values
            .Single(row => (RecruitStepKind)row.Kind == RecruitStepKind.Call);
        bool accepted;
        object query = null;
        switch (operation)
        {
            case "Prepare":
                accepted = recruit.PrepareCallPool(input, step, now);
                break;
            case "Multiply":
                accepted = recruit.SetCallMultiply(input, step, value);
                break;
            case "Refresh":
                accepted = recruit.RefreshCallPool(input, step, (RecruitRefreshKind)value, receipt, now);
                break;
            case "Call":
                accepted = recruit.Call(input, step, tasks, receipt, value, diamond, now);
                break;
            case "Acknowledge":
                accepted = RecruitEntity.AcknowledgeCall(input, receipt);
                break;
            case "Query":
                var ids = RecruitEntity.GetCallCandidates(input, step);
                query = new
                {
                    candidates = ids,
                    probabilities = ids.Select(id => new
                    {
                        id,
                        probability = recruit.GetCallProbability(input, step, id)
                    }),
                    diamondCost = RecruitEntity.GetCallDiamondCost(input, input.recruit.callMultiplier)
                };
                accepted = true;
                break;
            default:
                throw new InvalidOperationException(operation);
        }

        return JsonConvert.SerializeObject(new
        {
            accepted,
            before = JObject.Parse(before),
            after = input,
            query,
            liveUnchanged = liveBefore == JsonConvert.SerializeObject(home.village.Snapshot()),
            detached = true,
            clockChanged = false,
            frame = Time.frameCount
        });
    }

    /// <summary>Runs the actual internal experience rule against a detached declared input.</summary>
    /// <param name="path">Frozen fixture.</param>
    /// <param name="hero">Actual fixture owner.</param>
    /// <param name="receipt">Unique activity source identity.</param>
    /// <param name="amount">Explicit positive experience boundary amount.</param>
    /// <returns>Before and after plus an unchanged live village.</returns>
    public static string ExperienceOperation(string path, int hero, string receipt, long amount)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            throw new InvalidOperationException("Home is unavailable for detached observation.");

        string liveBefore = JsonConvert.SerializeObject(home.village.Snapshot());
        var input = ReadInput(path);
        string before = JsonConvert.SerializeObject(input);
        var method = typeof(HeroEntity).GetMethod("GrantExperience", BindingFlags.Static | BindingFlags.NonPublic);
        bool accepted = (bool)method.Invoke(null, new object[] { input, hero, receipt, amount });

        return JsonConvert.SerializeObject(new
        {
            accepted,
            before = JObject.Parse(before),
            after = input,
            liveUnchanged = liveBefore == JsonConvert.SerializeObject(home.village.Snapshot()),
            detached = true,
            naturalExperienceClaimed = false,
            frame = Time.frameCount
        });
    }

    /// <summary>Preserves the exact Int64 boundary through the CLI's string argument contract.</summary>
    /// <param name="path">Frozen fixture path.</param>
    /// <param name="hero">Actual fixture owner.</param>
    /// <param name="receipt">Explicit isolated experience source.</param>
    /// <param name="amount">Invariant decimal Int64 input without a JSON floating conversion.</param>
    /// <returns>The same production-rule observation as the ordinary numeric bridge.</returns>
    public static string ExperienceBoundary(string path, int hero, string receipt, string amount)
    {
        return ExperienceOperation(path, hero, receipt,
            long.Parse(amount, System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>Locates actual generated linked glyphs rather than guessing a text centre.</summary>
    /// <returns>Unmodified href identities and current screen positions with raycast ownership.</returns>
    public static string Links()
    {
        var rows = new List<object>();
        foreach (var text in Object.FindObjectsOfType<HeroDescriptionText>())
        {
            var canvas = text.GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var field = typeof(HeroDescriptionText).GetField("links", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var link in (IEnumerable)field.GetValue(text))
            {
                var type = link.GetType();
                string href = (string)type.GetField("Item1").GetValue(link);
                var bounds = (List<Rect>)type.GetField("Item3").GetValue(link);
                foreach (var rect in bounds)
                {
                    var point = RectTransformUtility.WorldToScreenPoint(camera,
                        text.transform.TransformPoint(rect.center));
                    var pointer = new PointerEventData(EventSystem.current) { position = point };
                    var hits = new List<RaycastResult>();
                    EventSystem.current.RaycastAll(pointer, hits);
                    bool hit = text.TryGetLink(point, camera, out string resolved);
                    rows.Add(new
                    {
                        instance = text.GetInstanceID(),
                        text.name,
                        href,
                        point = new { point.x, point.y },
                        textBounds = Bounds(text.rectTransform),
                        resolved,
                        hit,
                        ownsRaycast = hits.Count > 0 && hits[0].gameObject == text.gameObject,
                        topHit = hits.Count == 0 ? string.Empty : hits[0].gameObject.name
                    });
                }
            }
        }

        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            width = Screen.width,
            height = Screen.height,
            rows
        });
    }

    /// <summary>Delivers a real checked pointer at one observed glyph or an explicitly chosen nonlink point.</summary>
    /// <param name="instance">Currently observed text component identity.</param>
    /// <param name="x">Actual screen x coordinate.</param>
    /// <param name="y">Actual screen y coordinate.</param>
    /// <returns>Native event delivery and original top hit.</returns>
    public static string ClickText(int instance, float x, float y)
    {
        var text = Object.FindObjectsOfType<HeroDescriptionText>().Single(item => item.GetInstanceID() == instance);

        var pointer = new PointerEventData(EventSystem.current)
        {
            position = new Vector2(x, y),
            pressPosition = new Vector2(x, y),
            button = PointerEventData.InputButton.Left,
            eligibleForClick = true
        };

        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        bool accepted = hits.Count > 0 && hits[0].gameObject == text.gameObject;
        if (accepted)
        {
            pointer.pointerPressRaycast = hits[0];
            pointer.pointerCurrentRaycast = hits[0];
            ExecuteEvents.Execute(text.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(text.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(text.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        return JsonConvert.SerializeObject(new
        {
            accepted,
            point = new { pointer.position.x, pointer.position.y },
            topHit = hits.Count == 0 ? string.Empty : hits[0].gameObject.name,
            frame = Time.frameCount
        });
    }

    /// <summary>Tests a real text point without clicking it, including mask and actual overlay ownership.</summary>
    /// <param name="instance">Observed current text identity.</param>
    /// <param name="x">Screen x coordinate.</param>
    /// <param name="y">Screen y coordinate.</param>
    /// <returns>Actual href hit and top raycast.</returns>
    public static string TextPoint(int instance, float x, float y)
    {
        var text = Object.FindObjectsOfType<HeroDescriptionText>().Single(item => item.GetInstanceID() == instance);
        var canvas = text.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var point = new Vector2(x, y);
        var pointer = new PointerEventData(EventSystem.current) { position = point };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        bool linked = text.TryGetLink(point, camera, out string href);

        return JsonConvert.SerializeObject(new
        {
            linked,
            href,
            ownsRaycast = hits.Count > 0 && hits[0].gameObject == text.gameObject,
            point = new { point.x, point.y }
        });
    }

    /// <summary>Reads a declared input without installing it or changing preferences.</summary>
    /// <param name="path">Frozen village or typed input file.</param>
    /// <returns>Detached village deserialized by the product serializer.</returns>
    private static HomeVillageSave ReadInput(string path)
    {
        var input = JObject.Parse(System.IO.File.ReadAllText(path));
        string body = input["home.homeentity.village"]?.Value<string>() ?? input.ToString();

        return JsonConvert.DeserializeObject<HomeVillageSave>(body);
    }
}
