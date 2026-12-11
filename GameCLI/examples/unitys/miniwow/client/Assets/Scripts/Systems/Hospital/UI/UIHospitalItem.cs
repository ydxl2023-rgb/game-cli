using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Forwards the current original medicine or material card's actual recipe identity.</summary>
public sealed class UIHospitalItem : UIWidget<VMHospitalItem>
{
    /// <summary>Original20-pixel material bubble offset converted to the established1080-wide canvas.</summary>
    private const float bubbleInset = 30;

    /// <summary>Existing contextual guide attached only to the actual material cell.</summary>
    [SerializeField]
    private TaskGuideTarget guideTarget;

    /// <summary>Binds the current cell once through native Metadata.</summary>
    /// <returns>Whether the input binding was installed.</returns>
    protected override bool Bind()
    {
        vm.SelectClick = OnSelect;
        if (guideTarget)
            guideTarget.Select(vm.isGuideTarget);

        return true;
    }

    /// <summary>Updates the visible flight origin and current first-material guide selection.</summary>
    private void LateUpdate()
    {
        if (!vm)
            return;

        CaptureOrigin();
        if (guideTarget)
            guideTarget.Select(vm.isGuideTarget);
    }

    /// <summary>Forwards actual identity without consuming inventory.</summary>
    /// <param name="button">Clicked medicine or material control.</param>
    /// <returns>Whether the owning page accepted the intention.</returns>
    private bool OnSelect(Button button)
    {
        CaptureOrigin();

        return vm.selected != null && vm.selected(vm.productId, button);
    }

    /// <summary>Captures the actual current card center and dimensions for its original post-commit flight.</summary>
    private void CaptureOrigin()
    {
        var rect = (RectTransform)transform;
        vm.sourcePosition = rect.TransformPoint(rect.rect.center);
        vm.sourceSize = rect.rect.size;
        vm.sourceBubblePosition = rect.TransformPoint(new Vector2(rect.rect.center.x,
            rect.rect.yMax - bubbleInset));
    }
}
