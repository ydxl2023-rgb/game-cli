using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;

/// <summary>Records actual native video callbacks and lifecycle observations without changing playback.</summary>
public static class OpeningLifecycleObserver
{
    /// <summary>Actual players to which passive native callback listeners were attached.</summary>
    private static readonly List<VideoPlayer> players = new List<VideoPlayer>();

    /// <summary>Original callbacks and frame samples retained independently.</summary>
    private static readonly List<object> samples = new List<object>();

    /// <summary>Actual borrowed native textures observed during this case.</summary>
    private static readonly List<Texture> textures = new List<Texture>();

    /// <summary>Last sampled game frame, so Editor repaint does not invent game frames.</summary>
    private static int lastFrame;

    /// <summary>Starts passive observation before normal login.</summary>
    /// <returns>Whether observation was installed.</returns>
    public static bool Begin()
    {
        End();
        players.Clear();
        samples.Clear();
        textures.Clear();
        lastFrame = -1;
        EditorApplication.update += Observe;

        return true;
    }

    /// <summary>Returns raw observations without modifying playback or delivery state.</summary>
    /// <returns>The actual native callback and frame evidence.</returns>
    public static string Snapshot()
    {
        return JsonConvert.SerializeObject(samples);
    }

    /// <summary>Inspects retained native owners and actual render references after production teardown.</summary>
    /// <returns>Player destruction, borrowed texture lifetime and any surviving screen references.</returns>
    public static string Resources()
    {
        return JsonConvert.SerializeObject(new
        {
            players = players.Select(player => new { exists = (bool)player, active = player && player.gameObject.activeInHierarchy }),
            borrowedTextures = textures.Select(texture => new { exists = (bool)texture, native = texture ? texture.GetNativeTexturePtr().ToInt64() : 0 }),
            liveScreenReferences = UnityEngine.Object.FindObjectsOfType<RawImage>(true)
                .Count(image => image.texture && textures.Contains(image.texture))
        });
    }

    /// <summary>Removes only this observer's listeners, preserving product listeners and decoder state.</summary>
    /// <returns>The retained actual samples.</returns>
    public static string End()
    {
        EditorApplication.update -= Observe;
        foreach (var player in players)
        {
            if (!player)
                continue;

            player.started -= Started;
            player.prepareCompleted -= Prepared;
            player.loopPointReached -= Finished;
            player.errorReceived -= Error;
        }

        return Snapshot();
    }

    /// <summary>Samples live players without changing native flags, clocks, time or enabled state.</summary>
    private static void Observe()
    {
        if (!EditorApplication.isPlaying || lastFrame == Time.frameCount)
            return;

        lastFrame = Time.frameCount;
        foreach (var player in UnityEngine.Object.FindObjectsOfType<VideoPlayer>(true))
        {
            if (!players.Contains(player))
            {
                players.Add(player);
                player.started += Started;
                player.prepareCompleted += Prepared;
                player.loopPointReached += Finished;
                player.errorReceived += Error;
                Record(player, "attached", null);
            }
            Record(player, "frame", null);
        }
    }

    /// <summary>Records an actual native started callback.</summary>
    /// <param name="player">The player reporting started.</param>
    private static void Started(VideoPlayer player) { Record(player, "started", null); }

    /// <summary>Records an actual native preparation callback.</summary>
    /// <param name="player">The player reporting readiness.</param>
    private static void Prepared(VideoPlayer player) { Record(player, "prepared", null); }

    /// <summary>Records an actual native end callback.</summary>
    /// <param name="player">The player reporting its loop point.</param>
    private static void Finished(VideoPlayer player) { Record(player, "finished", null); }

    /// <summary>Preserves actual native errors without replacing product handling.</summary>
    /// <param name="player">The player reporting an error.</param>
    /// <param name="message">Original native message.</param>
    private static void Error(VideoPlayer player, string message) { Record(player, "error", message); }

    /// <summary>Captures real player, widget confirmation and application state at one observation.</summary>
    /// <param name="player">The actual observed native player.</param>
    /// <param name="kind">Callback or sampled-frame identity.</param>
    /// <param name="message">Original native diagnostic, when present.</param>
    private static void Record(VideoPlayer player, string kind, string message)
    {
        var opening = player.GetComponent<UIHomeOpening>();
        var music = player.GetComponent<AudioSource>();
        var texture = player.texture;
        if (texture && !textures.Contains(texture))
            textures.Add(texture);
        samples.Add(new
        {
            kind,
            message,
            frame = Time.frameCount,
            uiTime = Time.unscaledTimeAsDouble,
            player = player.GetInstanceID(),
            player.name,
            player.isPrepared,
            player.isPlaying,
            player.isPaused,
            player.time,
            videoFrame = player.frame,
            player.enabled,
            active = player.gameObject.activeInHierarchy,
            confirmation = opening && opening.vm ? (bool?)opening.vm.ConfirmVisible : null,
            musicPlaying = music ? (bool?)music.isPlaying : null,
            musicSamples = music ? music.timeSamples : 0,
            editorPaused = EditorApplication.isPaused,
            focused = Application.isFocused
        });
    }
}
