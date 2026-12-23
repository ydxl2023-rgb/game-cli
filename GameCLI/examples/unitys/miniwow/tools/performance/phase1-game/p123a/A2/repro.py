"""Minimal framework reproduction using unchanged target sync and resource methods with audit22 mocks."""
from hashlib import sha256
from pathlib import Path
from tempfile import TemporaryDirectory
import subprocess
import sys

here = Path(__file__).resolve().parent
widget = here.parents[4] / 'client/LocalPackages/com.oathx.widget'
audit = here.parents[2] / 'audit22/widget-test'
sync = widget / 'Runtime/Metadata/MetadataSyncFactory.cs'
factory = sync.read_text(encoding='utf-8-sig')
block = factory[factory.index('    public class SyncSprite :'):factory.index('    [Binding(typeof(Graphic))]\n    public class SyncRaycast')]
source = (audit / 'Program.cs').read_text(encoding='utf-8-sig')
shell = source[:source.index('    static void Main()')]
shell = shell.replace('    public class SyncSprite { public void ClearPending() {} }', block)
shell = 'using System.Collections.Generic;\nusing UnityEngine.UI;\n' + shell
shell += '''
    static void Main()
    {
        var loader = new TestLoader();
        var cache = new UIDefaultCacher();
        var manager = UIResourceManager.GetSingleton();
        var config = new ResourceConfigure { loader = loader, cacher = cache };
        manager.Startup(config);
        var sync = new SyncSprite();
        var first = new Image();
        var second = new Image();
        var left = new Property();
        left.components.Add(first);
        var right = new Property();
        right.components.Add(second);
        const string key = "widgets/common/icon.png";
        const string replacement = "widgets/hero/other.png";

        var original = new Sprite { name = "icon" };
        manager.PreloadAsync<Sprite>(key);
        loader.finish(original);
        manager.PreloadAsync<Sprite>(key);
        Console.WriteLine($"preload starts={loader.starts} refs={cache.Find(key).refcount} expected=1");
        sync.Sync("first", key, left, first);
        sync.Sync("second", key, right, second);
        Console.WriteLine($"shared starts={loader.starts} refs={cache.Find(key).refcount} expected=3");
        sync.UnSync(left);
        Console.WriteLine($"releaseA refs={cache.Find(key).refcount} expected=2 BValid={second.sprite == original}");
        sync.UnSync(right);
        Console.WriteLine($"releaseB refs={cache.Find(key).refcount} expected=1");
        sync.Sync("first", replacement, left, first);
        sync.Sync("first", key, left, first);
        loader.finish(new Sprite());
        Console.WriteLine($"late refs={cache.Find(replacement)?.refcount ?? 0} expected=0 AValid={first.sprite == original}");
        sync.UnSync(left);
        Console.WriteLine($"releaseReused refs={cache.Find(key).refcount} expected=1");
        manager.Shutdown();
    }
}
namespace UnityEngine
{
    public class Component : Object { }
}
namespace UnityEngine.UI
{
    public class Image : Component
    {
        public Sprite sprite;
        public bool enabled;
    }
}
namespace Oathx.Widget
{
    public class Property
    {
        public List<Component> components = new List<Component>();
    }

    public interface ISyncAction
    {
        void Sync(string propertyName, object value, Property property, Component component);
        void UnSync(Property property);
    }
}
'''
with TemporaryDirectory(prefix='p123a-ui-') as tmp:
    project = Path(tmp)
    (project / 'Repro.csproj').write_bytes(next(audit.glob('*.csproj')).read_bytes())
    (project / 'Program.cs').write_text(shell, encoding='utf-8')
    for file in (sync, widget / 'Runtime/ResourceManager/UILoader.cs',
                 widget / 'Runtime/ResourceManager/UIResourceManager.cs', audit / 'Program.cs'):
        print(file.name, sha256(file.read_bytes()).hexdigest(), flush=True)
    subprocess.run(['dotnet', 'run', '--project', project, '-p:WidgetRoot=' + str(widget)], check=True)
