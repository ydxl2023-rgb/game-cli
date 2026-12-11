using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Owns original sanctuary points and transient behavior bubbles, never revival results.</summary>
public sealed class HomeGraveyardWorldView : MonoBehaviour
{
    /// <summary>Original GraveyardPoint used by actual death arrivals and completion departures.</summary>
    [SerializeField]
    private Transform graveyardPoint;

    /// <summary>Original RebirthPoints children, preserved as scene references.</summary>
    [SerializeField]
    private Transform[] rebirthPoints;

    /// <summary>Actual scene-authored sanctuary model, without a fabricated replacement.</summary>
    [SerializeField]
    private GameObject buildingModel;

    /// <summary>Existing original oriented entrance/selection contract with source collider dimensions.</summary>
    [SerializeField]
    private HomeNpcSelection entrance;

    /// <summary>Original world camera used to project actual hero positions.</summary>
    [SerializeField]
    private Camera sceneCamera;

    /// <summary>Existing Home input canvas and its established scale.</summary>
    [SerializeField]
    private Canvas canvas;

    /// <summary>Native original HeroBehaviorBubble Rebirthing page.</summary>
    [SerializeField]
    private HomeGraveyardBubble bubbleTemplate;

    /// <summary>Original behavior layer visibility, separate from entrance-bubble cover.</summary>
    [SerializeField]
    private CanvasGroup presentation;

    /// <summary>Explicitly authored actual hero renderers with isolated source death materials.</summary>
    [SerializeField]
    private HomeGraveyardGhost[] ghosts;

    /// <summary>Scene-local bubbles keyed by actual owner.</summary>
    private readonly Dictionary<int, HomeGraveyardBubble> bubbles = new Dictionary<int, HomeGraveyardBubble>();

    /// <summary>Original deterministic exit-offset sequence shared by this building attachment.</summary>
    private int exitIndex;

    /// <summary>Reads the original navigation entrance used by the existing Home route adapter.</summary>
    /// <returns>Original sanctuary world point.</returns>
    public Vector3 GetNavigationPosition()
    {
        return graveyardPoint.position;
    }

    /// <summary>Reads the actual original endpoint for a dead hero's arrival.</summary>
    /// <returns>Original GraveyardPoint position.</returns>
    public Vector3 GetArrivalPosition()
    {
        return graveyardPoint.position;
    }

    /// <summary>Uses the source's real revival locations and bounded in-circle distribution.</summary>
    /// <returns>An original RebirthPoints child plus the original 1.5-world-unit offset.</returns>
    public Vector3 GetRebirthPosition()
    {
        var target = rebirthPoints[UnityEngine.Random.Range(0, rebirthPoints.Length)];
        Vector2 offset = UnityEngine.Random.insideUnitCircle * 1.5f;

        return target.position + new Vector3(offset.x, 0, offset.y);
    }

    /// <summary>Uses the source building entrance offsets when a completed hero reselects its action.</summary>
    /// <returns>Original GraveyardPoint plus the existing fifteen-position entrance spread.</returns>
    public Vector3 GetExitPosition()
    {
        int index = exitIndex++ % 15;

        return graveyardPoint.position + new Vector3((index % 3 - 2) * .3f
            + UnityEngine.Random.Range(-.1f, .1f), 0,
            index / 3 * .4f + UnityEngine.Random.Range(-.2f, .2f));
    }

    /// <summary>Projects actual construction from the unique Building collection.</summary>
    /// <param name="village">Current committed village projection.</param>
    public void ShowBuilding(HomeVillageEntity village)
    {
        buildingModel.SetActive(village.buildings.Level(60005) > 0);
        if (ghosts != null)
            foreach (var ghost in ghosts)
                ghost.Invalidate(village);
    }

    /// <summary>Preserves the original behavior layer while sanctuary presentation hides entrance bubbles.</summary>
    /// <param name="visible">Whether the current authoritative facility presentation permits behavior feedback.</param>
    public void SetFeedbackVisible(bool visible)
    {
        if (presentation)
            presentation.alpha = visible ? 1 : 0;
    }

    /// <summary>Projects the original entrance into the existing screen coordinate system.</summary>
    /// <returns>Screen point with the original world depth.</returns>
    public Vector3 GetEntryScreenPoint()
    {
        return sceneCamera.WorldToScreenPoint(entrance.GetEntryPosition());
    }

    /// <summary>Uses the existing original oriented-volume contract for actual player proximity.</summary>
    /// <param name="position">Actual player feet.</param>
    /// <param name="radius">Original player agent radius.</param>
    /// <param name="height">Original player agent height.</param>
    /// <param name="input">Whether the actual Home currently accepts input.</param>
    /// <returns>Whether the player overlaps the original source entrance volume.</returns>
    public bool IsEntryNearby(Vector3 position, float radius, float height, bool input)
    {
        entrance.Refresh(position, radius, height, input);

        return entrance.IsNearby(position, radius, height);
    }

    /// <summary>Displays the original progress bubble only for a genuinely running revival.</summary>
    /// <param name="visit">Actual detached visit.</param>
    /// <param name="position">Existing actor's actual world feet.</param>
    public void Present(GraveyardVisitSave visit, Vector3 position)
    {
        if (visit.phase != GraveyardVisitPhase.Reviving)
        {
            Remove(visit.heroId);

            return;
        }

        if (!bubbles.TryGetValue(visit.heroId, out var bubble))
        {
            bubble = Instantiate(bubbleTemplate, transform, false);
            bubble.gameObject.SetActive(true);
            bubbles.Add(visit.heroId, bubble);
        }

        Vector3 screen = sceneCamera.WorldToScreenPoint(position + Vector3.up * 2.5f);
        RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)transform, screen,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var world);
        bubble.transform.position = world;
        bubble.Invalidate(visit, DateTime.UtcNow.Ticks);
    }

    /// <summary>Releases one transient bubble without changing death or its completion receipt.</summary>
    /// <param name="heroId">Actual visit owner.</param>
    public void Remove(int heroId)
    {
        if (!bubbles.TryGetValue(heroId, out var bubble))
            return;

        Destroy(bubble.gameObject);
        bubbles.Remove(heroId);
    }

    /// <summary>Releases original bubbles whose visits no longer belong to the current attachment.</summary>
    /// <param name="heroIds">Current actual sanctuary visitors.</param>
    public void Retain(int[] heroIds)
    {
        foreach (int heroId in bubbles.Keys.ToArray())
            if (!heroIds.Contains(heroId))
                Remove(heroId);
    }

    /// <summary>Releases every transient visual before the actual Home scene is destroyed.</summary>
    public void Clear()
    {
        foreach (int heroId in bubbles.Keys.ToArray())
            Remove(heroId);

        if (ghosts != null)
            foreach (var ghost in ghosts)
                ghost.Clear();
    }

    /// <summary>Releases scene-local visuals when their existing world canvas is disabled.</summary>
    private void OnDisable()
    {
        Clear();
    }
}
