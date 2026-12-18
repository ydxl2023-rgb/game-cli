"""Prepare native scale rebinding for random identities only. Requires resource_audit.py."""
from pathlib import Path
from collections import defaultdict
import json
root=Path(__file__).resolve().parents[2]
work=root/'client/Library/GameCLI/MW073'
scales=json.loads((work/'scales.json').read_bytes())
def table(name):
    return {r['ID']:r for r in json.loads((root/'research/config-study/tables'/('tb'+name+'.json')).read_bytes())}
def cfg(name):
    return json.loads((root/'client/Assets/Data/Jsons/Excels'/(name+'Config.bytes')).read_bytes())['data']
b,m,g=map(table,['battle','monster','monstergroup'])
rules=cfg('FightRule')
rooms=defaultdict(list)
previews={}
plays=table('skillplay')
timeline=defaultdict(dict)
def model(i):
    return m[i]['Model'][0].split('/')[0]
for event in cfg('ExploreRandomEvent').values():
    i=event['BattleID']
    r=b[i]
    name=model(r['MonsterShow'])
    previews[str(i)]=dict(model=name,skeletonScale=scales[name])
    for k in ('NormalMonsterGroup','EliteMonsterGroup'):
        for group in r[k]:
            for monster in g[group]['Monster']:
                j=monster['Id']
                play=plays[m[j]['AttackPlayId']]
                if play['Particles']:
                    timeline[rules[str(i)]['RoomPath']][play['ID']]=dict(id=play['ID'],cast=play['Particles'][0]['Name'])
                rooms[rules[str(i)]['RoomPath']].append(dict(id=j,skeletonScale=scales[model(j)]))
assert len(previews)==223 and len(rooms)==23 and sum(map(len,rooms.values()))==1561
(work/'ratios.json').write_text(json.dumps(dict(rooms=rooms,previews=previews),indent=2))

(work/'timeline.json').write_text(json.dumps({k:list(v.values()) for k,v in timeline.items()},indent=2))
