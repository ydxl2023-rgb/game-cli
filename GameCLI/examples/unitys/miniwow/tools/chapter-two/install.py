"""Run formal UGUI, native reference authoring and Metadata with retained raw CLI evidence."""
from pathlib import Path
import json
import subprocess
import time

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).parent
CLIENT = ROOT / 'client'
CLI = CLIENT / 'Library/UnityCLI/UnityCLI.exe'
EVIDENCE = CLIENT / 'Library/GameCLI/ChapterTwo/installation'
EVIDENCE.mkdir(parents=True, exist_ok=True)


def cli(*args):
    for attempt in range(4):
        result = subprocess.run([str(CLI), '--project', str(CLIENT), '--format', 'json', *map(str, args)],
                                capture_output=True, text=True, encoding='utf-8', timeout=120)
        with (EVIDENCE / 'unity.jsonl').open('a', encoding='utf-8') as stream:
            stream.write(json.dumps({'args': args, 'stdout': result.stdout, 'stderr': result.stderr}, ensure_ascii=False) + '\n')
        data = json.loads(result.stdout)
        if data.get('error', {}).get('code') != 'unauthorized':
            break
        time.sleep(.3)
    assert result.returncode == 0 and data['ok'], data
    return data['data']


assert not cli('run', 'status')['isPlaying']
assert cli('console', '--type', 'error', '--count', '10')['totalCount'] == 0
for name, operation in [('UIRecruitWhistle', 'whistle'), ('UIRecruitCall', 'call')]:
    prefab = 'Assets/Data/Widgets/Recruit/' + name + '.prefab'
    arguments = ['ugui', name, '--json', str(OUT / (name + '.json')), '--manifest',
                 str(OUT / (name + '.materials.json')), '--prefab', prefab, '--no-scene-replace']
    preview = cli(*arguments, '--dry-run')
    assert not preview.get('issues'), preview
    cli(*arguments)
    cli('components', 'add', '--asset', prefab, '--path', name, '--component', name)
    target = OUT / 'install-result.json'
    if target.exists():
        target.unlink()
    temporary = OUT / 'install.request.tmp'
    temporary.write_text(operation, encoding='utf8')
    temporary.replace(OUT / 'install.request')
    deadline = time.monotonic() + 50
    while not target.exists():
        assert time.monotonic() < deadline, 'Native authoring did not finish: ' + operation
        time.sleep(.25)
    authored = json.loads(target.read_text(encoding='utf8'))
    assert authored['ok'] and authored['operation'] == operation, authored
    (EVIDENCE / (operation + '-authoring.json')).write_text(json.dumps(authored, ensure_ascii=False, indent=2), encoding='utf8')
    vm = name.replace('UI', 'VM', 1)
    metadata = ['widget-metadata', name, '--vm', vm, '--prefab', prefab]
    preview = cli(*metadata, '--dry-run')
    assert not preview.get('issues'), preview
    cli(*metadata)
    assert cli('console', '--type', 'error', '--count', '10')['totalCount'] == 0
    print('Installed and bound ' + name, flush=True)

target = OUT / 'install-result.json'
if target.exists():
    target.unlink()
temporary = OUT / 'install.request.tmp'
temporary.write_text('map', encoding='utf8')
temporary.replace(OUT / 'install.request')
deadline = time.monotonic() + 50
while not target.exists():
    assert time.monotonic() < deadline, 'Native map authoring did not finish'
    time.sleep(.25)
authored = json.loads(target.read_text(encoding='utf8'))
assert authored['ok'] and authored['operation'] == 'map', authored
metadata = ['widget-metadata', 'UIBattleEntry', '--vm', 'VMBattleEntry',
            '--prefab', 'Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab']
preview = cli(*metadata, '--dry-run')
assert not preview.get('issues'), preview
cli(*metadata)
assert cli('console', '--type', 'error', '--count', '10')['totalCount'] == 0
print('Bound original old-road boss row', flush=True)
