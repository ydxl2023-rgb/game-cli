using System;
using System.Collections;
using Oathx.Widget;
using UnityEngine;
using Object = UnityEngine.Object;

// Exercise the package sources with manually completed loads, outside the running Unity project.
namespace UnityEngine
{
    public class Object
    {
        public string name;
        public bool destroyed;
        public static implicit operator bool(Object obj) => obj != null && !obj.destroyed;
    }
    public class Sprite : Object {}
    public class Texture : Object {}
    public class Coroutine { public Object asset; }
    public static class Resources
    {
        public static Coroutine LoadAsync<T>(string path) => throw new NotSupportedException();
        public static Coroutine LoadAsync(string path, Type type) => throw new NotSupportedException();
        public static void UnloadAsset(Object obj) => obj.destroyed = true;
    }
    public static class Debug
    {
        public static void LogException(Exception error) => throw error;
        public static void LogError(string message) => ++errors;
        public static int errors;
    }
}
namespace Oathx.Widget
{
    public interface UISender {}
    public interface IUIEventSender {}
    public class SyncSprite { public void ClearPending() {} }
    public class MetadataSyncFactory
    {
        public static MetadataSyncFactory GetSingleton() => new MetadataSyncFactory();
        public object GetAction(string name) => new SyncSprite();
    }
    public static class UICoroutine
    {
        public static Coroutine Run(IEnumerator iterator)
        {
            iterator.MoveNext();
            return new Coroutine();
        }
    }
}
class TestLoader : UILoader
{
    int starts;
    Action<Object> finish;
    public Coroutine LoadAsync<T>(string path, Action<Object> done) where T : Object
        => LoadAsync(path, typeof(T), done);
    public Coroutine LoadAsync(string path, Type type, Action<Object> done)
    {
        starts++;
        finish = done;
        return new Coroutine();
    }
    static void Check(bool condition, string scenario)
    {
        if (!condition) throw new Exception(scenario);
        Console.WriteLine("PASS " + scenario);
    }
    static void Main()
    {
        var loader = new TestLoader();
        var cache = new UIDefaultCacher();
        var manager = UIResourceManager.GetSingleton();
        var config = new ResourceConfigure { loader = loader, cacher = cache };
        manager.Startup(config);
        manager.PreloadAsync<Sprite>("Icon");
        manager.PreloadAsync("ICON", typeof(Sprite));
        loader.finish(new Sprite());
        for (int i = 0; i < 1000; i++) manager.LoadAsync<Sprite>("icon", null);
        int Count() => cache.Find("icon")?.refcount ?? 0;
        Check(Count() == 1 && loader.starts == 1, "concurrent and 1000 hot preloads");
        manager.LoadAsync<Sprite>("Icon", value => {});
        Check(Count() == 2, "hot consumer");
        manager.Unload("Icon");
        Check(Count() == 1, "warm owner survives release");
        cache.Find("icon").obj.destroyed = true;
        manager.PreloadAsync<Sprite>("icon");
        loader.finish(null);
        Check(Count() == 0 && Debug.errors == 1, "invalid asset and failed reload");
        int hits = 0;
        manager.LoadAsync<Sprite>("icon", value => { ++hits; manager.Unload("Icon"); });
        manager.LoadAsync<Sprite>("icon", value => { if (value) ++hits; });
        manager.PreloadAsync<Sprite>("icon");
        loader.finish(new Sprite());
        Check(Count() == 2 && hits == 2 && loader.starts == 3, "retry with mixed owners and reentrant release");
        manager.Unload("icon");
        Check(!manager.PreloadAsync<Texture>("icon") && Count() == 1, "incompatible type");
        cache.Remove("icon");
        manager.LoadAsync<Sprite>("icon", value => {});
        loader.finish(new Sprite());
        manager.PreloadAsync<Sprite>("icon");
        manager.PreloadAsync<Sprite>("icon");
        Check(Count() == 2, "first preload of bound resource");
        manager.Shutdown();
        manager.Startup(config);
        manager.PreloadAsync<Sprite>("icon");
        var late = loader.finish;
        manager.Shutdown();
        manager.Startup(config);
        manager.PreloadAsync<Sprite>("icon");
        late(new Sprite());
        Check(Count() == 0, "late callback after shutdown");
        loader.finish(new Sprite());
        Check(Count() == 1 && loader.starts == 6, "fresh session");
    }
}
