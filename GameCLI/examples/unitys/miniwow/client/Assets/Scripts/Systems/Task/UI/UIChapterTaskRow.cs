using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Routes actions from an issued task without capturing a mutable list index.</summary>
public sealed class UIChapterTaskRow : UIWidget<VMChapterTaskRow>
{
    /// <summary>Original progress text with its status-dependent color.</summary>
    [SerializeField]
    private Text progressLabel;

    /// <summary>Only overflowing reward strips own horizontal input.</summary>
    [SerializeField]
    private ScrollRect rewards;

    /// <summary>Binds each action once for this row's lifetime.</summary>
    /// <returns>Whether the action bindings were installed.</returns>
    protected override bool Bind()
    {
        rewards.enabled = vm.Rewards.Count > 2;
        vm.JumpClick = OnJump;
        vm.ReceiveClick = OnReceive;
        progressLabel.color = vm.JumpVisible ? new Color32(176, 0, 0, 255) : new Color32(36, 110, 0, 255);

        return true;
    }

    /// <summary>Passes the currently active task to the page owner.</summary>
    /// <param name="button">The actual jump button.</param>
    /// <returns>Whether navigation was requested.</returns>
    private bool OnJump(Button button)
    {
        if (!vm)
            return false;

        return vm.JumpVisible && Send(new ReqChapterTaskJump { taskId = vm.taskId });
    }

    /// <summary>Requests a claim only while the bound task is awaiting receipt.</summary>
    /// <param name="button">The actual receive button.</param>
    /// <returns>Whether the claim request was sent.</returns>
    private bool OnReceive(Button button)
    {
        if (!vm)
            return false;

        return vm.ReceiveVisible && Send(new ReqChapterTaskClaim { taskId = vm.taskId });
    }
}
