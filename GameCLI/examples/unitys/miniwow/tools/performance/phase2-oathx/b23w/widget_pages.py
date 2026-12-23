"""Compile the two real UISystems against deterministic Unity stubs. No Unity process is used."""
from pathlib import Path
from tempfile import TemporaryDirectory
import hashlib
import subprocess

here = Path(__file__).resolve().parent
audit = here.parents[1] / 'audit22/widget-test'
shell = (audit / 'Program.cs').read_text().split('        manager.Startup(config);')[0]
shell = shell.replace('public interface IUIEventSender {}','').replace(
    'public class Object','public partial class Object').replace(
    'public static class Resources','public static partial class Resources').replace(
    'public static void LogException(Exception error) => throw error;',
    'public static void LogException(Exception error, Object context = null) { ++errors; }').replace(
    'LogError(string message)', 'LogError(string message, Object context = null)')
shell = 'using System.Collections.Generic;\n' + shell + (here / 'trim23/widget_pages.inc').read_text()
for name in ('miniwow', 'development'):
    root = here.parents[4] / name / 'client/LocalPackages'
    widget = root / 'com.oathx.widget'
    with TemporaryDirectory(prefix='widget-pages-') as tmp:
        temp = Path(tmp)
        (temp / 'Pages.csproj').write_bytes(next(audit.glob('*.csproj')).read_bytes())
        (temp / 'Program.cs').write_text(shell)
        print(name, flush=True)
        for src in (root / 'com.oathx.widget.extension/Runtime/Scripts/UISystem.cs',
                    widget / 'Runtime/IWidget.cs', widget / 'Runtime/ResourceManager/IUIEventSender.cs'):
            print(src.name, hashlib.sha256(src.read_bytes()).hexdigest(), flush=True)
            (temp / src.name).write_bytes(src.read_bytes())
        subprocess.run(['dotnet', 'run', '--project', temp, '-p:WidgetRoot=' + str(widget),
                        '-p:DefineConstants=UNITY_2022_2_OR_NEWER'], check=True)
