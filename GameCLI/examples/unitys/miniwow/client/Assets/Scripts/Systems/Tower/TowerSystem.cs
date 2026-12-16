using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Owns the trial tab, local request boundary and interrupted report presentation.</summary>
public sealed class TowerSystem : RuntimeSystem
{
    /// <summary>Connects only the existing Home route and tower intents.</summary>
    /// <returns>Whether registration succeeded.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeReady>(OnReady);
        Subscribe<HomeSessionClosing>(OnClosing);
        Subscribe<ReqTowerOpen>(OnEntry);
        Subscribe<ReqTower>(OnRequest);

        return true;
    }

    /// <summary>Releases pending loads and live pages before closing the profile.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        Close();
    }

    /// <summary>Settle elapsed periods and resume an acknowledged report without rerunning combat.</summary>
    /// <param name="message">Current Home session.</param>
    private void OnReady(HomeReady message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var state = home.village.ReadTower();
        if (state == null)
            return;

        XPluginUtility.FireEvent(new HomeVillageChanged());
        if (state.pending != null)
            Open(home);
    }

    /// <summary>Release UI before the village disappears.</summary>
    /// <param name="message">Closing session.</param>
    private void OnClosing(HomeSessionClosing message)
    {
        Close();
    }

    /// <summary>Recheck the posted intent against the current village.</summary>
    /// <param name="message">Validated Home entry.</param>
    private void OnEntry(ReqTowerOpen message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (home && home.IsInitialized() && home.village.towerUnlocked)
            Open(home);
    }

    /// <summary>Check the active profile once more after asynchronous page creation.</summary>
    /// <param name="home">Owning player.</param>
    private void Open(HomeEntity home)
    {
        var ui = UISystem.GetSingleton();
        if (!IsActive() || ui.TryGetWidget<UITower>(out _))
            return;

        ui.OpenWidget<UITower>(page =>
        {
            if (page && home && home.IsInitialized())
            {
                page.Prepare(home.village, loaded =>
                {
                    if (page && ui.TryGetWidget<UITower>(out var active) && active == page)
                    {
                        if (loaded && home && home.IsInitialized() && page.Enter(home.village))
                            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged {
                                systemId = 10020, visible = true
                            });
                        else
                            Close();
                    }
                });
            }
            else
                Close();
        });
    }

    /// <summary>Route economic intents to the village's single commit boundary.</summary>
    /// <param name="request">Current displayed offer or report.</param>
    private void OnRequest(ReqTower request)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UITower>(out var page))
            return;

        if (request.command == TowerCommand.Close)
        {
            Close();
            if (request.guideId > 0)
                XPluginUtility.PostEvent(new ContextGuideRequested { guideId = request.guideId });

            return;
        }

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized())
            return;

        var village = home.village;
        bool ok = request.command switch
        {
            TowerCommand.Buy => village.BuyTowerKeys(request.revision),
            TowerCommand.Save => village.SetTowerTeam(request.revision, request.team, false),
            TowerCommand.Challenge => village.SetTowerTeam(request.revision, request.team, true),
            TowerCommand.Finish => village.FinishTower(request.revision),
            TowerCommand.Sweep => village.SweepTower(request.revision, request.quantity),
            TowerCommand.Refresh => true,
            TowerCommand.Speed => village.ChangeTowerSpeed(request.revision, request.fast),
            TowerCommand.Quit => village.QuitTower(request.revision),
            _ => false
        };
        var state = village.ReadTower();
        if (state == null)
        {
            Close();

            return;
        }

        if (ok && request.command != TowerCommand.Speed && request.command != TowerCommand.Refresh)
            XPluginUtility.FireEvent(new HomeVillageChanged());

        if (page)
            page.Respond(village, state, request.command, ok);
    }

    /// <summary>Release the modal input owner and cancel in-flight loads.</summary>
    private static void Close()
    {
        var ui = UISystem.GetSingleton();
        bool visible = ui.TryGetWidget<UITower>(out _);

        System.Type[] widgets = new System.Type[] {
            typeof(UITower)
        };

        ui.CloseWidget(widgets, immediate: true);
        if (visible)
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10020, visible = false });
    }
}
