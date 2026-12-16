using System.Collections.Generic;
using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Routes mansion actions to the current profile's village transaction boundary.</summary>
public sealed class StatueSystem : RuntimeSystem
{
    /// <summary>Distinguish our in-flight common reward from grants opened by other systems.</summary>
    private bool ownsReward;

    /// <summary>Listen for the normal Home entry and page commands.</summary>
    /// <returns>Whether routing is ready.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeEntryRequested>(OnEntry);
        Subscribe<HomeSessionClosing>(OnClosing);
        Subscribe<ReqStatue>(OnRequest);
        Subscribe<ReqStatueRewardClose>(OnRewardClose);
        Subscribe<ReqStatuePreview>(OnPreview);
        Subscribe<ReqStatuePreviewClose>(OnPreviewClose);

        return true;
    }

    /// <summary>Release the modal and pending loads before leaving the profile.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        Close();
    }

    /// <summary>Open the source mansion expansion for the active profile.</summary>
    /// <param name="message">Accepted Home destination.</param>
    private void OnEntry(HomeEntryRequested message)
    {
        if (message.route != HomeEntryRoute.Mansion || !IsActive())
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized() || !home.village.statueUnlocked)
            return;

        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIStatue>(out _))
            return;

        ui.OpenWidget<UIStatue>(page =>
        {
            if (page && home && home.IsInitialized() && home.village.statueUnlocked)
            {
                page.Enter(home.village);
                XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10021, visible = true });
            }
            else
                Close();
        });
    }

    /// <summary>Read the exact selected reward even before the mansion is unlocked.</summary>
    /// <param name="request">Reward identities captured on the original card.</param>
    private void OnPreview(ReqStatuePreview request)
    {
        var ui = UISystem.GetSingleton();
        if (!IsActive() || ui.TryGetWidget<UIStatuePreview>(out _)
            || !Config.Excel.totemConfig.TryGetValue(request.defId, out var seal))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        long id = request.instanceId;

        ui.OpenWidget<UIStatuePreview>(page =>
        {
            if (page && home && home.IsInitialized() && (ui.TryGetWidget<UIChapterReward>(out _)
                || ui.TryGetWidget<UIChapterTask>(out _) || ui.TryGetWidget<UITower>(out _)))
            {
                var item = id == 0 ? null : home.village.ReadTotems().FirstOrDefault(row => row.id == id
                    && row.defId == seal.ID);
                if ((id == 0 || item != null) && page.Present(seal, item))
                    return;
            }

            ClosePreview();
        });
    }

    /// <summary>Leave the invoking reward and its scroll position intact.</summary>
    /// <param name="request">Backdrop dismissal.</param>
    private void OnPreviewClose(ReqStatuePreviewClose request)
    {
        ClosePreview();
    }

    /// <summary>Close only the standalone reward detail.</summary>
    private static void ClosePreview()
    {
        System.Type[] widgets = new System.Type[] {
            typeof(UIStatuePreview)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Release pending UI before profile destruction.</summary>
    /// <param name="message">Departure notification.</param>
    private void OnClosing(HomeSessionClosing message)
    {
        Close();
    }

    /// <summary>Submit stable identities and the originally displayed revision.</summary>
    /// <param name="request">One user operation.</param>
    private void OnRequest(ReqStatue request)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIStatue>(out var page))
            return;

        if (request.command == StatueCommand.Close)
        {
            Close();

            return;
        }

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized() || !home.village.statueUnlocked)
        {
            Close();

            return;
        }

        var village = home.village;
        Dictionary<int, long> rewards = null;
        bool ok = request.command switch
        {
            StatueCommand.Equip => village.ReplaceTotem(request.revision, request.part, request.id),
            StatueCommand.Strengthen => village.StrengthenStatue(request.revision, request.part),
            StatueCommand.Promote => village.PromoteTotem(request.revision, request.id),
            StatueCommand.Decompose => village.DecomposeTotems(request.revision, request.ids, out rewards),
            _ => false
        };

        if (ok)
            XPluginUtility.FireEvent(new HomeVillageChanged());

        if (page)
            page.Respond(village, request, ok);

        var ui = UISystem.GetSingleton();
        if (!IsActive() || !page || rewards == null || ownsReward || ui.TryGetWidget<UIChapterReward>(out _))
            return;

        ownsReward = true;

        ui.OpenWidget<UIChapterReward>(popup =>
        {
            if (!popup)
                ownsReward = false;
            else if (!page || !home || !home.IsInitialized() || !popup.ShowStatue(rewards, page))
                CloseReward();
        });
    }

    /// <summary>Dismiss the result without replaying the batch.</summary>
    /// <param name="request">Backdrop click.</param>
    private void OnRewardClose(ReqStatueRewardClose request)
    {
        if (ownsReward)
            CloseReward();
    }

    /// <summary>Release the borrowed detail and the reward backdrop.</summary>
    private void CloseReward()
    {
        ownsReward = false;

        System.Type[] widgets = new System.Type[] {
            typeof(UIChapterReward)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Cancel the in-flight request or release the visible modal.</summary>
    private void Close()
    {
        var ui = UISystem.GetSingleton();
        bool visible = ui.TryGetWidget<UIStatue>(out _);
        if (ownsReward && (!ui.TryGetWidget<UIChapterReward>(out var reward) || reward.statueReward))
        {
            System.Type[] widgets = new System.Type[] {
                typeof(UIChapterReward),
                typeof(UIStatuePreview),
                typeof(UIStatue)
            };

            ui.CloseWidget(widgets, immediate: true);
        }
        else
        {
            System.Type[] widgets = new System.Type[] {
                typeof(UIStatuePreview),
                typeof(UIStatue)
            };

            ui.CloseWidget(widgets, immediate: true);
        }

        ownsReward = false;
        if (visible)
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10021, visible = false });
    }
}
