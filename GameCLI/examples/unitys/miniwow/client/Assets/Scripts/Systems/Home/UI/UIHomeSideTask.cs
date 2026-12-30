using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects the first claimable or active side task without changing chapter tracking.</summary>
public sealed class UIHomeSideTask : UIWidget<VMHomeSideTask>
{
    /// <summary>Source status gear pairs in the plate and reward frame.</summary>
    [SerializeField]
    private GameObject[] activeArt;

    /// <summary>Source status gear pairs for a claimable task.</summary>
    [SerializeField]
    private GameObject[] completeArt;

    /// <summary>Identity of the row that actually received the click.</summary>
    private int displayedSideTask;

    /// <summary>State rendered with the last projected identity.</summary>
    private TaskStatus displayedSideStatus;

    /// <summary>Last rendered value within that task.</summary>
    private long displayedProgress;

    /// <summary>Prevent a second click from consuming the next task in the same frame.</summary>
    private int clickedFrame = -1;

    /// <summary>Updates the original status gears and the first completion reward.</summary>
    /// <param name="task">Selected live side task, or null when the plate should be hidden.</param>
    public void Invalidate(TaskEntity task)
    {
        if (!vm)
            return;

        if (task == null)
        {
            if (displayedSideTask != 0)
            {
                displayedSideTask = 0;
                vm.SideTaskReward = null;
                gameObject.SetActive(false);
            }

            return;
        }

        var row = task.configuration;
        if (displayedSideTask == row.ID && displayedSideStatus == task.status && displayedProgress == task.progress)
            return;

        displayedSideTask = row.ID;
        displayedSideStatus = task.status;
        displayedProgress = task.progress;
        bool completed = task.status == TaskStatus.Completed;
        foreach (var art in activeArt)
            art.SetActive(!completed);
        foreach (var art in completeArt)
            art.SetActive(completed);

        string label = Config.Excel.propLanguageById(int.Parse(row.Description));
        string progress = string.Format(CommonText.Get(Config.Excel.TEXT_OPENING_TASK),
            label, " " + task.progress, row.FinishValue + " ");
        if (completed)
        {
            string value = "( " + task.progress + "/" + row.FinishValue + " )";
            progress = progress.Replace(value, "<color=#4FEC18>" + value + "</color>");
        }

        vm.SideTaskProgress = progress;
        bool reward = row.Rewards.Count > 0;
        string quantity = reward ? row.Rewards[0].Num.ToString() : "0";
        vm.SideTaskCount = completed ? quantity : "<color=#FFF5E4>" + quantity + "</color>";
        vm.SideTaskReward = reward ? Config.Excel.taskRewardDisplayConfig[row.Rewards[0].Id].IconPath : null;
        gameObject.SetActive(true);
    }

    /// <summary>Starts hidden until the installed collection supplies an eligible task.</summary>
    /// <returns>Whether the plate has a model.</returns>
    protected override bool Bind()
    {
        if (!vm)
            return false;

        displayedSideTask = 0;
        gameObject.SetActive(false);
        vm.SideTaskClick = OnSideTaskClick;

        return true;
    }

    /// <summary>Revalidate the displayed identity and state in the same Home request path.</summary>
    /// <param name="button">Original side-task button.</param>
    /// <returns>Whether the shortcut request was delivered.</returns>
    private bool OnSideTaskClick(Button button)
    {
        if (displayedSideTask == 0 || clickedFrame == Time.frameCount)
            return false;

        clickedFrame = Time.frameCount;

        return Send(new ReqHomeShortcut {
            route = HomeShortcut.Task,
            taskId = displayedSideTask,
            taskStatus = displayedSideStatus
        });
    }
}
