"""Check the recovered tables and prepare the existing source-plan importer input."""
import csv, json, shutil
from pathlib import Path
import openpyxl

root = Path(__file__).resolve().parents[2]
out = root/'client/Library/GameCLI/IdleProduction'
out.mkdir(exist_ok=True, parents=True)

def table(name):
    return json.loads((root/f'research/config-study/tables/tb{name}.json').read_bytes())

def exported(name):
    return json.loads((root/f'client/Assets/Data/Jsons/Excels/{name}Config.bytes').read_bytes())['data']

catalog = list(csv.DictReader((root/'tools/development-tasks/idle-production-source-catalog.csv').open(encoding='utf-8-sig')))
battle = {r['ID']:r for r in table('battle')}
item = {r['Id']:r for r in table('item')}
fixed = exported('BattleEntry')
rows = []
for order,(src, record) in enumerate(zip(table('idleproduction'), catalog, strict=True),1):
    stage = src['ID']
    reward, = src['Production']
    assert stage in battle and str(stage) == record['battleId'] and int(record['sourceOrder']) == order
    assert battle[stage]['Sequence'] == int(record['battleSequence']) and battle[stage]['MainLevels'] == record['mainLevels']
    if str(stage) in fixed:
        assert fixed[str(stage)]['AreaID'] == int(record['areaId'])
    assert reward['Id'] in item and reward['Id'] == 70001
    assert json.loads(record['originalProduction']) == [dict(Id=reward['Id'], Num=reward['Num'])]
    assert src['UpTxt'] == record['nextUpgradeText']
    rows.append(dict(ID=stage, SourceOrder=order, ItemID=reward['Id'], Hourly=reward['Num'], UpTxt=src['UpTxt']))
assert len({r['ID'] for r in rows}) == 90
gate, = [r for r in table('featureunlock') if r['ID']['name']=='IdleProduction']
condition, = gate['UnlockNeedCondition']
task = condition['Value']
assert condition['Type']['name']=='ChapterTask' and task==60212
assert any(r['TaskID']==task for r in table('task')) and any(task in r['TaskId'] for r in table('chaptertask'))
g = table('global')[0]
setting = dict(ID=gate['ID']['value'],RequiredTaskID=task,MinSeconds=g['IdleProductionMinTime'],
               MaxSeconds=g['IdleProductionMaxTime'])
assert (setting['ID'],setting['MinSeconds'],setting['MaxSeconds']) == (1048,10,57600)
lang = root/'config/propLanguage.xlsx'
assert not any(any(r[4:8]) for r in list(openpyxl.load_workbook(lang,read_only=True).active.values)[3:])
if not (out/lang.name).exists():
    shutil.copy2(lang,out/lang.name)
labels = {r['ID']:r['SimpleChinese'] for r in table('language')}
existing = {r[0]:r[1] for r in list(openpyxl.load_workbook(root/'config/propCommonText.xlsx',read_only=True).active.values)[3:] if r[0]}
# Insert line breaks only at clause boundaries. Keep the original wording and numbering.
layout = labels['Tax_Info'].replace('. ','.').replace('消耗活力','消耗活力\n').replace('材料,','材料,\n').replace('推进,','推进,\n').replace('累计,','累计,\n')
assert ''.join(layout.split()) == ''.join(labels['Tax_Info'].split())
texts = []
for key,value in dict(UP='通关{0}产出提升',MAX='产出速度已达上限',INFO=labels['Tax_Info'],
                      TITLE=labels['Tax_Title'],INFO_LAYOUT=layout,WAN=labels['Res_wan'],YI=labels['Res_yi']).items():
    alias = 'TEXT_IDLE_'+key
    existing.setdefault(alias,max(existing.values())+1)
    texts.append(dict(ID=alias,NumID=existing[alias],Context=value))
sheets = [dict(file='propVillage.xlsx',sheet=name,rows=data,
               fields=[[key,'string' if key=='UpTxt' else 'int'] for key in data[0]])
          for name,data in [('IdleProduction',rows),('IdleSetting',[setting])]]
sheets.append(dict(file='propCommonText.xlsx',sheet='CommonText',rows=texts,fields=[]))
(out/'source.json').write_text(json.dumps(dict(sheets=sheets),ensure_ascii=False),encoding='utf8')
print(len(rows),setting,sum(str(r['ID']) in fixed for r in rows))

