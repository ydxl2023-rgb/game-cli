using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows explicit material or equipment transaction confirmation.</summary>
[Config("Assets/Data/Widgets/Blacksmith/UIBlacksmithConfirm.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIBlacksmithConfirm : UIWidget<VMBlacksmithConfirm>
{
    /// <summary>Original forge button, disabled for sale confirmation.</summary>
    [SerializeField]
    private TaskGuideTarget guideTarget;

    /// <summary>Read-only recipe card layered above this confirmation.</summary>
    [SerializeField]
    private UIForgePreview equipmentPreview;

    /// <summary>Shared result frame, icon and caption in the source two-column layout.</summary>
    [SerializeField]
    private RectTransform[] resultParts;

    /// <summary>Authored horizontal centers for the forge result and standalone sale item.</summary>
    [SerializeField]
    private Vector2 resultCenters;

    /// <summary>Latest projected formula for the single product click binding.</summary>
    private Config.BlacksmithRecipe previewRecipe;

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

    /// <summary>Only the shortfall actually displayed for confirmation.</summary>
    private System.Collections.Generic.Dictionary<int, long> quote;

    /// <summary>Quoted recipe key.</summary>
    private int quoteRecipe;

    /// <summary>Quoted batch size.</summary>
    private int quoteQuantity;

    /// <summary>Quoted diamond total.</summary>
    private long quotePrice;

    /// <summary>Material whose original source is currently visible.</summary>
    private int source;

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
        guideTarget.Select(action == BlacksmithAction.Forge);
        vm.SaleVisible = action == BlacksmithAction.Sell;
        float center = action == BlacksmithAction.Sell ? resultCenters.y : resultCenters.x;
        foreach (var part in resultParts)
        {
            var position = part.anchoredPosition;
            position.x = center + (part.pivot.x - .5f) * part.rect.width;
            part.anchoredPosition = position;
        }
        var saved = village.CaptureActivity();
        int recipeId = action == BlacksmithAction.Forge ? forge.selectedRecipe
            : saved.blacksmith.shelf.Single(item => item.id == forge.selectedEquipment).recipeId;
        var recipe = Config.Excel.blacksmithRecipeConfig[recipeId];
        previewRecipe = recipe;
        vm.Title = CommonText.Get(recipe.NameTextID);
        vm.EquipmentIcon = recipe.IconPath;
        vm.ResultFrame = recipe.QualityFramePath;
        vm.PaperFrame = recipe.QualityFramePath;
        vm.PaperIcon = recipe.PaperIconPath;
        vm.QuantityVisible = action == BlacksmithAction.Forge;
        vm.Quantity = forge.quantity.ToString();
        displayedQuantity = forge.quantity;
        maximumQuantity = forge.GetMaximumQuantity(village);
        quantitySlider.minValue = 1;
        quantitySlider.maxValue = Config.Excel.blacksmithSettingConfig[60002].MaxQuantity;
        quantitySlider.SetValueWithoutNotify(displayedQuantity);
        vm.ConfirmText = CommonText.Get(action == BlacksmithAction.Forge
            ? Config.Excel.TEXT_BLACKSMITH_FORGE : Config.Excel.TEXT_FORGE_DEAL_TRADE);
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
            material.itemId = cost.ItemID;
            material.Icon = Config.Excel.blacksmithMaterialConfig[cost.ItemID].FullIconPath;
            material.Amount = "<color=" + color + ">" + ExploreNumberText.Format(available) + "</color>/"
                + ExploreNumberText.Format(required);
            if (index == vm.Materials.Count)
                vm.Materials.Add(material);
        }

        while (vm.Materials.Count > costs.Length)
            vm.Materials.RemoveAt(vm.Materials.Count - 1);

        return true;
    }

    /// <summary>Shows a newly quoted deficit without sending a purchase.</summary>
    /// <param name="forge">Live selection at quote time.</param>
    /// <param name="missing">Only eligible material deficits.</param>
    /// <param name="price">Exact quoted diamonds.</param>
    public void ShowSupply(BlacksmithEntity forge, System.Collections.Generic.Dictionary<int, long> missing, long price)
    {
        quote = missing;
        quoteRecipe = forge.selectedRecipe;
        quoteQuantity = forge.quantity;
        quotePrice = price;
        vm.SourcePanel = false;
        vm.SupplyLabel = string.Join("\n", quote.Select(pair =>
            string.Format(CommonText.Get(Config.Excel.TEXT_EQUIPMENT_BUYOUT),
                CommonText.Get(Config.Excel.blacksmithMaterialConfig[pair.Key].NameTextID), pair.Value,
                pair.Value * Config.Excel.blacksmithMaterialConfig[pair.Key].BuyoutPrice)))
            + "\n" + string.Format(CommonText.Get(Config.Excel.TEXT_GEAR_PRICE), quotePrice);
        vm.SupplyPanel = true;
    }

    /// <summary>Returns to the selected recipe without crafting.</summary>
    /// <param name="result">Committed supply result.</param>
    public void CompleteSupply(int result)
    {
        quote = null;
        vm.SupplyPanel = false;
        if (result != 0)
            ShowFeedback(result);
    }

    /// <summary>Shows the original source label for a selected cost.</summary>
    /// <param name="id">Material identity.</param>
    public void ShowSource(int id)
    {
        source = id;
        var row = Config.Excel.blacksmithMaterialConfig[id];
        vm.SourceName = CommonText.Get(row.NameTextID) + "\n" + CommonText.Get(row.JumpTextIDs[0]);
        vm.SecondSource = row.JumpTextIDs.Count > 1;
        if (vm.SecondSource)
            vm.AlternateSource = CommonText.Get(row.JumpTextIDs[1]);

        vm.SourcePanel = true;
    }

    /// <summary>Displays a localized rejection without dismissing the confirmation.</summary>
    /// <param name="textId">Feedback identity.</param>
    public void ShowFeedback(int textId)
    {
        if (action == BlacksmithAction.Forge && textId == Config.Excel.TEXT_BLACKSMITH_NO_MATERIAL)
        {
            vm.TransientFeedback = CommonText.Get(Config.Excel.TEXT_FORGE_MATERIAL_SHORTAGE);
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
        vm.PreviewGroup = new VList<VMForgePreview> { new VMForgePreview() };
        vm.ResultPreviewClick = button => action == BlacksmithAction.Forge && equipmentPreview.Show(previewRecipe);
        vm.SupplyPanel = false;
        vm.SourcePanel = false;
        vm.SupplyConfirmName = CommonText.Get(Config.Excel.TEXT_TRADE_CONFIRM);
        vm.SupplyCancelName = CommonText.Get(Config.Excel.TEXT_BLACKSMITH_CANCEL);
        vm.SupplyConfirm = button => quote != null && Send(new ReqEquipmentOperation {
            action = BlacksmithAction.Supply,
            recipeId = quoteRecipe,
            quantity = quoteQuantity,
            price = quotePrice,
            materials = quote
        });
        vm.SupplyCancel = button =>
        {
            CompleteSupply(0);

            return true;
        };
        vm.SourceCancel = button =>
        {
            vm.SourcePanel = false;

            return true;
        };
        vm.AlternateGo = button => Send(new ReqForgeMaterial { itemId = source, jump = true, sourceIndex = 1 });
        vm.SourceGo = button => Send(new ReqForgeMaterial { itemId = source, jump = true });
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
