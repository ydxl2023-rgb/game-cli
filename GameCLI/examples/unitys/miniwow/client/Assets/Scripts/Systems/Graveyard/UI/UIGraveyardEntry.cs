using Oathx.Widget;
using UnityEngine;

/// <summary>Projects the original floating entrance through the existing scene and Widget ownership.</summary>
[Config("Assets/Data/Widgets/Graveyard/UIGraveyardEntry.prefab", WidgetLayer.background, cacheWidget: false)]
[DefaultExecutionOrder(55)]
public sealed class UIGraveyardEntry : UIWidget<VMGraveyardEntry>
{
    /// <summary>Original floating entry rectangle bound by native authoring.</summary>
    [SerializeField]
    private RectTransform bubble;

    /// <summary>Existing actual Home scene supplied by its runtime.</summary>
    private HomeScene scene;

    /// <summary>Current authoritative Home entity used only to project actual player position.</summary>
    private HomeEntity home;

    /// <summary>Actual feature qualification from the current strong entity refresh.</summary>
    private bool available;

    /// <summary>Actual committed first-construction state.</summary>
    private bool built;

    /// <summary>Last downward displacement of the complete plaque and its stretched button.</summary>
    private float activityOffset;

    /// <summary>Leftward clearance of the same plaque from the right-hand function buttons.</summary>
    private float functionOffset;

    /// <summary>Releases scene and entity aliases when the actual Widget model is detached.</summary>
    /// <param name="value">Current model being released.</param>
    public override void Unref(VM value)
    {
        if (!vm || !ReferenceEquals(vm, value))
            return;

        activityOffset = 0;
        functionOffset = 0;
        scene = null;
        home = null;

        base.Unref(value);
    }

    /// <summary>Supplies the existing world projection without discovering scene references.</summary>
    /// <param name="value">Current ready Home scene.</param>
    public void BindWorld(HomeScene value)
    {
        scene = value;
    }

    /// <summary>Projects only current actual building state and its original cost.</summary>
    /// <param name="graveyard">Actual sanctuary identity owner.</param>
    /// <param name="current">Existing Home and hero owner.</param>
    /// <param name="tasks">Actual feature prerequisites.</param>
    public void Invalidate(GraveyardEntity graveyard, HomeEntity current, TaskCollectionEntity tasks)
    {
        if (!vm)
            return;

        home = current;
        available = current.village.buildings.IsAvailable(graveyard.buildingId, tasks);
        built = current.village.buildings.Level(graveyard.buildingId) > 0;
        vm.BuiltVisible = built;
        vm.RepairVisible = !built;
        var costs = current.village.buildings.GetRepairCosts(graveyard.buildingId);
        vm.Cost = costs.Length == 0 ? string.Empty : costs[0].Amount.ToString();
    }

    /// <summary>Routes original construction and entry clicks through the existing registered Home request.</summary>
    /// <returns>Whether the original entrance bindings were installed.</returns>
    protected override bool Bind()
    {
        vm.EnterClick = button => Send(new ReqHomeResidentVisit { buildingId = 60005 });
        vm.RepairClick = button => Send(new ReqHomeResidentVisit { buildingId = 60005 });

        return true;
    }

    /// <summary>Tracks the actual original anchor and oriented player-volume proximity.</summary>
    private void LateUpdate()
    {
        if (!vm || !scene || !home)
            return;

        var view = scene.GetGraveyardView();
        if (!view)
            return;

        Vector3 screen = view.GetEntryScreenPoint();
        bool input = scene.AcceptsInput();
        bool nearby = scene.IsPlayerAtGraveyard();
        var root = (RectTransform)transform;
        bubble.anchoredPosition = new Vector2((screen.x / Screen.width - .5f) * root.rect.width,
            (screen.y / Screen.height - .5f) * root.rect.height);
        // RepairClick stretches across EntryVisible. Keep the hit area and the price together.
        bool visible = available && input && screen.z > 0 && (!built || nearby)
            && scene.PlaceBuildingRepair(bubble, bubble);
        vm.EntryVisible = visible;
        if (visible && !built && UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
        {
            Vector2 min = bubble.TransformPoint(bubble.rect.min);
            Vector2 max = bubble.TransformPoint(bubble.rect.max);
            var bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            // Only constrain an intersecting world projection. A departed marker must stay off screen.
            var area = hud.RepairArea();
            bounds.x = Mathf.Clamp(bounds.x, area.xMin, area.xMax - bounds.width);
            bounds.y = Mathf.Clamp(bounds.y, area.yMin, area.yMax - bounds.height);
            activityOffset = Mathf.Clamp(Mathf.MoveTowards(activityOffset, 0,
                bounds.height * Time.unscaledDeltaTime / .2f), hud.ActivityClearance(bounds), bounds.yMin - area.yMin);
            bounds.y -= activityOffset;
            functionOffset = Mathf.Clamp(Mathf.MoveTowards(functionOffset, 0,
                bounds.width * Time.unscaledDeltaTime / .2f), hud.FunctionClearance(bounds), bounds.xMin - area.xMin);
            bounds.x -= functionOffset;
            bubble.position += (Vector3)(bounds.min - min);
        }
        else
        {
            activityOffset = 0;
            functionOffset = 0;
        }
    }
}
