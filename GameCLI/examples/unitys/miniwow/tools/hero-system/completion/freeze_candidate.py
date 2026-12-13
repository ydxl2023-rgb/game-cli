"""Freeze the single complete final candidate after integrated native authoring checks."""
import datetime
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
WORK = ROOT / 'client/Library/GameCLI/HeroSystem/completion'


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    target = WORK / 'candidate-total-05.json'
    assert not target.exists(), 'Never overwrite a frozen final candidate'
    original = json.loads((WORK / 'candidate-total-04.json').read_bytes())
    files = {ROOT / row['path'] for row in original['files']}
    files.update(path for path in (ROOT / 'client/Assets').rglob('*') if path.is_file())
    files.update((ROOT / 'config').glob('*.xlsx'))
    assert all(path.is_file() for path in files)
    current = dict(original, heroTotalRound=5,
                   name=json.loads((ROOT / 'tools/hero-system/completion/rounds.json').read_bytes())['rounds'][1]['name'],
                   frozenAtUtc=datetime.datetime.now(datetime.timezone.utc).isoformat(),
                   files=[dict(path=path.relative_to(ROOT).as_posix(), sha256=sha(path)) for path in sorted(files)])
    target.write_text(json.dumps(current, ensure_ascii=False, indent=2)+'\n', encoding='utf8')
    before = {row['path']: row['sha256'] for row in original['files']}
    after = {row['path']: row['sha256'] for row in current['files']}
    delta = dict(previous=sha(WORK / 'candidate-total-04.json'), final=sha(target),
                 added=[key for key in after if key not in before],
                 changed=[key for key in before if before[key] != after[key]],
                 removed=[key for key in before if key not in after])
    (WORK / 'candidate-total-05-diff.json').write_text(json.dumps(delta, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(dict(candidate=str(target), sha256=sha(target), files=len(files),
                         added=len(delta['added']), changed=len(delta['changed']), removed=len(delta['removed']))))


if __name__ == '__main__':
    main()
