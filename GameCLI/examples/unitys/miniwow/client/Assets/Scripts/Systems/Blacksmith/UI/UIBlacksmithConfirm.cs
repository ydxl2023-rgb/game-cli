using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows explicit material or equipment transaction confirmation.</summary>
[Config("Assets/Data/Widgets/Blacksmith/UIBlacksmithConfirm.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIBlacksmithConfirm : UIWidget<VMBlacksmithConfirm>
{
    /// <summary>Original transient refusal bar, owned and cancelled with this actual page.</summary>
    [SerializeField]
    private GrowthFeedbackMotion feedbackMotion;

    /// <summary>Original whole-item quantity slider.</summary>
    [SerializeField]
    private Slider quantitySlider;

    /// <summary>Original maximum affordable quantity control.</summary>
    [SerializeField]
    private Button maximumButton;

    /// <summary>Last projected whole-item quantity.</summary>
    private int displayedQuantity;

    /// <summary>Entity-calculated affordable quantity.</summary>
    private int maximumQuantity;

    /// <summary>Transaction represented by the current confirmation.</summary>
    private BlacksmithAction action;

    /// <summary>Projects the current pending selection.</summary>
    /// <param name="forge">Selection owner.</param>
    /// <param name="village">Committed inventory.</param>
    /// <returns>Whether the current view accepted the projection.</returns>
    public bool Invalidate(BlacksmithEntity forge, HomeVillageEntity village)
    {
        if (!vm)
            return false;

        action = forge.selectedEquipment != 0 ? BlacksmithAction.Sell : BlacksmithAction.Forge;
        vm.PopupTitle = CommonText.Get(action == BlacksmithAction.Forge
            ? Config.Excel.TEXT_BLACKSMITH_FORGE : Config.Excel.TEXT_BLACKSMITH_SELL);
        vm.ForgeVisible = action == BlacksmithAction.Forge;
        vm.SaleVisible = action == BlacksmithAction.Sell;
        var saved = village.Snapshot();
        int recipeId = action == BlacksmithAction.Forge ? forge.selectedRecipe
            : saved.blacksmith.shelf.Single(item => item.id == forge.selectedEquipment).recipeId;
        var recipe = Config.Excel.blacksmithRecipeConfig[recipeId];
        vm.Title = CommonText.Get(recipe.NameTextID);
        vm.EquipmentIcon = recipe.IconPath;
        vm.ResultFrame = recipe.QualityFramePath;
        vm.PaperFrame = recipe.QualityFramePath;
        vm.PaperIcon = recipe.IconPath;
        vm.QuantityVisible = action == BlacksmithAction.Forge;
        vm.Quantity = forge.quantity.ToString();
        displayedQuantity = forge.quantity;
        maximumQuantity = forge.GetMaximumQuantity(village);
        quantitySlider.minValue = 1;
        quantitySlider.maxValue = Config.Excel.blacksmithSettingConfig[60002].MaxQuantity;
        quantitySlider.SetValueWithoutNotify(displayedQuantity);
        vm.ConfirmText = action == BlacksmithAction.Forge ? CommonText.Get(Config.Excel.TEXT_BLACKSMITH_CONFIRM)
            : string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_SELL_CONFIRM), recipe.Price);
        vm.Cost = action == BlacksmithAction.Forge ? string.Join("\n",
            Config.Excel.blacksmithCostConfig.Values.Where(row => row.RecipeID == recipeId).Select(row =>
                string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_COST),
                    CommonText.Get(Config.Excel.blacksmithMaterialConfig[row.ItemID].NameTextID),
                    village.Count(row.ItemID), (long)row.Amount * forge.quantity)))
            : string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_HERO_NAME),
                CommonText.Get(Config.Excel.blacksmithHeroConfig[
                    forge.selectedHero != 0 ? forge.selectedHero : saved.heroId].NameTextID))
                + "\n" + string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_HERO_GOLD),
                    village.ReadHeroGold(forge.selectedHero != 0 ? forge.selectedHero : saved.heroId))
                + "\n" + string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_PRICE), recipe.Price);
        if (vm.Materials == null)
            vm.Materials = new VList<VMBlacksmithMaterial>();

        var costs = Config.Excel.blacksmithCostConfig.Values.Where(row =>
            action == BlacksmithAction.Forge && row.RecipeID == recipeId).ToArray();
        for (int index = 0; index < costs.Length; index++)
        {
            var cost = costs[index];
            long required = (long)cost.Amount * forge.quantity;
            long available = village.Count(cost.ItemID);
            string color = available >= required ? "#70c210" : "#fd2b2b";
            var material = index < vm.Materials.Count ? vm.Materials[index] : new VMBlacksmithMaterial();
            material.Icon = Config.Excel.blacksmithMaterialConfig[cost.ItemID].IconPath;
            material.Amount = "<color=" + color + ">" + available + "</color>/" + required;
            if (index == vm.Materials.Count)
                vm.Materials.Add(material);
        }

        while (vm.Materials.Count > costs.Length)
            vm.Materials.RemoveAt(vm.Materials.Count - 1);

        return true;
    }

    /// <summary>Displays a localized rejection without dismissing the confirmation.</summary>
    /// <param name="textId">Feedback identity.</param>
    public void ShowFeedback(int textId)
    {
        if (action == BlacksmithAction.Forge && textId == Config.Excel.TEXT_BLACKSMITH_NO_MATERIAL)
        {
            vm.TransientFeedback = CommonText.Get(textId);
            feedbackMotion.Play();
        }
        else
            vm.Feedback = CommonText.Get(textId);
    }

    /// <summary>Releases page-owned quantity callbacks.</summary>
    /// <param name="model">Released binding model.</param>
    public override void Unref(VM model)
    {
        quantitySlider.onValueChanged.RemoveListener(OnQuantityChanged);
        maximumButton.onClick.RemoveListener(OnMaximumClick);

        base.Unref(model);
    }

    /// <summary>Binds transaction intentions.</summary>
    /// <returns>Whether bindings succeeded.</returns>
    protected override bool Bind()
    {
        vm.ConfirmClick = OnConfirmClick;
        vm.CancelClick = Send<ReqBlacksmithCancel>;
        quantitySlider.onValueChanged.AddListener(OnQuantityChanged);
        maximumButton.onClick.AddListener(OnMaximumClick);

        return true;
    }

    /// <summary>Requests the selected whole-item quantity.</summary>
    /// <param name="value">Slider value.</param>
    private void OnQuantityChanged(float value)
    {
        Send(new ReqBlacksmithQuantity { delta = Mathf.RoundToInt(value) - displayedQuantity });
    }

    /// <summary>Requests the original maximum affordable quantity.</summary>
    private void OnMaximumClick()
    {
        Send(new ReqBlacksmithQuantity { delta = maximumQuantity - displayedQuantity });
    }

    /// <summary>Requests the explicitly displayed transaction.</summary>
    /// <param name="button">Clicked control.</param>
    /// <returns>Whether sent.</returns>
    private bool OnConfirmClick(Button button)
    {
        return Send(new ReqBlacksmithAction { action = action });
    }
}
