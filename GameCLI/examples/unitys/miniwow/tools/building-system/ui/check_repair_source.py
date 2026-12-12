"""Read-only source/style diagnostics; no Unity execution or generated product code writes."""
import hashlib
import json
import os
from pathlib import Path
import subprocess

root = Path(__file__).resolve().parents[3]
out = Path(__file__).resolve().parent
base = json.loads((out / 'package-files.json').read_text(encoding='utf-8'))
names = {row['path'] for row in base['files'] if row['path'].endswith('.cs')}
names.update(path.relative_to(root).as_posix() for path in
             (root / 'client/Assets/Scripts/Systems/Building').rglob('*.cs'))
names.add('client/Assets/Editor/MiniwowBuildingRepairSetup.cs')
files = [{'path': name, 'content': (root / name).read_text(encoding='utf-8-sig')}
         for name in sorted(names)]
environment = dict(os.environ, DOTNET_ROLL_FORWARD='Major')
result = subprocess.run(['dotnet',
    'D:/sv_client/game-cli/GameCLI/clis/code-verify/bin/Release/net8.0/CodeVerify.dll'],
    input=json.dumps({'files': files}), capture_output=True, encoding='utf-8', env=environment)
if result.returncode:
    raise RuntimeError(result.stdout + result.stderr)
review = json.loads(result.stdout)
(out / 'repair-code-review.json').write_text(json.dumps(review, ensure_ascii=False, indent=2), encoding='utf-8')
print(json.dumps({'files': len(files), 'issues': review['issues']}, ensure_ascii=False))
