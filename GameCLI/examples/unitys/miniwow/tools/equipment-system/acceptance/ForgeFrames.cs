using System;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Read-only samples of visible forge frames, serialized after the presentation window.</summary>
public static class ForgeFrames
{
    /// <summary>One pre-render observation for a real game frame.</summary>
    private struct Sample
    {
        public int frame;
        public long ticks;
        public double time;
        public double gameTime;
        public float fill;
        public bool progress;
        public bool result;
        public bool image;
    }

    private static readonly List<Sample> frames = new List<Sample>(512);
    private static GameObject progress;
    private static Image image;
    private static GameObject result;

    /// <summary>Resolves page-owned references once before the actual purchase.</summary>
    public static void Begin()
    {
        Release();
        frames.Clear();
        if (!UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out var page))
            throw new InvalidOperationException("Forge page not mounted.");
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        progress = (GameObject)typeof(UIBlacksmith).GetField("forging", flags).GetValue(page);
        image = (Image)typeof(UIBlacksmith).GetField("forgingProgress", flags).GetValue(page);
        result = (GameObject)typeof(UIBlacksmith).GetField("forgeFinish", flags).GetValue(page);
        Canvas.willRenderCanvases += Observe;
        UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Release;
    }

    /// <summary>Retains the last canvas submission in each rendered frame.</summary>
    private static void Observe()
    {
        if (!progress || !image || !result || frames.Count >= 2048)
            return;
        var row = new Sample {
            frame = Time.frameCount, ticks = DateTime.UtcNow.Ticks, time = Time.realtimeSinceStartupAsDouble,
            gameTime = Time.timeAsDouble, fill = image.fillAmount, progress = progress.activeInHierarchy,
            result = result.activeInHierarchy, image = image.isActiveAndEnabled
        };
        if (frames.Count > 0 && frames[frames.Count - 1].frame == row.frame)
            frames[frames.Count - 1] = row;
        else
            frames.Add(row);
    }

    /// <summary>Detaches the passive observation on normal completion and reload.</summary>
    private static void Release()
    {
        Canvas.willRenderCanvases -= Observe;
        UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= Release;
        progress = null;
        image = null;
        result = null;
    }

    /// <summary>Flushes the samples after the short interval.</summary>
    /// <returns>Rendered frame times and visible progress.</returns>
    public static string Finish()
    {
        Release();
        return JsonConvert.SerializeObject(frames);
    }
}
