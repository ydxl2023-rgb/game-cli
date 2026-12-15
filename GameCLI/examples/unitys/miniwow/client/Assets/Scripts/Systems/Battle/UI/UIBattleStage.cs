using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Submits original fixed-boss row intentions using the displayed configuration identity.</summary>
public sealed class UIBattleStage : UIWidget<VMBattleStage>
{
    /// <summary>Native selection button on this row, independent of its separate item preview.</summary>
    [SerializeField]
    private TaskGuideTarget selectGuide;

    /// <summary>Latest-stage background below the original new marker.</summary>
    [SerializeField]
    private Image latestBacking;

    /// <summary>Original row label shared between selected, available and dim states.</summary>
    [SerializeField]
    private Text stageTitle;

    /// <summary>Edge contrast for the dark completed and locked plates.</summary>
    [SerializeField]
    private Outline titleOutline;

    /// <summary>Retires the guide when a removed row is awaiting deferred destruction.</summary>
    /// <param name="refVM">List element being detached.</param>
    public override void Unref(VM refVM)
    {
        if (vm && ReferenceEquals(vm, refVM))
            selectGuide.BindKey(string.Empty);

        base.Unref(refVM);
    }

    /// <summary>Binds this reusable row without retaining a source list index.</summary>
    /// <returns>Whether the row accepted its view model.</returns>
    protected override bool Bind()
    {
        if (!vm)
            return false;

        var stage = Config.Excel.battleEntryConfig[vm.stageId];
        int index = Config.Excel.exploreAreaConfig[stage.AreaID].BossIDs.IndexOf(stage.ID);
        selectGuide.BindKey(index >= 0 ? $"Level/BossListPage/List/{index}" : string.Empty);
        vm.SelectClick = OnSelect;
        vm.SpecialClick = OnSpecial;

        return true;
    }

    /// <summary>Applies the source state colors and keeps the newest marker above the selected artwork.</summary>
    /// <param name="sender">Current stage model.</param>
    /// <param name="propertyIndex">Metadata property index.</param>
    /// <param name="propertyName">Bound stage field.</param>
    /// <param name="newValue">Updated field value.</param>
    protected override void OnPropertyChanaged(object sender, int propertyIndex, string propertyName, object newValue)
    {
        base.OnPropertyChanaged(sender, propertyIndex, propertyName, newValue);

        latestBacking.enabled = !vm.Selected;
        bool dim = !vm.Selected && !vm.Latest;
        titleOutline.enabled = dim;
        stageTitle.color = dim ? new Color32(255, 245, 217, 255)
            : vm.Latest ? new Color32(152, 60, 7, 255) : new Color32(39, 32, 17, 255);
    }

    /// <summary>Requests inspection through the existing entry qualification boundary.</summary>
    /// <param name="button">Actual row raycast target.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnSelect(Button button)
    {
        return Send(new ReqBattleEntrySelect { stageId = vm.stageId });
    }

    /// <summary>Shows original special-item information without starting a battle.</summary>
    /// <param name="button">Original separate special-item raycast target.</param>
    /// <returns>Whether the represented item has an explanation.</returns>
    private bool OnSpecial(Button button)
    {
        return vm.itemId > 0 && Send(new ReqBattleEntryDropTip { itemId = vm.itemId });
    }
}
