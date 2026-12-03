using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>Independent requested intention at a real native preparation boundary.</summary>
public enum OpeningBoundaryMode
{
    /// <summary>Press the real skip control before preparation completes.</summary>
    Skip,

    /// <summary>Return through the production session route before preparation completes.</summary>
    Return
}

/// <summary>Observes native preparation and sends only real UI or session intentions.</summary>
public static class OpeningBoundaryObserver
{
    /// <summary>One armed test intention, independent of delivery state.</summary>
    private static OpeningBoundaryMode mode;

    /// <summary>Whether the requested intention has been sent.</summary>
    private static bool applied;

    /// <summary>Whether preparation completed before an actual testable input window appeared.</summary>
    private static bool missed;

    /// <summary>Readonly native and control observations retained for review.</summary>
    private static readonly List<object> frames = new List<object>();

    /// <summary>Arms an observer before clicking the normal login button.</summary>
    /// <param name="requested">One of the declared test intentions.</param>
    /// <returns>The selected boundary mode.</returns>
    public static string Arm(string requested)
    {
        EditorApplication.update -= Observe;
        mode = (OpeningBoundaryMode)Enum.Parse(typeof(OpeningBoundaryMode), requested);
        if (!Enum.IsDefined(typeof(OpeningBoundaryMode), mode))
            throw new ArgumentException("Unsupported opening boundary intention.", nameof(requested));
        applied = false;
        missed = false;
        frames.Clear();
        EditorApplication.update += Observe;

        return mode.ToString();
    }

    /// <summary>Reports whether the actual pre-preparation intention has been delivered.</summary>
    /// <returns>Test status and raw native samples.</returns>
    public static string Snapshot()
    {
        return JsonConvert.SerializeObject(new { mode = mode.ToString(), applied, missed, frames });
    }

    /// <summary>Unsubscribes the independent observer without touching player or delivery state.</summary>
    /// <returns>The retained evidence.</returns>
    public static string End()
    {
        EditorApplication.update -= Observe;

        return Snapshot();
    }

    /// <summary>Captures real state and clicks before native preparation only when the authored widget is ready.</summary>
    private static void Observe()
    {
        var widget = UnityEngine.Object.FindObjectOfType<UIHomeOpening>();
        if (!widget || !widget.vm)
            return;

        var player = widget.GetComponent<VideoPlayer>();
        if (!player)
            return;

        frames.Add(new
        {
            frame = Time.frameCount,
            decoder = player.GetInstanceID(),
            player.isPrepared,
            player.isPlaying,
            player.isPaused,
            player.time,
            confirm = widget.vm.ConfirmVisible,
            musicPlaying = widget.GetComponent<AudioSource>().isPlaying,
            musicSamples = widget.GetComponent<AudioSource>().timeSamples,
            playingRoot = widget.gameObject.activeInHierarchy
        });
        if (applied || missed)
            return;

        if (player.isPrepared)
        {
            missed = true;

            return;
        }

        if (mode == OpeningBoundaryMode.Skip)
        {
            applied = MiniwowChapterProbe.ClickButton("SkipClick");
        }
        else
        {
            MiniwowTaskProbe.Return();
            applied = true;
        }
    }
}
