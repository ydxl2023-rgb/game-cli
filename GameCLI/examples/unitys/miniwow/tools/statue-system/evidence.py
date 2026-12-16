"""Summarize local immutable checkpoints and sealed clips without copying preferences."""
import hashlib, json, sys
from pathlib import Path
base=Path('client/Library/GameCLI/Continuous')
def load(path):
    return json.loads(path.read_bytes())
def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()
def inspect(run):
    restore=load(run/'restoration.json')
    assert restore['exactNamespace'] and restore['exactTyped'] and not restore['errors']
    assert not restore['backupActive'] and not restore['recordingPids']
    assert not any(restore['editor'][k] for k in ('isPlaying','isPaused','isPlayingOrWillChangePlaymode'))
    clips=[]
    for index in run.glob('recordings-*/video-index.json'):
        for clip in load(index)['clips']:
            assert sha(Path(clip['video']))==clip['sha256']
            clips.append({k:clip[k] for k in ('clip','sha256','frames','firstPts','lastPts','lowChangeWarning')})
    events=[]
    for line in (run/'transactions.jsonl').read_bytes().splitlines():
        row=json.loads(line)
        path=Path(row['path'])
        assert sha(path)==row['sha256']
        doc=load(path)
        v=json.loads(doc['home.homeentity.village'])
        t=json.loads(doc['task.taskcollectionentity.chapterid'])
        assert t['chapterId']==15
        event=dict(label=row['label'],file=path.name,sha256=row['sha256'],
                   tasks={r['id']:r['status'] for r in t['tasks'] if 61500<r['id']<61600},
                   seals=len(v['totems']),equipped=[i['defId'] for i in v['totems'].values() if i.get('inStatue')],
                   parts=v.get('statueParts'),upgrades=v.get('statueUpgrades'),material=v['items'].get('70043',0))
        fight=(v.get('tower') or {}).get('pending')
        if fight:
            event.update(floor=fight['defId'],won=fight['won'],members=[
                {k:h[k] for k in ('ownedHeroId','tradeType','level','attack','armor','maxHealth','power')}
                for h in fight['formation'][0]['members']])
        events.append(event)
    return dict(path=run.relative_to(base).as_posix(),restoration=sha(run/'restoration.json'),
                namespace=restore['namespaceHash'],typed=restore['typedHash'],clips=clips,events=events,
                errors=load(run/'final-console.json')['totalCount'],finished=(run/'completed.json').exists())

if __name__=='__main__':
    for name in sys.argv[1:]:
        for run in (base/('statue-'+name)).iterdir():
            result=inspect(run)
            print(result['path'],result['finished'],result['errors'],len(result['clips']))
            for event in result['events']:
                if 'members' in event:
                    print(event['floor'],event['members'][:2])
            (run/'ledger-index.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf8')

