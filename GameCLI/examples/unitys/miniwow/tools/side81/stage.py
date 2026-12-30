from pathlib import Path
import sys,json
sys.path.insert(0,'tools/save-db')
import save_db as db
root=Path('client/Library/GameCLI/Side81')
for mode,rel in [('map','DFIX500-R1/20261218-070402-394e7b8c/checkpoints/00009.json'),('gate','Plunder-R5Main/20261217-085710-a7bf465a/checkpoints/00170.json')]:
    p=root.parent/'Continuous'/rel
    raw=json.loads(p.read_bytes())
    t=json.loads(raw[db.TASK])
    v=json.loads(raw[db.VILLAGE])
    sha=db.digest(p)
    print(mode,sha,t['chapterId'],v['explore']['unlockedAreas'],[k for k in (61431,63213) if k in v['receipts']],v['items'].get('70001'),v['items'].get('190004'))
    if mode=='map': assert sha==json.loads(Path('tools/relic-system/closeout/gates/verified.json').read_bytes())['parent']
    result=db.stage(p,root/('isolated-closeout-'+mode),sha)
    (root/(mode+'.json')).write_text(json.dumps(dict(result,path=str(p),changes=[])))
