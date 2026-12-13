using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Oathx.Widget;

/// <summary>Closes only the inn page.</summary>
public sealed class ReqInnClose : UIRequestEvent { }

/// <summary>Requests current entity inputs for the selected food details.</summary>
public sealed class ReqInnRefresh : UIRequestEvent { }

/// <summary>Requests first construction.</summary>
public sealed class ReqInnRepair : UIRequestEvent { }

/// <summary>Requests one configured food batch.</summary>
public sealed class ReqInnCraft : UIRequestEvent
{
    /// <summary>Actual product identity; zero retains the historical first recipe.</summary>
    public int productId
    { get; set; }
}

/// <summary>Requests an unpaid visit by an owned hero.</summary>
public sealed class ReqInnRest : UIRequestEvent
{
    /// <summary>Actual visitor; zero selects the primary hero.</summary>
    public int heroId
    { get; set; }
}

/// <summary>Requests the persistent automatic production choice.</summary>
public sealed class ReqInnAuto : UIRequestEvent
{
    /// <summary>Desired switch value.</summary>
    public bool enabled
    { get; set; }
}

/// <summary>Cancels only one hero's unpaid waiting.</summary>
public sealed class ReqInnCancelRest : UIRequestEvent
{
    /// <summary>Actual waiting visitor.</summary>
    public int heroId
    { get; set; }
}

/// <summary>Requests the completed inn task reward.</summary>
public sealed class ReqInnClaim : UIRequestEvent { }

/// <summary>Requests an upgrade using the level displayed when the control was clicked.</summary>
public sealed class ReqInnUpgrade : UIRequestEvent
{
    /// <summary>Displayed building identity.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Displayed level to recheck at the transaction boundary.</summary>
    public int expectedLevel
    { get; set; }
}

/// <summary>Requests the contextual guide shown by the current inn page.</summary>
public sealed class ReqInnUpgradeGo : UIRequestEvent
{
    /// <summary>Guide configured by the displayed building level.</summary>
    public int guideId
    { get; set; }
}

/// <summary>Projects original lists and real per-hero services through native Widget Metadata.</summary>
[Config("Assets/Data/Widgets/Inn/UIInn.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIInn : UIWidget<VMInn>
{
    /// <summary>Existing original building details, upgrades and production display.</summary>
    [SerializeField]
    private ConsumablePagePresentation presentation;

    /// <summary>Historical material control retained for contextual guides.</summary>
    [SerializeField]
    private Button materialButton;

    /// <summary>Authored original material flight image.</summary>
    [SerializeField]
    private RectTransform flyingMaterial;

    /// <summary>Original innkeeper production target.</summary>
    [SerializeField]
    private RectTransform productionTarget;

    /// <summary>Page-owned committed-production animation.</summary>
    private Coroutine production;

    /// <summary>Display-only selected product.</summary>
    private int selectedProductId;

    /// <summary>Original clicked-material input cooldowns, owned only by this visible page.</summary>
    private readonly Dictionary<int, float> manualCooldowns = new Dictionary<int, float>();

    /// <summary>Latest committed switch projection used to construct UI intentions.</summary>
    private bool automatic;

    /// <summary>Releases page animation without canceling entity-owned services.</summary>
    public override void Deactive()
    {
        if (production != null)
            StopCoroutine(production);

        production = null;
        manualCooldowns.Clear();
        flyingMaterial.gameObject.SetActive(false);
        presentation.ShowProgress(0);

        base.Deactive();
    }

    /// <summary>Releases page-owned intentions only when the currently bound model is detached.</summary>
    /// <param name="value">Model being detached by the widget lifecycle.</param>
    public override void Unref(VM value)
    {
        if (vm && ReferenceEquals(vm, value))
        {
            presentation.BindActions(null, null);
            base.Unref(value);
        }
    }

    /// <summary>Projects committed recipes, wallets and exact service identities.</summary>
    /// <param name="inn">Existing inn rules.</param>
    /// <param name="home">Existing aggregate owner.</param>
    /// <param name="tasks">Current tracked task and upgrade prerequisites.</param>
    public void Invalidate(InnEntity inn, HomeEntity home, TaskCollectionEntity tasks)
    {
        if (!vm)
            return;

        var village = home.village;
        var state = village.Snapshot();
        var services = inn.CaptureServices(village);
        int levelNumber = village.buildings.Level(inn.buildingId);
        var level = Config.Excel.homeBuildingLevelConfig[inn.buildingId * 1000 + Math.Max(1, levelNumber)];
        if (!services.Any(service => service.productId == selectedProductId))
            selectedProductId = services.Last().productId;

        var selected = services.Single(service => service.productId == selectedProductId);
        vm.Title = string.Format(CommonText.Get(Config.Excel.TEXT_INN_LEVEL), levelNumber);
        vm.Gold = village.Count(village.configuration.GoldID).ToString();
        vm.Gem = home.Snapshot().profile.gem.ToString();
        presentation.Invalidate(level.ID, services.Sum(service => village.Count(service.productId)), selected.price);
        presentation.InvalidateUpgrade(village, tasks, level);
        vm.RepairVisible = levelNumber == 0;
        vm.BusinessVisible = levelNumber > 0;
        vm.RestVisible = levelNumber > 0;
        vm.Patient = false;
        var task = tasks.GetTrackedTask();
        bool relevant = task != null && task.configuration.TaskBuildingType == Config.ETaskBuildingType.Hotel;
        vm.TaskVisible = relevant;
        vm.TaskText = relevant
            ? string.Format(CommonText.Get(Config.Excel.TEXT_OPENING_TASK),
                Config.Excel.propLanguageById(int.Parse(task.configuration.Description)),
                task.progress, task.configuration.FinishValue) : string.Empty;
        vm.ClaimVisible = relevant && task.status == TaskStatus.Completed;
        vm.RepairCost = string.Format(CommonText.Get(Config.Excel.TEXT_INN_REPAIR),
            village.buildings.GetRepairCosts(inn.buildingId).Sum(row => row.Amount));
        vm.PriceBonus = "+" + level.PricePercent + "%";
        vm.TimeBonus = "-" + level.CutSeconds + "s";
        vm.CapacityBonus = level.Capacity.ToString();
        automatic = state.inn.automatic;
        vm.AutoSelected = automatic;
        vm.Automatic = CommonText.Get(automatic ? Config.Excel.TEXT_INN_AUTO_ON : Config.Excel.TEXT_INN_AUTO_OFF);
        RefreshRecipes(services, village);
        RefreshHeroes(home, state);
        RefreshDetail(selected, village);
        RefreshTimers(village);
    }

    /// <summary>Updates only paid clocks and page-owned input cooldowns between business changes.</summary>
    /// <param name="village">Current service clock owner.</param>
    public void RefreshTimers(HomeVillageEntity village)
    {
        if (!vm)
            return;

        long now = DateTime.UtcNow.Ticks;
        for (int index = 0; index < vm.Heroes.Count; index++)
        {
            var hero = vm.Heroes[index];
            if (village.TryGetInnVisitTiming(hero.heroId, out var phase, out _, out long endTicks)
                && phase == InnVisitPhase.Dining)
                RefreshHeroTimer(hero, phase, endTicks, now);
        }
        for (int index = 0; index < vm.Diners.Count; index++)
        {
            var diner = vm.Diners[index];
            if (!village.TryGetInnVisitTiming(diner.heroId, out _, out long startTicks, out long endTicks))
                continue;

            double seconds = Math.Max(0, (endTicks - now) / (double)TimeSpan.TicksPerSecond);
            diner.Countdown = Mathf.CeilToInt((float)seconds) + "s";
            diner.Progress = endTicks <= startTicks ? 1
                : Mathf.Clamp01((float)((now - startTicks) / (double)(endTicks - startTicks)));
        }
        for (int index = 0; index < vm.Materials.Count; index++)
        {
            var material = vm.Materials[index];
            if (!manualCooldowns.TryGetValue(material.productId, out float deadline) || deadline > Time.unscaledTime)
                continue;

            manualCooldowns.Remove(material.productId);
            material.SelectInteractable = true;
        }
    }

    /// <summary>Displays a localized transaction result.</summary>
    /// <param name="textId">Stable language identity.</param>
    public void ShowFeedback(int textId)
    {
        if (vm)
            vm.Feedback = CommonText.Get(textId);
    }

    /// <summary>Plays a material flight after an actual committed batch.</summary>
    /// <param name="productId">Actual output; zero selects the historical first recipe.</param>
    /// <param name="manual">Whether the original clicked-material cooldown applies to this batch.</param>
    public void PlayProduction(int productId = 0, bool manual = false)
    {
        if (!vm)
            return;

        if (production != null)
            StopCoroutine(production);

        int actualProductId = productId == 0 ? vm.Materials[0].productId : productId;
        if (manual)
        {
            manualCooldowns[actualProductId] = Time.unscaledTime
                + Config.Excel.homeInnSettingConfig[60017].CraftSeconds;
            var material = vm.Materials.Find(item => item.productId == actualProductId);
            material.SelectInteractable = false;
        }

        production = StartCoroutine(AnimateProduction(actualProductId));
    }

    /// <summary>Plays the original successful-upgrade effect after its real transaction.</summary>
    public void PlayUpgrade()
    {
        presentation.PlayUpgrade();
    }

    /// <summary>Binds UI intentions without owning business state.</summary>
    /// <returns>Whether the page bindings were installed.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqInnClose>;
        vm.RepairClick = Send<ReqInnRepair>;
        vm.CraftClick = OnLegacyCraft;
        vm.RestClick = OnHeroes;
        vm.ClaimClick = Send<ReqInnClaim>;
        vm.AutoClick = OnAutomatic;
        vm.HeroesCloseClick = OnHeroesClose;
        vm.Products = new VList<VMInnItem>();
        vm.Materials = new VList<VMInnItem>();
        vm.Diners = new VList<VMInnDiner>();
        vm.Heroes = new VList<VMInnHero>();
        presentation.BindActions(OnUpgradeGo, OnUpgrade);
        flyingMaterial.gameObject.SetActive(false);

        return true;
    }

    /// <summary>Sends the contextual guide identity supplied by the displayed upgrade control.</summary>
    /// <param name="guideId">Guide configured by the displayed building level.</param>
    private void OnUpgradeGo(int guideId)
    {
        Send(new ReqInnUpgradeGo { guideId = guideId });
    }

    /// <summary>Sends the displayed transaction expectation through this page's request entry.</summary>
    /// <param name="buildingId">Displayed building identity.</param>
    /// <param name="expectedLevel">Displayed level to recheck before committing.</param>
    private void OnUpgrade(int buildingId, int expectedLevel)
    {
        Send(new ReqInnUpgrade {
            buildingId = buildingId,
            expectedLevel = expectedLevel
        });
    }

    /// <summary>Refreshes bound recipe cells; only changed configuration rebuilds membership.</summary>
    /// <param name="services">Original-order recipes.</param>
    /// <param name="village">Committed inventory.</param>
    private void RefreshRecipes(BuildingService[] services, HomeVillageEntity village)
    {
        bool changed = vm.Products.Count != services.Length;
        for (int index = 0; !changed && index < services.Length; index++)
            changed = vm.Products[index].productId != services[index].productId;
        if (changed)
        {
            for (int index = vm.Products.Count - 1; index >= 0; index--)
            {
                vm.Products.RemoveAt(index);
                vm.Materials.RemoveAt(index);
            }
            foreach (var service in services)
            {
                var product = new VMInnItem
                {
                    productId = service.productId,
                    selected = OnProduct
                };

                var material = new VMInnItem
                {
                    productId = service.productId,
                    selected = OnMaterial
                };

                vm.Products.Add(product);
                vm.Materials.Add(material);
            }
        }
        foreach (var service in services)
        {
            var product = vm.Products.Find(item => item.productId == service.productId);
            product.Icon = Config.Excel.homeBuildingItemConfig[service.productId].IconPath;
            product.Stock = village.Count(service.productId).ToString();
            product.Price = service.price.ToString();
            product.Selection = selectedProductId == service.productId;
            product.SelectInteractable = true;
            var material = vm.Materials.Find(item => item.productId == service.productId);
            material.Icon = Config.Excel.homeBuildingItemConfig[service.materialId].IconPath;
            material.Stock = village.Count(service.materialId).ToString();
            material.Price = string.Empty;
            material.Selection = false;
            material.Shortage = service == services.Last() && village.Count(service.materialId) == 0;
            material.isGuideTarget = service == services[0];
            material.SelectInteractable = !manualCooldowns.ContainsKey(service.productId);
        }
    }

    /// <summary>Projects world-ready choices while retaining existing visits and actual paid room occupants.</summary>
    /// <param name="home">Existing hero owner.</param>
    /// <param name="state">One committed snapshot.</param>
    private void RefreshHeroes(HomeEntity home, HomeVillageSave state)
    {
        int[] ids = home.village.heroes.GetHeroIds().Where(id => HeroResources.WorldReady(id)
            || state.inn.visits.TryGetValue(id, out var visit) && visit.phase != InnVisitPhase.Complete).ToArray();
        for (int index = vm.Heroes.Count - 1; index >= 0; index--)
            if (!ids.Contains(vm.Heroes[index].heroId))
                vm.Heroes.RemoveAt(index);

        foreach (int id in ids)
            if (!vm.Heroes.Exists(item => item.heroId == id))
                vm.Heroes.Add(new VMInnHero { heroId = id });

        for (int index = vm.Diners.Count - 1; index >= 0; index--)
            if (!state.inn.visits.TryGetValue(vm.Diners[index].heroId, out var visit)
                || visit.phase != InnVisitPhase.Dining)
                vm.Diners.RemoveAt(index);
        foreach (var visit in state.inn.visits.Values.Where(item => item.phase == InnVisitPhase.Dining))
            if (!vm.Diners.Exists(item => item.heroId == visit.heroId))
                vm.Diners.Add(new VMInnDiner { heroId = visit.heroId });

        foreach (VMInnHero hero in vm.Heroes)
            RefreshHero(hero, state);
        foreach (VMInnDiner hero in vm.Diners)
            hero.Body = Config.Excel.blacksmithHeroConfig[hero.heroId].BodyIconPath;
    }

    /// <summary>Updates one hero's own wallet, power units and paid deadline.</summary>
    /// <param name="hero">Existing bound model.</param>
    /// <param name="state">Committed snapshot.</param>
    private static void RefreshHero(VMInnHero hero, HomeVillageSave state)
    {
        var definition = Config.Excel.blacksmithHeroConfig[hero.heroId];
        string name = CommonText.Get(definition.NameTextID);
        int power = InnEntity.ReadPower(state, hero.heroId, out int capacity);
        hero.HeroHead = definition.HeadIconPath;
        hero.HeroIdentity = string.Format(CommonText.Get(Config.Excel.TEXT_INN_HERO_STATUS),
            name, power, capacity, HomeVillageEntity.ReadHeroGold(state, hero.heroId));
        state.inn.visits.TryGetValue(hero.heroId, out var visit);
        bool active = visit != null && visit.phase != InnVisitPhase.Complete;
        hero.HeroRestVisible = !active && power < capacity;
        hero.HeroCancelVisible = active
            && (visit.phase == InnVisitPhase.GoingToWait || visit.phase == InnVisitPhase.Waiting
                || visit.phase == InnVisitPhase.GoingToRest);
        if (!active)
            hero.HeroStatus = string.Empty;
        else if (visit.phase != InnVisitPhase.Dining)
            RefreshHeroTimer(hero, visit.phase, visit.endTicks, DateTime.UtcNow.Ticks);
    }

    /// <summary>Formats only one existing hero row's current service clock.</summary>
    /// <param name="hero">Existing bound hero row.</param>
    /// <param name="phase">Current service stage.</param>
    /// <param name="endTicks">Frozen paid deadline.</param>
    /// <param name="now">One page refresh's UTC time.</param>
    private static void RefreshHeroTimer(VMInnHero hero, InnVisitPhase phase, long endTicks, long now)
    {
        if (phase == InnVisitPhase.Complete)
        {
            hero.HeroStatus = string.Empty;

            return;
        }

        string name = CommonText.Get(Config.Excel.blacksmithHeroConfig[hero.heroId].NameTextID);
        double seconds = Math.Max(0, (endTicks - now) / (double)TimeSpan.TicksPerSecond);
        int textId = phase == InnVisitPhase.GoingToRest ? Config.Excel.TEXT_INN_SERVICE_TO_REST
            : phase == InnVisitPhase.Dining ? Config.Excel.TEXT_INN_SERVICE_DINING
            : phase == InnVisitPhase.Leaving ? Config.Excel.TEXT_INN_SERVICE_LEAVING
            : Config.Excel.TEXT_INN_SERVICE_WAIT;
        hero.HeroStatus = string.Format(CommonText.Get(textId), name, seconds);
    }

    /// <summary>Projects original selected-food details.</summary>
    /// <param name="service">Actual selected recipe.</param>
    /// <param name="village">Committed inventory.</param>
    private void RefreshDetail(BuildingService service, HomeVillageEntity village)
    {
        var product = Config.Excel.homeBuildingItemConfig[service.productId];
        vm.ProductName = CommonText.Get(product.NameTextID);
        vm.ProductIcon = product.IconPath;
        vm.ProductStock = village.Count(service.productId).ToString();
        vm.MaterialStock = village.Count(service.materialId).ToString();
        vm.ProductsVisible = vm.Products.FindAll(item => village.Count(item.productId) > 0).Count > 0;
        vm.EmptyVisible = !vm.ProductsVisible;
        vm.Detail = string.Format(CommonText.Get(Config.Excel.TEXT_INN_DETAIL),
            service.recoveryPercent, service.seconds, service.price);
        vm.Energy = string.Empty;
    }

    /// <summary>Selects an actual food card for detail display.</summary>
    /// <param name="productId">Selected product.</param>
    /// <param name="button">Original card.</param>
    /// <returns>Whether the refresh intention was sent.</returns>
    private bool OnProduct(int productId, Button button)
    {
        selectedProductId = productId;

        bool sent = Send(new ReqInnRefresh());
        presentation.SelectProduct();

        return sent;
    }

    /// <summary>Sends the actual recipe identity; animation resolves that identity's current bound material card.</summary>
    /// <param name="productId">Actual output.</param>
    /// <param name="button">Clicked raw-material card.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnMaterial(int productId, Button button)
    {
        return Send(new ReqInnCraft { productId = productId });
    }

    /// <summary>Retains the existing contextual guide's first-material input adapter.</summary>
    /// <param name="button">Actual guide control.</param>
    /// <returns>Whether the recipe intention was sent.</returns>
    private bool OnLegacyCraft(Button button)
    {
        return vm.Materials.Count > 0 && OnMaterial(vm.Materials[0].productId, materialButton);
    }

    /// <summary>Requests the opposite of the last committed switch projection.</summary>
    /// <param name="button">Original automatic control.</param>
    /// <returns>Whether the intention was delivered.</returns>
    private bool OnAutomatic(Button button)
    {
        return Send(new ReqInnAuto { enabled = !automatic });
    }

    /// <summary>Opens the existing manual adaptation's owned-hero selector.</summary>
    /// <param name="button">Arrange control.</param>
    /// <returns>Whether the selector opened.</returns>
    private bool OnHeroes(Button button)
    {
        vm.HeroesVisible = true;

        return true;
    }

    /// <summary>Closes the selector without canceling actual services.</summary>
    /// <param name="button">Selector close.</param>
    /// <returns>Whether the selector closed.</returns>
    private bool OnHeroesClose(Button button)
    {
        vm.HeroesVisible = false;

        return true;
    }

    /// <summary>Displays approved post-commit production and original raw-material flight.</summary>
    /// <param name="productId">Stable product whose current bound material card owns the flight origin.</param>
    /// <returns>The page-owned visual operation.</returns>
    private IEnumerator AnimateProduction(int productId)
    {
        yield return null;

        var material = vm.Materials.Find(item => item.productId == productId);
        if (material == null)
        {
            production = null;

            yield break;
        }
        Vector3 origin = material.sourcePosition;
        vm.FlyingIcon = material.Icon;
        float elapsed = 0;
        var setting = Config.Excel.homeInnSettingConfig[60017];
        while (elapsed < setting.CraftSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            presentation.ShowProgress(Mathf.Clamp01(elapsed / setting.CraftSeconds));
            flyingMaterial.gameObject.SetActive(elapsed < setting.FlightSeconds);
            flyingMaterial.position = Vector3.Lerp(origin, productionTarget.position,
                elapsed / setting.FlightSeconds);

            yield return null;
        }

        flyingMaterial.gameObject.SetActive(false);
        presentation.ShowProgress(0);
        production = null;
    }
}
