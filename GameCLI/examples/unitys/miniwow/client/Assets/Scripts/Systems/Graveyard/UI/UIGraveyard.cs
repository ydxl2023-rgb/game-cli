using System;
using System.Linq;
using Oathx.Widget;

/// <summary>Requests the original sanctuary page from its real world entrance.</summary>
public sealed class ReqGraveyardOpen : UIRequestEvent { }

/// <summary>Requests actual sanctuary construction with the original player-gold cost.</summary>
public sealed class ReqGraveyardRepair : UIRequestEvent { }

/// <summary>Requests one original building upgrade using the level displayed at click time.</summary>
public sealed class ReqGraveyardUpgrade : UIRequestEvent
{
    /// <summary>Actual displayed building level.</summary>
    public int expectedLevel
    { get; set; }
}

/// <summary>Requests acceleration for the displayed original revival identity.</summary>
public sealed class ReqGraveyardSpeed : UIRequestEvent
{
    /// <summary>Actual owner, never an item sibling index.</summary>
    public int heroId
    { get; set; }

    /// <summary>Actual displayed visit identity.</summary>
    public string visitId
    { get; set; }
}

/// <summary>Closes the original sanctuary page without changing its durable visits.</summary>
public sealed class ReqGraveyardClose : UIRequestEvent { }

/// <summary>Opens the original sanctuary explanation.</summary>
public sealed class ReqGraveyardInfo : UIRequestEvent { }

/// <summary>Closes only the original explanation or successful-upgrade overlay.</summary>
public sealed class ReqGraveyardOverlayClose : UIRequestEvent { }

/// <summary>Projects the original sanctuary page and real waiting/reviving item states.</summary>
[Config("Assets/Data/Widgets/Graveyard/UIGraveyard.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIGraveyard : UIWidget<VMGraveyard>
{
    /// <summary>Displayed building level rechecked by the aggregate when upgrading.</summary>
    private int currentLevel;

    /// <summary>Detaches populated native rows on the framework's actual close path.</summary>
    /// <param name="value">The current model being released.</param>
    public override void Unref(VM value)
    {
        if (!vm || !ReferenceEquals(vm, value))
            return;

        if (vm.Heroes != null)
            while (vm.Heroes.Count > 0)
                vm.Heroes.RemoveAt(vm.Heroes.Count - 1);

        base.Unref(value);
    }

    /// <summary>Projects actual building costs, conditions and same-owner visit data.</summary>
    /// <param name="graveyard">Existing sanctuary rule owner.</param>
    /// <param name="village">Existing authoritative village transaction owner.</param>
    /// <param name="tasks">Current feature prerequisites.</param>
    public void Invalidate(GraveyardEntity graveyard, HomeVillageEntity village, TaskCollectionEntity tasks)
    {
        if (!vm)
            return;

        currentLevel = village.buildings.Level(graveyard.buildingId);
        var setting = Config.Excel.homeGraveyardSettingConfig[graveyard.buildingId];
        vm.Title = string.Format(CommonText.Get(Config.Excel.TEXT_GRAVEYARD_LEVEL), currentLevel);
        vm.RepairVisible = currentLevel == 0;
        int nextId = graveyard.buildingId * 1000 + currentLevel + 1;
        bool nextExists = Config.Excel.homeBuildingLevelConfig.ContainsKey(nextId);
        var requirement = currentLevel == 0 ? null
            : village.GetBuildingUpgradeRequirement(graveyard.buildingId, tasks);
        bool available = village.buildings.IsAvailable(graveyard.buildingId, tasks);
        vm.UpgradeVisible = currentLevel > 0 && nextExists && requirement == null;
        vm.CostVisible = nextExists && available && requirement == null;
        vm.UpgradeInteractable = available && requirement == null;
        vm.Condition = !available ? CommonText.Get(Config.Excel.TEXT_GRAVEYARD_LOCKED)
            : requirement == null ? string.Empty : CommonText.Get(requirement.DescriptionTextID);
        long cost = nextExists ? Config.Excel.homeBuildingCostConfig.Values
            .Where(row => row.LevelID == nextId).Sum(row => row.Amount) : 0;
        vm.Cost = !nextExists ? string.Empty : village.Count(setting.GoldID) < cost
            ? "<color=#FD2B2B>" + cost + "</color>" : cost.ToString();
        RefreshHeroes(village, setting);
    }

    /// <summary>Displays the actual rejected transaction without changing any business state.</summary>
    /// <param name="status">Actual acceleration result.</param>
    public void ShowSpeedResult(GraveyardSpeedStatus status)
    {
        if (!vm)
            return;

        vm.Feedback = status == GraveyardSpeedStatus.Insufficient
            ? CommonText.Get(Config.Excel.TEXT_GRAVEYARD_INSUFFICIENT)
            : status == GraveyardSpeedStatus.Stale
                ? CommonText.Get(Config.Excel.TEXT_GRAVEYARD_CHANGED) : string.Empty;
    }

    /// <summary>Displays a real construction or upgrade rejection.</summary>
    public void ShowRejected()
    {
        if (vm)
            vm.Feedback = CommonText.Get(Config.Excel.TEXT_BUILDING_UPGRADE_REJECTED);
    }

    /// <summary>Binds user intentions through the existing registered Widget sender.</summary>
    /// <returns>Whether the actual model received its input bindings.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqGraveyardClose>;
        vm.RepairClick = Send<ReqGraveyardRepair>;
        vm.InfoClick = Send<ReqGraveyardInfo>;
        vm.UpgradeClick = button => Send(new ReqGraveyardUpgrade { expectedLevel = currentLevel });
        vm.Heroes = new VList<VMGraveyardHero>();

        return true;
    }

    /// <summary>Maintains existing row bindings while projecting changing actual deadlines.</summary>
    /// <param name="village">Current actual hero and visit owner.</param>
    /// <param name="setting">Original acceleration currency and price.</param>
    private void RefreshHeroes(HomeVillageEntity village, Config.HomeGraveyardSetting setting)
    {
        var visits = village.CaptureGraveyardVisits()
            .Where(visit => visit.phase != GraveyardVisitPhase.Complete)
            .OrderBy(visit => visit.phase == GraveyardVisitPhase.Reviving ? 0 : 1)
            .ThenBy(visit => visit.order).ToArray();
        int count = visits.Length;
        for (int index = 0; index < 20 - count; index++)
            count++;

        while (vm.Heroes.Count < count)
            vm.Heroes.Add(new VMGraveyardHero());
        while (vm.Heroes.Count > count)
            vm.Heroes.RemoveAt(vm.Heroes.Count - 1);

        long now = DateTime.UtcNow.Ticks;
        for (int index = 0; index < count; index++)
        {
            var row = vm.Heroes[index];
            var visit = index < visits.Length ? visits[index] : null;
            row.heroId = visit == null ? 0 : visit.heroId;
            row.visitId = visit == null ? null : visit.visitId;
            row.OccupiedVisible = visit != null;
            row.EmptyVisible = visit == null;
            row.ReviveVisible = visit != null && visit.phase == GraveyardVisitPhase.Reviving;
            row.WaitVisible = visit != null && visit.phase != GraveyardVisitPhase.Reviving;
            if (visit == null)
                continue;

            var definition = Config.Excel.blacksmithHeroConfig[visit.heroId];
            var hero = village.heroes.Find(visit.heroId);
            row.Portrait = definition.HeadIconPath;
            row.Identity = string.Format(CommonText.Get(Config.Excel.TEXT_GRAVEYARD_HERO),
                CommonText.Get(definition.NameTextID), hero.health, hero.maxHealth);
            row.Progress = visit.endTicks <= visit.startTicks ? 0
                : UnityEngine.Mathf.Clamp01((float)((now - visit.startTicks)
                    / (double)(visit.endTicks - visit.startTicks)));
            row.Countdown = TimeSpan.FromTicks(Math.Max(0, visit.endTicks - now)).ToString(@"mm\:ss");
            row.SpeedInteractable = row.ReviveVisible && village.Count(setting.GoldID) >= setting.SpeedUpCost;
            row.SpeedCost = row.SpeedInteractable ? setting.SpeedUpCost.ToString()
                : "<color=#B00000>" + setting.SpeedUpCost + "</color>";
        }
    }
}
