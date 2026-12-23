using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Oathx.Widget
{
    [System.Serializable]
    public class ResourceConfigure
    {
        public UILoader loader;
        public UICacher cacher;

        /// <summary>Application adapter for business requests from widgets.</summary>
        private readonly UISender sender;

        /// <summary>Optional lifecycle adapters copied into UISystem during startup.</summary>
        public List<IUIEventSender> eventSenders
        { get; set; } = new List<IUIEventSender>();

        /// <summary>Create a configuration without a request sender.</summary>
        public ResourceConfigure()
        {
        }

        /// <summary>Create a configuration with the application's request sender.</summary>
        public ResourceConfigure(UISender adapter)
        {
            sender = adapter;
        }

        /// <summary>Return the request sender supplied by the application.</summary>
        public UISender GetSender()
        {
            return sender;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public sealed class UIResourceManager
    {
        /// <summary>
        /// 
        /// </summary>
        private static readonly UIResourceManager instance = new UIResourceManager();

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public static UIResourceManager GetSingleton()
        {
            return instance;
        }

        /// <summary>
        /// 
        /// </summary>
        private UILoader loader;
        private UICacher cacher;

        /// <summary>Request adapter installed for the current UI session.</summary>
        private UISender sender;

        private sealed class PendingLoad
        {
            internal System.Type type;
            internal bool preload;

            /// <summary>Preload observers are notified but do not each acquire a reference.</summary>
            internal int owners;

            internal readonly List<System.Action<Object>> consumers = new List<System.Action<Object>>();
        }

        /// <summary>Stops queued deliveries if a previous callback shuts down this session.</summary>
        private int session;

        private readonly Dictionary<string, PendingLoad> loading = new Dictionary<string, PendingLoad>();

        /// <summary>
        /// resource startup, set loader and cacher
        /// </summary>
        /// <param name="conf"></param>
        public void Startup(ResourceConfigure conf)
        {
            loader = conf.loader;
            cacher = conf.cacher;
            sender = conf.GetSender();
        }

        /// <summary>Return the request sender installed for the current UI session.</summary>
        public UISender GetSender()
        {
            return sender;
        }

        /// <summary>
        /// close ui resource mananger
        /// </summary>
        public void Shutdown()
        {
            sender = null;
            session++;
            loading.Clear();

            ImageBinding.Clear();

            if (cacher != null)
                cacher.Clear();
        }

        /// <summary>Release one ordinary owner by its original path.</summary>
        /// <param name="path">Address passed to the loader.</param>
        public void Unload(string path)
        {
            if (!string.IsNullOrEmpty(path))
                Release(cacher?.Find(path.ToLower()));
        }

        /// <summary>Release a uniquely identifiable object from the default cache.</summary>
        /// <param name="obj">Loaded object. Aliases require the path or entry overload.</param>
        public void Unload(Object obj)
        {
            if (obj && cacher is UIDefaultCacher cache)
                Release(cache.FindUnique(obj));
        }

        /// <summary>Find the exact cache entry in a successful completion without adding a reference.</summary>
        /// <param name="path">Original loading address.</param>
        /// <param name="value">Object received by the consumer.</param>
        /// <returns>The acquired entry, or null for a failed or uncached load.</returns>
        public UIAsset GetLoadedAsset(string path, Object value)
        {
            var asset = value ? cacher?.Find(path.ToLower()) : null;

            return asset != null && ReferenceEquals(asset.obj, value) ? asset : null;
        }

        /// <summary>Release only the acquired entry. Unity and bundle users can still share the native object.</summary>
        /// <param name="asset">Entry retained by the consumer at completion.</param>
        public void Release(UIAsset asset)
        {
            if (asset != null && ReferenceEquals(cacher?.Find(asset.name), asset)
                && asset.refcount > (asset.preloaded ? 1 : 0) && asset.Unref() == 0)
                cacher.Remove(asset.name);
        }

        /// <summary>Warm one resource and observe completion without acquiring a consumer reference.</summary>
        /// <typeparam name="T">Requested resource type.</typeparam>
        /// <param name="path">Resource path before normalization.</param>
        /// <param name="done">Observer that borrows the warmed resource.</param>
        /// <returns>Whether this call started the load or hit the cache.</returns>
        public bool PreloadAsync<T>(string path, System.Action<Object> done) where T : Object
        {
            return BeginLoad(path, typeof(T), done,
                (address, complete) => loader.LoadAsync<T>(address, complete), true);
        }

        /// <summary>Warms the cache once per address until eviction or shutdown.</summary>
        public bool PreloadAsync<T>(string path) where T : Object
        {
            return LoadAsync<T>(path, null);
        }

        /// <summary>Warms a runtime-typed resource without acquiring a consumer reference.</summary>
        public bool PreloadAsync(string path, System.Type type)
        {
            return LoadAsync(path, type, null);
        }

        /// <summary>Loads for a consumer. A null callback requests cache preloading.</summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="path"></param>
        /// <param name="done"></param>
        /// <returns></returns>
        public bool LoadAsync<T>(string path, System.Action<Object> done) where T : Object
        {
            return BeginLoad(path, typeof(T), done, (address, complete) => loader.LoadAsync<T>(address, complete));
        }

        /// <summary>Loads by runtime type. A null callback requests cache preloading.</summary>
        /// <param name="path">Resource path.</param>
        /// <param name="type">Requested Unity asset type.</param>
        /// <param name="done">Completion callback, receiving null on failure.</param>
        /// <returns>Whether a new load was accepted or a cached asset was available.</returns>
        public bool LoadAsync(string path, System.Type type, System.Action<Object> done)
        {
            return BeginLoad(path, type, done, (address, complete) => loader.LoadAsync(address, type, complete));
        }

        /// <summary>Coalesces one resource request while retaining every waiting consumer.</summary>
        /// <param name="path">Resource path before normalization.</param>
        /// <param name="type">Asset type expected by the caller.</param>
        /// <param name="done">Consumer notified exactly once unless the manager is shut down.</param>
        /// <param name="start">Existing loader overload used to start this request.</param>
        /// <param name="preload">Whether a callback observes the shared cache owner.</param>
        /// <returns>False when this consumer joined an existing load or was rejected.</returns>
        private bool BeginLoad(string path, System.Type type, System.Action<Object> done,
            System.Func<string, System.Action<Object>, Coroutine> start, bool preload = false)
        {
            preload |= done == null;
            if (type == null || string.IsNullOrEmpty(path) || (preload && cacher == null))
            {
                Notify(done, null);
                return false;
            }

            string address = path.ToLower();
            if (loading.TryGetValue(address, out var pending))
            {
                if (!type.IsAssignableFrom(pending.type))
                    Notify(done, null);
                else
                {
                    pending.preload |= preload;
                    if (!preload)
                        pending.owners++;
                    if (done != null)
                        pending.consumers.Add(done);
                }

                return false;
            }

            var asset = cacher != null ? cacher.Find(address) : null;
            if (asset != null && !asset.obj)
            {
                cacher.Remove(address);
                asset = null;
            }
            if (asset != null)
            {
                if (!type.IsInstanceOfType(asset.obj))
                {
                    Notify(done, null);
                    return false;
                }
                if (preload && asset.preloaded)
                {
                    Notify(done, asset.obj);

                    return true;
                }

                if (preload)
                    asset.preloaded = true;
                int count = asset.Ref();
#if UNITY_EDITOR
                Debug.Log($"Load resource {type.Name} : {path} ref {count}");
#endif
                Notify(done, asset.obj);

                return true;
            }

            var request = new PendingLoad { type = type, preload = preload, owners = preload ? 0 : 1 };
            if (done != null)
                request.consumers.Add(done);
            loading.Add(address, request);
            UICoroutine.Run(LoadResource(address, request, start));

            return true;
        }

        /// <summary>Observes loader termination even when its failure path never invokes a callback.</summary>
        /// <param name="address">Normalized resource address.</param>
        /// <param name="request">Identity owned by this coalesced load.</param>
        /// <param name="start">Existing resource loader operation.</param>
        /// <returns>The resource loading continuation.</returns>
        private IEnumerator LoadResource(string address, PendingLoad request,
            System.Func<string, System.Action<Object>, Coroutine> start)
        {
            bool completed = false;
            Coroutine operation = null;
            try
            {
                operation = start(address, OnLoaded);
            }
            catch (System.Exception error)
            {
                Debug.LogException(error);
            }
            if (!completed && operation != null)
                yield return operation;
            if (!completed)
                OnLoaded(null);

            /// <summary>Delivers one terminal result for this loader operation.</summary>
            /// <param name="value">Loaded asset, or null for failure.</param>
            void OnLoaded(Object value)
            {
                if (completed)
                    return;

                completed = true;
                CompleteLoad(address, request, value);
            }
        }

        /// <summary>Removes pending state before notifying consumers so retries can start immediately.</summary>
        /// <param name="address">Normalized resource address.</param>
        /// <param name="request">Identity that must still own this address.</param>
        /// <param name="value">Loaded asset or null on failure.</param>
        private void CompleteLoad(string address, PendingLoad request, Object value)
        {
            if (!loading.TryGetValue(address, out var current) || !ReferenceEquals(current, request))
                return;

            loading.Remove(address);
            if (!request.type.IsInstanceOfType(value))
                value = null;
            if (value && cacher != null)
            {
                var asset = cacher.Add(address, value);
                asset.preloaded = request.preload;
                // Add grants the first reference. Reserve every other owner before callbacks can release.
                int owners = request.owners + (request.preload ? 1 : 0);
                for (int i = 1; i < owners; ++i)
                    asset.Ref();
            }
            if (!value)
                Debug.LogError("Unable to load UI resource: " + address);

            int activeSession = session;
            foreach (var callback in request.consumers)
            {
                if (activeSession != session)
                    break;

                Notify(callback, value);
            }
        }

        /// <summary>Isolates consumer exceptions so another queued completion cannot be lost.</summary>
        /// <param name="callback">One waiting consumer.</param>
        /// <param name="value">Terminal resource result.</param>
        private static void Notify(System.Action<Object> callback, Object value)
        {
            try
            {
                callback?.Invoke(value);
            }
            catch (System.Exception error)
            {
                Debug.LogException(error);
            }
        }
    }
}
