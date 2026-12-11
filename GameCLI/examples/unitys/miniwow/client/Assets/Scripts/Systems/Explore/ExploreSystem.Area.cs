using System;
using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Coordinates original area pages and covered-map handoff through existing Widget ownership.</summary>
public sealed partial class ExploreSystem
{
    /// <summary>Accepted guide action owned until a real area selection or cancellation.</summary>
    private TaskPresentationAction areaGuide;

    /// <summary>Opens the original map from its actual switch-map intention.</summary>
    /// <param name="message">Original map-switch request.</param>
    private void OnAreaOpen(ReqExploreAreaOpen message)
    {
        if (!IsActive() || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>())
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        home.village.InitializeExploreAreas(explore);

        UISystem.GetSingleton().OpenWidget<UIExploreBigMap>(widget =>
        {
            if (widget)
                widget.Invalidate(explore, home.village);
            else if (areaGuide != null)
            {
                areaGuide.Complete(false);
                areaGuide = null;
            }
        });
    }

    /// <summary>Commits only the real selected area and then plays the original cloud-covered page replacement.</summary>
    /// <param name="message">Actual original area mount intention.</param>
    private void OnAreaSelect(ReqExploreAreaSelect message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIExploreBigMap>(out var widget)
            || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>())
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        long now = DateTime.UtcNow.Ticks;
        home.village.InitializeExploreAreas(explore);
        var status = home.village.SelectExploreArea(explore, message.areaId, now);
        if (status == ExploreAreaSelectStatus.Locked)
        {
            widget.ShowLocked(explore.ReadAreas(home.village.Snapshot(), now)
                .Single(item => item.configId == message.areaId));

            return;
        }
        if (status != ExploreAreaSelectStatus.Applied && status != ExploreAreaSelectStatus.AlreadySelected)
            return;

        if (status == ExploreAreaSelectStatus.Applied)
        {
            ReportProgress();
            XPluginUtility.FireEvent(new HomeVillageChanged());
        }
        if (areaGuide != null && status == ExploreAreaSelectStatus.Applied
            && message.areaId == checked((int)areaGuide.argument.AsNumber()))
        {
            areaGuide.Complete(true);
            areaGuide = null;
        }
        if (!IsActive())
            return;

        UISystem.GetSingleton().OpenWidget<UIExploreCloud>(cloud =>
        {
            if (cloud)
                cloud.Begin(OnAreaCovered);
        });
    }

    /// <summary>Replaces only presentation while the original source clouds cover the screen.</summary>
    private void OnAreaCovered()
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIExploreBigMap)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);

        XPluginUtility.FireEvent(new ExploreAreaSelected());
    }

    /// <summary>Records a view only after the actual map background and detail scene are initialized.</summary>
    /// <param name="message">Actual resource-ready map acknowledgement.</param>
    private void OnAreaViewed(ReqExploreAreaViewed message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var widget)
            || widget.DisplayedArea() != message.areaId)
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        if (message.areaId == explore.ReadCurrentArea(home.village.Snapshot())
            && home.village.MarkExploreAreaViewed(explore, message.areaId))
            XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Closes the original map without changing business selection.</summary>
    /// <param name="message">Actual original Back intention.</param>
    private void OnAreaClose(ReqExploreAreaClose message)
    {
        if (areaGuide != null)
        {
            areaGuide.Complete(false);
            areaGuide = null;
        }

        System.Type[] widgets = new System.Type[]
        {
            typeof(UIExploreBigMap)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Releases the completed cloud overlay through the framework's existing owner map.</summary>
    /// <param name="message">Actual completed source cloud transition.</param>
    private void OnCloudClose(ReqExploreCloudClose message)
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIExploreCloud)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Accepts the generic configured exploration-area guide operation.</summary>
    /// <param name="message">Existing typed task presentation request.</param>
    private void OnAreaPresentation(TaskPresentationRequested message)
    {
        if (message.action.operation != TaskPresentation.SelectExploreArea)
            return;

        if (!IsActive() || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>())
        {
            message.accepted = true;
            message.action.Complete(false);

            return;
        }

        areaGuide = message.action;
        message.accepted = true;
        OnAreaOpen(new ReqExploreAreaOpen());
    }

    /// <summary>Releases only the exact guide action that owns this area presentation.</summary>
    /// <param name="message">Existing typed cancellation.</param>
    private void OnAreaPresentationCancelled(TaskPresentationCancelled message)
    {
        if (!ReferenceEquals(areaGuide, message.action))
            return;

        areaGuide = null;

        System.Type[] widgets = new System.Type[]
        {
            typeof(UIExploreBigMap)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Refreshes actual unlocks while retaining the user's current drag position.</summary>
    private void RefreshAreaPage()
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIExploreBigMap>(out var widget))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        widget.Invalidate(explore, home.village);
    }

    /// <summary>Releases owned area pages and an accepted guide handle when Home closes.</summary>
    private void CloseAreaPages()
    {
        if (areaGuide != null)
        {
            areaGuide.Complete(false);
            areaGuide = null;
        }

        System.Type[] widgets = new System.Type[]
        {
            typeof(UIExploreCloud),
            typeof(UIExploreBigMap)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }
}
