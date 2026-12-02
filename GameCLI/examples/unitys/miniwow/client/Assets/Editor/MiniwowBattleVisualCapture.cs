using System;
using System.Collections;
using System.Globalization;
using System.IO;
using Oathx.Core;
using UnityEngine;

/// <summary>Records consecutive rendered Game View frames with their realtime timestamps.</summary>
public static class MiniwowBattleVisualCapture
{
    private static bool recording;
    private static string directory;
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
        const int width = 720;
        int height = Mathf.RoundToInt((float)Screen.height * width / Screen.width / 2) * 2;
        var source = RenderTexture.GetTemporary(Screen.width, Screen.height);
        var target = RenderTexture.GetTemporary(width, height);
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        var wait = new WaitForEndOfFrame();
        float start = Time.realtimeSinceStartup;
        File.WriteAllText(Path.Combine(directory, "clock.json"),
            Newtonsoft.Json.JsonConvert.SerializeObject(new
            {
                captureStartRealtime = start,
                startUiTime = Time.unscaledTimeAsDouble,
                startFrame = Time.frameCount,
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
                    if (now < next) continue;
                    next = now + 1f / 24f;
                    ScreenCapture.CaptureScreenshotIntoRenderTexture(source);
                    var previous = RenderTexture.active;
                    try
                    {
                        Graphics.Blit(source, target);
                        RenderTexture.active = target;
                        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                        image.Apply(false, false);
                    }
                    finally
                    {
                        RenderTexture.active = previous;
                    }
                    string name = frames.ToString("D5") + ".jpg";
                    File.WriteAllBytes(Path.Combine(directory, name), image.EncodeToJPG(97));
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
            UnityEngine.Object.Destroy(image);
            RenderTexture.ReleaseTemporary(source);
            RenderTexture.ReleaseTemporary(target);
            File.WriteAllText(Path.Combine(directory, "done"), frames.ToString());
        }
    }
}

