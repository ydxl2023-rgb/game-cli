"""Link window registrations to prefabs and typed, recorded pointer observations."""
import re,csv,json
from pathlib import Path
here=Path(__file__).resolve().parent
client=here.parents[1]/'client'
root=client/'Library/GameCLI/Continuous'
owners={}
for p in sorted(root.glob('*/*/actions.jsonl')):
    if not (p.parent/'duration.json').exists(): continue
    for line in p.read_text(encoding='utf-8-sig').splitlines():
        a=json.loads(line)
        if 'request' in a:
            req=a['request']
            if req.get('owner'): owners.setdefault(req['owner'],[]).append(str(p.parent.relative_to(root).as_posix()))
samples={r['页面或子控件']:r['证据'] for r in csv.DictReader((here/'coverage.csv').open(encoding='utf-8-sig'))}
with (here/'pages.csv').open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.writer(f)
    w.writerow(['widget','asset','registration','sample','pointerRequests','exampleRun'])
    for p in sorted((client/'Assets/Scripts').rglob('*.cs')):
        for path in re.findall(r'\[Config\("(Assets/Data/Widgets/[^"]+\.prefab)"',p.read_text(encoding='utf-8-sig')):
            name=Path(path).stem
            assert (client/path).is_file(),path
            calls=owners.get(name,[])
            w.writerow([name,path,p.relative_to(client).as_posix(),samples.get(name,'缺证'),len(calls),calls[-1] if calls else ''])
