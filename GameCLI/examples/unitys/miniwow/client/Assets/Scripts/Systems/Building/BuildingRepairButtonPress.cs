using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Preserves the original CommonButtonBig scale-down effect on the actual nearby confirmation.</summary>
public sealed class BuildingRepairButtonPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IPointerExitHandler
{
    /// <summary>Actual original confirmation control.</summary>
    [SerializeField]
    private Button button;

    /// <summary>Original source downEffectValue authored from the selected component.</summary>
    [SerializeField]
    private float downScale;

    /// <summary>The actual pre-press scale, including the original entrance animation.</summary>
    private Vector3 previousScale;

    /// <summary>Whether a real accepted pointer currently owns the source down effect.</summary>
    private bool pressed;

    /// <summary>Applies the source scale effect only to a real interactable confirmation.</summary>
    /// <param name="eventData">Actual accepted pointer.</param>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (!button.IsInteractable())
            return;

        previousScale = transform.localScale;
        pressed = true;
        transform.localScale = previousScale * downScale;
    }

    /// <summary>Restores the exact pre-press scale on release.</summary>
    /// <param name="eventData">Actual pointer release.</param>
    public void OnPointerUp(PointerEventData eventData)
    {
        ReleasePress();
    }

    /// <summary>Restores the source button after its accepted pointer leaves.</summary>
    /// <param name="eventData">Actual pointer exit.</param>
    public void OnPointerExit(PointerEventData eventData)
    {
        ReleasePress();
    }

    /// <summary>Releases the actual pointer effect when the original confirmation closes.</summary>
    private void OnDisable()
    {
        ReleasePress();
    }

    /// <summary>Ends only an actual accepted press.</summary>
    private void ReleasePress()
    {
        if (pressed)
        {
            transform.localScale = previousScale;
            pressed = false;
        }
    }
}
