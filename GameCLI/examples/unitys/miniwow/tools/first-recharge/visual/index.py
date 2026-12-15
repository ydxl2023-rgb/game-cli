"""Index only native resources actually consumed by this unpaid page."""
from pathlib import Path
import json,re,hashlib,csv
here=Path(__file__).resolve().parent
root=here.parents[2]
client=root/'client'
layout=json.loads((here/'layout.json').read_bytes())
def table(name):
    return json.loads((client/'Assets/Data/Jsons/Excels'/(name+'Config.bytes')).read_bytes())['data']
def digest(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()
def identity(p):
    return re.search(r'^guid: ([0-9a-f]+)',Path(str(p)+'.meta').read_text(),re.M)[1]
def asset(key,source,path):
    p=client/path
    assert p.is_file()
    return key,source,path,identity(p),digest(p)
page='Assets/Data/Widgets/FirstRecharge/'
rows=[asset('Activity/FirstChargePage','ui://g8lmuvcnhyvh1g',page+'UIFirstRecharge.prefab')]
for key,row in layout['images'].items():
    rows.append(asset(key,row['item_id'],row['path']))
for name,row in layout['spines'].items():
    stem=page+'Spine/'+name+'/'+name
    for ext,sha in row['files'].items():
        assert digest(client/(stem+ext))==sha
        rows.append(asset(name,row['source']+ext,stem+ext))
    rows.append(asset(name,row['source']+'_skeletondata.asset.json',stem+'_SkeletonData.asset'))
for row in json.loads((here/'shine-imports.json').read_bytes())['assets']:
    assert digest(client/row['destination'])==row['sha256']
    rows.append(asset('e_ui_daoju_saoguang_1',row['path_id'],row['destination']))
rows.append(asset('e_ui_daoju_saoguang_1','1257300610311588520',page+'Effects/Shine.prefab'))
for k in sorted(set(i['Id'] for day in table('FirstRecharge').values() for i in day['Rewards'])):
    item=table('TaskRewardDisplay')[str(k)]
    for key in ('IconPath','QualityFramePath'):
        rows.append(asset('CommonItem/'+key,'tbitem/'+str(k),item[key]))
hero=table('BlacksmithHero')['153']
for key in ('HeadIconPath','HeadFramePath','TradeIconPath'):
    rows.append(asset('CommonShowHeroBubble/'+key,'tbhero/153',hero[key]))
for key in table('HeroSkillMap')[str(153000+table('HeroGrowth')['153']['MaxStar'])]['Skills']:
    rows.append(asset('CommonSkill','tbheroskill/'+str(key),table('HeroAbility')[str(key)]['Icon']))
with (here/'resources.csv').open('w',encoding='utf8',newline='') as f:
    out=csv.writer(f)
    out.writerow(['role','source','native','guid','sha256'])
    out.writerows(rows)
print(len(rows),len(set(r[2] for r in rows)))
