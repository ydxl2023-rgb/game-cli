"""Rerun create-new verification outputs after preserving the previous exact reports."""
import hashlib
import json
import os
from pathlib import Path
import subprocess

from migrate import ROOT, HERE, CLIENT

workspace = ROOT.parents[2]
environment = dict(os.environ)
environment['DOTNET_ROLL_FORWARD'] = 'Major'
results = []
for kind in ['code', 'architecture']:
    report = HERE / ('final-' + kind + '.json')
    previous = HERE / ('pre-eof-final-' + kind + '.json')
    assert previous.read_bytes() == report.read_bytes(), 'Do not remove an unpreserved report.'
    stdout = HERE / ('final-' + kind + '.stdout.json')
    failed = HERE / ('failed-eof-existing-output-' + kind + '.stdout.json')
    assert not failed.exists()
    failed.write_bytes(stdout.read_bytes())
    assert 'EEXIST' in failed.read_text(encoding='utf-8-sig')
    report.unlink()
    command = ['node', str(workspace / 'integrations/codex/cli/gamecli.mjs'), 'verify', kind,
        '--project', 'p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3']
    if kind == 'code':
        command.extend(['--system', 'Battle'])
    command.extend(['--output', str(report)])
    process = subprocess.run(command, cwd=workspace, env=environment, capture_output=True,
        encoding='utf-8', errors='replace')
    stdout.write_text(process.stdout, encoding='utf-8')
    assert process.returncode == 0, {'exit': process.returncode, 'stdout': process.stdout, 'stderr': process.stderr}
    current = json.loads(report.read_text(encoding='utf-8-sig'))
    assert current['passed']
    verified = []
    for row in current['sources']:
        actual = hashlib.sha256((CLIENT / row['path']).read_bytes()).hexdigest()
        assert row['sha256'] == actual, row
        verified.append({'path': row['path'], 'sha256': actual})
    results.append({'kind': kind, 'command': command, 'exit': process.returncode,
        'stderr': process.stderr, 'report': str(report), 'passed': current['passed'],
        'sourcesVerifiedAgainstRawBytes': len(verified), 'mismatches': [], 'verifiedSources': verified})
(HERE / 'EOF-CHECK-SOURCE-AUDIT.json').write_text(json.dumps(results, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(json.dumps([{'kind': row['kind'], 'passed': row['passed'],
    'rawSourceMatches': row['sourcesVerifiedAgainstRawBytes'], 'mismatches': row['mismatches']} for row in results]))
