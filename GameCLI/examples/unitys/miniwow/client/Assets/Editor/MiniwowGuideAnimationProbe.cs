using System.Collections;
using System.IO;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using UnityEngine;

/// <summary>Observes real guide animation frames without changing player progress.</summary>
public static class MiniwowGuideAnimationProbe
{
    /// <summary>Records one complete visible click loop on the current settlement guide.</summary>
    public static void Record()
    {
        XCoroutine.Run(Observe());
    }

    /// <summary>Samples the playing Animator rather than manually posing the clip.</summary>
    /// <returns>The observation operation.</returns>
    private static IEnumerator Observe()
    {
        var target = TaskGuideTarget.Resolve("Main/GuildMainPage/UpgradeBtn");
        var animator = target.GetComponentInChildren<Animator>();
        if (!animator || !animator.runtimeAnimatorController)
            throw new System.InvalidOperationException("Visible guide has no animation controller.");

        var finger = animator.transform.Find("Finger");
        var ring = animator.transform.Find("PointRing").GetComponent<UnityEngine.UI.Image>();
        var frames = new JArray();
        float minimum = float.MaxValue;
        float maximum = float.MinValue;
        for (int index = 0; index < 24; index++)
        {
            float scale = finger.localScale.x;
            minimum = Mathf.Min(minimum, scale);
            maximum = Mathf.Max(maximum, scale);
            frames.Add(new JObject {
                ["time"] = Time.unscaledTime,
                ["scale"] = scale,
                ["ringAlpha"] = ring.color.a,
                ["ringScale"] = ring.transform.localScale.x
            });

            yield return new WaitForSecondsRealtime(0.05f);
        }

        bool passed = maximum - minimum > 0.15f;
        File.WriteAllText("../tools/task-guide/animation-runtime-result.json", new JObject {
            ["passed"] = passed,
            ["minimumScale"] = minimum,
            ["maximumScale"] = maximum,
            ["frames"] = frames
        }.ToString());
        if (!passed)
            throw new System.InvalidOperationException("Guide stayed static during a complete animation loop.");
    }
}
