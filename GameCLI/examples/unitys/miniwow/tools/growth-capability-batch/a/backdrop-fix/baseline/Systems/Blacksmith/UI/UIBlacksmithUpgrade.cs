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
    /// <summary>Native animation authored from the source FGUI entrance tracks.</summary>
    [SerializeField]
    private Animation entrance;

    /// <summary>Plays the original entrance once when this result opens.</summary>
    /// <returns>Whether the framework activated this actual result page.</returns>
    public override bool Active()
    {
        if (!base.Active())
            return false;

        entrance.Play(BlacksmithUpgradeAnimationNames.entrance);

        return true;
    }

    /// <summary>Stops page-owned tracks before releasing its bindings.</summary>
    public override void Deactive()
    {
        entrance.Stop();

        base.Deactive();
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
}
