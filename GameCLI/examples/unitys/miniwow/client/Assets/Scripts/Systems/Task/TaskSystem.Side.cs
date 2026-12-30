using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;

/// <summary>Reevaluate unlock inputs only at registration, real changes and calendar boundaries.</summary>
public sealed partial class TaskSystem
{
    /// <summary>Unscaled time of the next inexpensive calendar check.</summary>
    private float nextSideCheck;

    /// <summary>Last observed calendar day using the exploration reset offset.</summary>
    private long sideDay;

    /// <summary>Read the same calendar as the exploration server day.</summary>
    /// <returns>UTC offset adjusted calendar date in ticks.</returns>
    private static long SideDay()
    {
        int offset = Config.Excel.exploreHornSettingConfig[1].ResetUtcOffsetHours;

        return System.DateTime.UtcNow.AddHours(offset).Date.Ticks;
    }

    /// <summary>Handle midnight even when no gameplay transaction is running.</summary>
    private void CheckSideDay()
    {
        if (rewards == null || Time.unscaledTime < nextSideCheck)
            return;

        nextSideCheck = Time.unscaledTime + 1;
        if (sideDay != SideDay() && rewards is HomeVillageEntity village)
        {
            var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
            IssueSideTasks(collection, village);
        }
    }

    /// <summary>Handle area and manor unlocks reported by the installed economy.</summary>
    /// <param name="message">Committed village change.</param>
    private void OnSideInputsChanged(HomeVillageChanged message)
    {
        if (rewards is HomeVillageEntity village)
        {
            var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
            IssueSideTasks(collection, village);
        }
    }

    /// <summary>Evaluate after the active task collection and economy are both restored.</summary>
    /// <param name="collection">Restored task ledger.</param>
    /// <param name="village">Active economy.</param>
    private void IssueSideTasks(TaskCollectionEntity collection, HomeVillageEntity village)
    {
        collection.IssueEligible(village);
        sideDay = SideDay();
    }

    /// <summary>Present one completion and retire the corresponding weak guide.</summary>
    /// <param name="message">Committed progress or dispatch.</param>
    private void OnSideTaskUpdated(SideTaskUpdated message)
    {
        if (message.completed)
        {
            if (guidedTaskId == message.taskId)
            {
                guides.Cancel();
                guidedTaskId = 0;
            }

            var ui = UISystem.GetSingleton();
            if (ui.TryGetWidget<UITaskFinish>(out var announcement))
                announcement.Show(message.taskId);
            else
            {
                announcements.Enqueue(message.taskId);
                ui.OpenWidget<UITaskFinish>(OnAnnouncementsOpened);
            }
        }

        XPluginUtility.PostEvent(new TaskChanged { taskId = message.taskId });
    }
}
