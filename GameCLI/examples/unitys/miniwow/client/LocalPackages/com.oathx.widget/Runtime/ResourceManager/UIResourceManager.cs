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

        private readonly Dictionary<string, object> loading = new Dictionary<string, object>();

        /// <summary>
        /// cache callbacks
        /// </summary>
        private readonly Dictionary<string, List<System.Action<Object>>> callbacks = new Dictionary<string, List<System.Action<Object>>>();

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
            loading.Clear();
            callbacks.Clear();

            var sprites = (SyncSprite)MetadataSyncFactory.GetSingleton().GetAction(nameof(SyncSprite));
            sprites.ClearPending();

            if (cacher != null)
                cacher.Clear();
        }

        /// <summary>
        /// unload resource
        /// </summary>
        /// <param name="path"></param>
        public void Unload(string path)
        {
            var asset = cacher.Find(path);
            if (asset != null)
            {
                if (asset.Unref() <= 0)
                    Resources.UnloadAsset(asset.obj);
            }
        }

        /// <summary>
        /// unload resource
        /// </summary>
        /// <param name="obj"></param>
        public void Unload(UnityEngine.Object obj)
        {
            if (cacher != null)
            {
                var address = obj.name;

                var asset = cacher.Find(address);
                if (asset != null)
                {
                    if (asset.Unref() <= 0)
                    {
                        Resources.UnloadAsset(asset.obj);

                        // unload asset address and remove it
                        cacher.Remove(address);
                    }
                }
            }
        }

        /// <summary>
        /// load resource
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="path"></param>
        /// <param name="done"></param>
        /// <returns></returns>
        public bool LoadAsync<T>(string path, System.Action<Object> done) where T : Object
        {
            return BeginLoad(path, done, (address, complete) => loader.LoadAsync<T>(address, complete));
        }

        /// <summary>Loads an asset by runtime type and reports both success and failure.</summary>
        /// <param name="path">Resource path.</param>
        /// <param name="type">Requested Unity asset type.</param>
        /// <param name="done">Completion callback, receiving null on failure.</param>
        /// <returns>Whether a new load was accepted or a cached asset was available.</returns>
        public bool LoadAsync(string path, System.Type type, System.Action<Object> done)
        {
            return BeginLoad(path, done, (address, complete) => loader.LoadAsync(address, type, complete));
        }

        /// <summary>Coalesces one resource request while retaining every waiting consumer.</summary>
        /// <param name="path">Resource path before normalization.</param>
        /// <param name="done">Consumer notified exactly once unless the manager is shut down.</param>
        /// <param name="start">Existing loader overload used to start this request.</param>
        /// <returns>False when this consumer joined an existing load.</returns>
        private bool BeginLoad(string path, System.Action<Object> done,
            System.Func<string, System.Action<Object>, Coroutine> start)
        {
            string address = path.ToLowerInvariant();
            if (loading.ContainsKey(address))
            {
                callbacks[address].Add(done);

                return false;
            }

            var asset = cacher != null ? cacher.Find(address) : null;
            if (asset != null)
            {
                asset.Ref();
                Notify(done, asset.obj);

                return true;
            }

            var request = new object();
            loading.Add(address, request);
            callbacks.Add(address, new List<System.Action<Object>> { done });
            UICoroutine.Run(LoadResource(address, request, start));

            return true;
        }

        /// <summary>Observes loader termination even when its failure path never invokes a callback.</summary>
        /// <param name="address">Normalized resource address.</param>
        /// <param name="request">Identity owned by this coalesced load.</param>
        /// <param name="start">Existing resource loader operation.</param>
        /// <returns>The resource loading continuation.</returns>
        private IEnumerator LoadResource(string address, object request,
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
        private void CompleteLoad(string address, object request, Object value)
        {
            if (!loading.TryGetValue(address, out var current) || !ReferenceEquals(current, request))
                return;

            var waiting = callbacks[address].ToArray();
            loading.Remove(address);
            callbacks.Remove(address);
            if (value && cacher != null)
                cacher.Add(address, value);
            if (!value)
                Debug.LogError("Unable to load UI resource: " + address);

            foreach (var callback in waiting)
                Notify(callback, value);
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
