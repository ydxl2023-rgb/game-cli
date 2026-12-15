"""Project the supplied activity, feature, global rewards and item effects into e2cs inputs."""
import json
from pathlib import Path
import openpyxl

root = Path(__file__).resolve().parents[2]
def table(name):
    return json.loads((root / 'research/config-study/tables' / ('tb'+name+'.json')).read_bytes())

def add(sheet, row, key=0):
    matches = [r for r in sheet.values if r[key] == row[key]]
    if matches:
        assert matches == [tuple(row)], matches
    else:
        sheet.append(row)

books = {k: openpyxl.load_workbook(root/'config'/f'{k}.xlsx') for k in
         ('Home','propFunctionSystem','propTask','propCommonText','propHomeBuilding')}
entry, = [r for r in books['Home']['Entries'] if r[6].value=='SevenDayLogin']
entry[4].value = entry[5].value = False
feature, = [r for r in table('featureunlock') if r['ID']['name']=='SevenDaySign']
gate, = feature['UnlockNeedCondition']
assert gate['Type']['name']=='ChapterTask'
activity, = [r for r in table('mainactivity') if r['Type']['name']=='SevenDaySign']
assert activity['Icon'].split('/')[-1]==entry[3].value
add(books['propFunctionSystem'].active,[10017,10017,'SevenDaySignSystem',0,1])
add(books['propHomeBuilding']['HomeFeature'],[feature['ID']['value'],gate['Value'],17001018,
    'Assets/Data/Widgets/Home/Unlock/'+feature['Icon'].split('/')[-1]+'.png'])
for suffix, key, value in [('FEATURE',17001018,feature['Name']),('DAY',18000301,'第{0}天'),
                           ('WAIT',18000302,'明日可领取'),('COMPLETE',18000303,'奖励已全部领取'),('GET',18000304,'领取')]:
    add(books['propCommonText']['CommonText'],['TEXT_SEVEN_DAY_SIGN_'+suffix,key,value],1)
items = {r['Id']:r for r in table('item')}
rewards = table('global')[0]['SevenDaySign']['Items']
assert len(rewards)==7
book = openpyxl.Workbook()
def sheet(page, name, fields, types):
    page.title = name
    page.append(fields.split())
    page.append(fields.split())
    page.append(types.split())
sheet(book.active,'SevenDaySignSetting','ID FeatureID EntryID ActivityID','int int int int')
book.active.append([1,feature['ID']['value'],entry[0].value,activity['Type']['value']])
days = book.create_sheet()
sheet(days,'SevenDaySignDay','ID NeedDay ItemID ItemNum AutoUse HeroID','int int int int bool int')
for day, reward in enumerate(rewards,1):
    item = items[reward['Id']]
    hero = item['UseEffect'].get('HeroId',0)
    assert item['AutoUse']==bool(hero)
    days.append([day,day,item['Id'],reward['Num'],item['AutoUse'],hero])
    if hero:
        h, = [r for r in table('hero') if r['ID']==hero]
        stats = {r['AttributeID']:r['AttributeValue'] for r in h['MaxAttribute']}
        path = 'Assets/Data/Widgets/Common/Icons/'
        assert item['Quality']['value']==4 and hero==145
        add(books['propTask']['TaskRewardDisplay'],[item['Id'],path+item['Icon'].split('/')[-1]+'.png',
            path+'common_bg_25.png',item['Tier'],item['Star'],item['ShowType']['value'],900145,0,hero,
            stats[4100],stats[4107],stats[4101]])
book.save(root/'config/propSevenDaySign.xlsx')
for name,w in books.items():
    w.save(root/'config'/f'{name}.xlsx')
