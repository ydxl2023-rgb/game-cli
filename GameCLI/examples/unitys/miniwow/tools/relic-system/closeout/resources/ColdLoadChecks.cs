using System;
using System.Collections;
using System.Collections.Generic;
using Oathx.Widget;
using Object = UnityEngine.Object;

// Unity engine boundary for the offline scheduler test only. The manager and cache come from LocalPackages.
namespace UnityEngine
{
    public class Object
    {
        public bool alive = true;

        public static implicit operator bool(Object value)
        {
            return value != null && value.alive;
        }
    }

    public class GameObject : Object { }
    public class Sprite : Object { }
    public class Coroutine { }

    public static class Debug
    {
        public static int failures;

        public static void LogError(string message)
        {
            failures++;
        }

        public static void LogException(Exception error)
        {
            throw error;
        }
    }

    public sealed class ResourceRequest
    {
        public Object asset;
    }

    public static class Resources
    {
        public static ResourceRequest LoadAsync<T>(string path)
        {
            throw new NotSupportedException();
        }

        public static ResourceRequest LoadAsync(string path, Type type)
        {
            throw new NotSupportedException();
        }
    }
}

namespace Oathx.Widget
{
    public interface UISender { }
    public interface IUIEventSender { }

    public static class ImageBinding
    {
        public static void Clear() { }
    }

    public static class UICoroutine
    {
        public static readonly Queue<IEnumerator> jobs = new Queue<IEnumerator>();

        public static UnityEngine.Coroutine Run(IEnumerator job)
        {
            jobs.Enqueue(job);

            return new UnityEngine.Coroutine();
        }
    }

    /// <summary>Delay delivery by one test tick. Only the underlying delivery is simulated.</summary>
    public sealed class ColdLoadChecks : UILoader
    {
        public int calls;
        public Object value = new UnityEngine.GameObject();

        public UnityEngine.Coroutine LoadAsync<T>(string path, Action<Object> done) where T : Object
        {
            return LoadAsync(path, typeof(T), done);
        }

        public UnityEngine.Coroutine LoadAsync(string path, Type type, Action<Object> done)
        {
            calls++;
            done(value);

            return null;
        }

        private static void Assert(bool ok, string key)
        {
            if (!ok)
                throw new InvalidOperationException(key);

            Console.WriteLine("ok " + key);
        }

        private static void Tick()
        {
            while (UICoroutine.jobs.Count > 0)
            {
                var operation = UICoroutine.jobs.Dequeue();
                while (operation.MoveNext()) { }
            }
        }

        public static void Main()
        {
            const string path = "assets/data/widgets/relic/uirelicdraw.prefab";
            string alias = path.ToUpperInvariant();
            var cache = new UIDefaultCacher();
            var loader = new ColdLoadChecks();
            var manager = new UIResourceManager();
            manager.Startup(new ResourceConfigure { loader = loader, cacher = cache });
            int seen = 0;
            Action<Object> acknowledge = obj =>
            {
                if (obj)
                    seen++;
            };

            for (int i = 0; i < 40; i++)
            {
                manager.PreloadAsync<UnityEngine.GameObject>(alias, acknowledge);
                manager.PreloadAsync(path, typeof(UnityEngine.GameObject));
                manager.PreloadAsync<UnityEngine.GameObject>(path);
            }

            UIAsset first = null;
            UIAsset second = null;
            manager.LoadAsync<UnityEngine.GameObject>(path, v => first = manager.GetLoadedAsset(path, v));
            manager.LoadAsync(alias, typeof(UnityEngine.GameObject), v => second = manager.GetLoadedAsset(alias, v));
            Object mismatch = loader.value;
            manager.PreloadAsync<UnityEngine.Sprite>(alias, obj => mismatch = obj);
            Assert(UICoroutine.jobs.Count == 1 && !mismatch && seen == 0, "one pending request, incompatible type rejected");
            Tick();
            Assert(seen == 40 && loader.calls == 1, "120 preloads coalesced, 40 observers notified once");
            Assert(first == second && first.refcount == 3 && first.preloaded, "one cache owner plus two consumers");
            for (int i = 0; i < 40; i++)
                manager.PreloadAsync<UnityEngine.GameObject>(alias, acknowledge);

            Assert(seen == 80 && first.refcount == 3 && loader.calls == 1, "warm hits do not increase references");
            manager.Release(first);
            manager.Release(second);
            manager.Release(first);
            Assert(first.refcount == 1, "no release below preload floor");
            first.obj.alive = false;
            loader.value = new UnityEngine.GameObject();
            manager.LoadAsync<UnityEngine.GameObject>(alias, v => second = manager.GetLoadedAsset(alias, v));
            Tick();
            Assert(first != second && second.refcount == 1 && loader.calls == 2, "invalid cache entry replaced");
            manager.Release(first);
            Assert(second.refcount == 1 && cache.Find(path) == second, "stale release ignored");
            manager.Release(second);
            Assert(cache.Find(path) == null, "ordinary final owner removed from cache");

            loader.value = null;
            manager.PreloadAsync<UnityEngine.GameObject>(path, acknowledge);
            Tick();
            Assert(cache.Find(path) == null && UnityEngine.Debug.failures == 1, "cold failure inserts no entry");
            loader.value = new UnityEngine.GameObject();
            manager.PreloadAsync<UnityEngine.GameObject>(path, acknowledge);
            Tick();
            Assert(cache.Find(path).refcount == 1 && seen == 81, "cold retry accepted once");

            const string album = "assets/data/widgets/relic/uirelicalbum.prefab";
            manager.LoadAsync<UnityEngine.GameObject>(album, acknowledge);
            manager.Shutdown();
            Tick();
            Assert(seen == 81 && cache.Find(album) == null && cache.Find(path) == null, "late completion after shutdown discarded");
        }
    }
}
