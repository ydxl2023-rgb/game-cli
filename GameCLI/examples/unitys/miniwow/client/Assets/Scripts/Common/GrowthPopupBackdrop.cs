using System;
using System.Collections;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Owns each popup's original static screenshot and temporary parent visibility.</summary>
public sealed class GrowthPopupBackdrop : MonoBehaviour
{
    /// <summary>Original full-page screenshot below the source black overlay.</summary>
    [SerializeField]
    private RawImage snapshot;

    /// <summary>Bound native root that hides rendering while keeping the page's raycast shield alive.</summary>
    [SerializeField]
    private CanvasGroup presentation;

    /// <summary>Original full-screen shade, including the existing result dismissal control.</summary>
    [SerializeField]
    private RectTransform shade;

    /// <summary>One page-owned wait for the previous complete rendered frame.</summary>
    private Coroutine capture;

    /// <summary>Persistent native surface used only while this popup is open.</summary>
    private RenderTexture surface;

    /// <summary>Exact optional same-Popup parent canvas borrowed after capture.</summary>
    private Canvas parentCanvas;

    /// <summary>Exact optional same-Popup parent raycaster borrowed after capture.</summary>
    private GraphicRaycaster parentRaycaster;

    /// <summary>The borrowed parent's original render state, including an already-disabled state.</summary>
    private bool canvasEnabled;

    /// <summary>The borrowed parent's original interaction state.</summary>
    private bool raycasterEnabled;

    /// <summary>Whether this component currently owns the parent's temporary visibility change.</summary>
    private bool borrowed;

    /// <summary>Whether the actual static surface has been submitted for this page.</summary>
    private bool ready;

    /// <summary>Starts source entrance tracks only after the static backdrop and content become visible.</summary>
    public event Action presentationReady;

    /// <summary>Waits for an actual previous frame; loading and close ownership remain with UISystem.</summary>
    /// <param name="previous">Actual same-Popup parent, or null for a Screen background or Top result.</param>
    /// <returns>Whether this exact page acquired its first capture request.</returns>
    public bool Capture(IWidget previous)
    {
        if (!isActiveAndEnabled || capture != null || surface || ready)
            return false;

        parentCanvas = previous ? previous.GetComponent<Canvas>() : null;
        parentRaycaster = previous ? previous.GetComponent<GraphicRaycaster>() : null;
        if (previous && (!parentCanvas || !parentRaycaster))
            throw new InvalidOperationException("The growth Popup parent requires its native Canvas and raycaster.");

        FitBackdrop();
        presentation.alpha = 0;
        presentation.interactable = false;
        presentation.blocksRaycasts = true;
        capture = StartCoroutine(CaptureFrame());

        return true;
    }

    /// <summary>Reports whether a late-created reward item can start its original entrance immediately.</summary>
    /// <returns>Whether this popup's static backdrop is visible.</returns>
    public bool IsReady()
    {
        return ready;
    }

    /// <summary>Stops the one owned wait, releases all surfaces and restores exact borrowed states.</summary>
    public void Release()
    {
        if (capture != null)
            StopCoroutine(capture);

        capture = null;
        ready = false;
        presentationReady = null;
        if (snapshot)
            snapshot.texture = null;
        if (surface)
        {
            surface.Release();
            Destroy(surface);
        }

        surface = null;
        if (borrowed)
        {
            if (parentCanvas)
                parentCanvas.enabled = canvasEnabled;
            if (parentRaycaster)
                parentRaycaster.enabled = raycasterEnabled;
        }

        borrowed = false;
        parentCanvas = null;
        parentRaycaster = null;
        if (presentation)
        {
            presentation.alpha = 1;
            presentation.interactable = true;
            presentation.blocksRaycasts = true;
        }
    }

    /// <summary>Maps the actual canvas viewport even when the Widget's layout parent has zero size.</summary>
    /// <param name="target">This page's original screenshot or shade rectangle.</param>
    /// <param name="viewport">Existing full-screen root Canvas in the installed UI hierarchy.</param>
    private static void FitViewport(RectTransform target, RectTransform viewport)
    {
        var parent = (RectTransform)target.parent;
        Vector2 lower = parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.min));
        Vector2 upper = parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.max));
        target.anchorMin = new Vector2(.5f, .5f);
        target.anchorMax = target.anchorMin;
        target.pivot = target.anchorMin;
        target.anchoredPosition = (lower + upper) * .5f - parent.rect.center;
        target.sizeDelta = upper - lower;
    }

    /// <summary>Fills the current viewport and preserves the static frame's proportions with centered cropping.</summary>
    private void FitBackdrop()
    {
        var viewport = (RectTransform)snapshot.canvas.rootCanvas.transform;
        FitViewport(snapshot.rectTransform, viewport);
        FitViewport(shade, viewport);
        if (!surface)
            return;

        float sourceAspect = (float)surface.width / surface.height;
        var bounds = snapshot.rectTransform.rect;
        float viewportAspect = bounds.width / bounds.height;
        float width = viewportAspect < sourceAspect ? viewportAspect / sourceAspect : 1;
        float height = viewportAspect > sourceAspect ? sourceAspect / viewportAspect : 1;
        float x = (1 - width) * .5f;
        float y = (1 - height) * .5f;
        snapshot.uvRect = SystemInfo.graphicsUVStartsAtTop
            ? new Rect(x, 1 - y, width, -height) : new Rect(x, y, width, height);
    }

    /// <summary>Captures completed pixels before hiding the old Popup; no blur algorithm is inferred.</summary>
    /// <returns>The one page-owned completed-render-frame wait.</returns>
    private IEnumerator CaptureFrame()
    {
        yield return new WaitForEndOfFrame();

        int height = Mathf.Max(1, (int)(720f * Screen.height / Screen.width));
        var previousActive = RenderTexture.active;
        var full = RenderTexture.GetTemporary(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
        bool submitted = false;
        try
        {
            surface = new RenderTexture(720, height, 0, RenderTextureFormat.ARGB32);
            surface.name = "GrowthPopupBackdrop_" + GetInstanceID();
            surface.filterMode = FilterMode.Bilinear;
            if (!surface.Create())
                throw new InvalidOperationException("The growth popup screenshot surface could not be created.");
            ScreenCapture.CaptureScreenshotIntoRenderTexture(full);
            Graphics.Blit(full, surface);
            snapshot.texture = surface;
            FitBackdrop();
            if (parentCanvas)
            {
                canvasEnabled = parentCanvas.enabled;
                parentCanvas.enabled = false;
            }
            if (parentRaycaster)
            {
                raycasterEnabled = parentRaycaster.enabled;
                parentRaycaster.enabled = false;
            }

            borrowed = parentCanvas || parentRaycaster;
            ready = true;
            presentation.alpha = 1;
            presentation.interactable = true;
            submitted = true;
        }
        finally
        {
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(full);
            capture = null;
            if (!submitted)
                Release();
        }

        presentationReady?.Invoke();
    }

    /// <summary>Retains full-screen coverage when an open popup's viewport changes without recapturing its frame.</summary>
    private void OnRectTransformDimensionsChange()
    {
        if (isActiveAndEnabled && (capture != null || surface))
            FitBackdrop();
    }

    /// <summary>Handles forced removal as well as the framework's normal close path.</summary>
    private void OnDisable()
    {
        Release();
    }

    /// <summary>Releases idempotently when a noncached Widget is destroyed without Deactive.</summary>
    private void OnDestroy()
    {
        Release();
    }
}
