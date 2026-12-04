using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>External acceptance observer; never saved under Assets or used by gameplay.</summary>
public static class IndependentNumberAudit
{
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static JArray frames;
    private static int lastFrame;
    private static JObject pool;

    private static T Read<T>(object owner, string name)
    {
        return (T)owner.GetType().GetField(name, flags).GetValue(owner);
    }

    public static string Begin()
    {
        if (frames != null) throw new InvalidOperationException("Independent observer already running");
        frames = new JArray();
        lastFrame = -1;
        EditorApplication.update += Record;
        return "observing";
    }

    public static string End(string path)
    {
        EditorApplication.update -= Record;
        File.WriteAllText(path, frames.ToString());
        int count = frames.Count;
        frames = null;
        return new JObject { ["frames"] = count, ["path"] = path }.ToString();
    }

    private static void Record()
    {
        if (!EditorApplication.isPlaying || frames == null || lastFrame == Time.frameCount) return;
        lastFrame = Time.frameCount;
        frames.Add(Inspect(false));
    }

    public static string Snapshot() { return Inspect(true).ToString(); }

    private static JObject Inspect(bool meshDetails)
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var rows = new JArray();
        foreach (var item in UnityEngine.Object.FindObjectsOfType<BattleNumberIndicator>(true))
        {
            var content = Read<RectTransform>(item, "content");
            var number = Read<BattleBitmapText>(item, "number");
            var opacity = Read<CanvasGroup>(item, "opacity");
            var motion = (RectTransform)content.parent;
            var row = new JObject
            {
                ["id"] = item.GetInstanceID(), ["active"] = item.gameObject.activeInHierarchy,
                ["style"] = Read<AnimationClip>(item, "transition").name,
                ["born"] = Read<double>(item, "born"), ["value"] = number ? Read<string>(number, "value") : null,
                ["alpha"] = opacity.alpha, ["xy"] = new JArray(motion.anchoredPosition.x, motion.anchoredPosition.y),
                ["scale"] = new JArray(content.localScale.x, content.localScale.y),
                ["owner"] = item.transform.parent.GetInstanceID(),
                ["size"] = new JArray(content.sizeDelta.x, content.sizeDelta.y),
                ["contentXY"] = new JArray(content.anchoredPosition.x, content.anchoredPosition.y)
            };
            if (meshDetails)
            {
                var graphic = content.GetComponent<Graphic>();
                var renderer = content.GetComponent<CanvasRenderer>();
                var mesh = renderer ? renderer.GetMesh() : null;
                row["canvasRenderer"] = renderer ? true : false;
                row["texture"] = graphic ? AssetDatabase.GetAssetPath(graphic.mainTexture) : "";
                row["textureSize"] = graphic ? new JArray(graphic.mainTexture.width, graphic.mainTexture.height) : null;
                row["raycastTarget"] = graphic && graphic.raycastTarget;
                row["meshVertices"] = mesh ? mesh.vertexCount : 0;
                row["meshUv"] = mesh ? new JArray(mesh.uv.Select(uv => new JArray(uv.x, uv.y))) : null;
                row["meshPositions"] = mesh ? new JArray(mesh.vertices.Select(v => new JArray(v.x, v.y, v.z))) : null;
                row["meshColors"] = mesh ? new JArray(mesh.colors32.Select(c => new JArray(c.r, c.g, c.b, c.a))) : null;
                row["screenAnchor"] = new JArray(item.transform.position.x, item.transform.position.y);
            }
            rows.Add(row);
        }
        return new JObject { ["frame"] = Time.frameCount, ["uiTime"] = Time.unscaledTimeAsDouble,
            ["engineTimeScale"] = Time.timeScale, ["speed"] = runtime == null ? 0 : Read<int>(runtime, "speed"),
            ["items"] = rows, ["presenters"] = new JArray(UnityEngine.Object.FindObjectsOfType<BattleNumberPresenter>(true)
                .Select(item => item.GetInstanceID())) };
    }

    public static string BeginPool()
    {
        var lane = UnityEngine.Object.FindObjectsOfType<BattleLaneView>().First();
        var presenter = Read<BattleNumberPresenter>(lane, "indicators");
        var camera = Read<Camera>(lane, "laneCamera");
        var surface = Read<RectTransform>(lane, "surface");
        pool = new JObject { ["status"] = "watching", ["samples"] = new JArray(),
            ["syntheticOnly"] = true, ["firstStartFrame"] = Time.frameCount };
        var runner = new GameObject("IndependentNumberPoolObserver").AddComponent<IndependentNumberAuditRunner>();
        runner.Begin(RunPool(presenter, camera, surface));
        return pool.ToString();
    }

    public static string PoolStatus() { return pool.ToString(); }

    private static JObject PoolFrame(BattleNumberPresenter presenter)
    {
        var queues = Read<Dictionary<BattleNumberKind, Queue<BattleNumberIndicator>>>(presenter, "idle");
        Queue<BattleNumberIndicator> queue;
        var ids = queues.TryGetValue(BattleNumberKind.Heal, out queue)
            ? queue.Select(item => item.GetInstanceID()).ToArray() : Array.Empty<int>();
        var instances = Read<List<BattleNumberIndicator>>(presenter, "instances");
        var heal = instances.Where(item => item && Read<AnimationClip>(item, "transition").name == "BattleText_Heal");
        return new JObject { ["frame"] = Time.frameCount, ["uiTime"] = Time.unscaledTimeAsDouble,
            ["idle"] = new JArray(ids), ["instances"] = new JArray(heal.Select(item =>
                new JObject { ["id"] = item.GetInstanceID(), ["active"] = item.gameObject.activeInHierarchy,
                    ["born"] = Read<double>(item, "born"), ["value"] = Read<string>(Read<BattleBitmapText>(item,"number"),"value"),
                    ["screenAnchor"] = new JArray(item.transform.position.x,item.transform.position.y) })) };
    }

    private static IEnumerator RunPool(BattleNumberPresenter presenter, Camera camera, RectTransform surface)
    {
        var snapshot = PoolFrame(presenter);
        if (((JArray)snapshot["instances"]).Count != 0)
        {
            pool["status"] = "preexisting-heal-components";
            yield break;
        }
        var expected = new JArray();
        for (int i = 0; i < 3; i++)
        {
            Vector3 point = camera.transform.position + new Vector3(.123f + i * .2f, .217f, 20);
            Vector3 viewport = camera.WorldToViewportPoint(point);
            Rect rect = surface.rect;
            Vector3 screen = surface.TransformPoint(new Vector3(rect.xMin + viewport.x * rect.width,
                rect.yMin + viewport.y * rect.height));
            string value = new[] { "+1", "+24", "+888" }[i];
            expected.Add(new JObject { ["value"] = value, ["worldSnapshot"] = new JArray(point.x, point.y, point.z),
                ["expectedScreenAnchor"] = new JArray(screen.x, screen.y) });
            presenter.Show(BattleNumberKind.Heal, value, camera, surface, point);
        }
        pool["expected"] = expected;
        var samples = (JArray)pool["samples"];
        samples.Add(PoolFrame(presenter));
        for (int i = 0; i < 180; i++)
        {
            yield return null;
            if (!presenter) { pool["status"] = "page-disappeared"; yield break; }
            var state = PoolFrame(presenter);
            samples.Add(state);
            if (((JArray)state["idle"]).Count == 3)
            {
                pool["reuseStartFrame"] = Time.frameCount;
                pool["expectedFifoIds"] = state["idle"].DeepClone();
                for (int j = 0; j < 4; j++)
                    presenter.Show(BattleNumberKind.Heal, "+" + (11 * (j + 1)), camera, surface, camera.transform.position + Vector3.forward * 20);
                for (int j = 0; j < 5; j++)
                {
                    yield return null;
                    samples.Add(PoolFrame(presenter));
                }
                pool["status"] = "complete";
                yield break;
            }
        }
        pool["status"] = "timeout";
    }
}

/// <summary>Unsaved scene helper for a bounded diagnostic coroutine.</summary>
public sealed class IndependentNumberAuditRunner : MonoBehaviour
{
    public void Begin(IEnumerator task) { StartCoroutine(Run(task)); }
    private IEnumerator Run(IEnumerator task)
    {
        yield return task;
        UnityEngine.Object.Destroy(gameObject);
    }
}
