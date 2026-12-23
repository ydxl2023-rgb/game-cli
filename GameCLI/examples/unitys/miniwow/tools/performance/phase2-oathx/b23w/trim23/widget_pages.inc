        var ui = new GameObject().AddComponent<UISystem>();
        ui.Startup(config);
        var prefab = new GameObject();
        const string path = "shared.prefab";
        int Refs() => cache.Find(path)?.refcount ?? 0;
        var setting = new ConfigAttribute(path, WidgetLayer.center, cacheWidget: false);
        int late = 0;
        TestPage first = null;
        IWidget second = null;
        void Open() => ui.OpenWidget<TestPage>(page => first = page);
        void Close() => ui.CloseWidget(typeof(TestPage), immediate: true);
        ui.LoadAsyncWidget<TestPage>(path, page => late++, setting, ui.transform);
        Close();
        Open();
        ui.LoadAsyncWidget(typeof(TestPage), path, page => second = page, setting, ui.transform);
        loader.finish(prefab);
        Check(first && second == null && late == 0 && loader.starts == 1 && Refs() == 1,
            "close then reopen, ignore later Type call");
        CachedPage cached = null;
        ui.OpenWidget<CachedPage>(page => cached = page);
        Check(Refs() == 2 && cached && cached != first, "two independent pages share one prefab");
        Close();
        Check(!first && cached && Refs() == 1 && ui.GetTopWidget() == cached, "non-top page retirement");
        ui.CloseWidget(typeof(CachedPage), immediate: true);
        Check(Refs() == 1 && cached && !cached.gameObject.activeSelf, "cache hidden still owns template");
        CachedPage reused = null;
        ui.OpenWidget<CachedPage>(page => reused = page);
        Check(cached && cached == reused && Refs() == 1, "cache reopen no extra acquisition");
        Object.Destroy(cached.gameObject);
        Check(Refs() == 0 && !ui.TryGetWidget<CachedPage>(out _), "external parent destruction");
        int duplicates = 0;
        ui.OpenWidget<TestPage>(page => Close());
        ui.OpenWidget<TestPage>(page => duplicates++);
        loader.finish(prefab);
        Check(duplicates == 0 && Refs() == 0, "no second notification after close");
        ui.OpenWidget<CachedPage>(page => ui.CloseWidget(typeof(CachedPage), immediate: true));
        ui.OpenWidget<CachedPage>(page => duplicates++);
        loader.finish(prefab);
        Check(duplicates == 0 && Refs() == 1, "no second notification after hide");
        ui.Clearup();
        Check(Refs() == 0, "evict hidden cache");
        var parent = new GameObject();
        ui.LoadAsyncWidget<TestPage>(path, page => first = page, setting, parent.transform);
        Object.Destroy(parent);
        loader.finish(prefab);
        Check(first == null && Refs() == 0, "parent destroyed before completion");
        foreach (string failure in new[] { "load", "instantiate", "bind", "throw-bind", "activate", "throw-activate" })
        {
            TestPage.failure = failure;
            int results = 0;
            ui.OpenWidget<TestPage>(page => { if (page == null) results++; });
            ui.OpenWidget<TestPage>(page => { if (page == null) results++; });
            loader.finish(failure == "load" ? null : prefab);
            Check(results == 1 && Refs() == 0 && !ui.TryGetWidget<TestPage>(out _), "failure " + failure);
        }
        TestPage.failure = null;
        Open();
        loader.finish(prefab);
        Check(first && Refs() == 1, "retry after failures");
        ui.Shutdown();
        Check(!first && Refs() == 0, "shutdown retires active non-cached instance");
        ui.Startup(config);
        Open();
        var previous = loader.finish;
        ui.Shutdown();
        ui.Startup(config);
        Open();
        previous(prefab);
        Check(Refs() == 0 && !ui.TryGetWidget<TestPage>(out _), "shutdown suppresses late prefab");
        loader.finish(prefab);
        Check(Refs() == 1 && first, "new startup owns new instance");
        Close();
        Check(Refs() == 0 && prefab, "logical release leaves native template intact");
        ui.OpenWidget<CachedPage>(page => cached = page);
        loader.finish(prefab);
        Open();
        ui.CloseWidget(typeof(CachedPage), immediate: true);
        Check(!cached.gameObject.activeSelf && !ui.TryGetWidget<CachedPage>(out _), "hidden non-top page left the stack");
        Close();
        ui.Clearup();
        int starts = loader.starts;
        int callbacks = 0;
        var different = new ConfigAttribute("other.prefab", WidgetLayer.center, cacheWidget: false);
        ui.OpenWidget<TestPage>(page => callbacks++);
        ui.OpenWidget<TestPage>(page => callbacks++);
        ui.LoadAsyncWidget(typeof(TestPage), different.path, page => duplicates++, different, new GameObject().transform);
        loader.finish(prefab);
        Check(callbacks == 1 && duplicates == 0 && loader.starts == starts + 1 && Refs() == 1,
            "no delivery to duplicates or conflicting parent and path");
        Close();
        Check(Refs() == 0, "duplicate requests leave no template owner");
    }
}

[Config("shared.prefab", WidgetLayer.center, cacheWidget: false)]
public class TestPage : IWidget
{
    public static string failure;
    VM model;
    public override VM GetVM() => model;
    public override Type GetVMType() => typeof(VM);
    public override bool Ref(VM data)
    {
        model = data;
        if (failure == "throw-bind") throw new Exception();
        return failure != "bind";
    }
    public override void Unref(VM vm) { model = null; }
    public override bool Active()
    {
        if (failure == "throw-activate") throw new Exception();
        gameObject.SetActive(true);
        return failure != "activate";
    }
    public override void Deactive() { gameObject.SetActive(false); }
}

[Config("shared.prefab", WidgetLayer.center, cacheWidget: true)]
public class CachedPage : TestPage { }

namespace Oathx.Widget
{
    public class VM { public static implicit operator bool(VM vm) => vm != null; }
    public interface ISyncAction {}
    public static class FactoryExtension
    {
        public static void Register(this MetadataSyncFactory factory, string name, ISyncAction sync) {}
    }
}

namespace UnityEngine
{
    public class SerializeField : Attribute {}
    public partial class Object
    {
        public static void DontDestroyOnLoad(Object obj) {}
        public static void DestroyImmediate(Object obj) => Destroy(obj);
        public static void Destroy(Object obj)
        {
            obj.destroyed = true;
            if (obj is GameObject go)
            {
                foreach (var c in go.components.Values)
                {
                    c.destroyed = true;
                    c.lifetime.Cancel();
                }
            }
        }
    }
    public class GameObject : Object
    {
        public Dictionary<Type, Component> components = new Dictionary<Type, Component>();
        public GameObject gameObject => this;
        public Transform transform;
        public bool activeSelf = true;
        public bool activeInHierarchy => activeSelf;
        public GameObject() { transform = AddComponent<RectTransform>(); }
        public void SetActive(bool active) => activeSelf = active;
        public static GameObject Find(string key) => null;
        public static GameObject Instantiate(GameObject source) =>
            TestPage.failure == "instantiate" ? null : new GameObject();
        public Component AddComponent(Type type)
        {
            var c = (Component)Activator.CreateInstance(type);
            c.gameObject = this;
            components.Add(type, c);
            return c;
        }
        public T AddComponent<T>() where T : Component => (T)AddComponent(typeof(T));
        public Component GetComponent(Type t) => components.TryGetValue(t, out var c) ? c : null;
        public T GetComponent<T>() where T : Component => (T)GetComponent(typeof(T));
    }
    public class Component : Object
    {
        public GameObject gameObject;
        public new string name => gameObject.name;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
        public System.Threading.CancellationTokenSource lifetime = new();
        public System.Threading.CancellationToken destroyCancellationToken => lifetime.Token;
    }
    public class MonoBehaviour : Component {}
    public class Camera : Component { public static Camera main; }
    public class Transform : Component
    {
        public Vector3 position;
        public Transform Find(string path) => this;
        public void SetAsLastSibling() {}
        public void SetParent(Transform parent, bool worldPositionStays) {}
    }
    public class RectTransform : Transform
    {
        public Vector2 offsetMax, offsetMin;
        public Vector3 localScale, localPosition, sizeDelta;
    }
    public struct Vector3 { public static Vector3 zero, one; public static implicit operator Vector2(Vector3 v) => default; }
    public struct Vector2 { public static Vector2 zero; }
    public class Canvas : Component { public int sortingOrder; public bool overrideSorting; }
    public class CanvasGroup : Component { public bool interactable, blocksRaycasts; }
    public class Animator : Component
    {
        public bool enabled;
        public Object runtimeAnimatorController;
        public bool HasState(int layer, int hash) => false;
        public void Play(int hash) {}
        public static int StringToHash(string text) => 0;
        public (int shortNameHash, float normalizedTime) GetCurrentAnimatorStateInfo(int layer) => (0, 1);
    }
    public static class Time { public static float unscaledTime; }
    public static class Application { public static bool isPlaying = true; }
    public static partial class Resources { public static T Load<T>(string path) where T : Object => null; }
}
namespace UnityEngine.Rendering.Universal
{
    public enum CameraRenderType { Overlay }
    public class CameraData : Object
    {
        public CameraRenderType renderType;
        public List<Camera> cameraStack = new();
    }
    public static class CameraExtension
    {
        public static CameraData GetUniversalAdditionalCameraData(this Camera camera) => new();
    }
}

namespace Oathx.Widget
{
    internal static class ImageBinding
    {
        internal static void Clear() { }
    }
}
