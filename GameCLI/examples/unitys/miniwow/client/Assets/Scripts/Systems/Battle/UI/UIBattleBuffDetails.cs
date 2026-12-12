using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects the original read-only state list for one current character attribute component.</summary>
[Config("Assets/Data/Widgets/Battle/UIBattleBuffDetails.prefab", WidgetLayer.topmost, cacheWidget: false)]
public sealed class UIBattleBuffDetails : UIWidget<VMBattleBuffDetails>
{
    /// <summary>Original detail group whose position is clamped within the current viewport.</summary>
    [SerializeField]
    private RectTransform group;

    /// <summary>Actual attribute component whose visible states this popup follows.</summary>
    private BattleHealthIndicator owner;

    /// <summary>Releases list rows through their existing native synchronizer.</summary>
    /// <param name="model">Model being unbound.</param>
    public override void Unref(VM model)
    {
        if (vm && ReferenceEquals(vm, model) && vm.Rows != null)
            while (vm.Rows.Count > 0)
                vm.Rows.RemoveAt(vm.Rows.Count - 1);

        owner = null;

        base.Unref(model);
    }

    /// <summary>Reprojects current source-visible states without changing battle authority.</summary>
    /// <param name="source">Actual visible character component.</param>
    /// <param name="states">ShowId-deduplicated original state snapshots.</param>
    public void Invalidate(BattleHealthIndicator source, FightBuffChange[] states)
    {
        if (!vm)
            return;

        owner = source;
        var ordered = states.OrderBy(state => state.presentation.sort).ToArray();
        for (int index = 0; index < ordered.Length; index++)
        {
            var state = ordered[index];
            var row = index < vm.Rows.Count ? vm.Rows[index] : new VMBattleBuffRow();
            row.Icon = state.presentation.iconPath;
            row.Label = state.presentation.label;
            if (index == vm.Rows.Count)
                vm.Rows.Add(row);
        }

        while (vm.Rows.Count > ordered.Length)
            vm.Rows.RemoveAt(vm.Rows.Count - 1);
    }

    /// <summary>Tests the real component ownership before a state update or hide notification.</summary>
    /// <param name="source">Character component issuing the display notification.</param>
    /// <returns>Whether this popup belongs to that component.</returns>
    public bool IsFor(BattleHealthIndicator source)
    {
        return ReferenceEquals(owner, source);
    }

    /// <summary>Ports the source anchor and viewport clamping after the current list has laid out.</summary>
    /// <param name="worldPosition">Original attribute-local offset projected into the UI canvas.</param>
    public void Place(Vector3 worldPosition)
    {
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(group);
        var root = (RectTransform)transform;
        Vector3 local = root.InverseTransformPoint(worldPosition);
        float width = group.rect.width;
        float height = group.rect.height;
        local.x = Mathf.Clamp(local.x, root.rect.xMin, Mathf.Max(root.rect.xMin, root.rect.xMax - width));
        local.y = Mathf.Clamp(local.y, Mathf.Min(root.rect.yMax, root.rect.yMin + height), root.rect.yMax);
        group.position = root.TransformPoint(local);
    }

    /// <summary>Binds the source outside-click close and the existing dynamic row synchronizer once.</summary>
    /// <returns>Whether this view accepted its bindings.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = OnClose;
        vm.Rows = new VList<VMBattleBuffRow>();

        return true;
    }

    /// <summary>Closes only this read-only popup without emitting a gameplay operation.</summary>
    /// <param name="button">Original outside-click backing.</param>
    /// <returns>Whether the display close was accepted.</returns>
    private bool OnClose(Button button)
    {
        System.Type[] widgets = new System.Type[] {
            typeof(UIBattleBuffDetails)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);

        return true;
    }
}
