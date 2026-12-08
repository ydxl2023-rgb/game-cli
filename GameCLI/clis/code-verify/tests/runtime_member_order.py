"""Verify actual GameRuntime unload/leave overrides without weakening ordinary method ordering."""
import json
from pathlib import Path
import subprocess
import sys

binary = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[1] / 'bin/Release/net8.0/CodeVerify.dll'
callbacks = ['OnLoadLeave', 'OnReadyLeave', 'OnUnloadEnter', 'OnUnloadUpdate', 'OnUnloadLeave']
for callback in callbacks:
    override = 'protected override void ' + callback + '() {}'
    public = 'public void Visit() {}'
    for label, members, expected in [
        ('lifecycle before public', override + '\n' + public, False),
        ('lifecycle after public', public + '\n' + override, True),
        ('ordinary protected before public', override.replace('override ', '') + '\n' + public, True),
        ('ordinary protected after public', public + '\n' + override.replace('override ', ''), False),
    ]:
        request = dict(files=[dict(path='RuntimeOrder.cs', content='class Sample\n{\n' + members + '\n}')])
        result = subprocess.run(['dotnet', str(binary)], input=json.dumps(request), capture_output=True,
                                text=True, encoding='utf8', check=True)
        issues = json.loads(result.stdout)['issues']
        actual = any(issue['rule'] == 'OX007' for issue in issues)
        assert actual == expected, (callback, label, issues)
        print('PASS', callback, label)
print('PASS 20 runtime member-order cases')
