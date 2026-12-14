using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Original forge-upgrade result animation names shared with native authoring.</summary>
public static class BlacksmithUpgradeAnimationNames
{
    /// <summary>Original ShopUpgradePage and nested RewardPanel entrance tracks.</summary>
    public const string entrance = "BlacksmithUpgradeEntrance";
}

/// <summary>Shows the original upgrade result only after the village transaction commits.</summary>
[Config("Assets/Data/Widgets/Blacksmith/UIBlacksmithUpgrade.prefab", WidgetLayer.topmost, cacheWidget: false)]
public sealed class UIBlacksmithUpgrade : UIWidget<VMBlacksmithUpgrade>
{
    /// <summary>Serialized original screenshot and temporary Popup-parent presentation owner.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>Native animation authored from the source FGUI entrance tracks.</summary>
    [SerializeField]
    private Animation entrance;

    /// <summary>Original building whose committed result owns this instance.</summary>
    private int displayedBuildingId;

    /// <summary>Stops page-owned tracks before releasing its bindings.</summary>
    public override void Deactive()
    {
        entrance.Stop();
        backdrop.presentationReady -= OnBackdropReady;

        base.Deactive();
    }

    /// <summary>Releases native capture ownership before the framework destroys this noncached page.</summary>
    /// <param name="complete">Existing UISystem close completion.</param>
    public override void Close(System.Action complete)
    {
        backdrop.Release();
        entrance.Stop();

        base.Close(complete);
    }

    /// <summary>Captures the previous rendered UI without changing its business lifecycle.</summary>
    /// <param name="previous">Same-Popup parent only; Screen and Top backgrounds pass null.</param>
    /// <returns>Whether this page acquired its one original backdrop capture.</returns>
    public bool PrepareBackdrop(IWidget previous)
    {
        backdrop.presentationReady -= OnBackdropReady;
        backdrop.presentationReady += OnBackdropReady;

        return backdrop.Capture(previous);
    }

    /// <summary>Projects the newly available formulas from the committed building-level boundary.</summary>
    /// <param name="buildings">The unique building rule owner.</param>
    /// <param name="buildingId">The original committed building.</param>
    /// <param name="previous">The exact successful input level.</param>
    /// <param name="current">The exact successful output level.</param>
    /// <returns>Whether the bound result accepted its projection.</returns>
    public bool Invalidate(BuildingEntity buildings, int buildingId, int previous, int current)
    {
        if (!vm)
            return false;

        displayedBuildingId = buildingId;
        vm.PreviousLevel = BuildingPresentation.Title(buildingId, previous);
        vm.NextLevel = BuildingPresentation.Title(buildingId, current);
        var entries = new VList<VMBlacksmithUpgradeEntry>();
        foreach (int id in buildings.GetAddedNormalFormula(buildingId, previous, current))
        {
            var formula = Config.Excel.homeBuildingFormulaConfig[id];

            var entry = new VMBlacksmithUpgradeEntry {
                recipeId = id,
                Icon = formula.IconPath
            };

            entries.Add(entry);
        }

        if (vm.Recipes == null)
            vm.Recipes = entries;
        else if (!SameEntries(entries))
        {
            vm.Recipes.Clear();
            foreach (VMBlacksmithUpgradeEntry entry in entries)
                vm.Recipes.Add(entry);
        }

        return true;
    }

    /// <summary>Binds only the result background close intention.</summary>
    /// <returns>Whether the result interaction was bound.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = OnCloseClick;

        return true;
    }

    /// <summary>Compares actual typed formula rows without assuming VList exposes a generic enumerable.</summary>
    /// <param name="entries">Exact committed difference in original source order.</param>
    /// <returns>Whether the current initialized result already contains those exact identities.</returns>
    private bool SameEntries(VList<VMBlacksmithUpgradeEntry> entries)
    {
        if (vm.Recipes.Count != entries.Count)
            return false;

        for (int index = 0; index < entries.Count; index++)
        {
            if (entries[index].recipeId != vm.Recipes[index].recipeId)
                return false;
        }

        return true;
    }

    /// <summary>Returns the result to its owning building page.</summary>
    /// <param name="button">Original empty-background control.</param>
    /// <returns>Whether its fresh close intention was dispatched.</returns>
    private bool OnCloseClick(Button button)
    {
        if (Config.Excel.blacksmithShopConfig.ContainsKey(displayedBuildingId)
            && UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out _))
            return Send(new ReqBlacksmithUpgradeClose());

        return Send(new ReqBuildingResultClose());
    }

    /// <summary>Starts the original entrance at the first visible frame after capture.</summary>
    private void OnBackdropReady()
    {
        backdrop.presentationReady -= OnBackdropReady;
        entrance.Play(BlacksmithUpgradeAnimationNames.entrance);
    }
}
