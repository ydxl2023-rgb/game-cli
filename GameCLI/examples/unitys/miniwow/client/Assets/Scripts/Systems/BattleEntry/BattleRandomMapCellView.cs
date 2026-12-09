using System;
using UnityEngine;

/// <summary>Projects one actual discovery into the original native MapCell subtree.</summary>
public sealed class BattleRandomMapCellView : MonoBehaviour
{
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

    /// <summary>Displayed actual event identity, independent from the reusable battle definition.</summary>
    private string eventId;

    /// <summary>Parent Widget-owned event-selection intention.</summary>
    private Action<string> selected;

    /// <summary>Emits the actual displayed identity through the original raycast button.</summary>
    public void Select()
    {
        if (!string.IsNullOrEmpty(eventId))
            selected(eventId);
    }

    /// <summary>Projects the single unhandled discovery without changing its business state.</summary>
    /// <param name="current">Actual current event, or null when no discovery exists.</param>
    /// <param name="selection">Parent Widget-owned selection callback.</param>
    internal void Show(ExploreRandomEventSave current, Action<string> selection)
    {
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
            return;

        marker.anchoredPosition = new Vector2(current.x, -current.y) * units;
        foreach (var item in completed)
            item.SetActive(current.status == ExploreRandomEventStatus.Reward);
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
