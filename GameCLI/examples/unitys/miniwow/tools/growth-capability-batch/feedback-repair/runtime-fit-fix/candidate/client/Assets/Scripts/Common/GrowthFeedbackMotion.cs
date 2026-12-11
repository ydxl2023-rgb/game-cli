using Oathx.Widget;
using UnityEngine;

/// <summary>Stable native state identity for the original TipsBar transition.</summary>
public static class GrowthFeedbackAnimationNames
{
    /// <summary>Native state created from the original TipsBar.in curves.</summary>
    public const string entrance = "GrowthFeedbackIn";
}

/// <summary>Plays the original two-second TipsBar transition without owning any gameplay state.</summary>
public sealed class GrowthFeedbackMotion : MonoBehaviour
{
    /// <summary>Actual nested canvas assigned after the owning page has been attached and activated.</summary>
    [SerializeField]
    private Canvas layer;

    /// <summary>Page-owned native playback, disabled with the actual feedback owner.</summary>
    [SerializeField]
    private Animator motion;

    /// <summary>Replays the source transition after the owning Widget has projected its current message.</summary>
    public void Play()
    {
        gameObject.SetActive(true);
        var rectangle = (RectTransform)transform;
        rectangle.anchorMin = Vector2.zero;
        rectangle.anchorMax = Vector2.one;
        rectangle.pivot = new Vector2(.5f, .5f);
        var parent = (RectTransform)rectangle.parent;
        var viewport = (RectTransform)layer.rootCanvas.transform;
        Vector2 lower = parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.min));
        Vector2 upper = parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.max));
        rectangle.offsetMin = lower - parent.rect.min;
        rectangle.offsetMax = upper - parent.rect.max;

        motion.enabled = true;
        motion.Rebind();
        motion.Play(GrowthFeedbackAnimationNames.entrance, 0, 0f);
        motion.Update(0f);

        layer.overrideSorting = true;
        layer.sortingOrder = (int)WidgetLayer.topmost + 499;
    }

    /// <summary>Closes the presentation when its actual native transition has completed.</summary>
    private void Update()
    {
        if (motion.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f)
            gameObject.SetActive(false);
    }

    /// <summary>Stops playback when the tip finishes or its owning page closes.</summary>
    private void OnDisable()
    {
        motion.enabled = false;
    }
}
