using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Routes row intentions independently of chapter claims.</summary>
public sealed class UIDailyTaskRow : UIWidget<VMChapterTaskRow>
{
    /// <summary>Original title and progress text.</summary>
    [SerializeField]
    private Text[] labels;

    /// <summary>Binds the actual task identity at click time.</summary>
    /// <returns>Whether both actions are installed.</returns>
    protected override bool Bind()
    {
        foreach (var text in labels)
        {
            text.color = vm.ReceiveVisible ? new Color32(79, 236, 24, 255) : new Color32(255, 245, 228, 255);
            text.GetComponent<Outline>().effectColor = vm.ReceiveVisible
                ? new Color32(14, 54, 0, 255) : new Color32(113, 86, 54, 255);
        }

        vm.JumpClick = button => vm && vm.JumpVisible && Send(new ReqDailyGoto { taskId = vm.taskId });
        vm.ReceiveClick = button => vm && vm.ReceiveVisible && Send(new ReqDailyClaim { taskId = vm.taskId });

        return true;
    }
}
