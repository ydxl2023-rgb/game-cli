using System.Linq;
using Oathx.Widget;
using UnityEngine;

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

    /// <summary>Stops page-owned tracks before releasing its bindings.</summary>
    public override void Deactive()
    {
        entrance.Stop();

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
    /// <param name="previous">The exact successful input level.</param>
    /// <param name="current">The exact successful output level.</param>
    /// <returns>Whether the bound result accepted its projection.</returns>
    public bool Invalidate(int previous, int current)
    {
        if (!vm)
            return false;

        vm.PreviousLevel = string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_LEVEL), previous);
        vm.NextLevel = string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_LEVEL), current);
        var entries = new VList<VMBlacksmithUpgradeEntry>();
        foreach (var recipe in Config.Excel.blacksmithRecipeConfig.Values
            .Where(row => row.Level > previous && row.Level <= current).OrderBy(row => row.ID))
        {
            var entry = new VMBlacksmithUpgradeEntry {
                recipeId = recipe.ID,
                Icon = recipe.IconPath
            };

            entries.Add(entry);
        }

        if (vm.Recipes == null)
            vm.Recipes = entries;
        else
        {
            for (int index = 0; index < entries.Count; index++)
            {
                if (index == vm.Recipes.Count)
                    vm.Recipes.Add(entries[index]);
                else
                {
                    vm.Recipes[index].recipeId = entries[index].recipeId;
                    vm.Recipes[index].Icon = entries[index].Icon;
                }
            }

            while (vm.Recipes.Count > entries.Count)
                vm.Recipes.RemoveAt(vm.Recipes.Count - 1);
        }

        return true;
    }

    /// <summary>Binds only the result background close intention.</summary>
    /// <returns>Whether the result interaction was bound.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqBlacksmithUpgradeClose>;

        return true;
    }

    /// <summary>Starts the original entrance at the first visible frame after capture.</summary>
    private void OnBackdropReady()
    {
        backdrop.presentationReady -= OnBackdropReady;
        entrance.Play(BlacksmithUpgradeAnimationNames.entrance);
    }
}
