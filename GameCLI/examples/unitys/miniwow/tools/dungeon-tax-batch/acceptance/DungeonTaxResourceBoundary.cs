using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Widget;
using UnityEngine;

/// <summary>External one-resource fault adapter, following the already verified obtained-page test mechanism.</summary>
public static class DungeonTaxResourceBoundary
{
    /// <summary>Current explicit adapter, absent during ordinary loading.</summary>
    private static ResourceGate gate;

    /// <summary>One actual cancelled UI consumer retained solely for a declared stale-callback test.</summary>
    private static Action<UnityEngine.Object> retiredConsumer;

    /// <summary>The original asset path associated with the retained consumer.</summary>
    private static string retiredAddress;

    /// <summary>Retains the real framework consumer while one declared request A is held.</summary>
    public static void RetainActualConsumer()
    {
        if (gate == null || gate.Held() != 1 || retiredConsumer != null)
            throw new InvalidOperationException("Retain one actual pending A before closing it.");

        var pending = (System.Collections.IDictionary)typeof(UIResourceManager)
            .GetField("callbacks", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(UIResourceManager.GetSingleton());
        var consumers = (System.Collections.IList)pending[gate.Address()];
        if (consumers.Count != 1)
            throw new InvalidOperationException("The held original request must have exactly one real consumer.");

        retiredConsumer = (Action<UnityEngine.Object>)consumers[0];
        retiredAddress = gate.Address();
    }

    /// <summary>Replays actual cancelled A after B exists, using the normally cached original prefab.</summary>
    /// <returns>The source path; no new request, page, identity or lifecycle state is constructed.</returns>
    public static string ReplayRetiredConsumer()
    {
        if (gate != null || retiredConsumer == null)
            throw new InvalidOperationException("Release the original shared resource and create B first.");

        var cacher = (UICacher)typeof(UIResourceManager)
            .GetField("cacher", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(UIResourceManager.GetSingleton());
        var asset = cacher.Find(retiredAddress);
        if (asset == null || !asset.obj)
            throw new InvalidOperationException("The original prefab must have loaded normally before replay.");

        string path = retiredAddress;
        var callback = retiredConsumer;
        retiredConsumer = null;
        retiredAddress = null;
        callback(asset.obj);
        return path;
    }

    /// <summary>Holds one declared tax or map page while all other requests use the installed product loader.</summary>
    /// <param name="path">Exact original product page path.</param>
    public static void Arm(string path)
    {
        string address = path.ToLowerInvariant();
        var allowed = new[]
        {
            "assets/data/widgets/home/uihometax.prefab",
            "assets/data/widgets/home/uihometaxreport.prefab",
            "assets/data/widgets/battleentry/uibattleentry.prefab"
        };

        if (gate != null || !allowed.Contains(address))
            throw new InvalidOperationException("Use one declared page boundary and restore its existing loader first.");
        var manager = UIResourceManager.GetSingleton();
        var fields = BindingFlags.Instance | BindingFlags.NonPublic;
        var loaderField = typeof(UIResourceManager).GetField("loader", fields);
        var original = (UILoader)loaderField.GetValue(manager);
        var cacher = (UICacher)typeof(UIResourceManager).GetField("cacher", fields).GetValue(manager);
        cacher?.Remove(address);
        gate = new ResourceGate(original, address);
        loaderField.SetValue(manager, gate);
    }

    /// <summary>Restores the original loader before releasing the explicit held request.</summary>
    /// <param name="fail">Whether this one terminal resource is null.</param>
    public static void Release(bool fail)
    {
        if (gate == null)
            throw new InvalidOperationException("No declared resource boundary is armed.");
        var manager = UIResourceManager.GetSingleton();
        typeof(UIResourceManager).GetField("loader", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(manager, gate.Original());
        gate.Release(fail);
        gate = null;
    }

    /// <summary>Restores the native loader while keeping old request A explicitly delayed.</summary>
    public static void RestoreLoaderWhileHeld()
    {
        if (gate == null)
            throw new InvalidOperationException("No declared resource boundary is armed.");
        typeof(UIResourceManager).GetField("loader", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(UIResourceManager.GetSingleton(), gate.Original());
    }

    /// <summary>Reads interception state without progressing or replacing product clocks.</summary>
    /// <returns>Actual held-request count and adapter identity.</returns>
    public static string Snapshot()
    {
        return JsonConvert.SerializeObject(new
        {
            armed = gate != null,
            held = gate?.Held() ?? 0,
            path = gate?.Address()
        });
    }

    /// <summary>Forwards the two actual UILoader overloads and delays only one exact declared address.</summary>
    private sealed class ResourceGate : UILoader
    {
        /// <summary>Preserved application loader.</summary>
        private readonly UILoader original;

        /// <summary>One declared test address.</summary>
        private readonly string address;

        /// <summary>Whether the normal coroutine can complete.</summary>
        private bool released;

        /// <summary>Whether the explicit terminal result is failure.</summary>
        private bool failed;

        /// <summary>Actual intercepted underlying requests.</summary>
        private int held;

        /// <summary>Preserves the installed adapter and selected resource.</summary>
        /// <param name="loader">Current application loader.</param>
        /// <param name="path">Exact normalized test resource.</param>
        internal ResourceGate(UILoader loader, string path)
        {
            original = loader;
            address = path;
        }

        /// <summary>Reads the preserved production adapter.</summary>
        /// <returns>The unchanged original loader.</returns>
        internal UILoader Original()
        {
            return original;
        }

        /// <summary>Reads actual intercepted underlying requests.</summary>
        /// <returns>Observed count.</returns>
        internal int Held()
        {
            return held;
        }

        /// <summary>Reads the selected test address.</summary>
        /// <returns>The unchanged normalized path.</returns>
        internal string Address()
        {
            return address;
        }

        /// <summary>Releases the held callback on its next ordinary frame.</summary>
        /// <param name="fail">Whether the declared result is null.</param>
        internal void Release(bool fail)
        {
            failed = fail;
            released = true;
        }

        /// <summary>Uses the same gate for the generic loader overload.</summary>
        /// <typeparam name="T">Actual requested asset type.</typeparam>
        /// <param name="path">Product resource address.</param>
        /// <param name="done">Original completion callback.</param>
        /// <returns>Forwarded or held normal coroutine.</returns>
        public Coroutine LoadAsync<T>(string path, Action<UnityEngine.Object> done) where T : UnityEngine.Object
        {
            return LoadAsync(path, typeof(T), done);
        }

        /// <summary>Forwards all resources except the exact declared test address.</summary>
        /// <param name="path">Normalized resource address.</param>
        /// <param name="type">Requested native type.</param>
        /// <param name="done">Unchanged framework callback.</param>
        /// <returns>Original or explicitly held coroutine.</returns>
        public Coroutine LoadAsync(string path, Type type, Action<UnityEngine.Object> done)
        {
            if (path != address)
                return original.LoadAsync(path, type, done);

            held++;

            return UICoroutine.Run(Wait(path, type, done));
        }

        /// <summary>Waits ordinary frames and then supplies one declared null or the original loader result.</summary>
        /// <param name="path">The one controlled address.</param>
        /// <param name="type">Actual requested asset type.</param>
        /// <param name="done">Original owner callback.</param>
        /// <returns>The normal test boundary coroutine.</returns>
        private IEnumerator Wait(string path, Type type, Action<UnityEngine.Object> done)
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
