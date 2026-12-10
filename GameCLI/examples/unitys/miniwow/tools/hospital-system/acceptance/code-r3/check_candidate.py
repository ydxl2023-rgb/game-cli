"""Independently hash every listed product and policy input without invoking Unity."""
import argparse
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]
OUT = Path(__file__).resolve().parent
parser = argparse.ArgumentParser()
parser.add_argument('candidate')
args = parser.parse_args()
manifest = ROOT / f'client/Library/GameCLI/HospitalSystem/{args.candidate}/manifest.json'
data = json.loads(manifest.read_text(encoding='utf8'))
checked = []
differences = []
for kind, entries in [('files', data['files']), ('policyDependencies', data.get('policyDependencies', []))]:
    for item in entries:
        path = Path(item['path']) if kind == 'policyDependencies' else ROOT / item['path']
        actual = hashlib.sha256(path.read_bytes()).hexdigest() if path.is_file() else None
        size = path.stat().st_size if path.is_file() else None
        match = actual == item['sha256'] and size == item['bytes']
        record = dict(path=str(path), sha256=actual, bytes=size, expectedSha256=item['sha256'],
                      expectedBytes=item['bytes'], matches=match, category=kind)
        checked.append(record)
        if not match:
            differences.append(record)
report = dict(status='passed' if not differences else 'failed', candidate=args.candidate,
              checkedUtc=datetime.now(timezone.utc).isoformat(),
              manifest=str(manifest), manifestSha256=hashlib.sha256(manifest.read_bytes()).hexdigest(),
              files=len(data['files']), policyDependencies=len(data.get('policyDependencies', [])),
              differences=differences, checks=checked,
              limits='All manifest-listed bytes and policy inputs verified. This is not a completeness proof for unlisted files.')
output = OUT / (args.candidate + '-manifest-check.json')
output.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf8')
print(json.dumps({k:v for k,v in report.items() if k not in ['checks']}))
