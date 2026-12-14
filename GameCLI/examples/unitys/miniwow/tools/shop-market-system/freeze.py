"""Create one immutable file manifest after preflight and compare it after the batch."""
import argparse
from datetime import datetime, timezone
from pathlib import Path
import hashlib
import json
import sys

ROOT = Path(__file__).resolve().parents[2]
CACHE = ROOT / 'client/Library/GameCLI/ShopMarket'


def digest(path):
    with path.open('rb') as source:
        return hashlib.file_digest(source, 'sha256').hexdigest()


def manifest(observer):
    paths = [p for folder in ('client/Assets','client/Packages','client/ProjectSettings','client/LocalPackages',
                              'tools/shop-market-system')
             for p in (ROOT/folder).rglob('*')
             if p.is_file() and '__pycache__' not in p.parts and p.suffix not in ('.md','.pyc')]
    paths.extend((ROOT/'config').glob('*.xlsx'))
    paths.extend([ROOT/'tools/town/export-scene-config.ps1',ROOT/'tools/shop-ui/build.mjs',ROOT/'tools/shop-ui/verify.py',
                  ROOT/'tools/development-tasks/shop-market-source-catalog.csv'])
    paths += list((CACHE/'observers'/observer).glob('*.*'))
    return {p.relative_to(ROOT).as_posix(): digest(p) for p in sorted(paths)}


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('number',type=int,choices=(1,2,3))
    parser.add_argument('--observer')
    parser.add_argument('--verify',action='store_true')
    args=parser.parse_args()
    output=CACHE/f'candidate{args.number:02d}.json'
    if args.verify:
        old=json.loads(output.read_bytes())
        files=manifest(old['observer'])
        delta=[k for k in old['files'].keys() | files.keys() if old['files'].get(k)!=files.get(k)]
        if delta:
            sys.exit('Changed candidate files: '+str(sorted(delta)))
    else:
        if not args.observer or not (CACHE/'observers'/args.observer/'review.json').is_file():
            sys.exit('Missing compiled observer')
        files=manifest(args.observer)
        with output.open('x',encoding='utf8') as target:
            json.dump(dict(utc=datetime.now(timezone.utc).isoformat(), observer=args.observer, files=files),
                      target,ensure_ascii=False,indent=1)
    print(output.name,len(files),digest(output))
