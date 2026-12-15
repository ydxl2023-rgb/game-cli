"""Offline continuation gate. Only use a new checkpoint after the actual last action is reconciled."""
import json
from pathlib import Path
from preflight_chain import read,digest,BASE,BACKUP
from reconcile import LAST,HASH,lineage,roundtrip
from report import lines


def latest():
    if not __debug__ or BACKUP.exists():
        raise RuntimeError('Active backup or disabled checks')
    lineage()
    path,expected=LAST,HASH
    for directory in sorted((BASE/'Continuous/natural').glob('*')):
        source=read(directory/'source.json')
        assert source['mode']=='natural' and Path(source['path'])==path and source['sha256']==expected
        restored=read(directory/'restoration.json')
        assert restored['exactTyped'] and restored['exactNamespace'] and not restored['backupActive']
        records=lines(directory/'transactions.jsonl')
        assert records and len(records)==len(list((directory/'checkpoints').glob('*')))
        for record in records:
            path=Path(record['path']).resolve(strict=True)
            assert path.parent==directory/'checkpoints' and record['parent']==expected
            expected=digest(path)
            assert expected==record['sha256']
        actions=lines(directory/'actions.jsonl')
        native=lines(directory/'native.jsonl')
        assert not native or records[-1]['monotonic']>=native[-1]['monotonic']
        assert len(native)%2==0 and all(a['token']==b['token'] and 'reply' in b
            for a,b in zip(native[::2],native[1::2]))
        assert len(actions)%2==0 and all(a['request']['id']==b['result']['id'] and b['result']['done']
            for a,b in zip(actions[::2],actions[1::2]))
        assert not actions or records[-1]['monotonic']>=actions[-1]['monotonic']
        assert not (directory/'observation-error.json').exists()
        assert records[-1]['label'] in ('interrupted','terminal','blocked')
        if (directory/'failure.json').exists():
            # Independently reconciled first load. Only this exact failure may resume.
            from report import checked_restore
            from recovery import reconcile_attempt
            checked_restore(directory)
            assert directory.name=='20261215-054002-1888f2d7' and source['sha256']==HASH
            assert expected=='658fd57a541e7f079af268ecd05993f732e2c3af5cbf8552fb856b96ba0d3470'
            assert [r['label'] for r in records]==['loaded','interrupted']
            assert records[0]['sha256']==expected and not actions and len(native)==2
            assert native[0]['member']=='ClickStart' and json.loads(native[1]['reply'])['loginPhase']=='Entering'
            assert 'Loaded paid transaction or inventory changed' in read(directory/'failure.json')
            assert reconcile_attempt(roundtrip(read(LAST))[1],roundtrip(read(path))[1])=='assembled'
    return path,expected


def paid(home):
    pending=[(k,e) for k,e in home['explore']['randomEvents'].items() if e['status']==1]
    assert len(pending)<=1
    if not pending:
        return None
    event,row=pending[0]
    attempt=row['attemptId']
    assert attempt and row['assembly']['attemptId']==attempt and row['assembly']['eventId']==event
    assert attempt not in home['fightReceipts'] and row['assemblies'].count(attempt)==1
    return event,attempt,row['assembly'],home['items'].get('83008',0)


if __name__=='__main__':
    path,expected=latest()
    state,home=roundtrip(read(path))
    print(expected,(paid(home) or ())[:2])

