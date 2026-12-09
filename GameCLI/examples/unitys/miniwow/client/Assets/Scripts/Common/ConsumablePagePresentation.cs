using System.Linq;
using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays the original shared consumable card, details and production progress.</summary>
public sealed class ConsumablePagePresentation : MonoBehaviour
{
    /// <summary>Original affordability glow whose surface follows this page's visible lifetime.</summary>
    [SerializeField]
    private BuildingUpgradeEffect upgradeGlow;

    /// <summary>Original one-shot successful-upgrade presentation.</summary>
    [SerializeField]
    private BuildingUpgradeEffect upgradeEffect;

    /// <summary>Original selectable product card.</summary>
    [SerializeField]
    private Button product;

    /// <summary>Details shown only after selecting the product.</summary>
    [SerializeField]
    private GameObject details;

    /// <summary>Actual price of one serving.</summary>
    [SerializeField]
    private Text price;

    /// <summary>Next-level gold cost beside the upgrade control.</summary>
    [SerializeField]
    private Text upgradeCost;

    /// <summary>Configured next-level attribute difference.</summary>
    [SerializeField]
    private Text upgradeHint;

    /// <summary>Controls shown only when upgrade requirements are met.</summary>
    [SerializeField]
    private GameObject upgradeAvailable;

    /// <summary>Original condition label shown instead of the gold cost.</summary>
    [SerializeField]
    private Text upgradeRequirement;

    /// <summary>Original text-only contextual guide button.</summary>
    [SerializeField]
    private Button upgradeGo;

    /// <summary>Original upgrade button.</summary>
    [SerializeField]
    private Button upgradeButton;

    /// <summary>Localized contextual navigation label.</summary>
    [SerializeField]
    private Text goLabel;

    /// <summary>Displayed building configuration, independent of any task identity.</summary>
    private Config.HomeBuildingLevel buildingLevel;

    /// <summary>Owning page's callback for the displayed contextual guide.</summary>
    private Action<int> upgradeGoRequested;

    /// <summary>Owning page's callback for the displayed building and expected level.</summary>
    private Action<int, int> upgradeRequested;

    /// <summary>Original consumable help button.</summary>
    [SerializeField]
    private Button information;

    /// <summary>Original shared information popup.</summary>
    [SerializeField]
    private GameObject informationPanel;

    /// <summary>Original popup close control.</summary>
    [SerializeField]
    private Button informationClose;

    /// <summary>Localized popup heading.</summary>
    [SerializeField]
    private Text informationTitle;

    /// <summary>Original localized consumable explanation.</summary>
    [SerializeField]
    private Text informationText;

    /// <summary>Original progress-bar background.</summary>
    [SerializeField]
    private GameObject progress;

    /// <summary>Original horizontal progress image.</summary>
    [SerializeField]
    private Image fill;

    /// <summary>Replaces the owning page's two upgrade intentions without registering more button listeners.</summary>
    /// <param name="onUpgradeGo">Displayed guide identity callback, or null when unbinding.</param>
    /// <param name="onUpgrade">Displayed building and expected level callback, or null when unbinding.</param>
    public void BindActions(Action<int> onUpgradeGo, Action<int, int> onUpgrade)
    {
        upgradeGoRequested = onUpgradeGo;
        upgradeRequested = onUpgrade;
    }

    /// <summary>Projects existing configuration without changing production or inventory.</summary>
    /// <param name="levelId">Current original building level ID.</param>
    /// <param name="stock">Current product quantity.</param>
    /// <param name="unitPrice">Current service price.</param>
    public void Invalidate(int levelId, long stock, long unitPrice)
    {
        price.text = unitPrice.ToString();
        var costs = Config.Excel.homeBuildingCostConfig.Values.Where(row => row.LevelID == levelId + 1);
        upgradeCost.text = costs.Any() ? costs.First().Amount.ToString() : string.Empty;
        if (stock == 0)
            details.SetActive(false);

        var current = Config.Excel.homeBuildingLevelConfig[levelId];
        if (!Config.Excel.homeBuildingLevelConfig.TryGetValue(levelId + 1, out var next))
            upgradeHint.text = CommonText.Get(Config.Excel.TEXT_CONSUMABLE_MAX_LEVEL);
        else if (next.PricePercent > current.PricePercent)
            upgradeHint.text = string.Format(CommonText.Get(Config.Excel.TEXT_CONSUMABLE_PRICE_UPGRADE),
                next.PricePercent - current.PricePercent);
        else if (next.CutSeconds > current.CutSeconds)
            upgradeHint.text = string.Format(CommonText.Get(Config.Excel.TEXT_CONSUMABLE_TIME_UPGRADE),
                next.CutSeconds - current.CutSeconds);
        else
            upgradeHint.text = string.Format(CommonText.Get(Config.Excel.TEXT_CONSUMABLE_CAPACITY_UPGRADE),
                next.Capacity - current.Capacity);
    }

    /// <summary>Displays the remaining production fraction.</summary>
    /// <param name="fraction">Fraction remaining, or zero when finished.</param>
    public void ShowProgress(float fraction)
    {
        progress.SetActive(fraction > 0f);
        fill.fillAmount = Mathf.Clamp01(fraction);
    }

    /// <summary>Displays original details selected by an actual consumable list cell.</summary>
    public void SelectProduct()
    {
        details.SetActive(true);
    }

    /// <summary>Projects the next level's actual requirement and original contextual guide.</summary>
    /// <param name="village">Authoritative village data.</param>
    /// <param name="tasks">Actual task receipts.</param>
    /// <param name="level">Displayed building level.</param>
    public void InvalidateUpgrade(HomeVillageEntity village, TaskCollectionEntity tasks,
        Config.HomeBuildingLevel level)
    {
        buildingLevel = level;
        var requirement = village.GetBuildingUpgradeRequirement(level.BuildingID, tasks);
        bool blocked = requirement != null;
        upgradeAvailable.SetActive(!blocked && Config.Excel.homeBuildingLevelConfig.ContainsKey(level.ID + 1));
        upgradeRequirement.gameObject.SetActive(blocked);
        upgradeGo.gameObject.SetActive(blocked);
        upgradeButton.interactable = true;
        if (upgradeGlow)
            upgradeGlow.gameObject.SetActive(!blocked
                && Config.Excel.homeBuildingLevelConfig.ContainsKey(level.ID + 1)
                && Config.Excel.homeBuildingCostConfig.Values.Where(row => row.LevelID == level.ID + 1)
                    .All(row => village.Count(row.ItemID) >= row.Amount));
        goLabel.text = CommonText.Get(Config.Excel.TEXT_BUILDING_GO);
        if (!blocked)
            return;

        if ((HomeBuildingConditionType)requirement.Type == HomeBuildingConditionType.GuildLevel)
            upgradeRequirement.text = string.Format(CommonText.Get(Config.Excel.TEXT_BUILDING_REQUIREMENT),
                CommonText.Get(Config.Excel.homeSettlementConfig[requirement.Value].NameTextID));
        else if ((HomeBuildingConditionType)requirement.Type == HomeBuildingConditionType.MapId)
            upgradeRequirement.text = CommonText.Get(requirement.DescriptionTextID);
        else
            upgradeRequirement.text = string.Format(CommonText.Get(Config.Excel.TEXT_BUILDING_TASK_REQUIREMENT),
                Config.Excel.taskConfig[requirement.Value].Name);
    }

    /// <summary>Plays the original successful-upgrade effect without changing its already committed result.</summary>
    public void PlayUpgrade()
    {
        if (upgradeEffect)
            upgradeEffect.Play();
    }

    /// <summary>Installs the product selection interaction.</summary>
    private void Awake()
    {
        product.onClick.AddListener(OnProductClick);
        information.onClick.AddListener(OnInformationClick);
        informationClose.onClick.AddListener(OnInformationClose);
        upgradeGo.onClick.AddListener(OnUpgradeGo);
        upgradeButton.onClick.AddListener(OnUpgradeClick);
        details.SetActive(false);
        progress.SetActive(false);
        informationPanel.SetActive(false);
    }

    /// <summary>Releases the page's selection callback.</summary>
    private void OnDestroy()
    {
        product.onClick.RemoveListener(OnProductClick);
        information.onClick.RemoveListener(OnInformationClick);
        informationClose.onClick.RemoveListener(OnInformationClose);
        upgradeGo.onClick.RemoveListener(OnUpgradeGo);
        upgradeButton.onClick.RemoveListener(OnUpgradeClick);
    }

    /// <summary>Selects the available product and displays its original detail region.</summary>
    private void OnProductClick()
    {
        details.SetActive(true);
    }

    /// <summary>Shows the original consumable explanation.</summary>
    private void OnInformationClick()
    {
        informationTitle.text = CommonText.Get(Config.Excel.TEXT_CONSUMABLE_INFO_TITLE);
        informationText.text = CommonText.Get(Config.Excel.TEXT_CONSUMABLE_INFO);
        informationPanel.SetActive(true);
    }

    /// <summary>Closes only the explanation popup.</summary>
    private void OnInformationClose()
    {
        informationPanel.SetActive(false);
    }

    /// <summary>Reports the original guide identity configured by the displayed building level.</summary>
    private void OnUpgradeGo()
    {
        upgradeGoRequested?.Invoke(buildingLevel.JumpGuideID);
    }

    /// <summary>Reports the displayed building and expected level without dispatching business events.</summary>
    private void OnUpgradeClick()
    {
        upgradeRequested?.Invoke(buildingLevel.BuildingID, buildingLevel.Level);
    }
}
