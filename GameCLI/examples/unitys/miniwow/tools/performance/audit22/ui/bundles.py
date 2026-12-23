"""Analyze generated Oathx manifest edges and simulate idle release for a selected path set.

No Unity execution. An inactive root/edge in the manifest never acquires a dependency
registration unless its asset is requested in this simplified model.
"""
from pathlib import Path
from collections import Counter
import argparse,csv,json,hashlib
arg=argparse.ArgumentParser()
arg.add_argument('sheet',type=Path)
arg.add_argument('result',type=Path)
arg.add_argument('--roots',nargs='*',default=['miniwow_ui_login','miniwow_ui_home','miniwow_ui_hero'])
args=arg.parse_args()
raw=args.sheet.read_bytes()
sheet=json.loads(raw)
entries={e['name']:e for e in sheet['entrys'] if e['name'].startswith('miniwow_')}
deps={k:set(e['dependencies'] or []) for k,e in entries.items()}
missing=set.union(*deps.values())-set(entries)
assert not missing,missing
stream=args.sheet.parents[1]/'StreamingAssets'
paths={r['file'].lower():k for k,e in entries.items() for r in e['files']}
sizes={k:(stream/k).stat().st_size if (stream/k).is_file() else None for k in entries}
pages=list(csv.DictReader((Path(__file__).resolve().parent/'pages.csv').open(encoding='utf-8-sig')))
def reachable(key):
    reached={key}
    todo=[key]
    while todo:
        k=todo.pop()
        for d in deps[k]-reached:
            todo.append(d)
            reached.add(d)
    return reached
closure={k:reachable(k) for k in deps}
sets={tuple(sorted(d for d in closure[k] if k in closure[d])) for k in deps}
paired=sorted([k,d] for k in deps for d in deps[k] if k<d and k in deps[d])
def idle(roots):
    # Use stored dependency lists exactly once per requested bundle. Dependencies
    # reached through LoadAssetBundleAsync(bundle,false) do not register upstream.
    active=set(roots)
    loaded=active|set.union(*(deps[k] for k in active))
    retained=set(loaded)
    rounds=[]
    while retained:
        needed=set().union(*(deps[k] for k in retained&active))
        released=retained-needed
        if not released:break
        retained-=released
        rounds.append(sorted(released))
    return dict(requested=sorted(active),opened=sorted(loaded),eligibleRounds=rounds,blockedAfterIdle=sorted(retained))
result=dict(sha256=hashlib.sha256(raw).hexdigest(),sheetVersion=sheet['version'],bundles=len(entries),paths=len(paths),
    pagesMissing=[p['path'] for p in pages if p['path'].lower() not in paths],
    mismatchedSizes={k:[e['size'],sizes[k]] for k,e in entries.items() if e['size']!=sizes[k]},
    components=sorted([g for g in sets if len(g)>1]),mutualPairs=len(paired),
    edges=sum(map(len,deps.values())),edgeCounts=dict(Counter(map(len,deps.values()))),
    scenarios=[idle(args.roots[:n]) for n in range(1,len(args.roots)+1)],
    graph={k:dict(fileBytes=sizes[k],directAndTransitive=sorted(deps[k]),assetCount=len(entries[k]['files'])) for k in sorted(entries)})
args.result.write_text(json.dumps(result,indent=2,ensure_ascii=False),'utf-8')
print({k:v for k,v in result.items() if k not in ('graph','mismatchedSizes','scenarios','pagesMissing')})
print(len(result['mismatchedSizes']),len(result['pagesMissing']),[(len(r['opened']),len(r['blockedAfterIdle'])) for r in result['scenarios']])
