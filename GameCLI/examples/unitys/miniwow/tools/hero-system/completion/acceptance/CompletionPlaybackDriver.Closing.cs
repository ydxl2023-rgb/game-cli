using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

/// <summary>Staged external-owner boundaries; no product action or persistence contract is replaced.</summary>
public sealed partial class CompletionPlaybackDriver
{
    /// <summary>Explicit terminal-consumer-only scope reusing the already verified complete same report.</summary>
    private static bool closingResultOnly;

    /// <summary>Explicit closing configuration supplied before Begin.</summary>
    private static string closingMode;

    /// <summary>Actual original hero selected by the declared boundary.</summary>
    private static int closingHero;

    /// <summary>External native trace path supplied by the root runner.</summary>
    private static string closingPath;

    /// <summary>Last exact boundary retained after End removes the owner.</summary>
    private static object closingBoundary;

    /// <summary>Actual original result callback, distinct from a direct End.</summary>
    private static object closingNavigation;

    /// <summary>Trace writer scoped to this isolated owner.</summary>
    private StreamWriter closingTrace;

    /// <summary>Native listener created only when the skipped Home context supplied none.</summary>
    private AudioListener closingListener;

    /// <summary>Real time at which a continuously satisfied visual boundary was first seen.</summary>
    private float closingSince = -1;

    /// <summary>Configures one actual-frame closing test before the ordinary Begin call.</summary>
    /// <param name="mode">Declared closing boundary.</param>
    /// <param name="heroId">Original identity selected by the declared scope.</param>
    /// <param name="tracePath">Fresh trace in the ignored evidence directory.</param>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    public static string ConfigureClosing(string mode, int heroId, string tracePath)
    {
        if (active || !new[] { "observe", "hide-close", "lightning-close" }
            .Contains(mode))
            throw new InvalidOperationException("Configure one declared boundary before Begin.");

        if (File.Exists(tracePath))
            throw new InvalidOperationException("A closing trace cannot overwrite retained evidence.");

        closingMode = mode;
        closingHero = heroId;
        closingPath = tracePath;
        closingBoundary = null;
        closingNavigation = null;

        return JsonConvert.SerializeObject(new { mode, heroId, tracePath, noBusinessMutation = true });
    }

    /// <summary>Opens only the actual terminal consumer, explicitly reusing prior full playback evidence.</summary>
    /// <param name="playbackSpeed">Original one or two times playback.</param>
    public static void BeginResultBoundary(int playbackSpeed)
    {
        closingResultOnly = true;
        Begin(playbackSpeed);
    }

    /// <summary>Reads the retained boundary and original result-navigation evidence after owner cleanup.</summary>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    public static object ClosingStatus()
    {
        return new { mode = closingMode, heroId = closingHero, boundary = closingBoundary,
            navigation = closingNavigation };
    }

    /// <summary>Supplies only the native listener that production obtains from its loaded Home camera.</summary>
    private void InitializeClosingContext()
    {
        var listeners = UnityEngine.Object.FindObjectsOfType<AudioListener>(true)
            .Where(listener => listener.isActiveAndEnabled).ToArray();
        if (listeners.Length > 1)
            throw new InvalidOperationException("Isolation must not add to multiple existing listeners.");

        if (listeners.Length == 0)
            closingListener = gameObject.AddComponent<AudioListener>();

        if (!string.IsNullOrEmpty(closingPath))
            closingTrace = new StreamWriter(closingPath, false, new System.Text.UTF8Encoding(false))
            {
                AutoFlush = true
            };
    }

    /// <summary>Samples after production Update and closes only while the actual visual window remains active.</summary>
    private void LateUpdate()
    {
        if (closing || lanes == null || failure != null)
            return;

        try
        {
            var snapshot = ClosingNative.Capture(lanes);
            closingTrace?.WriteLine(snapshot.ToString(Formatting.None));
            if (closingMode == "observe" || string.IsNullOrEmpty(closingMode))
                return;

            if (!screen || !(bool)JObject.FromObject(Viewport())["visible"])
            {
                closingSince = -1;

                return;
            }

            var selected = lanes.FirstOrDefault(MatchesClosingBoundary);
            if (!selected)
            {
                closingSince = -1;

                return;
            }

            if (closingSince < 0)
                closingSince = Time.realtimeSinceStartup;

            float visibleSeconds = Time.realtimeSinceStartup - closingSince;
            float required = closingMode == "lightning-close" ? .1f : .15f;
            if (visibleSeconds < required)
                return;

            var before = ClosingNative.Capture(lanes);
            var retained = lanes.ToArray();
            var hidden = (MeshRenderer)ClosingNative.Read(selected, "hiddenRenderer");
            int rendererId = hidden ? hidden.GetInstanceID() : 0;
            var source = selected.GetComponentsInChildren<AudioSource>(true).FirstOrDefault();
            End();
            closingBoundary = new { mode = closingMode, selectedRoom = selected.GetInstanceID(),
                rendererId, actualContinuousRealSeconds = visibleSeconds,
                before, afterClose = ClosingNative.Capture(retained),
                sameRendererAfterClose = hidden ? new { instance = hidden.GetInstanceID(), hidden.enabled } : null,
                sameAudioAfterClose = source ? new { instance = source.GetInstanceID(), source.isPlaying } : null };
            File.WriteAllText(closingPath + ".boundary.json", JsonConvert.SerializeObject(closingBoundary,
                Formatting.Indented));
        }
        catch (Exception error)
        {
            failure = error.ToString();
            closingTrace?.WriteLine(JsonConvert.SerializeObject(new { failure, frame = Time.frameCount }));
            Debug.LogException(error);
        }
    }

    /// <summary>Uses actual renderer, delayed queue and root particle state, never a wall-clock guess.</summary>
    /// <param name="lane">Actual current room being tested.</param>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    private bool MatchesClosingBoundary(BattleLaneView lane)
    {
        var action = (FightAction)ClosingNative.Read(lane, "playing");
        if (action == null)
            return false;

        var formation = (FightLane)ClosingNative.Read(lane, "formation");
        if (closingHero > 0 && !formation.GetMembers().Any(member => member.ownedHeroId == closingHero
            && member.instanceId == action.casterId))
            return false;

        var effects = (BattleLaneEffects)ClosingNative.Read(lane, "effects");
        if (closingMode.StartsWith("hide", StringComparison.Ordinal))
        {
            var renderer = (MeshRenderer)ClosingNative.Read(lane, "hiddenRenderer");
            var play = (Config.FightPlay)ClosingNative.Read(lane, "choreography");
            float elapsed = (float)ClosingNative.Read(lane, "actionTime");

            return renderer && !renderer.enabled && play.HideDuration > 0
                && elapsed >= play.HideDelay && elapsed < play.HideDelay + play.HideDuration;
        }

        var state = ClosingNative.Effects(effects);
        if (closingMode == "lightning-close")
            return state["queued"].Any(entry => (int)entry["kind"] == 3
                && (float)entry["elapsed"] < (float)entry["delay"]
                && state["roots"].Any(root => ((string)root["name"]).StartsWith(
                    (string)entry["prefabName"] + "(", StringComparison.Ordinal)
                    && root["particles"].Any(particle => (int)particle["count"] > 0)));

        return false;
    }

    /// <summary>Releases only this owner's trace and optional missing-context listener.</summary>
    private void ReleaseClosingContext()
    {
        closingTrace?.Dispose();
        closingTrace = null;
        if (closingListener)
            closingListener.enabled = false;
    }
}
