from pathlib import Path
import json,hashlib
run,=Path('client/Library/GameCLI/Continuous/Closure06').iterdir()
last=json.loads((run/'transactions.jsonl').read_text().splitlines()[-1])
source=Path(last['path'])
assert hashlib.sha256(source.read_bytes()).hexdigest()==last['sha256']
samples=[json.loads(s) for s in (run/'unity.jsonl').open(encoding='utf8') if 'CapturePreferences' in s[:220]][-2:]
def raw(x):return json.loads(json.loads(x['stdout'])['data']['returnSummary'])
assert raw(samples[0])==json.loads(source.read_bytes())
end=raw(samples[1])
delta=[k for k in set(end)|set(raw(samples[0])) if end.get(k)!=raw(samples[0]).get(k)]
out=run/'user-stop-snapshot.json'
if not out.exists():out.write_text(json.loads(samples[1]['stdout'])['data']['returnSummary'],encoding='utf8')
assert json.loads(out.read_bytes())==end
print(json.dumps(dict(times=[s['utc'] for s in samples],last=last['path'],sha256=last['sha256'],snapshot=str(out),changed=delta),indent=2))
