using UnityEngine;
using UnityEngine.UI;

/// <summary>Non-interactive diagnostics on an independent canvas.</summary>
internal sealed class FrameRateDisplay
{
    /// <summary>Timing readout on its own canvas.</summary>
    private Text label;

    /// <summary>Move diagnostics clear of the expedition results without changing the F8 preference.</summary>
    internal static bool settlementVisible;
    private bool atTop;

    /// <summary>Start of the sampling interval in seconds.</summary>
    private double start;

    /// <summary>Time of the last rendered update.</summary>
    private double previous;

    /// <summary>Longest frame in the interval in seconds.</summary>
    private double peak;

    /// <summary>Frames observed in the current interval.</summary>
    private int frames;

    /// <summary>Measure wall time including stalls and refresh twice per second.</summary>
    public void Update()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        if (!label)
        {
            Create();
            Reset(now);

            return;
        }

        if (atTop != settlementVisible)
        {
            atTop = settlementVisible;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, atTop ? 0.97f : 0.845f);
        }

        if (Input.GetKeyDown(KeyCode.F8))
        {
            label.enabled = !label.enabled;
            Reset(now);
        }

        if (!label.enabled)
            return;

        peak = System.Math.Max(peak, now - previous);
        previous = now;
        frames++;
        double elapsed = now - start;
        if (elapsed < 0.5)
            return;

        double fps = frames / elapsed;
        label.text = $"{fps:0} FPS   {1000 / fps:0.0} ms   MAX {peak * 1000:0.0} ms";
        Reset(now);
    }

    /// <summary>Remove the persistent overlay with the plugin.</summary>
    public void Shutdown()
    {
        if (label)
            Object.Destroy(label.canvas.gameObject);
    }

    /// <summary>Begin a fresh measurement interval.</summary>
    /// <param name="now">Current wall time in seconds.</param>
    private void Reset(double now)
    {
        start = previous = now;
        peak = 0;
        frames = 0;
    }

    /// <summary>Keep label updates independent of gameplay canvas rebuilds.</summary>
    private void Create()
    {
        var canvas = new GameObject("FrameRate", typeof(RectTransform)).AddComponent<Canvas>();
        Object.DontDestroyOnLoad(canvas.gameObject);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        label = new GameObject("Timing", typeof(RectTransform)).AddComponent<Text>();
        var rect = label.rectTransform;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.845f);
        rect.sizeDelta = new Vector2(800, 42);
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 27;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
    }
}
