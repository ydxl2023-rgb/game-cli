"""Offline observer build against the exact Unity-generated assemblies. Does not enter Play."""
import hashlib
import json
import sys
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CACHE = ROOT / 'client/Library/GameCLI/ShopMarket/observers'
sys.path.insert(0, str(ROOT / 'tools/hero-system/acceptance'))
import compile_observer


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def build(label):
    if not re.fullmatch(r'[a-zA-Z0-9_-]+', label):
        raise ValueError(label)
    folder = CACHE / label
    staging = folder.with_name(label + '-sources')
    staging.mkdir(parents=True, exist_ok=False)
    # Retain the original 072 navigation helper against actual Home NPC targets.
    sources = [*sorted(HERE.glob('*.cs')), ROOT / 'tools/random-dungeon-system/CompletionObserver.cs']
    for source in sources:
        (staging / source.name).write_bytes(source.read_bytes())
    compile_observer.HERE = staging
    compile_observer.CACHE = CACHE
    dll = compile_observer.build(label)
    data = json.loads((folder / 'compile.json').read_bytes())
    (folder / 'review.json').write_text(json.dumps({
        'sources': {str(p.relative_to(ROOT)): sha(p) for p in sources},
        'references': data['references'], 'dll': str(dll), 'sha256': sha(dll)
    }, indent=2), encoding='utf8')


if __name__ == '__main__':
    build(sys.argv[1])

