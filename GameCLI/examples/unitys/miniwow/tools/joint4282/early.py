from pathlib import Path
import json,csv,hashlib
root=Path('client/Library/GameCLI/Joint4282')
out=Path(__file__).parent
rows={r['id']:r for r in json.loads((root/'baseline.json').read_bytes())}
early=[f'MW-{i:03}' for i in [*range(1,9),*range(10,15),16]]
deps={k:[i for i in r['depends_on'] if rows[i]['status']!='done'] for k,r in rows.items() if r['status']=='done'}
deps={k:v for k,v in deps.items() if v}
assert len(deps)==7 and sum(map(len,deps.values()))==8
with (out/'early.csv').open('w',newline='',encoding='utf-8-sig') as f:
 w=csv.writer(f)
 w.writerow(['工单','状态','标题','定义哈希','未结依赖','原始条款及补项','已登记历史证据与本机可读性','后续查证'])
 for k in early+list(deps):
    r=rows[k]
    evidence=[]
    for ref in r['completion_evidence']:
        path=ref if isinstance(ref,str) else ref['path']
        p=Path(path)
        evidence.append(path+(' [可读]' if p.is_file() else ' [需定位]'))
    w.writerow([k,r['status'],r['title'],r['definition_sha256'],'、'.join(deps.get(k,[])),' | '.join(r['definition']['acceptance']),' | '.join(evidence),r['definition']['acceptance'][-1] if k in early else '只复用本单已验场景，回上游逐条对照'])
