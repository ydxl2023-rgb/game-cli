using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Requests an immediate membership change for one actual owned hero.</summary>
public sealed class ReqBattleDeploymentToggle : UIRequestEvent
{
    /// <summary>Actually owned identity displayed by the clicked source card.</summary>
    public int heroId { get; set; }

    /// <summary>Desired deployed membership, revalidated by the entity.</summary>
    public bool deploy { get; set; }
}

/// <summary>Requests the original fast-deploy operation.</summary>
public sealed class ReqBattleDeploymentFast : UIRequestEvent { }

/// <summary>Closes the original deployment page without a second save operation.</summary>
public sealed class ReqBattleDeploymentClose : UIRequestEvent { }

/// <summary>Display-only profession filter corresponding to the original six tabs.</summary>
public enum BattleDeploymentTradeFilter
{
    /// <summary>All owned heroes.</summary>
    All = -1,
    /// <summary>Original tank profession.</summary>
    Tank,
    /// <summary>Original captain profession.</summary>
    Captain,
    /// <summary>Original ranger profession.</summary>
    Ranger,
    /// <summary>Original mage profession.</summary>
    Mage,
    /// <summary>Original healer profession.</summary>
    Healer
}

/// <summary>Projects source DeployHeroPage from actual owned heroes and the single saved arrangement.</summary>
[Config("Assets/Data/Widgets/Battle/UIBattleDeployment.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIBattleDeployment : UIWidget<VMBattleDeployment>
{
    /// <summary>Supported exact source hero identities paired with appearance paths.</summary>
    [SerializeField]
    private int[] appearanceIds;

    /// <summary>Padded original BodyIcon assets in identity order.</summary>
    [SerializeField]
    private string[] bodyPaths;

    /// <summary>Original untrimmed BodyIcon dimensions consumed by the source auto-size loader.</summary>
    [SerializeField]
    private Vector2[] bodyNativeSizes;

    /// <summary>Padded original HalfIcon assets in identity order.</summary>
    [SerializeField]
    private string[] halfPaths;

    /// <summary>Original quality-controller card assets in identity order.</summary>
    [SerializeField]
    private string[] cardFramePaths;

    /// <summary>Original quality-controller name backings in identity order.</summary>
    [SerializeField]
    private string[] nameBackingPaths;

    /// <summary>Native original selected filter presentations in All then profession order.</summary>
    [SerializeField]
    private GameObject[] filterSelections;

    /// <summary>Original five profession count labels in source TradeType order.</summary>
    [SerializeField]
    private Text[] tradeCountLabels;

    /// <summary>Original profession shortage label with its actual balance-controller tint.</summary>
    [SerializeField]
    private Text tradeTipLabel;

    /// <summary>Current display-only profession tab.</summary>
    private BattleDeploymentTradeFilter filter = BattleDeploymentTradeFilter.All;

    /// <summary>Entity retained only for repeatable display projections on local filter changes.</summary>
    private BattleEntryEntity entry;

    /// <summary>Aggregate retained only while the page presents its actual owned data.</summary>
    private HomeVillageEntity village;

    /// <summary>The existing provider for actual equipment ownership counts.</summary>
    private BlacksmithEntity blacksmith;

    /// <summary>Artwork shared by the current roster across scrolling and profession filters.</summary>
    private Dictionary<string, UIAsset> cardAssets;

    /// <summary>Return the roster's references independently of the visible cells.</summary>
    /// <param name="value">View model being detached.</param>
    public override void Unref(VM value)
    {
        if (vm && ReferenceEquals(vm, value) && cardAssets != null)
        {
            var resources = UIResourceManager.GetSingleton();
            foreach (var asset in cardAssets.Values)
                resources.Release(asset);

            cardAssets = null;
        }

        base.Unref(value);
    }

    /// <summary>Releases page-owned projection references.</summary>
    public override void Deactive()
    {
        entry = null;
        village = null;
        blacksmith = null;

        base.Deactive();
    }

    /// <summary>Projects committed data without initializing or saving a default arrangement.</summary>
    /// <param name="rules">Single deployment policy entry.</param>
    /// <param name="current">Authoritative village aggregate.</param>
    /// <param name="equipment">Existing equipment count and attribute provider.</param>
    /// <returns>Whether the page projected the current state.</returns>
    public bool Invalidate(BattleEntryEntity rules, HomeVillageEntity current, BlacksmithEntity equipment)
    {
        if (!vm)
            return false;

        entry = rules;
        village = current;
        blacksmith = equipment;
        var deployment = village.CaptureDeployment(out int capacity);
        var ordered = deployment.slots.OrderBy(row => row.lane).ThenBy(row => row.slot).ToArray();
        vm.DeploymentCount = string.Format(CommonText.Get(Config.Excel.TEXT_DEPLOYMENT_COUNT),
            ordered.Length, capacity);
        vm.EquipmentCount = string.Format(CommonText.Get(Config.Excel.TEXT_DEPLOYMENT_EQUIPMENT_COUNT),
            blacksmith.CountEquippedHeroes(village), village.heroes.GetHeroIds()
                .Sum(id => blacksmith.CountEquippedPieces(village, id)));
        vm.Gold = village.Count(70001).ToString();
        vm.Gems = village.Count(70008).ToString();
        if (vm.Slots == null)
            vm.Slots = new VList<VMBattleDeploymentSlot>(Enumerable.Range(0, 15)
                .Select(index => new VMBattleDeploymentSlot()).ToList());

        int nextLevel = Config.Excel.homeSettlementConfig.Values.OrderBy(row => row.ID)
            .Where(row => row.ID > village.settlementLevel && row.DeployHero > capacity)
            .Select(row => row.ID).FirstOrDefault();
        for (int index = 0; index < vm.Slots.Count; index++)
        {
            var row = vm.Slots[index];
            row.heroId = index < ordered.Length ? ordered[index].ownedHeroId : 0;
            row.Occupied = row.heroId != 0;
            row.Empty = !row.Occupied && index < capacity;
            row.NextUnlock = !row.Occupied && index == capacity && nextLevel > 0;
            row.Locked = !row.Occupied && !row.Empty && !row.NextUnlock;
            row.UnlockText = row.NextUnlock
                ? string.Format(CommonText.Get(Config.Excel.TEXT_DEPLOYMENT_NEXT_LEVEL), nextLevel) : "";
            if (!row.Occupied)
                continue;

            int appearance = Appearance(row.heroId);
            row.Body = bodyPaths[appearance];
            var nativeSize = bodyNativeSizes[appearance];
            row.BodySize = nativeSize * 0.4f * 1.5f;
            row.BodyPosition = new Vector2((67f - nativeSize.x * 0.2f) * 1.5f,
                -(97f - nativeSize.y * 0.4f) * 1.5f);
            row.TradeIcon = Config.Excel.blacksmithHeroConfig[row.heroId].TradeIconPath;
        }

        int[] counts = Enumerable.Range(0, 5).Select(trade => ordered.Count(row =>
            Config.Excel.blacksmithHeroConfig[row.ownedHeroId].Trade == trade)).ToArray();
        vm.TankCount = counts[0].ToString();
        vm.CaptainCount = counts[1].ToString();
        vm.RangerCount = counts[2].ToString();
        vm.MageCount = counts[3].ToString();
        vm.HealerCount = counts[4].ToString();
        int guidance = TradeTip(counts, capacity);
        vm.TradeTip = CommonText.Get(guidance);
        for (int index = 0; index < tradeCountLabels.Length; index++)
            tradeCountLabels[index].color = counts[index] > 0
                ? new Color32(255, 245, 228, 255) : new Color32(176, 0, 0, 255);
        tradeTipLabel.color = guidance == Config.Excel.TEXT_DEPLOYMENT_BALANCED
            ? new Color32(255, 245, 228, 255) : new Color32(176, 0, 0, 255);
        RefreshHeroes(ordered.Select(row => row.ownedHeroId).ToArray());
        for (int index = 0; index < filterSelections.Length; index++)
            filterSelections[index].SetActive(index == (int)filter + 1);

        return true;
    }

    /// <summary>Displays a localized domain decision after the entity has accepted or rejected the request.</summary>
    /// <param name="status">Actual transaction outcome.</param>
    public void ShowFeedback(BattleDeploymentStatus status)
    {
        if (vm)
            vm.Feedback = status == BattleDeploymentStatus.Applied || status == BattleDeploymentStatus.Unchanged
                ? "" : CommonText.Get(TextFor(status));
    }

    /// <summary>Binds source intentions once; dynamic cards use the existing FancyGrid index contract.</summary>
    /// <returns>Whether all display bindings were established.</returns>
    protected override bool Bind()
    {
        cardAssets = new Dictionary<string, UIAsset>(StringComparer.OrdinalIgnoreCase);
        vm.CloseClick = Send<ReqBattleDeploymentClose>;
        vm.FastClick = Send<ReqBattleDeploymentFast>;
        vm.AllClick = OnAllClick;
        vm.TankClick = OnTankClick;
        vm.CaptainClick = OnCaptainClick;
        vm.RangerClick = OnRangerClick;
        vm.MageClick = OnMageClick;
        vm.HealerClick = OnHealerClick;
        vm.HeroesTabClick = OnPendingClick;
        vm.PetsTabClick = OnPendingClick;
        vm.TradeTipsClick = OnTradeTipsClick;
        vm.HeroesClick = OnHeroClick;
        vm.Heroes = new VList<VMBattleDeploymentHero>();

        return true;
    }

    /// <summary>Acquire each address once before the hero page or recycled cells release their copies.</summary>
    /// <param name="path">Artwork used in this roster.</param>
    private void HoldCardAsset(string path)
    {
        if (string.IsNullOrEmpty(path) || cardAssets.ContainsKey(path))
            return;

        var roster = cardAssets;
        roster.Add(path, null);
        var resources = UIResourceManager.GetSingleton();

        resources.LoadAsync<Sprite>(path, value =>
        {
            var asset = resources.GetLoadedAsset(path, value);
            if (cardAssets != roster)
                resources.Release(asset);
            else if (asset != null)
                roster[path] = asset;
            else
                roster.Remove(path);
        });
    }

    /// <summary>Publishes complete card sets and refreshes selection in place for an unchanged roster.</summary>
    /// <param name="deployed">Current deployed identities.</param>
    private void RefreshHeroes(int[] deployed)
    {
        var powers = village.heroes.GetHeroIds().Where(id => BattleDeploymentEntity.HasResources(id)
            && (filter == BattleDeploymentTradeFilter.All
                || Config.Excel.blacksmithHeroConfig[id].Trade == (int)filter))
            .ToDictionary(id => id, id => village.CaptureAttributes(id).power);
        int[] ids = powers.Keys.OrderByDescending(id => powers[id]).ThenBy(id => id).ToArray();
        bool rebuild = vm.Heroes.Count != ids.Length;
        for (int index = 0; !rebuild && index < ids.Length; index++)
        {
            int id = ids[index];
            var current = vm.Heroes[index];
            rebuild = current.heroId != id || current.Power != powers[id].ToString()
                || current.Level != village.heroes.Find(id).level.ToString();
        }

        // Each Add to a bound Fancy grid refreshes and rebinds every visible card.
        var rows = rebuild ? new VList<VMBattleDeploymentHero>(ids.Length) : vm.Heroes;

        for (int index = 0; index < ids.Length; index++)
        {
            int id = ids[index];
            var owned = village.heroes.Find(id);
            var row = rebuild ? new VMBattleDeploymentHero { heroId = id } : rows[index];
            if (rebuild)
            {
                int appearance = Appearance(id);
                var definition = Config.Excel.blacksmithHeroConfig[id];
                HoldCardAsset(halfPaths[appearance]);
                HoldCardAsset(cardFramePaths[appearance]);
                HoldCardAsset(nameBackingPaths[appearance]);
                HoldCardAsset(definition.TradeIconPath);
                row.Half = halfPaths[appearance];
                row.CardFrame = cardFramePaths[appearance];
                row.NameBacking = nameBackingPaths[appearance];
                row.TradeIcon = definition.TradeIconPath;
                row.NameText = CommonText.Get(definition.NameTextID);
                row.Power = powers[id].ToString();
                row.Level = owned.level.ToString();
            }

            int stars = (owned.star - 1) % 3 + 1;
            row.FirstStar = stars >= 1;
            row.SecondStar = stars >= 2;
            row.ThirdStar = stars >= 3;
            row.Selected = deployed.Contains(id);

            if (rebuild)
                rows.Add(row);
        }

        if (rebuild)
            vm.Heroes = rows;
    }

    /// <summary>Checks exact supported identity mappings without a same-name fallback image.</summary>
    /// <param name="heroId">Actual owned appearance key.</param>
    /// <returns>The explicitly authored appearance array index.</returns>
    private int Appearance(int heroId)
    {
        int index = Array.IndexOf(appearanceIds, heroId);
        if (index < 0)
            throw new InvalidOperationException("Missing source-identified deployment appearance: " + heroId);

        return index;
    }

    /// <summary>Resolves the actual currently displayed card before sending a business identity.</summary>
    /// <param name="sender">Framework-owned virtual grid.</param>
    /// <param name="index">Visible grid record index.</param>
    /// <returns>Whether the actual owned membership request was sent.</returns>
    private bool OnHeroClick(FancyGridScrollView sender, int index)
    {
        if (!vm || index < 0 || index >= vm.Heroes.Count)
            return false;

        var row = vm.Heroes[index];

        return Send(new ReqBattleDeploymentToggle { heroId = row.heroId, deploy = !row.Selected });
    }

    /// <summary>Applies only a presentation filter, without changing the durable arrangement.</summary>
    /// <param name="value">Original profession tab.</param>
    /// <returns>Whether actual owned cards were refreshed.</returns>
    private bool SelectFilter(BattleDeploymentTradeFilter value)
    {
        filter = value;
        if (entry == null || village == null || blacksmith == null)
            return false;

        return Invalidate(entry, village, blacksmith);
    }

    /// <summary>Selects the original all-professions tab.</summary>
    /// <param name="button">Actual filter button.</param>
    /// <returns>Whether the display changed.</returns>
    private bool OnAllClick(Button button)
    {
        return SelectFilter(BattleDeploymentTradeFilter.All);
    }

    /// <summary>Selects owned tanks.</summary>
    /// <param name="button">Actual filter button.</param>
    /// <returns>Whether the display changed.</returns>
    private bool OnTankClick(Button button)
    {
        return SelectFilter(BattleDeploymentTradeFilter.Tank);
    }

    /// <summary>Selects owned captains.</summary>
    /// <param name="button">Actual filter button.</param>
    /// <returns>Whether the display changed.</returns>
    private bool OnCaptainClick(Button button)
    {
        return SelectFilter(BattleDeploymentTradeFilter.Captain);
    }

    /// <summary>Selects owned rangers.</summary>
    /// <param name="button">Actual filter button.</param>
    /// <returns>Whether the display changed.</returns>
    private bool OnRangerClick(Button button)
    {
        return SelectFilter(BattleDeploymentTradeFilter.Ranger);
    }

    /// <summary>Selects owned mages.</summary>
    /// <param name="button">Actual filter button.</param>
    /// <returns>Whether the display changed.</returns>
    private bool OnMageClick(Button button)
    {
        return SelectFilter(BattleDeploymentTradeFilter.Mage);
    }

    /// <summary>Selects owned healers.</summary>
    /// <param name="button">Actual filter button.</param>
    /// <returns>Whether the display changed.</returns>
    private bool OnHealerClick(Button button)
    {
        return SelectFilter(BattleDeploymentTradeFilter.Healer);
    }

    /// <summary>Reports unsupported source tabs without implying a completed parent chapter.</summary>
    /// <param name="button">Original detail or pet button.</param>
    /// <returns>Whether localized pending feedback was shown.</returns>
    private bool OnPendingClick(Button button)
    {
        if (!vm)
            return false;

        vm.Feedback = CommonText.Get(Config.Excel.TEXT_DEPLOYMENT_PENDING);

        return true;
    }

    /// <summary>Repeats the current original profession guidance without opening an invented page.</summary>
    /// <param name="button">Original trade-tip button.</param>
    /// <returns>Whether guidance was shown.</returns>
    private bool OnTradeTipsClick(Button button)
    {
        if (!vm)
            return false;

        vm.Feedback = vm.TradeTip;

        return true;
    }

    /// <summary>Selects the original ordered profession shortage guidance.</summary>
    /// <param name="counts">Counts in source TradeType order.</param>
    /// <param name="capacity">Actual source village deployed capacity.</param>
    /// <returns>The localized guidance identity.</returns>
    private static int TradeTip(int[] counts, int capacity)
    {
        if (counts[0] < capacity / 5f)
            return Config.Excel.TEXT_DEPLOYMENT_LACK_TANK;
        if (counts[4] < capacity / 5f)
            return Config.Excel.TEXT_DEPLOYMENT_LACK_HEALER;
        if (counts[3] < capacity / 5f)
            return Config.Excel.TEXT_DEPLOYMENT_LACK_MAGE;
        if (counts[2] < capacity / 5f)
            return Config.Excel.TEXT_DEPLOYMENT_LACK_RANGER;
        if (counts[1] < capacity / 5f)
            return Config.Excel.TEXT_DEPLOYMENT_LACK_CAPTAIN;

        return Config.Excel.TEXT_DEPLOYMENT_BALANCED;
    }

    /// <summary>Selects configured feedback without embedding product text in runtime code.</summary>
    /// <param name="status">Actual domain rejection.</param>
    /// <returns>The configured localized text identity.</returns>
    private static int TextFor(BattleDeploymentStatus status)
    {
        switch (status)
        {
            case BattleDeploymentStatus.MissingHero: return Config.Excel.TEXT_DEPLOYMENT_MISSING;
            case BattleDeploymentStatus.Ineligible: return Config.Excel.TEXT_DEPLOYMENT_INELIGIBLE;
            case BattleDeploymentStatus.ResourceUnavailable: return Config.Excel.TEXT_HERO_RESOURCE_UNAVAILABLE;
            case BattleDeploymentStatus.Capacity: return Config.Excel.TEXT_DEPLOYMENT_CAPACITY;
            case BattleDeploymentStatus.Busy: return Config.Excel.TEXT_DEPLOYMENT_BUSY;
            default: return Config.Excel.TEXT_DEPLOYMENT_INVALID;
        }
    }
}
