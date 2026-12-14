using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Coordinates the roster with the existing Home session and its single transaction owner.</summary>
public sealed partial class HomeSystem
{
    /// <summary>Guide waiting for the roster to bind its real data.</summary>
    private TaskPresentationAction heroGuide;

    /// <summary>Opens the roster through the same loader as the other Home pages.</summary>
    /// <param name="message">Validated navigation destination.</param>
    private void OnHeroEntry(HomeEntryRequested message)
    {
        if (message.route != HomeEntryRoute.Heroes)
            return;

        UISystem.GetSingleton().OpenWidget<UIHero>(OnRosterOpened);
    }

    /// <summary>Routes an original HeroMainPage command through the Home destination rules.</summary>
    /// <param name="action">Guide that owns this request until the page opens.</param>
    private void OpenGuidedRoster(TaskPresentationAction action)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var result = home.RequestRoute(HomeEntryRoute.Heroes);
        if (result != HomeEntryResult.Allowed)
        {
            if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var overlay))
                overlay.ShowFeedback(result);

            action.Complete(false);

            return;
        }

        heroGuide = action;
        UISystem.GetSingleton().OpenWidget<UIHero>(OnRosterOpened);
    }

    /// <summary>Completes the guide only after the real roster is bound.</summary>
    /// <param name="page">Loaded roster or a failed resource request.</param>
    private void OnRosterOpened(UIHero page)
    {
        var action = heroGuide;
        heroGuide = null;
        if (!page)
        {
            action?.Complete(false);

            return;
        }

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        page.Invalidate(HeroCard.Capture(home.village));
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10003, visible = true });
        action?.Complete(true);
    }

    /// <summary>Returns to camp without mutating a preview.</summary>
    /// <param name="message">Player back action.</param>
    private void OnHeroClose(ReqHeroClose message)
    {
        CloseHeroes();
    }

    /// <summary>Reuses the hero skill bubble above an actual obtained-hero page.</summary>
    /// <param name="message">Obtained identity, original slot and clicked icon position.</param>
    private void OnHeroSkill(ReqHeroSkill message)
    {
        if (!IsActive())
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home.village.heroes.Contains(message.heroId) || message.slot < 0 || message.slot > 2)
            return;

        UISystem.GetSingleton().OpenWidget<UIHero>(page =>
        {
            if (page)
                page.ShowReceivedSkill(HeroCard.Capture(home.village), message.heroId, message.slot, message.point);
        });
    }

    /// <summary>Cancels a pending open or immediately releases the roster.</summary>
    private void CloseHeroes()
    {
        heroGuide?.Complete(false);
        heroGuide = null;

        var widgets = new[] { typeof(UIHero) };
        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        if (facilityPages.Contains(10003))
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10003, visible = false });
    }

    /// <summary>Hands equipment navigation to the existing forge.</summary>
    /// <param name="message">Selected owner.</param>
    private void OnHeroEquipment(ReqHeroEquipment message)
    {
        if (message.itemId != 0)
        {
            if (!Config.Excel.blacksmithMaterialConfig.TryGetValue(message.itemId, out var row)
                || !row.JumpIDs.Contains(message.guideId))
                return;

            CloseHeroes();
            XPluginUtility.FireEvent(new ContextGuideRequested {
                sourceItemId = message.itemId,
                guideId = message.guideId
            });

            return;
        }

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home.village.heroes.Contains(message.heroId))
            return;

        CloseHeroes();
        XPluginUtility.FireEvent(new SystemActive {
            id = 10008,
            complete = new BlacksmithOpenRequested { heroId = message.heroId, buildingId = message.buildingId }
        });
    }

    /// <summary>Requests a single ownership transaction.</summary>
    /// <param name="message">Selected locked hero.</param>
    private void OnHeroCompose(ReqHeroCompose message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (UISystem.GetSingleton().TryGetWidget<UIHero>(out var page))
            PresentHero(page, message.heroId, 0, home.village.ComposeHero(message.heroId));
    }

    /// <summary>Forwards the reviewed star and the player's explicit fragment choice.</summary>
    /// <param name="message">Reviewed upgrade.</param>
    private void OnHeroUpgrade(ReqHeroUpgrade message)
    {
        if (message.expectedStar < 1 || !UISystem.GetSingleton().TryGetWidget<UIHero>(out var page))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        bool committed = home.village.UpgradeHero(message.heroId, message.expectedStar, message.useGeneral);
        PresentHero(page, message.heroId, message.expectedStar, committed);
    }

    /// <summary>Publishes only a committed transition and shows its result after refresh.</summary>
    /// <param name="page">Open roster.</param>
    /// <param name="heroId">Selected identity.</param>
    /// <param name="previous">Reviewed star or zero for activation.</param>
    /// <param name="committed">Whether the transaction succeeded.</param>
    private void PresentHero(UIHero page, int heroId, int previous, bool committed)
    {
        if (!committed)
        {
            page.ShowFeedback(CommonText.Get(Config.Excel.TEXT_HOME_INVALID));

            return;
        }

        XPluginUtility.FireEvent(new HomeVillageChanged());
        page.ShowResult(heroId, previous);
    }
}
