"""Hash the candidate once and verify in place. Nothing is frozen on import or build."""
import argparse
from datetime import datetime, timezone
import json
from pathlib import Path

from equipment_probe import CACHE, ROOT, SHOP, runner, sha


def utc():
    return datetime.now(timezone.utc).isoformat()


def manifest(label):
    _,input_record=runner.check_tool(label)
    paths=set()
    for location in ('client/Assets','client/Packages','client/LocalPackages','client/ProjectSettings',
                     'tools/equipment-system','tools/random-dungeon-system','tools/shop-market-system/acceptance'):
        paths.update(p for p in (ROOT/location).rglob('*') if p.is_file() and not {'__pycache__','bin','obj'}.intersection(p.parts)
                     and p.suffix.lower() not in ('.md','.pyc','.mp4','.log'))
    paths.update(p for p in (ROOT/'config').glob('*.xlsx') if not p.name.startswith('~$'))
    paths.update((ROOT/'tools/development-tasks').glob('equipment*.csv'))
    paths.update((CACHE/'observers'/label).glob('*.*'))
    paths.update(ROOT/'research/config-study/tables'/('tb'+name+'.json') for name in
                 ['heroequip','equipmentenhancelevel','equipmentaffixlib','equipmentaffixpack','attribute',
                  'totalattribute','building','buildinglevel','global','featureunlock','item','task','chaptertask'])
    paths.update({ROOT/'tools/town/export-scene-config.ps1',ROOT/input_record['path']})
    inputs=ROOT/'tools/growth-capability-batch/NEXT-INPUTS.json'
    paths.add(inputs)
    paths.add(ROOT/next(row['path'] for row in runner.read(inputs)['inputs'] if row['key']=='original-legal-start'))
    metadata=runner.read(CACHE/'observers'/label/'review.json')
    paths.update(ROOT/key for key in metadata['sources'])
    return {p.relative_to(ROOT).as_posix():sha(p) for p in sorted(paths)}


def candidate(number):
    return CACHE/f'candidate{number:02}.json'


def verify(number,label):
    path=candidate(number)
    prior=runner.read(path)
    assert prior['observer']==label and prior['number']==number
    files=manifest(label)
    changed=sorted(k for k in files.keys()|prior['files'].keys() if prior['files'].get(k)!=files.get(k))
    assert not changed,changed
    return dict(path=str(path),sha256=sha(path),files=len(files),checked=utc())


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('number',type=int,choices=[1,2,3])
    parser.add_argument('--observer')
    parser.add_argument('--verify',action='store_true')
    args=parser.parse_args()
    if not __debug__:
        raise RuntimeError('Enable Python assertions')
    dest=candidate(args.number)
    if args.verify:
        print(json.dumps(verify(args.number,runner.read(dest)['observer'])))
        return
    assert args.observer
    if args.number>1:
        assert (CACHE/f'round{args.number-1:02}'/'closed.json').exists()
    files=manifest(args.observer)
    with dest.open('x',encoding='utf8') as stream:
        json.dump(dict(number=args.number,observer=args.observer,utc=utc(),files=files),stream,ensure_ascii=False,indent=1)
    print(dest,len(files),sha(dest))


if __name__=='__main__':
    main()
