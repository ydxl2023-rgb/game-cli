using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Owns the chapter page, its return path and the original popup reward channel.</summary>
public sealed partial class TaskSystem
{
    /// <summary>Opens the list from the separate chapter plate.</summary>
    /// <param name="message">Home button intent.</param>
    private void OnChapterTaskOpen(ReqChapterTaskOpen message)
    {
        guides.Cancel();
        guidedTaskId = 0;
        UISystem.GetSingleton().OpenWidget<UIChapterTask>(OnChapterTaskOpened);
    }

    /// <summary>Reads the latest collection after the native widget becomes ready.</summary>
    /// <param name="page">Loaded chapter task page.</param>
    private void OnChapterTaskOpened(UIChapterTask page)
    {
        if (!page)
            return;

        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (page.Invalidate(collection, true))
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged {
                systemId = TaskConfigurationIds.system,
                visible = true
            });
    }

    /// <summary>Refreshes committed progress while preserving the current scroll position.</summary>
    /// <param name="message">An issued task or chapter changed.</param>
    private void OnChapterTaskChanged(TaskChanged message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIChapterTask>(out var page))
            return;

        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        page.Invalidate(collection, false);
    }

    /// <summary>Returns to Home before dispatching the active row's original guide.</summary>
    /// <param name="message">The row's immutable issued identity.</param>
    private void OnChapterTaskJump(ReqChapterTaskJump message)
    {
        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!collection.IsChapterTask(message.taskId) || !collection.IsActive(message.taskId))
            return;

        CloseChapter();
        XPluginUtility.FireEvent(new HomeMainRequested());
        if (collection.GetTask(message.taskId).configuration.GuideID != 0)
            OnGuide(new TaskGuideRequested { taskId = message.taskId });
    }

    /// <summary>Requests one transaction for an issued chapter row.</summary>
    /// <param name="message">The clicked task identity.</param>
    private void OnChapterTaskClaim(ReqChapterTaskClaim message)
    {
        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (collection.IsChapterTask(message.taskId)
            && collection.GetTask(message.taskId).status == TaskStatus.Completed)
            OnClaim(new TaskClaimRequested { taskId = message.taskId, fromChapter = true });
    }

    /// <summary>Shows the committed bundle without granting it again.</summary>
    /// <param name="row">Configuration captured before a possible chapter transition.</param>
    private void ShowChapterReward(Config.Task row)
    {
        CloseChapterReward();

        UISystem.GetSingleton().OpenWidget<UIChapterReward>(page =>
        {
            if (!page || !page.Invalidate(row.Rewards, null, row.ID))
            {
                CloseChapterReward();
                XPluginUtility.PostEvent(new ChapterRewardDismissed());
            }
        });
    }

    /// <summary>Returns to the already refreshed chapter list.</summary>
    /// <param name="message">Reward overlay dismissal.</param>
    private void OnChapterRewardClose(ReqChapterRewardClose message)
    {
        CloseChapterReward();
        XPluginUtility.PostEvent(new ChapterRewardDismissed());
    }

    /// <summary>Releases the old screenshot before returning or showing a new batch.</summary>
    private static void CloseChapterReward()
    {
        System.Type[] widgets = {
            typeof(UIChapterReward)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Releases the chapter page on a user dismissal.</summary>
    /// <param name="message">Page close intent.</param>
    private void OnChapterTaskClose(ReqChapterTaskClose message)
    {
        CloseChapter();
    }

    /// <summary>Cancels outstanding widget loads before the Home session is released.</summary>
    /// <param name="message">End of the owning Home session.</param>
    private void OnHomeClosing(HomeSessionClosing message)
    {
        CloseChapter();
    }

    /// <summary>Closes child first and restores the Home input owner.</summary>
    private void CloseChapter()
    {
        var ui = UISystem.GetSingleton();
        bool visible = ui.TryGetWidget<UIChapterTask>(out _);

        System.Type[] pages = {
            typeof(UIChapterReward),
            typeof(UIChapterTask)
        };

        ui.CloseWidget(pages, immediate: true);
        if (visible)
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged {
                systemId = TaskConfigurationIds.system,
                visible = false
            });
    }
}
