using System.Linq;
using Config;
using Oathx.Widget;
using UnityEngine;

/// <summary>EquipmentDetailCom in recipe preview and read-only instance modes.</summary>
public sealed class UIForgePreview : UIWidget<VMForgePreview>
{
    /// <summary>Original tinted header.</summary>
    [SerializeField]
    private UnityEngine.UI.Image heading;

    /// <summary>Quality colors in recipe order.</summary>
    [SerializeField]
    private Color[] colors;

    /// <summary>Source affix grade icons in evaluation order.</summary>
    [SerializeField]
    private string[] grades;

    /// <summary>Shows a definition without generating an instance or consuming the random stream.</summary>
    /// <param name="recipe">Displayed formula.</param>
    /// <returns>Whether shown.</returns>
    public bool Show(BlacksmithRecipe recipe)
    {
        Present(recipe, null);
        vm.PreviewAffixes = recipe.InitLib.Count == 0 ? CommonText.Get(Excel.TEXT_AUCTION_NO_AFFIX)
            : string.Join("\n", recipe.InitLib.Select(key => CommonText.Get(Excel.TEXT_FORGE_DEAL_RANDOM)));
        vm.PreviewPower = string.Empty;

        return true;
    }

    /// <summary>Inspects the actual piece using its owner's combat projection on a detached snapshot.</summary>
    /// <param name="saved">Page-local village snapshot.</param>
    /// <param name="id">Actual owner or the selected buyer.</param>
    /// <param name="item">Displayed instance.</param>
    /// <returns>Whether shown.</returns>
    public bool Inspect(HomeVillageSave saved, int id, BlacksmithEquipment item)
    {
        var recipe = Excel.blacksmithRecipeConfig[item.recipeId];
        Present(recipe, item);
        vm.PreviewAffixes = UIBlacksmith.Affixes(item);
        var owners = saved.blacksmith.Owners(recipe.Slot);
        owners.TryGetValue(id, out var current);
        try
        {
            owners[id] = item;
            long withItem = BlacksmithEntity.CaptureAttributes(saved, id).power;
            owners.Remove(id);
            long withoutItem = BlacksmithEntity.CaptureAttributes(saved, id).power;
            vm.PreviewPower = string.Format(CommonText.Get(Excel.TEXT_FORGE_DEAL_POWER), withItem - withoutItem);
        }
        finally
        {
            if (current != null)
                owners[id] = current;
            else
                owners.Remove(id);
        }

        return true;
    }

    /// <summary>Closes just this overlay without changing the underlying selection.</summary>
    /// <returns>Whether the close was handled.</returns>
    public bool Hide()
    {
        if (vm)
            vm.PreviewContent = false;

        return true;
    }

    /// <summary>Initializes the source popup's background dismissal.</summary>
    /// <returns>Whether bound.</returns>
    protected override bool Bind()
    {
        vm.PreviewClose = button => Hide();

        return Hide();
    }

    /// <summary>Projects shared title, base stats and the original common equipment icon.</summary>
    /// <param name="recipe">Source equipment definition.</param>
    /// <param name="item">Actual piece or null for the zero-level preview.</param>
    private void Present(BlacksmithRecipe recipe, BlacksmithEquipment item)
    {
        heading.color = colors[recipe.Quality];
        vm.PreviewName = CommonText.Get(recipe.NameTextID);
        vm.PreviewType = UIBlacksmith.QualityType(recipe);
        vm.PreviewFrame = recipe.QualityFramePath;
        vm.PreviewIcon = recipe.IconPath;
        vm.PreviewTier = string.Format(CommonText.Get(Excel.TEXT_HERO_PAGE_LEVEL), recipe.Tier * 10);
        vm.PreviewStarOne = recipe.Stars > 0;
        vm.PreviewStarTwo = recipe.Stars > 1;
        vm.PreviewStarThree = recipe.Stars > 2;
        vm.PreviewLocked = item?.locked == true;
        vm.PreviewEnhanced = item?.level > 0;
        vm.PreviewStrength = vm.PreviewEnhanced ? "+" + item.level : string.Empty;
        vm.PreviewStats = UIBlacksmith.Stats(recipe.ID, item?.level ?? 0);
        int count = item?.affixes.Count ?? 0;
        vm.PreviewGradeVisible1 = count >= 1;
        if (vm.PreviewGradeVisible1)
            vm.PreviewGrade1 = grades[Excel.blacksmithAffixPackConfig[item.affixes[0]].UpgradeNeed];
        vm.PreviewGradeVisible2 = count >= 2;
        if (vm.PreviewGradeVisible2)
            vm.PreviewGrade2 = grades[Excel.blacksmithAffixPackConfig[item.affixes[1]].UpgradeNeed];
        vm.PreviewGradeVisible3 = count >= 3;
        if (vm.PreviewGradeVisible3)
            vm.PreviewGrade3 = grades[Excel.blacksmithAffixPackConfig[item.affixes[2]].UpgradeNeed];
        vm.PreviewGradeVisible4 = count >= 4;
        if (vm.PreviewGradeVisible4)
            vm.PreviewGrade4 = grades[Excel.blacksmithAffixPackConfig[item.affixes[3]].UpgradeNeed];
        vm.PreviewContent = true;
    }
}
