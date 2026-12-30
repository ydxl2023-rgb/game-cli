'''Freeze current product files and isolated acceptance evidence without overwriting any run.'''
import datetime,hashlib,json,sys
from pathlib import Path

root=Path('client/Library/GameCLI/Joint5357')
here=Path('tools/joint5357')
def files():
    for folder in ('Scripts','Data/Widgets/Home','Data/Widgets/Task','Data/Widgets/Blacksmith',
                   'Data/Widgets/Manor','Data/Widgets/Arena','Data/Jsons/Excels'):
        for p in (Path('client/Assets')/folder).rglob('*'):
            if p.is_file():yield p
    yield from Path('config').glob('*.xlsx')
    yield from [Path(p) for p in ('client/Assets/Editor/MiniwowArenaSetup.cs','tools/arena-system/ui/source.json','tools/mw080/check_business.py','tools/task-config/verify.py','tools/task-config/chapter-release.json',
        'tools/task-config/validation.json','tools/growth-capability-batch/m/verify.py')]
    for p in here.rglob('*'):
        if p.is_file() and not any(x in p.parts for x in ('__pycache__','current','final','reviews')) and not p.name.startswith(('ACCEPTANCE','ROUNDS','MEDIA-R','STATUS','R1.','R2.','R3.')):
            yield p
    for folder in sorted(root.glob('[0-9]*-*')):
        if not (folder/'manifest.json').is_file():continue
        for pattern in ('*.json','unity.jsonl','capture/capture.mp4','capture/*timestamps.tsv','capture/validation.json','capture/clock.json'):
            yield from folder.glob(pattern)
    for pattern in ('*-process.json','*-play.json','*-idle.json','stop-*.json','*reject-*/result.log','*-boundary-*/bounds.json'):
        yield from root.glob(pattern)
    for name in ['baseline.json','protected/verified.json','protected/manifest.json','stopped.json',
                 'main.json','legacy.json','partial.json','final.json','forge.json','architecture.json',
                 'guided.json','shade.txt','shade.json','stopped-R2.json','architecture-R2.json','verify-R2.log','symbols.json','verify-post.log','author.txt','export2.log']:
        yield root/name
def digest(p):
    with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
if __name__=='__main__':
    label=sys.argv[1]
    assert label in ('R1','R2','R3','precheck')
    out=here/(label+'.json')
    items={p.as_posix():digest(p) for p in sorted(set(files()))}
    if out.exists():
        old=json.loads(out.read_bytes())['files']
        diff=[k for k in items.keys()|old.keys() if old.get(k)!=items.get(k)]
        assert not diff,diff[:15]
    else:
        with out.open('x',encoding='utf8') as f:
            json.dump(dict(time=datetime.datetime.now().astimezone().isoformat(),files=items),f,ensure_ascii=False,indent=2)
    print(len(items),digest(out))
