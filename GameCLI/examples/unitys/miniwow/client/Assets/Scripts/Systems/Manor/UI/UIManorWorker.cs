using Oathx.Widget;
using UnityEngine;

/// <summary>Worker card mounted by the existing list synchronizer.</summary>
public sealed class UIManorWorker : UIWidget<VMManorWorker>
{
    /// <summary>Finger on the roster's existing selection control.</summary>
    [SerializeField]
    private TaskGuideTarget guideTarget;

    /// <summary>Release the first visible slot before recycling this worker.</summary>
    /// <param name="model">Worker previously bound to this card.</param>
    public override void Unref(VM model)
    {
        if (guideTarget)
            guideTarget.BindKey(string.Empty);

        base.Unref(model);
    }

    /// <summary>Expose only the first roster row, never the shared dispatch cards.</summary>
    /// <returns>Whether the current worker presentation is ready.</returns>
    protected override bool Bind()
    {
        guideTarget.BindKey(vm.firstInRoster ? "Manor/ManorWorkerBagPage/list/0" : string.Empty);

        return true;
    }

    /// <summary>Release any live binding when the parent closes.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
