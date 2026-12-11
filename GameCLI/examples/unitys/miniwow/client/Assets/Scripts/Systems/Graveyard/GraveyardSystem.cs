using System.Collections;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;

/// <summary>Opens the explicit sanctuary dependency after its real Home entrance or guide.</summary>
public sealed class GraveyardOpenRequested : IEvent
{
    /// <summary>Optional exact guide whose native route reached the sanctuary.</summary>
    public TaskPresentationAction guide
    { get; set; }

    /// <summary>Whether the active sanctuary owner accepted this opening intention.</summary>
    public bool accepted
    { get; set; }
}

/// <summary>Reports only a real current sanctuary route's native arrival.</summary>
public sealed class GraveyardHeroArrived : IEvent
{
    /// <summary>Exact current world attachment that installed this route.</summary>
    public HomeGraveyardRuntime routeOwner
    { get; set; }

    /// <summary>Actual current visit identity.</summary>
    public string visitId
    { get; set; }

    /// <summary>Actual owned hero.</summary>
    public int heroId
    { get; set; }

    /// <summary>Business phase frozen when this route was installed.</summary>
    public GraveyardVisitPhase phase
    { get; set; }

    /// <summary>Whether original navigation reached its actual last corner.</summary>
    public bool arrived
    { get; set; }
}

/// <summary>Orchestrates sanctuary pages, actual world arrivals and the existing persistent village clock.</summary>
public sealed class GraveyardSystem : RuntimeSystem
{
    /// <summary>Current Home attachment clock, independent of page visibility.</summary>
    private Coroutine clock;

    /// <summary>Installs exact event handlers and requests the actual ready Home attachment.</summary>
    /// <returns>Whether the synchronous attachment request was accepted.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeSessionAvailable>(OnSessionAvailable);
        Subscribe<HomeSessionClosing>(OnSessionClosing);
        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<TaskChanged>(OnTaskChanged);
        Subscribe<HomeMainRequested>(OnMainRequested);
        Subscribe<GraveyardOpenRequested>(OnOpen);
        Subscribe<GraveyardHeroArrived>(OnHeroArrived);
        Subscribe<ReqGraveyardOpen>(OnPageOpen);
        Subscribe<ReqGraveyardRepair>(OnRepair);
        Subscribe<ReqGraveyardUpgrade>(OnUpgrade);
        Subscribe<ReqGraveyardSpeed>(OnSpeed);
        Subscribe<ReqGraveyardClose>(OnClose);
        Subscribe<ReqGraveyardInfo>(OnInformation);
        Subscribe<ReqGraveyardOverlayClose>(OnOverlayClose);
        Subscribe<HomeBuildingUpgraded>(OnBuildingUpgraded);
        Subscribe<HomeBuildingUpgradeRejected>(OnBuildingRejected);

        return InstallGraveyard();
    }

    /// <summary>Releases pages, subscriptions and scene-local handles while preserving durable deadlines.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        UninstallGraveyard();
    }

    /// <summary>Requests the existing Home session without loading a second gameplay owner.</summary>
    /// <returns>Whether the synchronous request was sent.</returns>
    private bool InstallGraveyard()
    {
        XPluginUtility.FireEvent(new HomeSessionRequested());

        return true;
    }

    /// <summary>Stops this attachment's clock and native routes without discarding saved revival identities.</summary>
    private void UninstallGraveyard()
    {
        if (clock != null)
            XCoroutine.StopCoroutine(clock);

        clock = null;
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        if (runtime)
            runtime.ReleaseGraveyardRoutes();

        ClosePages();

        System.Type[] widgets = new System.Type[]
        {
            typeof(UIGraveyardEntry)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Starts the business clock and original entry only after actual world readiness.</summary>
    /// <param name="message">Actual ready Home notification.</param>
    private void OnHomeReady(HomeReady message)
    {
        StartGraveyard();
    }

    /// <summary>Reattaches an explicitly reinstalled sanctuary to the current ready Home.</summary>
    /// <param name="message">Actual session availability response.</param>
    private void OnSessionAvailable(HomeSessionAvailable message)
    {
        StartGraveyard();
    }

    /// <summary>Releases attachment-owned resources before Home releases its existing actors.</summary>
    /// <param name="message">Actual normal shutdown notification.</param>
    private void OnSessionClosing(HomeSessionClosing message)
    {
        UninstallGraveyard();
    }

    /// <summary>Refreshes actual page inputs after a committed result.</summary>
    /// <param name="message">Actual aggregate commit notification.</param>
    private void OnVillageChanged(HomeVillageChanged message)
    {
        RefreshPages();
    }

    /// <summary>Refreshes original feature and upgrade conditions from the current task owner.</summary>
    /// <param name="message">Actual task collection change.</param>
    private void OnTaskChanged(TaskChanged message)
    {
        RefreshPages();
    }

    /// <summary>Returns to the main world without canceling any running revival.</summary>
    /// <param name="message">Actual main-view intention.</param>
    private void OnMainRequested(HomeMainRequested message)
    {
        ClosePages();
    }

    /// <summary>Starts one current clock and loads the entrance through the existing Widget owner.</summary>
    private void StartGraveyard()
    {
        if (!IsActive())
            return;

        if (clock != null)
            XCoroutine.StopCoroutine(clock);

        clock = XCoroutine.Run(UpdateGraveyard());
        var attachment = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        if (attachment && attachment.IsReady())
            attachment.AttachGraveyardRoutes();

        UISystem.GetSingleton().OpenWidget<UIGraveyardEntry>(widget =>
        {
            if (!widget)
                return;

            var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
            if (runtime && runtime.IsReady())
                runtime.BindGraveyardEntry(widget);

            RefreshPages();
        });
    }

    /// <summary>Advances the same saved deadline whether the sanctuary page is visible or closed.</summary>
    /// <returns>The current attachment's scheduling coroutine.</returns>
    private IEnumerator UpdateGraveyard()
    {
        var graveyard = XEntityManager.GetSingleton().QueryEntity<GraveyardEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var interval = new WaitForSeconds(.1f);
        while (true)
        {
            if (home.village.AdvanceGraveyard(graveyard, tasks))
                XPluginUtility.FireEvent(new HomeVillageChanged());

            RefreshPages();
            yield return interval;
        }
    }

    /// <summary>Accepts only a current ready Home attachment and this system's live scheduling ownership.</summary>
    /// <param name="message">Actual original route completion.</param>
    private void OnHeroArrived(GraveyardHeroArrived message)
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        if (clock == null || !runtime || !runtime.OwnsGraveyardRoute(message.routeOwner))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var graveyard = XEntityManager.GetSingleton().QueryEntity<GraveyardEntity>();
        if (home.village.ArriveGraveyard(graveyard, message))
            XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Accepts the existing world entrance or exact completed guide.</summary>
    /// <param name="message">Actual opening intention.</param>
    private void OnOpen(GraveyardOpenRequested message)
    {
        message.accepted = OpenPage(message.guide);
    }

    /// <summary>Accepts a registered original entrance Widget intention.</summary>
    /// <param name="message">Actual original entrance click.</param>
    private void OnPageOpen(ReqGraveyardOpen message)
    {
        OpenPage();
    }

    /// <summary>Opens the original page only while the actual feature is available.</summary>
    /// <param name="guide">Optional original guide waiting for actual page readiness.</param>
    /// <returns>Whether the existing Widget loader accepted the page.</returns>
    private bool OpenPage(TaskPresentationAction guide = null)
    {
        if (!IsActive())
            return false;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var graveyard = XEntityManager.GetSingleton().QueryEntity<GraveyardEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!home.village.buildings.IsAvailable(graveyard.buildingId, tasks))
            return false;

        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10013, visible = true });
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        if (runtime && runtime.IsReady())
            runtime.FocusGraveyard(true);

        return UISystem.GetSingleton().OpenWidget<UIGraveyard>(widget =>
        {
            if (widget)
                widget.Invalidate(graveyard, home.village, tasks);
            else
                ClosePages();

            if (guide != null)
                XPluginUtility.FireEvent(new HomeFacilityOpened { action = guide, succeeded = widget });
        });
    }

    /// <summary>Requests original construction through the unique aggregate transaction.</summary>
    /// <param name="message">Actual displayed construction click.</param>
    private void OnRepair(ReqGraveyardRepair message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var graveyard = XEntityManager.GetSingleton().QueryEntity<GraveyardEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (home.village.ConstructGraveyard(graveyard, tasks))
        {
            XPluginUtility.FireEvent(new HomeVillageChanged());
            ShowUpgrade();
        }
        else if (UISystem.GetSingleton().TryGetWidget<UIGraveyard>(out var widget))
            widget.ShowRejected();
    }

    /// <summary>Forwards the displayed expected level to the existing Building transaction owner.</summary>
    /// <param name="message">Actual displayed upgrade click.</param>
    private void OnUpgrade(ReqGraveyardUpgrade message)
    {
        var graveyard = XEntityManager.GetSingleton().QueryEntity<GraveyardEntity>();
        XPluginUtility.FireEvent(new HomeBuildingUpgradeRequested
        {
            buildingId = graveyard.buildingId,
            expectedLevel = message.expectedLevel
        });
    }

    /// <summary>Projects only the sanctuary's actual successful building change.</summary>
    /// <param name="message">Actual committed building result.</param>
    private void OnBuildingUpgraded(HomeBuildingUpgraded message)
    {
        if (message.buildingId == 60005)
            ShowUpgrade();
    }

    /// <summary>Projects only the sanctuary's actual rejected upgrade.</summary>
    /// <param name="message">Actual rejected building transaction.</param>
    private void OnBuildingRejected(HomeBuildingUpgradeRejected message)
    {
        if (message.buildingId == 60005 && UISystem.GetSingleton().TryGetWidget<UIGraveyard>(out var widget))
            widget.ShowRejected();
    }

    /// <summary>Opens the original upgrade overlay from the already committed target level.</summary>
    private void ShowUpgrade()
    {
        if (!IsActive())
            return;

        var graveyard = XEntityManager.GetSingleton().QueryEntity<GraveyardEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();

        UISystem.GetSingleton().OpenWidget<UIGraveyardUpgrade>(widget =>
        {
            if (widget)
            {
                widget.Invalidate(graveyard, home.village);
                widget.PrepareBackdrop();
            }
        });
    }

    /// <summary>Commits acceleration once using the displayed hero and visit identities.</summary>
    /// <param name="message">Actual original speed-button click.</param>
    private void OnSpeed(ReqGraveyardSpeed message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var graveyard = XEntityManager.GetSingleton().QueryEntity<GraveyardEntity>();
        var status = home.village.SpeedUpGraveyard(graveyard, message.heroId, message.visitId);
        if (status == GraveyardSpeedStatus.Applied || status == GraveyardSpeedStatus.DueCompleted)
            XPluginUtility.FireEvent(new HomeVillageChanged());

        if (UISystem.GetSingleton().TryGetWidget<UIGraveyard>(out var widget))
            widget.ShowSpeedResult(status);
    }

    /// <summary>Closes original sanctuary pages without canceling any durable deadline.</summary>
    /// <param name="message">Actual original back-button click.</param>
    private void OnClose(ReqGraveyardClose message)
    {
        ClosePages();
    }

    /// <summary>Opens the original information page through the existing Widget loader.</summary>
    /// <param name="message">Original information-button click.</param>
    private void OnInformation(ReqGraveyardInfo message)
    {
        if (!IsActive())
            return;

        UISystem.GetSingleton().OpenWidget<UIGraveyardInfo>(widget =>
        {
            if (widget)
                widget.PrepareBackdrop();
            else
                Debug.LogError("The original sanctuary information page could not be loaded.");
        });
    }

    /// <summary>Closes only overlays, retaining the actual underlying sanctuary page and revival.</summary>
    /// <param name="message">Actual overlay-background dismissal.</param>
    private void OnOverlayClose(ReqGraveyardOverlayClose message)
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIGraveyardUpgrade),
            typeof(UIGraveyardInfo)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Refreshes only currently loaded original pages from strong entity inputs.</summary>
    private void RefreshPages()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || home.village == null)
            return;

        var graveyard = XEntityManager.GetSingleton().QueryEntity<GraveyardEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIGraveyard>(out var page))
            page.Invalidate(graveyard, home.village, tasks);
        if (ui.TryGetWidget<UIGraveyardEntry>(out var entry))
            entry.Invalidate(graveyard, home, tasks);
    }

    /// <summary>Releases loading ownership, native rows and temporary pages at the normal UI boundary.</summary>
    private void ClosePages()
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIGraveyard),
            typeof(UIGraveyardUpgrade),
            typeof(UIGraveyardInfo)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10013, visible = false });
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        if (runtime && runtime.IsReady())
            runtime.FocusGraveyard(false);
    }
}
