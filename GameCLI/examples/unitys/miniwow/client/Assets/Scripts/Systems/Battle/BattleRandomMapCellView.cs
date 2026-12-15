using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects one actual discovery into the original native MapCell subtree.</summary>
public sealed class BattleRandomMapCellView : MonoBehaviour
{
    /// <summary>Original clickable MapCell child carrying the displayed battle key.</summary>
    [SerializeField]
    private TaskGuideTarget eventGuide;

    /// <summary>Recovered native entrance and repeating idle animation clips.</summary>
    [SerializeField]
    private Animation motion;

    /// <summary>Elapsed native presentation time since the actual event identity changed.</summary>
    private float elapsed;

    /// <summary>Whether the native half-second idle handoff has run for this instance.</summary>
    private bool idleStarted;

    /// <summary>Original map-cell transform positioned in source map coordinates.</summary>
    [SerializeField]
    private RectTransform marker;

    /// <summary>Original completed-event check decorations.</summary>
    [SerializeField]
    private GameObject[] completed;

    /// <summary>Source-pixel to authored canvas-unit conversion.</summary>
    [SerializeField]
    private float units;

    /// <summary>Exact configured icon paths paired with the original imported discovery artwork.</summary>
    [SerializeField]
    private string[] iconPaths;

    /// <summary>Exact original icons paired with their configured paths, independent from rarity.</summary>
    [SerializeField]
    private Sprite[] eventIcons;

    /// <summary>Original colored marker sprites indexed by the quality controller.</summary>
    [SerializeField]
    private Sprite[] qualityMarkers;

    /// <summary>Original event icon kept on its existing animated transform.</summary>
    [SerializeField]
    private Image icon;

    /// <summary>Original marker kept on the existing animation path.</summary>
    [SerializeField]
    private Image qualityMarker;

    /// <summary>Displayed actual event identity, independent from the reusable battle definition.</summary>
    private string eventId;

    /// <summary>Unmodified original event position before short-screen adaptation.</summary>
    private Vector2 sourcePosition;

    /// <summary>Parent Widget-owned event-selection intention.</summary>
    private Action<string> selected;

    /// <summary>Emits the actual displayed identity through the original raycast button.</summary>
    public void Select()
    {
        if (!string.IsNullOrEmpty(eventId))
            selected(eventId);
    }

    /// <summary>Projects one unhandled discovery without changing its business state.</summary>
    /// <param name="current">Actual current event, or null when no discovery exists.</param>
    /// <param name="selection">Parent Widget-owned selection callback.</param>
    /// <param name="mounted">Battle keys already shown by earlier siblings in this refresh.</param>
    /// <returns>Whether an actual discovery was projected into the original cell.</returns>
    internal bool Show(ExploreRandomEventSave current, Action<string> selection, HashSet<int> mounted)
    {
        if (current == null || eventId != current.eventId)
            eventGuide.BindKey(string.Empty);

        gameObject.SetActive(current != null);
        if (current != null && eventId != current.eventId)
        {
            elapsed = 0;
            idleStarted = false;
            motion.Play(BattleMapCellAnimationNames.entrance, PlayMode.StopAll);
        }
        eventId = current?.eventId;
        selected = selection;
        if (current == null)
            return false;

        var definition = Config.Excel.exploreRandomEventConfig[current.defId];
        eventGuide.BindKey(mounted.Add(definition.BattleID)
            ? $"Level/ExploreMapPage/BossLayer/{definition.BattleID}/Button" : string.Empty);
        int quality = definition.Quality;
        icon.sprite = eventIcons[Array.IndexOf(iconPaths, definition.IconPath)];
        qualityMarker.sprite = qualityMarkers[quality];
        sourcePosition = new Vector2(current.x, -current.y) * units;
        marker.anchoredPosition = sourcePosition;
        foreach (var item in completed)
            item.SetActive(current.status == ExploreRandomEventStatus.Reward);

        return true;
    }

    /// <summary>Measures a map control in the same unrotated canvas as the landscape.</summary>
    /// <param name="view">Map container or clickable control.</param>
    /// <returns>World edges after canvas scaling.</returns>
    internal static Rect WorldBounds(RectTransform view)
    {
        Vector2 min = view.TransformPoint(view.rect.min);
        Vector2 max = view.TransformPoint(view.rect.max);

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    /// <summary>Restores the discovery point, then finds the nearest free button position above the landscape.</summary>
    /// <param name="bounds">Visible map above the foreground.</param>
    /// <param name="occupied">Previously placed map buttons in world coordinates.</param>
    internal void Place(Rect bounds, List<Rect> occupied)
    {
        if (!isActiveAndEnabled || string.IsNullOrEmpty(eventId))
            return;

        marker.anchoredPosition = sourcePosition;
        var face = WorldBounds((RectTransform)eventGuide.transform);
        var origin = face.position;
        face.x = Mathf.Clamp(face.x, bounds.xMin, bounds.xMax - face.width);
        face.y = Mathf.Clamp(face.y, bounds.yMin, bounds.yMax - face.height);
        var best = face;
        float distance = float.PositiveInfinity;

        // Each nearest free coordinate is either the requested one or touches an occupied edge.
        int count = occupied.Count * 2;
        for (int x = 0; x <= count && distance > 0; x++)
        {
            var candidate = face;
            if (x > 0)
            {
                var other = occupied[(x - 1) / 2];
                candidate.x = x % 2 == 1 ? other.xMin - face.width : other.xMax;
            }
            if (candidate.xMin < bounds.xMin || candidate.xMax > bounds.xMax)
                continue;

            for (int y = 0; y <= count; y++)
            {
                candidate.y = face.y;
                if (y > 0)
                {
                    var other = occupied[(y - 1) / 2];
                    candidate.y = y % 2 == 1 ? other.yMin - face.height : other.yMax;
                }
                float delta = (candidate.position - face.position).sqrMagnitude;
                if (delta >= distance || candidate.yMin < bounds.yMin || candidate.yMax > bounds.yMax)
                    continue;

                bool free = true;
                foreach (var other in occupied)
                    if (candidate.Overlaps(other))
                    {
                        free = false;
                        break;
                    }
                if (!free)
                    continue;

                best = candidate;
                distance = delta;
                if (distance == 0)
                    break;
            }
        }

        marker.position += (Vector3)(best.position - origin);
        occupied.Add(best);
    }

    /// <summary>Hands the original entrance to its looping icon movement at the native delay.</summary>
    private void Update()
    {
        if (idleStarted)
            return;

        elapsed += Time.deltaTime;
        if (elapsed < .5f)
            return;

        idleStarted = true;
        motion.Play(BattleMapCellAnimationNames.idle, PlayMode.StopSameLayer);
    }

    /// <summary>Stops clips owned by the hidden map instance.</summary>
    private void OnDisable()
    {
        motion.Stop();
        eventId = null;
    }

}
