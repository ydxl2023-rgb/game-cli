"""Read original task arrays and prior evidence. Never stage this input in Unity."""
import csv, json, runpy, tempfile
from pathlib import Path
from unittest.mock import patch
from preflight_chain import BASE, HERE, ROOT, digest, read
from resume import INITIAL, history, provenance
from continuous import IDS, config, roundtrip

OLD=HERE.parent/'mainline-chapters-11-14'
RESULT=OLD/'results'
LAST=BASE/'MW078/natural/20261215-042832/interrupted-natural-preferences.json'
HASH='807ca7d96aeb906705e9792079e0656faee5af2afbfffd705658fefce6475b64'
EVENT='e31d20dbccd94e289cec675967adb567'
ATTEMPT='89c3a17484924004b5e075f091b9684c'


def rows(file):
    with file.open(encoding='utf-8-sig',newline='') as f:
        return list(csv.DictReader(f))


def original_audits():
    # Redirect only the known report writes. All inputs retain their original paths.
    with tempfile.TemporaryDirectory(dir=BASE/'Continuous') as tmp:
        original=Path.open
        def output(path,mode='r',*args,**kw):
            if mode!='r' and mode!='rb':
                assert path.name in ('tasks.csv','dialogues.csv','guides.csv','rewards.csv','sources.json','economy.json')
                path=Path(tmp)/path.name
            return original(path,mode,*args,**kw)
        with patch.object(Path,'open',output):
            runpy.run_path(str(OLD/'matrix/build_matrix.py'))
            runpy.run_path(str(RESULT/'check_economy.py'))
        for path in Path(tmp).iterdir():
            ref=(RESULT if path.name=='economy.json' else OLD/'matrix')/path.name
            assert path.read_text(encoding='utf-8-sig')==ref.read_text(encoding='utf-8-sig'),path.name


def level(home,area=1):
    rows=config('ExploreLevel')
    key=(home['explore'].get('areaLevels') or {}).get(str(area))
    if key is None:
        return min((r for r in rows.values() if r['AreaID']==area),key=lambda r:r['Level'])
    result=rows[str(key)]
    assert result['AreaID']==area
    return result


def lineage():
    history()
    provenance(LAST)
    previous=INITIAL
    entries=rows(RESULT/'checkpoints.csv')
    for record in entries:
        assert BASE/record['原档']==previous
        previous=BASE/record['快照']
        assert digest(previous)==record['SHA256']
        state,home=roundtrip(read(previous))
        claimed={v['id'] for v in state['tasks'] if v['status']==2 and v['id'] in IDS}
        assert len(claimed)==int(record['主线已领'])
        assert all(home['receipts'].count(i)==int(i in claimed and bool(config('Task')[str(i)]['Rewards'])) for i in IDS)
    assert previous==LAST and digest(previous)==HASH and claimed==set(IDS[:47])
    event=home['explore']['randomEvents'][EVENT]
    assert event['attemptId']==event['assembly']['attemptId']==ATTEMPT and event['status']==1
    assert home['items']['83008']==15 and home['items']['76005']==6
    assert next(x for x in state['tasks'] if x['id']==60980)['progress']==1
    stale=read(LAST.parent/'continuation.json')
    assert digest(Path(stale['path']))==stale['sha256']!=HASH
    assert roundtrip(read(Path(stale['path'])))[1]['items']['83008']==16
    upgrade=read(next((LAST.parent.parent/'20261215-041259').glob('330-*UpgradeClick.json')))
    before,after=upgrade['before'],upgrade['after']
    assert level(before)['NextID']==level(after)['ID']==2
    assert after['items'].get('83003',0)==before['items']['83003']-1
    assert after['items']['70008']==before['items'].get('70008',0)+50
    print('Verified',len(entries),'checkpoints, 47/96, paid pending, stale pointer rejected, level 1 -> 2')


if __name__=='__main__':
    assert __debug__
    lineage()
    original_audits()
    matrix=rows(RESULT/'delivery-96.csv')
    assert matrix==rows(RESULT/'carry-63.csv')+rows(RESULT/'comparison-33.csv')
    assert [int(r['任务']) for r in matrix]==IDS
    print('96 rows match')
