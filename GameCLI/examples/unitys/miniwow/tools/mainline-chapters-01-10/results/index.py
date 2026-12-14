"""Index locally retained raw evidence. Never copy save files or convert recorded steps to a passing verdict."""
import json,hashlib,csv,sys
from pathlib import Path
from datetime import datetime
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
BASE=ROOT/'client/Library/GameCLI'
def read(path):
    return json.loads(path.read_bytes())
def sha(path):
    return hashlib.file_digest(path.open('rb'),'sha256').hexdigest()
def index(folder):
    log=folder/'unity.jsonl'
    with log.open(encoding='utf8') as reader:
        first=last=next(reader)
        count=1
        for count,last in enumerate(reader,2): pass
    a,b=[datetime.fromisoformat(json.loads(l)['utc']) for l in (first,last)]
    restore=read(folder/'restoration.json')
    ok=restore['exactNamespace'] and restore['exactTyped'] and not any([restore['backupActive'],restore['recordingPids'],
        restore['editor']['isPlaying'],restore['editor']['isPaused'],restore['editor']['isPlayingOrWillChangePlaymode']])
    assert ok,folder
    for mp4 in folder.rglob('capture.mp4'):
        segment=mp4.parent.name.removesuffix('-window-video')
        manifest=folder/(segment+'-manifest.json')
        sealed=False
        if manifest.exists():
            source=read(manifest)
            sealed=all((mp4.parent/o['name']).is_file() and sha(mp4.parent/o['name'])==o['sha256'] for o in source['files'])
        media.append([str(mp4.relative_to(BASE)),sha(mp4),sealed,manifest.name])
    return dict(path=folder.relative_to(BASE).as_posix(),first=a.isoformat(),last=b.isoformat(),cliSeconds=(b-a).total_seconds(),
        commands=count,cliSha=sha(log),failed=(folder/'failure.json').exists(),restore=restore,files={
        f.name:sha(f) for f in sorted(folder.glob('*.json')) if 'backup' not in f.name and 'native-' not in f.name})
media=[]
if __name__=='__main__':
    target=sys.argv[1]
    report=[index(BASE/p) for p in sys.argv[2:]]
    (HERE/(target+'.json')).write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
    with (HERE/(target+'-movies.csv')).open('w',encoding='utf-8-sig',newline='') as out:
        w=csv.writer(out)
        w.writerow(['本机原片','SHA256','封片清单文件一致','同运行目录下清单'])
        w.writerows(media)
    print(len(report),len(media),sum(not v[2] for v in media))
