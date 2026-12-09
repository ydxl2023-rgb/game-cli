using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;

/// <summary>Injects declared loading boundaries through the actual UI loader contract for independent review.</summary>
public static class HeroRewardLifecycleObserver
{
    /// <summary>Exact production resource intercepted only by the external test adapter.</summary>
    private const string rewardPath = "assets/data/widgets/recruit/uiheroreward.prefab";

    /// <summary>Currently installed explicit test gate.</summary>
    private static RewardGate gate;

    /// <summary>Installs a one-resource gate without changing product sources, prefabs or player data.</summary>
    public static void Arm()
    {
        var manager = UIResourceManager.GetSingleton();
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var loaderField = typeof(UIResourceManager).GetField("loader", flags);
        var loader = (UILoader)loaderField.GetValue(manager);
        var cacher = (UICacher)typeof(UIResourceManager).GetField("cacher", flags).GetValue(manager);
        cacher?.Remove(rewardPath);
        gate = new RewardGate(loader);
        loaderField.SetValue(manager, gate);
    }

    /// <summary>Returns the original loader before releasing the held resource as success or explicit failure.</summary>
    /// <param name="fail">Whether this declared boundary supplies a null terminal resource.</param>
    public static void Release(bool fail)
    {
        typeof(UIResourceManager).GetField("loader", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(UIResourceManager.GetSingleton(), gate.Original());
        gate.Release(fail);
    }

    /// <summary>Claims an actually completed task through its existing request owner.</summary>
    /// <param name="taskId">Actual issued task, never a synthesized result.</param>
    /// <returns>Immediate actual lifecycle and authoritative save after the request.</returns>
    public static string Claim(int taskId)
    {
        XPluginUtility.FireEvent(new TaskClaimRequested { taskId = taskId });

        return Snapshot();
    }

    /// <summary>Replays normal session availability solely to retry retained presentation.</summary>
    public static void Resume()
    {
        XPluginUtility.FireEvent(new HomeSessionAvailable());
    }

    /// <summary>Reads actual page ownership, resource requests and the authoritative live save.</summary>
    /// <returns>Detached lifecycle and business evidence without initiating an operation.</returns>
    public static string Snapshot()
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var pending = (IDictionary)typeof(UISystem).GetField("loadingMap", flags).GetValue(UISystem.GetSingleton());
        var manager = XEntityManager.GetSingleton();
        var home = manager.TryGetEntity(nameof(HomeEntity), out var value) ? value as HomeEntity : null;
        var resources = (IDictionary)typeof(UIResourceManager).GetField("loading", flags)
            .GetValue(UIResourceManager.GetSingleton());

        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            rewardLoading = pending.Contains(nameof(UIHeroReward)),
            resourceLoading = resources.Contains(rewardPath),
            rewardPages = UnityEngine.Object.FindObjectsOfType<UIHeroReward>(true)
                .Select(page => new { instance = page.GetInstanceID(), active = page.gameObject.activeInHierarchy }),
            callPages = UnityEngine.Object.FindObjectsOfType<UIRecruitCall>(true).Length,
            recruitPages = UnityEngine.Object.FindObjectsOfType<UIRecruit>(true).Length,
            whistlePages = UnityEngine.Object.FindObjectsOfType<UIRecruitWhistle>(true).Length,
            homeVisible = UnityEngine.Object.FindObjectsOfType<UIHome>().Length,
            heldRequests = gate == null ? 0 : gate.Held(),
            save = home ? home.village.Snapshot() : null
        });
    }

    /// <summary>Forwards every resource except one explicitly held obtained-hero request.</summary>
    private sealed class RewardGate : UILoader
    {
        /// <summary>Production loader preserved for ordinary assets and later successful completion.</summary>
        private readonly UILoader original;

        /// <summary>Whether the declared resource may finish.</summary>
        private bool released;

        /// <summary>Whether the declared completion is failure.</summary>
        private bool failed;

        /// <summary>Actual requests intercepted by the gate.</summary>
        private int held;

        /// <summary>Preserves the installed application adapter.</summary>
        /// <param name="loader">Actual loader currently held by UIResourceManager.</param>
        internal RewardGate(UILoader loader)
        {
            original = loader;
        }

        /// <summary>Reads the preserved adapter for exact restoration.</summary>
        /// <returns>The original application loader instance.</returns>
        internal UILoader Original()
        {
            return original;
        }

        /// <summary>Reads the actual number of intercepted resource requests.</summary>
        /// <returns>Observed requests.</returns>
        internal int Held()
        {
            return held;
        }

        /// <summary>Completes the declared resource boundary on its next normal coroutine frame.</summary>
        /// <param name="fail">Whether the terminal resource is null.</param>
        internal void Release(bool fail)
        {
            failed = fail;
            released = true;
        }

        /// <summary>Forwards the generic production overload through the same declared gate.</summary>
        /// <typeparam name="T">Actual requested Unity asset type.</typeparam>
        /// <param name="path">Normalized production path.</param>
        /// <param name="done">Actual framework-owned terminal callback.</param>
        /// <returns>The actual forwarded or held coroutine.</returns>
        public Coroutine LoadAsync<T>(string path, Action<UnityEngine.Object> done) where T : UnityEngine.Object
        {
            return LoadAsync(path, typeof(T), done);
        }

        /// <summary>Intercepts only the exact obtained-page path.</summary>
        /// <param name="path">Normalized production path.</param>
        /// <param name="type">Requested Unity type.</param>
        /// <param name="done">Framework callback retained unchanged.</param>
        /// <returns>Normal resource coroutine.</returns>
        public Coroutine LoadAsync(string path, Type type, Action<UnityEngine.Object> done)
        {
            if (path != rewardPath)
                return original.LoadAsync(path, type, done);

            held++;

            return UICoroutine.Run(WaitForRelease(path, type, done));
        }

        /// <summary>Yields normal frames, then supplies null or delegates to the actual production loader.</summary>
        /// <param name="path">Exact requested resource.</param>
        /// <param name="type">Requested asset type.</param>
        /// <param name="done">Existing callback owned by UIResourceManager.</param>
        /// <returns>Test boundary coroutine without altering battle or player clocks.</returns>
        private IEnumerator WaitForRelease(string path, Type type, Action<UnityEngine.Object> done)
        {
            while (!released)
                yield return null;
            if (failed)
                done(null);
            else
                yield return original.LoadAsync(path, type, done);
        }
    }
}
