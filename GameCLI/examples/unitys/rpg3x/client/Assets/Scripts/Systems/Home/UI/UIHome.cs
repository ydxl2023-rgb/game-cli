using System.Globalization;
using System.Linq;
using Oathx.Widget;

/// <summary>Displays the player snapshot and current task without changing progression.</summary>
[Config("Assets/Data/Widgets/Home/UIHome.prefab", WidgetLayer.center, cacheWidget: false)]
public sealed class UIHome : UIWidget<VMHome>
{
    /// <summary>Refresh resource balances and the current task.</summary>
    /// <param name="entity">Player data owned by Master.</param>
    /// <returns>True when the view was refreshed.</returns>
    public bool Invalidate(MasterEntity entity)
    {
        if (!vm)
            return false;

        vm.GoldText = entity.GetResourceValue(70001).ToString(CultureInfo.InvariantCulture);
        vm.DiamondText = entity.GetResourceValue(70008).ToString(CultureInfo.InvariantCulture);
        vm.HornText = entity.GetResourceValue(83008).ToString(CultureInfo.InvariantCulture);
        vm.PlayerName = CommonText.Get(Config.Excel.HOME_PLAYER_ID, entity.pid);

        var task = entity.tasks.GetCurrentTask();
        vm.TaskVisible = task != null;
        if (task != null)
        {
            var config = Config.Excel.taskConfig[task.taskId];
            var chapter = Config.Excel.taskChapterConfig.Values.First(value => value.TaskIDs.Contains(task.taskId));
            vm.ChapterText = chapter.ID + "-" + (chapter.TaskIDs.IndexOf(task.taskId) + 1);
            vm.TaskText = CommonText.GetConfigured(config.Description);
            vm.TaskProgress = task.progress.ToString(CultureInfo.InvariantCulture) + "/" + config.Target;
            vm.TaskAction = CommonText.Get(entity.tasks.GetStatus(task.taskId) == TaskStatus.Ready
                ? Config.Excel.HOME_TASK_RECEIVE : Config.Excel.HOME_TASK_GO);
            if (TaskParameters.IsFacility(config.Condition) || TaskParameters.IsActivity(config.Condition))
            {
                var parameters = TaskParameters.Read(task.taskId);
                foreach (var cost in parameters.costs)
                {
                    vm.TaskProgress += " · " + CommonText.Get(cost.id)
                        + " " + cost.number;
                }

                if (TaskParameters.IsFacility(config.Condition)
                    && entity.tasks.GetStatus(task.taskId) == TaskStatus.Ready)
                    vm.TaskAction = "解锁";
            }
        }

        return true;
    }

    /// <summary>Display the result of the latest skill shortcut.</summary>
    /// <param name="message">Localized feedback supplied by the Home flow.</param>
    /// <returns>Whether the open HUD accepted the message.</returns>
    public bool ShowSkillFeedback(string message)
    {
        if (!vm)
            return false;

        vm.SkillFeedback = message;

        return true;
    }

    /// <summary>Bind the task button to its UI intent.</summary>
    /// <returns>True when the action is bound.</returns>
    protected override bool Bind()
    {
        vm.TaskClick = Send<ReqHomeTask>;
        vm.SkillClick = Send<ReqOpenCharacter>;

        return true;
    }
}

/// <summary>Requests the current task action from the Home HUD.</summary>
public sealed class ReqHomeTask : UIRequestEvent
{
}
