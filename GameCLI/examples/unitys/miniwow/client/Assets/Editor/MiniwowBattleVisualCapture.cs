using System;
using System.Collections;
using System.Globalization;
using System.IO;
using Oathx.Core;
using UnityEngine;

/// <summary>Records consecutive rendered Game View frames with their realtime timestamps.</summary>
public static class MiniwowBattleVisualCapture
{
    /// <summary>Whether the current source-frame segment accepts another sample.</summary>
    private static bool recording;

    /// <summary>Current segment's original frames and timestamp index.</summary>
    private static string directory;

    /// <summary>Number of completed original frame files.</summary>
    private static int frames;

    /// <summary>Records active graphics and their effective alpha during village assembly.</summary>
    public static string AssemblyHud()
    {
        var rows = new System.Collections.Generic.List<object>();
        foreach (var graphic in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Graphic>())
        {
            var transform = graphic.transform;
            string path = transform.name;
            while (transform.parent)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }
            if (!graphic.enabled || graphic.canvasRenderer.cull || graphic.canvasRenderer.GetInheritedAlpha() < .01f)
                continue;
            rows.Add(new { path, type = graphic.GetType().Name, alpha = graphic.canvasRenderer.GetInheritedAlpha() });
        }
        return Newtonsoft.Json.JsonConvert.SerializeObject(rows);
    }

    /// <summary>Starts a fresh recording before the first map click.</summary>
    public static string Begin()
    {
        if (recording)
            throw new InvalidOperationException("Recording already active.");

        directory = Path.Combine("Library/MW024Visual", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        recording = true;
        frames = 0;
        XCoroutine.Run(Capture());

        return directory;
    }

    /// <summary>Stops capture after the final town frame; query Ready before encoding.</summary>
    public static int End()
    {
        recording = false;
        return frames;
    }

    /// <summary>Reports whether the frame index has been closed.</summary>
    public static bool Ready()
    {
        return File.Exists(Path.Combine(directory, "done"));
    }

    /// <summary>Saves the visible frame at up to 24 samples per real second.</summary>
    private static IEnumerator Capture()
    {
        var wait = new WaitForEndOfFrame();
        float start = Time.realtimeSinceStartup;
        File.WriteAllText(Path.Combine(directory, "clock.json"),
            Newtonsoft.Json.JsonConvert.SerializeObject(new
            {
                captureStartRealtime = start,
                startUiTime = Time.unscaledTimeAsDouble,
                startFrame = Time.frameCount,
                captureApi = "ScreenCapture.CaptureScreenshotAsTexture",
                sourceWidth = Screen.width,
                sourceHeight = Screen.height,
                tsvColumns = new[] { "captureRealtime", "file", "frame", "uiTime" }
            }));
        float next = start;
        try
        {
            using (var index = File.CreateText(Path.Combine(directory, "frames.tsv")))
            {
                while (recording && Time.realtimeSinceStartup - start < 240f)
                {
                    yield return wait;
                    float now = Time.realtimeSinceStartup;
                    if (now < next)
                        continue;

                    next = now + 1f / 24f;
                    var image = ScreenCapture.CaptureScreenshotAsTexture();
                    string name = frames.ToString("D5") + ".jpg";
                    try
                    {
                        File.WriteAllBytes(Path.Combine(directory, name), image.EncodeToJPG(97));
                    }
                    finally
                    {
                        UnityEngine.Object.Destroy(image);
                    }

                    index.WriteLine((now - start).ToString("R", CultureInfo.InvariantCulture) + "\t" + name
                        + "\t" + Time.frameCount + "\t"
                        + Time.unscaledTimeAsDouble.ToString("R", CultureInfo.InvariantCulture));
                    frames++;
                }
            }
        }
        finally
        {
            recording = false;
            File.WriteAllText(Path.Combine(directory, "done"), frames.ToString());
        }
    }
}

