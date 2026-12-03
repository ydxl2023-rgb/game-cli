"""Retain native delivery checks in an explicit new evidence directory without regenerating assets."""
from pathlib import Path
import argparse
import json
import subprocess

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('evidence_name')
arguments = parser.parse_args()
assert arguments.evidence_name.isalnum() or arguments.evidence_name.replace('-', '').isalnum()
root = Path(__file__).resolve().parents[2]
client = root / 'client'
output = client / 'Library/GameCLI/ChapterTwo' / arguments.evidence_name
output.mkdir(parents=True, exist_ok=True)

def cli(label, *args):
    result = subprocess.run([str(client / 'Library/UnityCLI/UnityCLI.exe'), '--project', str(client),
                             '--format', 'json', *args], capture_output=True, text=True, encoding='utf8', timeout=180)
    (output / (label + '.json')).write_text(result.stdout, encoding='utf8')
    value = json.loads(result.stdout)
    assert result.returncode == 0 and value['ok'], value
    return value['data']

assert not cli('run-status', 'run', 'status')['isPlaying']
cli('compile', 'compile', '--wait')
assert cli('console', 'console', '--type', 'error', '--count', '80')['totalCount'] == 0
for name in ['UIRecruitCall', 'UIRecruitWhistle']:
    path = 'Assets/Data/Widgets/Recruit/' + name + '.prefab'
    inspected = cli(name + '-references', 'prefab', 'inspect', '--prefab', path, '--recursive')
    assert inspected['missingReferenceCount'] == 0 and inspected['missingScriptCount'] == 0
    assert not inspected['issues']
    metadata = cli(name + '-metadata', 'widget-metadata', name, '--vm', name.replace('UI', 'VM', 1),
                   '--prefab', path, '--validate-existing')
    assert not metadata.get('issues'), metadata
    print(name + ': native references and Metadata valid', flush=True)
