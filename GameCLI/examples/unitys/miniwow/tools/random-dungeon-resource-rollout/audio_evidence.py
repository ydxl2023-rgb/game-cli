"""Verify frozen inputs and summarize only non-private evidence from the audio runs."""
import json,hashlib,csv,collections
from pathlib import Path
here=Path(__file__).resolve().parent
root=here.parents[1]
base=root/'client/Library/GameCLI'
def read(p):return json.loads(p.read_bytes())
def digest(p):
    with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def save(name,rows):
    with (here/name).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=rows[0].keys())
        w.writeheader()
        w.writerows(rows)
frozen=read(here/'R3.json')
assert len(frozen)==520 and all(digest(root/p)==h for p,h in frozen.items())
plan=read(base/'MW073/reactions.json')
sessions=[]
videos=[]
for case in ['MW073AudioDev','MW073R3']:
    run,=(base/'Continuous'/case).iterdir()
    restore=read(run/'restoration.json')
    assert restore['exactTyped'] and restore['exactNamespace'] and not restore['errors']
    assert not restore['backupActive'] and not restore['recordingPids']
    editor=read(run/'final-editor.json')
    assert not any(editor[k] for k in ('isPlaying','isPaused','isPlayingOrWillChangePlaymode'))
    sessions.append(dict(case=case,path=run.relative_to(base).as_posix(),seconds=read(run/'duration.json')['seconds'],
        inputHash=read(run/'source.json')['sha256'],restoration=digest(run/'restoration.json'),exact=True,
        errors=read(run/'final-console.json')['totalCount'],completed=(run/'completed.json').exists()))
    for index in run.glob('recordings-*/video-index.json'):
        data=read(index)
        for clip in data['clips']:
            p=Path(clip['video'])
            assert digest(p)==clip['sha256'] and digest(p.with_name('video-timestamps.tsv'))==clip['ptsSha256']
            assert (p.parents[1]/'sealed.json').exists()
            for event in data['events']:
                if event['label'] not in ('isolated-audio','stage-206003-battle','return-stage-206003','domain-restart','tall-battle-entry'):continue
                for i in event['intervals']:
                    if i['clip']==clip['clip']:
                        videos.append(dict(case=case,clip=i['clip'],event=event['label'],start=i['startPts'],end=i['endPts'],
                            logical=clip['logical'],frames=clip['frames'],sha256=clip['sha256'],ptsSha256=clip['ptsSha256']))
checks=read(run/'reaction-checks.json')
assert set(checks)==set(plan['rooms']) and read(next(run.glob('*isolated-remaining.json')))==0
rows=[]
bullets=[]
for path,results in checks.items():
    assert results['gain']==plan['volume'] and not results['muted'] and results['sourceVolume']==1 and results['stopped']
    for key,group in dict(block='blockSounds',priority='blockSounds',miss='missSounds',evade='missSounds',
                          missBeforeCrit='missSounds',critical='criticalSounds',old='',zero='').items():
        c=results[key]
        assert c['playing']==bool(group)
        assert c['clip'] in plan['groups'][group] and c['samples']>0 if group else not c['clip']
        rows.append(dict(path=path,case=key,**c,gain=results['gain'],stopped=True))
    for play,v in results['bullets'].items():
        assert v['moved']>0 and v['remaining']==0
        bullets.append(dict(room=path,play=play,**v))
assert len({v['play'] for v in bullets})==len(bullets)==40
save('audio-cases.csv',rows)
save('audio-bullets.csv',bullets)
save('audio-pts.csv',videos)
save('audio-sessions.csv',sessions)
report=read(run/'stage-206003-03-settled.json')['lastFight']
targets=[t for lane in report['formation'] for wave in lane['encounters'] for rnd in wave['rounds']
         for action in rnd['actions'] for e in action['effects'] for t in e['targets']]
flags=collections.Counter(k for t in targets for k in ['blocked','evaded','missed','critical'] if t.get(k))
print(sessions[-1],report['stageId'],report['won'],flags,read(next(run.glob('*lane-audio.json'))))
