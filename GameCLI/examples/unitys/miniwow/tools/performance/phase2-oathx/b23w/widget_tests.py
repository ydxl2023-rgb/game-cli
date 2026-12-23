"""Reuse the phase-one loader and coroutine doubles with both real synchronizer implementations."""
import hashlib, subprocess, tempfile
from pathlib import Path

here = Path(__file__).resolve().parent
audit = here.parents[1] / 'audit22/widget-test'
program = (audit / 'Program.cs').read_text(encoding='utf-8-sig')
for name in ('miniwow', 'development'):
    package = here.parents[4] / name / 'client/LocalPackages/com.oathx.widget'
    source = package / 'Runtime/Metadata/MetadataSyncFactory.cs'
    sync = source.read_text(encoding='utf-8-sig')
    classes = []
    for start, end in (('SyncSprite', 'SyncRaycast'), ('SyncImage', 'SyncImageAmount'),
                       ('SyncRawImage', 'SyncTexture')):
        a = sync.index('    public class ' + start + ' :')
        z = sync.rindex('    [Binding', a, sync.index('    public class ' + end + ' :', a))
        classes.append(sync[a:z])
    shell = 'using System.Collections.Generic;\nusing UnityEngine.UI;\n' + program
    shell = shell.replace('    public class SyncSprite { public void ClearPending() {} }', '\n'.join(classes))
    shell = shell.replace('        Check(Count() == 1 && loader.starts == 6, "fresh session");',
                         '        Check(Count() == 1 && loader.starts == 6, "fresh session");\n'
                         + (here / 'widget_tests.inc').read_text().replace('__PREVIEW__', '!a.sprite && !a.enabled' if name=='miniwow' else 'a.sprite != null')
                         + (here / 'final23/cases.inc').read_text())
    shell += """
namespace UnityEngine
{
    public class Component : Object { }
}
namespace UnityEngine.UI
{
    public class Graphic : Component
    {
        public bool enabled = true;
        public System.Threading.CancellationTokenSource lifetime = new System.Threading.CancellationTokenSource();
        public System.Threading.CancellationToken destroyCancellationToken => lifetime.Token;
    }
    public class Image : Graphic { public Sprite sprite; }
    public class RawImage : Graphic { public Texture texture; }
}
namespace Oathx.Widget
{
    public class Property { public ISyncAction action; public List<Component> components = new List<Component>(); }
    public interface ISyncAction
    {
        void Sync(string propertyName, object value, Property property, Component component);
        void UnSync(Property property);
    }
}
"""
    with tempfile.TemporaryDirectory(prefix='widget-b23w-') as tmp:
        root = Path(tmp)
        (root / 'WidgetTests.csproj').write_bytes(next(audit.glob('*.csproj')).read_bytes())
        (root / 'Program.cs').write_text(shell, encoding='utf-8')
        print(name, flush=True)
        for path in [source, package / 'Runtime/ResourceManager/UILoader.cs',
                     package / 'Runtime/ResourceManager/UIResourceManager.cs', root / 'Program.cs']:
            print(path.name, hashlib.sha256(path.read_bytes()).hexdigest(), flush=True)
        subprocess.run(['dotnet', 'run', '--project', root, '-p:WidgetRoot=' + str(package),
                        '-p:DefineConstants=UNITY_2022_2_OR_NEWER'], check=True)
