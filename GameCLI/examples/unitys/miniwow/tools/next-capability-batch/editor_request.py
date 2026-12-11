"""Queue one reviewed native edit-time request and preserve its exact result."""
import argparse
import datetime
import json
from pathlib import Path
import time

ROOT = Path(__file__).resolve().parents[2]
folder = ROOT / 'client/Library/GameCLI/NextCapabilityBatch'
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('worker')
parser.add_argument('input', type=Path)
parser.add_argument('--result', help='Existing native worker result filename.')
parser.add_argument('--plain', action='store_true', help='Use the existing worker plain-text operation format.')
args = parser.parse_args()
request = folder / (args.worker + '.request')
result = folder / (args.result or args.worker + '.result.json')
assert not request.exists(), 'Preserve an unconsumed request before queuing another.'
if result.exists():
    archive = folder / 'integration' / (datetime.datetime.now().strftime('%Y%m%d-%H%M%S-%f') + '-' + result.name)
    result.rename(archive)
if args.plain:
    request.write_text(args.input.read_text(encoding='utf8'), encoding='utf8')
else:
    payload = json.loads(args.input.read_text(encoding='utf8'))
    payload['resultPath'] = str(result.resolve())
    request.write_text(json.dumps(payload, ensure_ascii=False), encoding='utf8')
deadline = time.monotonic() + 45
while time.monotonic() < deadline:
    if not request.exists() and result.exists():
        response = json.loads(result.read_text(encoding='utf8'))
        summary = {key: response[key] for key in ['ok', 'operation', 'dryRun', 'error'] if key in response}
        print(json.dumps({'evidence': str(result), 'result': summary}, ensure_ascii=False))
        raise SystemExit(0 if response.get('ok') else 1)
    time.sleep(.2)
raise RuntimeError('Native editor request remains pending; preserve it and inspect editor state.')
