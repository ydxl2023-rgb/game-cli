using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DG.Tweening;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>External passive native Boss HUD and warning observation; never advances presentation.</summary>
public static class AcceptanceBossHud
{
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static JArray frames;
    private static int lastFrame;
    private static int errors;
    private static string armed;
    private static JObject closed;

    private static JObject NativeTween(Tween tween)
    {
        if (tween == null) return null;
        bool active = tween.IsActive();
        var result = new JObject { ["id"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(tween),
            ["active"] = active, ["speed"] = tween.timeScale, ["playing"] = active && tween.IsPlaying(),
            ["elapsed"] = active ? tween.Elapsed(false) : 0, ["duration"] = active ? tween.Duration(false) : 0 };
        if (active)
            foreach (string name in new[] { "startValue", "endValue" })
            {
                var field = tween.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null) result[name] = JToken.FromObject(field.GetValue(tween));
            }
        return result;
    }

    private static T Read<T>(object owner, string name)
    {
        owner = MiniwowBattleAuthoring.ResolveProbeOwner(owner, name);

        return (T)owner.GetType().GetField(name, flags).GetValue(owner);
    }

    private static float HeroFraction(BattleLaneView lane)
    {
        return (float)typeof(BattleLaneView).GetMethod("HeroHealth", flags | BindingFlags.Public).Invoke(lane, null);
    }

    private static JArray V(Vector3 v) { return new JArray(v.x, v.y, v.z); }
    private static JArray V(Vector2 v) { return new JArray(v.x, v.y); }

    private static JObject Geometry(RectTransform transform)
    {
        var corners = new Vector3[4];
        transform.GetWorldCorners(corners);
        return new JObject { ["name"] = transform.name, ["position"] = V(transform.position),
            ["anchored"] = V(transform.anchoredPosition), ["pivot"] = V(transform.pivot),
            ["anchorMin"] = V(transform.anchorMin), ["anchorMax"] = V(transform.anchorMax),
            ["size"] = new JArray(transform.rect.width, transform.rect.height),
            ["scale"] = V(transform.localScale), ["corners"] = new JArray(corners.Select(v => V(v))) };
    }

    private static JObject ImageState(Image image)
    {
        var result = Geometry(image.rectTransform);
        result["id"] = image.GetInstanceID();
        result["active"] = image.gameObject.activeInHierarchy;
        result["sprite"] = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null;
        result["spriteName"] = image.sprite ? image.sprite.name : null;
        result["imageType"] = image.type.ToString();
        result["fillMethod"] = image.fillMethod.ToString();
        result["fillOrigin"] = image.fillOrigin;
        result["fillAmount"] = image.fillAmount;
        result["rgba"] = new JArray(image.color.r, image.color.g, image.color.b, image.color.a);
        var tweens = DOTween.TweensByTarget(image, false);
        result["targetedTweens"] = tweens == null ? new JArray() : new JArray(tweens.Select(t =>
            new JObject { ["elapsed"] = t.Elapsed(false), ["duration"] = t.Duration(false),
                ["speed"] = t.timeScale, ["active"] = t.IsActive(), ["playing"] = t.IsPlaying() }));
        return result;
    }

    private static JObject Warning(SkeletonGraphic graphic)
    {
        var state = Read<Spine.AnimationState>(graphic, "state");
        var skeleton = Read<Spine.Skeleton>(graphic, "skeleton");
        var track = state == null ? null : state.GetCurrent(0);
        var result = Geometry(graphic.rectTransform);
        result["id"] = graphic.GetInstanceID();
        result["active"] = graphic.gameObject.activeInHierarchy;
        result["source"] = AssetDatabase.GetAssetPath(graphic.skeletonDataAsset);
        result["binary"] = AssetDatabase.GetAssetPath(graphic.skeletonDataAsset.skeletonJSON);
        result["assetScale"] = graphic.skeletonDataAsset.scale;
        result["canvasScale"] = graphic.canvas ? graphic.canvas.scaleFactor : 0;
        result["referencePixelsPerUnit"] = graphic.canvas ? graphic.canvas.referencePixelsPerUnit : 0;
        result["actualMeshScale"] = graphic.MeshScale;
        result["localEffectiveScale"] = V(graphic.transform.localScale * graphic.MeshScale);
        result["worldEffectiveScale"] = V(graphic.transform.lossyScale * graphic.MeshScale);
        result["track"] = track == null ? null : track.Animation.Name;
        result["trackTime"] = track == null ? 0 : track.TrackTime;
        result["animationTime"] = track == null ? 0 : track.AnimationTime;
        result["speed"] = graphic.timeScale;
        result["slots"] = new JArray(skeleton.Slots.Select(slot => new JObject {
            ["name"] = slot.Data.Name, ["attachment"] = slot.Attachment == null ? null : slot.Attachment.Name,
            ["rgba"] = new JArray(slot.R, slot.G, slot.B, slot.A) }));
        return result;
    }

    private static JObject NativeText(BattleDynamicText text)
    {
        var result = Geometry(text.rectTransform);
        var font = Read<Font>(text, "font");
        var value = Read<string>(text, "value");
        int size = Read<int>(text, "requestedSize");
        var outline = Read<Color>(text, "outlineColor");
        result["font"] = AssetDatabase.GetAssetPath(font);
        result["value"] = value;
        result["formatSize"] = Read<int>(text, "formatSize");
        result["units"] = Read<float>(text, "units");
        result["requestedSize"] = size;
        result["rasterScale"] = Read<float>(text, "rasterScale");
        result["outlineWidth"] = Read<float>(text, "outlineWidth");
        result["outlineColor"] = new JArray(outline.r, outline.g, outline.b, outline.a);
        result["outlineDirections"] = new JArray(Read<Vector2[]>(text, "outlineDirections").Select(v => V(v)));
        var glyphs = new JArray();
        foreach (char character in value)
        {
            CharacterInfo glyph;
            bool present = font.GetCharacterInfo(character, out glyph, size, FontStyle.Normal);
            glyphs.Add(new JObject { ["character"] = character.ToString(), ["present"] = present,
                ["advance"] = glyph.advance, ["min"] = new JArray(glyph.minX, glyph.minY),
                ["max"] = new JArray(glyph.maxX, glyph.maxY) });
        }
        result["glyphs"] = glyphs;
        return result;
    }

    private static JObject Inspect()
    {
        var passages = new JArray();
        foreach (var passage in UnityEngine.Object.FindObjectsOfType<BattlePassageView>())
        {
            var bars = Read<GameObject[]>(passage, "bossBars");
            var rows = new JArray();
            for (int index = 0; index < bars.Length; index++)
            {
                var bar = bars[index];
                var result = Geometry((RectTransform)bar.transform);
                result["displayOrder"] = index + 1;
                result["id"] = bar.GetInstanceID();
                result["active"] = bar.activeInHierarchy;
                result["alpha"] = bar.GetComponent<CanvasGroup>().alpha;
                result["images"] = new JArray(bar.GetComponentsInChildren<Image>(true).Select(ImageState));
                result["text"] = new JArray(bar.GetComponentsInChildren<Text>(true).Select(text =>
                    new JObject { ["geometry"] = Geometry(text.rectTransform), ["text"] = text.text,
                        ["fontSize"] = text.fontSize, ["font"] = AssetDatabase.GetAssetPath(text.font),
                        ["alignment"] = text.alignment.ToString() }));
                result["nativeText"] = new JArray(bar.GetComponentsInChildren<BattleDynamicText>(true).Select(NativeText));
                result["meters"] = new JArray(bar.GetComponentsInChildren<BattleBossHealthIndicator>(true).Select(meter =>
                    new JObject { ["id"] = meter.GetInstanceID(), ["active"] = meter.gameObject.activeInHierarchy,
                        ["current"] = Read<int>(meter, "currentHealth"), ["maximum"] = Read<int>(meter, "maximum"),
                        ["displayed"] = Read<float>(meter, "displayedHealth"), ["changedAtUi"] = Read<double>(meter, "changedAtUi"),
                        ["trail"] = Read<Image>(meter, "trail").fillAmount, ["red"] = Read<Image>(meter, "red").fillAmount,
                        ["transition"] = NativeTween(Read<Tween>(meter, "transition")) }));
                rows.Add(result);
            }
            passages.Add(new JObject { ["id"] = passage.GetInstanceID(), ["bars"] = rows,
                ["warnings"] = new JArray(Read<GameObject[]>(passage, "warnings")
                    .SelectMany(mount => mount.GetComponentsInChildren<SkeletonGraphic>(true))
                    .Where(g => g.IsValid).Select(Warning)) });
        }
        var lanes = new JArray(UnityEngine.Object.FindObjectsOfType<BattleLaneView>().Select(lane => {
            var formation = Read<FightLane>(lane, "formation");
            return new JObject { ["id"] = lane.GetInstanceID(), ["displayOrder"] = formation == null ? 0 : formation.displayOrder,
                ["boss"] = lane.bossPresent, ["health"] = lane.bossHealth, ["heroHealth"] = HeroFraction(lane),
                ["closed"] = Read<bool>(lane, "closed") };
        }));
        return new JObject { ["frame"] = Time.frameCount, ["uiTime"] = Time.unscaledTimeAsDouble,
            ["unscaledDelta"] = Time.unscaledDeltaTime, ["passages"] = passages, ["lanes"] = lanes };
    }

    public static string Begin()
    {
        frames = new JArray(); lastFrame = -1; errors = 0; armed = null; closed = null;
        EditorApplication.update += Record;
        return "external Boss HUD observing";
    }

    private static void Record()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        try {
            var state = Inspect(); frames.Add(state);
            if (armed != null)
            {
                bool ready = false;
                if (armed == "small-death")
                    foreach (var lane in UnityEngine.Object.FindObjectsOfType<BattleLaneView>())
                    {
                        var bar = Read<BattleHealthIndicator>(lane, "heroBar");
                        if (!bar || HeroFraction(lane) != 0) continue;
                        var tween = Read<Tween>(bar, "fadeTween");
                        float alpha = Read<CanvasGroup>(bar, "opacity").alpha;
                        ready |= tween != null && tween.IsActive() && alpha > .05f && alpha < .95f;
                    }
                if (armed == "boss-progress")
                    foreach (JObject passage in (JArray)state["passages"])
                    foreach (JObject bar in (JArray)passage["bars"])
                    foreach (JObject meter in (JArray)bar["meters"])
                    {
                        var tween = meter["transition"] as JObject;
                        ready |= tween != null && (bool)tween["active"] && (float)tween["elapsed"] > .05f
                            && (float)tween["elapsed"] < .45f && (int)meter["current"] > 0;
                    }
                if (ready)
                {
                    var tweens = new System.Collections.Generic.List<Tween>();
                    foreach (var bar in Resources.FindObjectsOfTypeAll<BattleHealthIndicator>())
                        if (bar.gameObject.scene.IsValid())
                            foreach (string name in new[] { "healthTween", "fadeTween" })
                            { var tween = Read<Tween>(bar, name); if (tween != null && tween.IsActive()) tweens.Add(tween); }
                    foreach (var meter in Resources.FindObjectsOfTypeAll<BattleBossHealthIndicator>())
                        if (meter.gameObject.scene.IsValid())
                        { var tween = Read<Tween>(meter, "transition"); if (tween != null && tween.IsActive()) tweens.Add(tween); }
                    closed = new JObject { ["status"] = "closed", ["phase"] = armed,
                        ["beforeBoss"] = state.DeepClone(), ["beforeFlow"] = JObject.Parse(AcceptanceRoomFlow.Snapshot()),
                        ["nativeTweensBefore"] = new JArray(tweens.Select(NativeTween)) };
                    armed = null;
                    closed["nativeClose"] = JObject.Parse(MiniwowBattleRoomFlowProbe.RememberAndClose());
                    closed["nativeTweensAfter"] = new JArray(tweens.Select(NativeTween));
                }
            }
        }
        catch (Exception error) { errors++; frames.Add(new JObject { ["observerError"] = error.ToString() });
            EditorApplication.update -= Record; }
    }

    public static string Snapshot() { return Inspect().ToString(); }
    public static string ArmClose(string phase) { armed = phase; closed = null; return phase; }
    public static string Closed() { return closed == null ? "{\"status\":\"waiting\"}" : closed.ToString(); }

    public static string End(string folder)
    {
        EditorApplication.update -= Record;
        File.WriteAllText(Path.Combine(folder, "independent-boss-hud-frames.json"), frames.ToString());
        return new JObject { ["frames"] = frames.Count, ["errors"] = errors }.ToString();
    }
}
