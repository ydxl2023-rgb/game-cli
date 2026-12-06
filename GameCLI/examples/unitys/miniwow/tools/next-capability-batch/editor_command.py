"""Run one queued UnityCLI command and preserve its unmodified response under ignored Library."""
import datetime
import json
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[2]
target = ROOT / 'client'
output = target / 'Library/GameCLI/NextCapabilityBatch/integration'
output.mkdir(parents=True, exist_ok=True)
arguments = sys.argv[1:]
result = subprocess.run([str(target / 'Library/UnityCLI/UnityCLI.exe'), '--project', str(target),
                         '--format', 'json', *arguments], capture_output=True, encoding='utf8', timeout=180)
token = datetime.datetime.now().strftime('%Y%m%d-%H%M%S-%f')
path = output / (token + '.json')
record = {'arguments': arguments, 'exitCode': result.returncode, 'stdout': result.stdout, 'stderr': result.stderr}
path.write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding='utf8')
response = json.loads(result.stdout) if result.stdout.strip() else {}
print(json.dumps({'evidence': str(path), 'result': response}, ensure_ascii=False))
raise SystemExit(result.returncode if result.returncode else 0 if response.get('ok') else 1)
