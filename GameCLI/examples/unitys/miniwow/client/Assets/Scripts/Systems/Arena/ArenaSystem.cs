using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Owns the trial tab, local request boundary and interrupted report presentation.</summary>
public sealed class ArenaSystem : RuntimeSystem
{
    /// <summary>Connects only the existing Home route and arena intents.</summary>
    /// <returns>Whether registration succeeded.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeReady>(OnReady);
        Subscribe<HomeSessionClosing>(OnClosing);
        Subscribe<HomeEntryRequested>(OnEntry);
        Subscribe<HomeFacilityPresentationChanged>(OnPresentation);
        Subscribe<ReqArena>(OnRequest);

        return true;
    }

    /// <summary>Releases pending loads and live pages before closing the profile.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        Close();
    }

    /// <summary>Keep the trial page covering Home until the tower has a bound first frame.</summary>
    /// <param name="message">Committed facility visibility.</param>
    private void OnPresentation(HomeFacilityPresentationChanged message)
    {
        if (message.visible && message.systemId == 10020 && UISystem.GetSingleton().TryGetWidget<UIArena>(out _))
            Close();
    }

    /// <summary>Settle elapsed periods and resume an acknowledged report without rerunning combat.</summary>
    /// <param name="message">Current Home session.</param>
    private void OnReady(HomeReady message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var state = home.village.ReadArena();
        if (state == null)
            return;

        XPluginUtility.FireEvent(new HomeVillageChanged());
        if (state.pending != 0)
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
    private void OnEntry(HomeEntryRequested message)
    {
        if (message.route != HomeEntryRoute.PlayMode)
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (home && home.IsInitialized() && home.village.arenaUnlocked)
            Open(home);
    }

    /// <summary>Check the active profile once more after asynchronous page creation.</summary>
    /// <param name="home">Owning player.</param>
    private void Open(HomeEntity home)
    {
        var ui = UISystem.GetSingleton();
        if (!IsActive() || ui.TryGetWidget<UIArena>(out _))
            return;

        ui.OpenWidget<UIArena>(page =>
        {
            if (page && home && home.IsInitialized())
            {
                page.Prepare(home.village, loaded =>
                {
                    if (page && ui.TryGetWidget<UIArena>(out var active) && active == page)
                    {
                        if (loaded && home && home.IsInitialized() && page.Enter(home.village))
                            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged {
                                systemId = 10019, visible = true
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
    private void OnRequest(ReqArena request)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIArena>(out var page))
            return;

        if (request.command == ArenaCommand.Close)
        {
            Close();

            return;
        }

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized())
            return;

        var village = home.village;
        ArenaRecord record = null;
        bool ok = request.command switch
        {
            ArenaCommand.Buy => village.BuyArenaTicket(request.revision),
            ArenaCommand.Refresh => village.RefreshArena(request.revision),
            ArenaCommand.Exchange => village.ExchangeArena(request.revision, request.shop, request.quantity),
            ArenaCommand.Save => village.SetArenaDefense(request.revision, request.team),
            ArenaCommand.Challenge => village.ChallengeArena(request.revision, request.id, request.team, out record),
            ArenaCommand.Finish => village.FinishArena(request.id),
            ArenaCommand.Speed => village.SetArenaSpeed(request.fast),
            ArenaCommand.Rollover => true,
            _ => false
        };
        var state = village.ReadArena();
        if (state == null)
        {
            Close();

            return;
        }

        if (ok && request.command != ArenaCommand.Speed)
            XPluginUtility.FireEvent(new HomeVillageChanged());

        if (page)
            page.Respond(village, state, request.command, ok, record);
    }

    /// <summary>Release the modal input owner and cancel in-flight loads.</summary>
    private static void Close()
    {
        var ui = UISystem.GetSingleton();
        bool visible = ui.TryGetWidget<UIArena>(out _);

        System.Type[] widgets = new System.Type[] {
            typeof(UIArena)
        };

        ui.CloseWidget(widgets, immediate: true);
        if (visible)
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10019, visible = false });
    }
}
