"""Build MW-037 numeric sources and cross-check the shared task definitions."""
import json
from pathlib import Path
import openpyxl

root = Path(__file__).resolve().parents[2]
def table(name):
    return json.loads((root / 'research/config-study/tables' / ('tb'+name+'.json')).read_bytes())

def ids(values):
    return '{' + ','.join(map(str,values)) + '}'

def rewards(rows):
    return ','.join('{%d,%d}' % (r['Id'],r['Num']) for r in rows)

book = openpyxl.Workbook()
book.remove(book.active)
def sheet(name, fields, types, rows):
    page = book.create_sheet(name)
    page.append(fields.split())
    page.append(fields.split())
    page.append(types.split())
    for row in rows:
        page.append(row)

source = {r['TaskID']:r for r in table('task')}
shared = openpyxl.load_workbook(root/'config/propTask.xlsx',read_only=True)
tasks = {r[0]:r for r in list(shared['Task'].values)[3:]}
pools = []
stages = {r['ID']:r for r in table('progresstask')}
used = set()
for row in table('dailytask'):
    rule, = row['UnlockNeedCondition']
    assert rule['Type']['name']=='CreateDay'
    for key in row['TaskId']:
        t, original = tasks[key], source[key]
        args = original['FinishConditionValues']
        assert t[5:11] == (original['FinishConditionType']['name'],original['FinishConditionType']['value'],
                           args['$type'].split('.')[-1],args.get('Param1',0),args.get('Param2',0),0)
        assert (t[2],t[12],t[14],t[15]) == (original['TaskName'],original['FinishValue'],original['JumpType'],rewards(original['Reward']))
    used.update(row['ProgressTaskID'])
    pools.append([row['ID'],rule['Value'],ids(row['TaskId']),ids(row['ProgressTaskID'])])
sheet('DailyPool','ID CreateDay TaskIDs StageIDs','int int List<int> List<int>',pools)
sheet('DailyStage','ID ItemID Threshold Rewards','int int int List<int:Id,long:Num>',
      [[k,stages[k]['ProgressItemID'],stages[k]['ProgressValue'],rewards(stages[k]['Reward'])] for k in sorted(used)])
entry, = [r for r in table('mainfunctions') if r['ID']['name']=='DailyTask']
feature, = [r for r in table('featureunlock') if r['ID']==entry['Feature']]
gate, = feature['UnlockNeedCondition']
assert gate['Type']['name']=='ChapterTask'
sheet('DailySetting','ID FeatureID RequiredTaskID FunctionID OpenSystem OffsetHours','int int int int int int',
      [[1,feature['ID']['value'],gate['Value'],entry['ID']['value'],1,8]])
def add(page,row,index=0):
    matches=[r for r in page.values if r[index]==row[index]]
    if matches:
        assert matches==[tuple(row)],matches
    else:
        page.append(row)
books={n:openpyxl.load_workbook(root/'config'/(n+'.xlsx')) for n in
       ('Home','propFunctionSystem','propTask','propCommonText','propHomeBuilding')}
entries=books['Home']['Entries']
for row in entries:
    if row[6].value=='Task':
        assert row[3].value==entry['Icon'].split('/')[-1]
        row[4].value=row[5].value=False
setting=book['DailySetting']
for i,v in enumerate(['EntryID','EntryID','int',next(r[0] for r in entries.values if r[6]=='Task')],1):
    setting.cell(i,7,v)
market,=[r for r in table('featureunlock') if r['ID']['name']=='MaterialShop']
for i,v in enumerate(['MarketRequiredTaskID','MarketRequiredTaskID','int',market['UnlockNeedCondition'][0]['Value']],1):
    setting.cell(i,8,v)
book.save(root/'config/propDaily.xlsx')
add(books['propFunctionSystem'].active,[10016,10016,'DailyTaskSystem',0,1])
add(books['propHomeBuilding']['HomeFeature'],[feature['ID']['value'],gate['Value'],17001019,'Assets/Data/Widgets/Home/Unlock/Function_1.png'])
item,=[r for r in table('item') if r['Id']==stages[min(used)]['ProgressItemID']]
for r in [['TEXT_DAILY_FEATURE',17001019,feature['Name']],['TEXT_DAILY_TIME',18000201,'下次刷新:{0}'],
          ['TEXT_DAILY_SCORE',18000202,item['Name']],['TEXT_DAILY_SCORE_DESC',18000203,item['Desc']]]:
    add(books['propCommonText']['CommonText'],r,1)
add(books['propTask']['TaskRewardDisplay'],[item['Id'],'Assets/Data/Widgets/DailyTask/Images/ScoreItem.png',
    'Assets/Data/Widgets/Common/Icons/common_bg_22.png',0,0,item['ShowType']['value'],18000202,18000203,0,0,0,0])
for name,w in books.items():
    w.save(root/'config'/(name+'.xlsx'))
