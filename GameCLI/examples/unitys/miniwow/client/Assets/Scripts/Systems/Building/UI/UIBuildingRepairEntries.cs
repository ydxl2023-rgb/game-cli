using System.Collections;
using System.Collections.Generic;
using Oathx.Core;
using Oathx.Widget;
using UnityEngine;

/// <summary>Owns original unbuilt world bubbles and their five-item pre-commit flight.</summary>
[Config("Assets/Data/Widgets/Building/UIBuildingRepairEntries.prefab", WidgetLayer.background, cacheWidget: false)]
public sealed class UIBuildingRepairEntries : UIWidget<VMBuildingRepairEntries>
{
    /// <summary>Explicit original world adapter supplied by Home.</summary>
    private HomeScene scene;

    /// <summary>The four original repair operations in the same fixed order as SyncGroup.</summary>
    [SerializeField]
    private UIBuildingRepairBubble[] bubbles;

    /// <summary>Original BuyAnimIcon template using the real current source currency artwork.</summary>
    [SerializeField]
    private RectTransform coinTemplate;

    /// <summary>Existing source TipsBar animation and ownership.</summary>
    [SerializeField]
    private GrowthFeedbackMotion feedbackMotion;

    /// <summary>Actual source flight, canceled with its owning world page.</summary>
    private Coroutine flight;

    /// <summary>Exact original repair interaction whose visual completion is pending.</summary>
    private BuildingRepairRequest flightRequest;

    /// <summary>Only the original five temporary currency graphics owned by this page.</summary>
    private readonly List<RectTransform> coins = new List<RectTransform>();

    /// <summary>Whether the actual map covers world repair operations.</summary>
    private bool mapVisible;

    /// <summary>Whether an actual facility covers world repair operations.</summary>
    private bool facilityVisible;

    /// <summary>Restores the owned movement gate and refuses uncommitted work before release.</summary>
    public override void Deactive()
    {
        CancelFlight();
        scene = null;

        base.Deactive();
    }

    /// <summary>Connects all explicitly authored world operations to their actual Home scene.</summary>
    /// <param name="world">Actual scene adapter.</param>
    public void BindWorld(HomeScene world)
    {
        scene = world;
        foreach (var bubble in bubbles)
            bubble.BindWorld(world);
    }

    /// <summary>Supplies the same explicit scene adapter to the source nearby confirmation.</summary>
    /// <param name="confirmation">Actual initialized bottom confirmation.</param>
    public void BindConfirmation(UIBuildingRepairConfirm confirmation)
    {
        confirmation.BindWorld(scene);
    }

    /// <summary>Projects actual unbuilt features without opening any shop or changing business state.</summary>
    /// <param name="village">Unique progression and inventory owner.</param>
    /// <param name="tasks">Actual feature and chapter receipts.</param>
    public void Invalidate(HomeVillageEntity village, TaskCollectionEntity tasks)
    {
        if (vm.Bubbles == null)
        {
            var rows = new VList<VMBuildingRepairBubble>();
            foreach (int id in new[] { 60002, 60003, 60016, 60017 })
                rows.Add(new VMBuildingRepairBubble { buildingId = id });

            vm.Bubbles = rows;
        }

        foreach (var bubble in bubbles)
            bubble.Invalidate(village, tasks);
    }

    /// <summary>Applies actual map cover and cancels uncommitted source flights.</summary>
    /// <param name="visible">Whether the map actually covers this world.</param>
    public void ShowMap(bool visible)
    {
        mapVisible = visible;
        RefreshCover();
    }

    /// <summary>Applies actual facility cover and cancels uncommitted source flights.</summary>
    /// <param name="visible">Whether a facility actually covers this world.</param>
    public void ShowFacility(bool visible)
    {
        facilityVisible = visible;
        RefreshCover();
    }

    /// <summary>Displays the original current refusal without changing or granting any material.</summary>
    /// <param name="message">Actual localized source refusal.</param>
    public void ShowFeedback(string message)
    {
        vm.TransientFeedback = message;
        feedbackMotion.Play();
    }

    /// <summary>Starts the source quarter-second arcs only after actual original route arrival.</summary>
    /// <param name="request">Exact actual repair interaction.</param>
    /// <returns>Whether this page accepted the original pre-commit flight.</returns>
    public bool PlayFlight(BuildingRepairRequest request)
    {
        if (!scene || flight != null || flightRequest != null || !scene.CanContinueBuildingRepair())
            return false;

        flightRequest = request;
        FindBubble(request.buildingId).ShowBusy(true);
        flight = StartCoroutine(FlyCost(request, scene.GetBuildingRepairFlightStart()));

        return true;
    }

    /// <summary>Plays the original operation-bubble checkmark only after the aggregate committed construction.</summary>
    /// <param name="buildingId">Actual successful original building.</param>
    public void FinishRepair(int buildingId)
    {
        FindBubble(buildingId).FinishRepair();
    }

    /// <summary>Releases only a failed or nearby-button interaction's source operation lock.</summary>
    /// <param name="buildingId">Actual original building.</param>
    public void CancelRepair(int buildingId)
    {
        foreach (var bubble in bubbles)
        {
            if (bubble.Represents(buildingId))
                bubble.ShowBusy(false);
        }
    }

    /// <summary>Stops the original unfinished flight and releases every operation's local click lock.</summary>
    public void CancelInteraction()
    {
        CancelFlight();
        foreach (var bubble in bubbles)
            bubble.ShowBusy(false);
    }

    /// <summary>Applies one shared map/facility cover without hiding a source flight through its own input gate.</summary>
    private void RefreshCover()
    {
        bool covered = mapVisible || facilityVisible;
        foreach (var bubble in bubbles)
            bubble.ShowCovered(covered);

        if (covered)
        {
            CancelFlight();
            Send(new ReqBuildingRepairCancel());
        }
    }

    /// <summary>Finds the explicitly bound operation representing an actual original building identity.</summary>
    /// <param name="buildingId">Actual original building.</param>
    /// <returns>The matching authored operation.</returns>
    private UIBuildingRepairBubble FindBubble(int buildingId)
    {
        return System.Array.Find(bubbles, bubble => bubble.Represents(buildingId));
    }

    /// <summary>Replays BuildingPlayer.FlyItemAnim's fixed source start and original last-arrival commit point.</summary>
    /// <param name="request">Actual original cost quote.</param>
    /// <param name="startWorldPosition">Player position frozen before the movement gate and every arc.</param>
    /// <returns>The owned original presentation operation.</returns>
    private IEnumerator FlyCost(BuildingRepairRequest request, Vector3 startWorldPosition)
    {
        const float interval = .1f;
        const float duration = .25f;
        int count = (int)System.Math.Min(request.itemCount, 5);
        for (int index = 0; index < count; index++)
        {
            var coin = Instantiate(coinTemplate, coinTemplate.parent);
            coin.gameObject.SetActive(false);
            coins.Add(coin);
        }

        XPluginUtility.FireEvent(new BuildingRepairMovementChanged { request = request, enabled = false });
        float elapsed = 0;
        while (elapsed < interval * count + duration)
        {
            if (!scene || !scene.CanContinueBuildingRepair())
            {
                flight = null;
                CompleteFlight(false);

                yield break;
            }

            elapsed += Time.unscaledDeltaTime;
            for (int index = 0; index < coins.Count; index++)
            {
                float progress = (elapsed - interval * (index + 1)) / duration;
                var coin = coins[index];
                coin.gameObject.SetActive(progress >= 0 && progress < 1);
                Vector3 screen = scene.GetBuildingRepairFlightScreenPoint(request.buildingId,
                    startWorldPosition, Mathf.Clamp01(progress));
                var parent = (RectTransform)coin.parent;
                coin.anchoredPosition = new Vector2((screen.x / Screen.width - .5f) * parent.rect.width,
                    (screen.y / Screen.height - .5f) * parent.rect.height);
            }

            yield return null;
        }

        flight = null;
        CompleteFlight(true);
    }

    /// <summary>Stops the current original flight before any successful completion can commit.</summary>
    private void CancelFlight()
    {
        if (flight != null)
            StopCoroutine(flight);

        flight = null;
        CompleteFlight(false);
    }

    /// <summary>Returns movement first, then reports the source last-coin outcome to the transaction owner.</summary>
    /// <param name="succeeded">Whether the original final quarter-second arc finished.</param>
    /// <returns>Whether an actual owned visual operation was completed.</returns>
    private bool CompleteFlight(bool succeeded)
    {
        var request = flightRequest;
        if (request == null)
            return false;

        flightRequest = null;
        foreach (var coin in coins)
            Destroy(coin.gameObject);

        coins.Clear();
        XPluginUtility.FireEvent(new BuildingRepairMovementChanged { request = request, enabled = true });
        XPluginUtility.FireEvent(new BuildingRepairFlightFinished { request = request, succeeded = succeeded });

        return true;
    }
}
