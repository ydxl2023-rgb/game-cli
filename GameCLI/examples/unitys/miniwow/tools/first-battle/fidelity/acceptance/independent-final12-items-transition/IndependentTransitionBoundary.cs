using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Tools-only frame-accurate close observation during delivered transition coroutines.</summary>
public static class IndependentTransitionBoundary
{
    /// <summary>Current independent observer result, never a gameplay owner.</summary>
    private static JObject result;

    /// <summary>Private field inspection flags.</summary>
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Starts from the actual DepartClick and waits for one named transition boundary.</summary>
    /// <param name="phase">March, focus or fade boundary.</param>
    /// <returns>Initial observation; poll Status for completion.</returns>
    public static string Begin(string phase)
    {
        if (phase != "march" && phase != "focus" && phase != "fade")
            throw new InvalidOperationException("Unknown independent transition phase.");
        var view = UnityEngine.Object.FindObjectOfType<BattlePassageView>();
        if (!view) throw new InvalidOperationException("Actual gathering page required.");
        result = new JObject { ["requested"] = phase, ["status"] = "watching",
            ["oldViewId"] = view.GetInstanceID(), ["startFrame"] = Time.frameCount };
        MiniwowBattleSessionProbe.RememberEntrance();
        if (!MiniwowHospitalProbe.Click("DepartClick"))
            throw new InvalidOperationException("Actual DepartClick rejected.");
        var runner = new GameObject("IndependentTransitionBoundaryObserver").AddComponent<IndependentTransitionBoundaryRunner>();
        runner.Begin(phase, view);
        return result.ToString();
    }

    /// <summary>Reads current and retired objects without altering the new scene.</summary>
    public static string Status()
    {
        var view = UnityEngine.Object.FindObjectOfType<BattlePassageView>();
        var data = result == null ? new JObject() : (JObject)result.DeepClone();
        data["frame"] = Time.frameCount;
        data["viewId"] = view ? view.GetInstanceID() : 0;
        if (view)
        {
            data["departing"] = (bool)Read(view, "departing");
            data["iris"] = ((Image)Read(view, "iris")).gameObject.activeInHierarchy;
            data["fade"] = ((Image)Read(view, "entryLoadingFade")).gameObject.activeInHierarchy;
        }
        return data.ToString();
    }

    /// <summary>Runs inside a temporary diagnostic component, using actual delivered state only.</summary>
    public static IEnumerator Observe(string phase, BattlePassageView view)
    {
        float deadline = Time.realtimeSinceStartup + 12;
        while (view && Time.realtimeSinceStartup < deadline)
        {
            var iris = (Image)Read(view, "iris");
            var fade = (Image)Read(view, "entryLoadingFade");
            var running = (bool[])Read(view, "departureRunning");
            bool target = phase == "march" ? !running.Any(value => value)
                : phase == "focus" ? running.All(value => value) && !iris.gameObject.activeInHierarchy
                : fade.gameObject.activeInHierarchy && fade.color.a < .95f && fade.color.a > .1f;
            if (target)
            {
                result["closedFrame"] = Time.frameCount;
                result["closedRealtime"] = Time.realtimeSinceStartup;
                result["running"] = new JArray(running);
                result["irisAtClose"] = iris.gameObject.activeInHierarchy;
                result["fadeAtClose"] = fade.gameObject.activeInHierarchy;
                result["fadeAlphaAtClose"] = fade.color.a;
                result["status"] = "closed";
                MiniwowBattleSessionProbe.Close();
                yield return null;
                result["oldDestroyed"] = !view;
                yield break;
            }
            yield return null;
        }
        result["status"] = "failed-to-observe-boundary";
    }

    /// <summary>Reads one explicitly named delivered presentation field.</summary>
    private static object Read(object owner, string name)
    {
        return owner.GetType().GetField(name, flags).GetValue(owner);
    }
}

/// <summary>Temporary diagnostic coroutine runner; never saved in an asset or scene.</summary>
public sealed class IndependentTransitionBoundaryRunner : MonoBehaviour
{
    /// <summary>Starts one observer and releases its temporary GameObject afterward.</summary>
    public void Begin(string phase, BattlePassageView view)
    {
        StartCoroutine(Run(phase, view));
    }

    /// <summary>Preserves the observation before removing the tools-side runner.</summary>
    private IEnumerator Run(string phase, BattlePassageView view)
    {
        yield return IndependentTransitionBoundary.Observe(phase, view);
        UnityEngine.Object.Destroy(gameObject);
    }
}
