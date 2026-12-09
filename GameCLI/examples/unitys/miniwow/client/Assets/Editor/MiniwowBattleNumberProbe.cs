using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Retains actual native component, mesh-size and UI-clock observations without changing saves.</summary>
public static class MiniwowBattleNumberProbe
{
    /// <summary>Private presentation state read for independent offline comparisons.</summary>
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Per-frame actual scene observations.</summary>
    private static JArray frames;

    /// <summary>Last recorded game frame, excluding duplicate Editor update callbacks.</summary>
    private static int previousFrame;

    /// <summary>Deliberately retained callback from a retired page for late-delivery verification.</summary>
    private static Action<BattleNumberIndicator> retiredCompletion;

    /// <summary>Retired callback argument retained only by this test.</summary>
    private static BattleNumberIndicator retiredIndicator;

    /// <summary>Actual objects belonging to the retired page.</summary>
    private static int[] retiredIds;

    /// <summary>Optional native frame capture prefix for the current title validation run.</summary>
    private static string titlePrefix;

    /// <summary>Actual unique dynamic title values already captured.</summary>
    private static readonly HashSet<string> capturedTitles = new HashSet<string>();

    /// <summary>Actual native font metrics and rendered mesh at each retained title frame.</summary>
    private static JArray titleCaptures;

    /// <summary>Actual game frame whose native screenshot has already been requested.</summary>
    private static int titleFrame;

    /// <summary>Begins raw observations of the real number components in the current fight.</summary>
    public static string Begin()
    {
        if (frames != null) throw new InvalidOperationException("Number observation already running.");
        frames = new JArray();
        previousFrame = -1;
        EditorApplication.update += Record;

        return "observing";
    }

    /// <summary>Stops and saves raw observations to an explicitly named local evidence file.</summary>
    public static string End(string name)
    {
        EditorApplication.update -= Record;
        string path = "Library/MW024/" + name + "-numbers.json";
        File.WriteAllText(path, frames.ToString());
        if (titlePrefix != null)
            File.WriteAllText("Library/MW024/" + titlePrefix + "-title-captures.json", titleCaptures.ToString());
        titlePrefix = null;
        int count = frames.Count;
        frames = null;

        return new JObject { ["path"] = path, ["frames"] = count }.ToString();
    }

    /// <summary>Requests passive native PNGs and glyph geometry for each actual localized title.</summary>
    /// <param name="prefix">Evidence filename prefix.</param>
    /// <returns>Capture status.</returns>
    public static string CaptureTitles(string prefix)
    {
        titlePrefix = prefix;
        capturedTitles.Clear();
        titleCaptures = new JArray();
        titleFrame = -1;

        return "captures native frames and source metrics without changing gameplay";
    }

    /// <summary>Reads actual active and pooled scene instances, including current source channel values.</summary>
    public static string Snapshot()
    {
        return Inspect().ToString();
    }

    /// <summary>Displays three expressly synthetic visual cases through the actual page-owned acquisition path.</summary>
    public static string Showcase()
    {
        var lane = UnityEngine.Object.FindObjectsOfType<BattleLaneView>().First();
        var presenter = Field<BattleNumberPresenter>(lane, "indicators");
        var camera = Field<Camera>(lane, "laneCamera");
        var surface = Field<RectTransform>(lane, "surface");
        Vector3 point = camera.transform.position + Vector3.forward * 20;
        presenter.Show(BattleNumberKind.Damage, "-888", camera, surface, point + Vector3.left * 2);
        presenter.Show(BattleNumberKind.Heal, "+42", camera, surface, point);
        presenter.Show(BattleNumberKind.Dodge, string.Empty, camera, surface, point + Vector3.right * 2);

        return "synthetic damage/heal/dodge presentation only; no battle result was modified";
    }

    /// <summary>Closes the actual fight with both active and not-yet-acquired number work.</summary>
    public static string RememberAndClose()
    {
        var items = UnityEngine.Object.FindObjectsOfType<BattleNumberIndicator>();
        retiredIndicator = items.First();
        retiredCompletion = Field<Action<BattleNumberIndicator>>(retiredIndicator, "completed");
        if (retiredCompletion == null) throw new InvalidOperationException("No active completion callback to retain.");
        retiredIds = UnityEngine.Object.FindObjectsOfType<BattleNumberIndicator>(true)
            .Select(item => item.GetInstanceID()).ToArray();
        Showcase();
        MiniwowBattleSessionProbe.Close();

        return new JObject { ["retiredIds"] = new JArray(retiredIds),
            ["pendingShowsQueuedBeforeSynchronousClose"] = 3 }.ToString();
    }

    /// <summary>Redelivers old completion twice after a new page has acquired fresh actual rooms.</summary>
    public static string LateNumbers()
    {
        retiredCompletion(retiredIndicator);
        retiredCompletion(retiredIndicator);
        var state = Inspect();
        bool absent = state["items"].All(item => !retiredIds.Contains((int)item["id"]));

        return new JObject { ["oldObjectsAbsent"] = absent, ["actual"] = state }.ToString();
    }

    /// <summary>Audits actual authored assets by native animation sampling and dynamic text resizing.</summary>
    public static string AuditAssets()
    {
        var result = new JArray();
        foreach (string name in new[] { BattleNumberAnimationNames.damage, BattleNumberAnimationNames.heal,
            BattleNumberAnimationNames.dodge, BattleNumberAnimationNames.skillName,
            BattleNumberAnimationNames.beneficialBuff })
        {
            string path = "Assets/Data/Widgets/Battle/Numbers/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var indicator = root.GetComponent<BattleNumberIndicator>();
                var clip = Field<AnimationClip>(indicator, "transition");
                var content = Field<RectTransform>(indicator, "content");
                var motion = (RectTransform)content.parent;
                var opacity = Field<CanvasGroup>(indicator, "opacity");
                var samples = new JArray();
                for (int index = 0; index <= 1000; index++)
                {
                    float time = clip.length * index / 1000;
                    indicator.Sample(time);
                    samples.Add(new JObject { ["time"] = time,
                        ["xy"] = new JArray(motion.anchoredPosition.x, motion.anchoredPosition.y),
                        ["scale"] = new JArray(content.localScale.x, content.localScale.y),
                        ["alpha"] = opacity.alpha });
                }
                var sizes = new JArray();
                var label = Field<BattleBitmapText>(indicator, "number");
                if (label)
                    foreach (string value in new[] { "-1", "-24", "-888", "+42" })
                    {
                        label.SetText(value);
                        sizes.Add(new JObject { ["value"] = value,
                            ["size"] = new JArray(label.rectTransform.sizeDelta.x, label.rectTransform.sizeDelta.y) });
                    }
                result.Add(new JObject { ["name"] = name, ["duration"] = clip.length,
                    ["samples"] = samples, ["sizes"] = sizes,
                    ["bindings"] = new JArray(AnimationUtility.GetCurveBindings(clip).Select(binding =>
                        new JObject { ["path"] = binding.path, ["type"] = binding.type.Name,
                            ["property"] = binding.propertyName })) });
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        string destination = "../tools/first-battle/fidelity/battle-text-source/native-audit.json";
        File.WriteAllText(destination, result.ToString());

        return new JObject { ["path"] = destination, ["components"] = result.Count }.ToString();
    }

    /// <summary>Reads one current concrete component field.</summary>
    private static T Field<T>(object host, string name)
    {
        host = MiniwowBattleAuthoring.ResolveProbeOwner(host, name);
        return (T)host.GetType().GetField(name, flags).GetValue(host);
    }

    /// <summary>Builds an actual scene snapshot, never loading prefab assets as scene instances.</summary>
    private static JObject Inspect()
    {
        var items = new JArray();
        foreach (var indicator in UnityEngine.Object.FindObjectsOfType<BattleNumberIndicator>(true))
        {
            var content = Field<RectTransform>(indicator, "content");
            var opacity = Field<CanvasGroup>(indicator, "opacity");
            var number = Field<BattleBitmapText>(indicator, "number");
            var title = Field<BattleDynamicText>(indicator, "title");
            var motion = (RectTransform)content.parent;
            items.Add(new JObject
            {
                ["id"] = indicator.GetInstanceID(), ["active"] = indicator.gameObject.activeInHierarchy,
                ["style"] = Field<AnimationClip>(indicator, "transition").name,
                ["value"] = number ? Field<string>(number, "value") : title ? Field<string>(title, "value") : null,
                ["size"] = new JArray(content.sizeDelta.x, content.sizeDelta.y),
                ["xy"] = new JArray(motion.anchoredPosition.x, motion.anchoredPosition.y),
                ["contentXY"] = new JArray(content.anchoredPosition.x, content.anchoredPosition.y),
                ["scale"] = new JArray(content.localScale.x, content.localScale.y), ["alpha"] = opacity.alpha,
                ["born"] = Field<double>(indicator, "born"),
                ["position"] = new JArray(indicator.transform.position.x, indicator.transform.position.y),
                ["owner"] = indicator.transform.parent.GetInstanceID(),
                ["vertices"] = number ? number.canvasRenderer.GetMesh()?.vertexCount ?? 0
                    : title ? title.canvasRenderer.GetMesh()?.vertexCount ?? 0 : 0
            });
        }
        return new JObject { ["frame"] = Time.frameCount, ["uiTime"] = Time.unscaledTimeAsDouble,
            ["engineTimeScale"] = Time.timeScale, ["items"] = items,
            ["presenters"] = new JArray(UnityEngine.Object.FindObjectsOfType<BattleNumberPresenter>(true)
                .Select(item => item.GetInstanceID())) };
    }

    /// <summary>Captures each actual Play frame at most once.</summary>
    private static void Record()
    {
        if (!EditorApplication.isPlaying || frames == null || Time.frameCount == previousFrame) return;
        previousFrame = Time.frameCount;
        frames.Add(Inspect());
        if (titlePrefix == null) return;
        foreach (var indicator in UnityEngine.Object.FindObjectsOfType<BattleNumberIndicator>())
        {
            var title = Field<BattleDynamicText>(indicator, "title");
            if (!title) continue;
            double elapsed = Time.unscaledTimeAsDouble - Field<double>(indicator, "born");
            string value = Field<string>(title, "value");
            if (elapsed < .25 || elapsed > .5 || capturedTitles.Contains(value)) continue;
            var mesh = title.canvasRenderer.GetMesh();
            if (!mesh || mesh.vertexCount == 0) continue;
            capturedTitles.Add(value);
            string path = "Library/MW024/" + titlePrefix + "-title-frame-" + Time.frameCount + ".png";
            if (titleFrame != Time.frameCount)
            {
                titleFrame = Time.frameCount;
                ScreenCapture.CaptureScreenshot(path);
            }
            var font = Field<Font>(title, "font");
            int size = Field<int>(title, "requestedSize");
            var glyphs = new JArray();
            foreach (char character in value)
            {
                if (!font.GetCharacterInfo(character, out var glyph, size, FontStyle.Normal))
                    throw new InvalidOperationException("Original font glyph missing in actual title.");
                glyphs.Add(new JObject { ["character"] = (int)character, ["advance"] = glyph.advance,
                    ["bounds"] = new JArray(glyph.minX, glyph.minY, glyph.maxX, glyph.maxY),
                    ["uv"] = new JArray(new JArray(glyph.uvBottomLeft.x, glyph.uvBottomLeft.y),
                        new JArray(glyph.uvTopLeft.x, glyph.uvTopLeft.y),
                        new JArray(glyph.uvTopRight.x, glyph.uvTopRight.y),
                        new JArray(glyph.uvBottomRight.x, glyph.uvBottomRight.y)) });
            }
            var vertices = mesh.vertices;
            var uvs = mesh.uv;
            var colors = mesh.colors32;
            titleCaptures.Add(new JObject
            {
                ["path"] = path, ["value"] = value, ["frame"] = Time.frameCount,
                ["elapsed"] = elapsed, ["size"] = size,
                ["scale"] = Field<float>(title, "rasterScale"),
                ["rect"] = new JArray(title.rectTransform.rect.x, title.rectTransform.rect.y,
                    title.rectTransform.rect.width, title.rectTransform.rect.height),
                ["glyphs"] = glyphs,
                ["mesh"] = new JArray(Enumerable.Range(0, vertices.Length).Select(index =>
                    new JArray(vertices[index].x, vertices[index].y, uvs[index].x, uvs[index].y,
                        colors[index].r, colors[index].g, colors[index].b, colors[index].a)))
            });
        }
    }
}
