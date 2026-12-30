"""Freeze product, code, authored inputs and original observations for one independent round."""
import json,sys,hashlib,datetime
from pathlib import Path
r=Path('client/Library/GameCLI/Joint83030')
def paths():
    for folder in ['client/Assets/Scripts','client/Assets/Data/Widgets/Home','client/Assets/Data/Widgets/Opening',
                   'client/Assets/Data/Widgets/Task','client/Assets/Data/Scenes/Home/Opening',
                   'client/Assets/Data/Jsons/Excels','tools/joint83030']:
        for p in Path(folder).rglob('*'):
            if (p.is_file() and '__pycache__' not in p.parts and 'current' not in p.parts
                and not p.name.startswith(('ACCEPTANCE','DELIVERY','ROUNDS'))):
                yield p
    yield Path('client/Assets/Scenes/Home.unity')
    for name in ['MiniwowOpeningHealthSetup','MiniwowHomeHighlightSetup']:
        yield from Path('client/Assets/Editor').glob(name+'.cs*')
    for d in sorted(r.glob('1*-*')):
        if not (d/'manifest.json').is_file():continue
        yield from d.glob('*.json')
        yield d/'unity.jsonl'
        yield d/'capture/capture.mp4'
        yield d/'capture/video-timestamps.tsv'
    for name in ['baseline.json','protected/verified.json','protected/manifest.json','stopped.json','source.json',
                 'fixture.json','paid-source.json','architecture.json','symbols.json','verify.log','authored.txt']:
        yield r/name
    yield Path((r/'build.txt').read_text())/'inputs.json'
    if sys.argv[1]=='R2':
        yield r/'transition-source.json'
        yield r/'R1.json'
        yield r/'round1/inputs.zip'
        yield from Path('tools/joint83030').glob('ACCEPTANCE-R1.*')
def digest(p):
    with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
if __name__=='__main__':
    out=r/(sys.argv[1]+'.json')
    items={str(p):digest(p) for p in paths()}
    if out.exists():
        original=json.loads(out.read_bytes())['files']
        diff=[k for k in items.keys()|original.keys() if original.get(k)!=items.get(k)]
        assert not diff,diff[:12]
    else:
        with out.open('x',encoding='utf8') as f:
            json.dump(dict(time=datetime.datetime.now().astimezone().isoformat(),files=items),f,ensure_ascii=False,indent=2)
    print(len(items),digest(out))
