from pathlib import Path
import pandas as pd,json
here=Path(__file__).parent
out=here.parent
data=here/'data'
def read(path,n=None):
    if not path.exists():return []
    return json.loads(pd.read_csv(path).head(n or 100000).round(5).to_json(orient='records',force_ascii=False))
def make():
    ranked={k:read(data/'t113'/(k+'30.csv')) for k in ('cpu','gc','idlecpu','idlegc')}
    roots=read(out/'framework/snap/development113/root_sets.csv')
    memory=read(data/'snap113/objects9Top50.csv')
    meta=read(here/'runs.csv')
    trend=read(data/'soak113/minutes.csv')
    pages=sum([read(data/name/'pages.csv') for name in ['pages113','trial14','more113','recheck','clinic']],[])
    issues=read(out/'issues.csv')
    hist=read(here/'spikes.csv')
    scenes=[r for r in read(here/'scenes.csv') if r['step']>0 and r['n']>10 and r['tag'] not in ('D113','R113','idle113','pilot','pages113','soak113','trial14')]
    js=json.dumps(dict(ranked=ranked,roots=roots,memory=memory,meta=meta,trend=trend,pages=pages,issues=issues,hist=hist,scenes=scenes),ensure_ascii=False,separators=(',',':')).replace('</','<\\/')
    (out/'index.html').write_text((here/'template.html').read_text(encoding='utf8').replace('/*DATA*/',js),encoding='utf8')
if __name__=='__main__':make()
