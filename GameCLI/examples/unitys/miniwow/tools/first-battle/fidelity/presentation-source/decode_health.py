"""Decode remaining original progress components without touching the frozen Unity delivery."""
from pathlib import Path
import json
HERE=Path(__file__).resolve().parent
base=HERE.parent/'battle-text-source/decode.py'
scope={'__file__':str(HERE/'decode_health.py')}
code=base.read_text(encoding='utf8')
exec(code[:code.index('components = [')],scope)
names={'HpBar','MoraleBar','ShieldBar','BattleCharacterAttr','BossHpBar','BossHpCom'}
rows=[]
for package in scope['items'].values():
 for item in package.values():
  if item['kind']==3 and item['name'] in names:
   d=scope['scope']['component'](item)
   d['packageExtension']=item['extension']
   rows.append(d)
assert {row['name'] for row in rows}==names
p=HERE/'native-health-components.json'
p.write_text(json.dumps({'scope':'Actual original native component data, including previously unreviewed morale/shield subcomponents; no Unity implementation or acceptance','packages':scope['package_records'],'components':rows},ensure_ascii=False,indent=2),encoding='utf8')
for row in rows:
 print(row['name'],row['width'],row['height'],'extension',row['packageExtension'])
 for child in row['children']:
  print({k:v for k,v in child.items() if k in ('name','sourceName','sourceSize','x','y','size','imageColor')})
