"""Verify the chapter prefix and all manor/Aura task and guide rows without a player profile."""
from pathlib import Path
import csv
import json

here = Path(__file__).resolve().parent
root = here.parents[1]
original = root/'research/config-study/tables'
exports = root/'client/Assets/Data/Jsons/Excels'


def source(name):
    return json.loads((original/f'tb{name}.json').read_bytes())


def config(name):
    return json.loads((exports/f'{name}Config.bytes').read_bytes())['data']


chapters = config('TaskChapter')
tasks = config('Task')
guides = config('TaskGuide')
projection = config('HomeFeature')
manor = config('ManorGlobal')['1']
assert __debug__ and chapters['26']['NextChapterID'] == 27
if chapters['27']['NextChapterID'] == 28:
    assert chapters['27']['TaskIDs'] == list(range(62701,62709))
    assert chapters['28']['TaskIDs'] == list(range(62801,62811)) and chapters['28']['NextChapterID'] == 0
else:
    assert chapters['27']['TaskIDs'] == [62701,62702] and chapters['27']['NextChapterID'] == 0
assert [r['ID'] for r in projection.values() if r['RequiredTaskID']==62701] == [1058]
assert manor['UnlockTaskID']==manor['AuraUnlockTaskID']==62701
assert config('RecruitStep')['62701']['DialogueGroupID']==tasks['62701']['NPCTalkID']==3050
assert config('RecruitDialogue')['3050001']['GroupID']==3050
assert not any(r['TaskId'] in (62701,62702) for r in source('taskunlock'))
assert not any(any(str(i) in r['Param'] for i in (62701,62702)) for r in source('guidetrigger'))
with (here.parent/'development-tasks/chapter-task-capabilities.csv').open(encoding='utf-8-sig') as f:
    matrix = {int(r['task_id']):r for r in csv.DictReader(f)}
raw = {r['TaskID']:r for r in source('task')}
rows = []
for chapter in source('chaptertask'):
    for position,identity in enumerate(chapter['TaskId'],1):
        r = raw[identity]
        name = r['FinishConditionType']['name']
        if identity != 62701 and name not in ('ManorHasGatheredResource','ManorGatherResourceTimes','UpBlessTotalTimes'):
            continue
        c = matrix[identity]
        t = tasks[str(identity)]
        assert (int(c['chapter']),int(c['position']),c['condition'])==(chapter['ID'],position,name)
        assert c['description']==r['TaskDescription'] and json.loads(c['reward'])==r['Reward']
        condition = r['FinishConditionValues']
        assert json.loads(c['parameters'])==condition and int(c['target_value'])==r['FinishValue']==t['FinishValue']
        assert int(c['guide_entry'])==r['JumpType']==t['GuideID'] and t['SourceConditionType']==r['FinishConditionType']['value']
        assert [(x['Id'],x['Num']) for x in r['Reward']]==[(x['Id'],x['Num']) for x in t['Rewards']]
        if name=='ManorGatherResourceTimes':
            assert condition['$type'].endswith('.TwoParamCondition') and (condition['Param1'],condition['Param2'])==(-1,0)
            assert (t['Param1'],t['Param2'])==(-1,0)
        else:
            assert condition['$type'].endswith('.EmptyCondition')
        rows.append([chapter['ID'],position,identity,name,condition['$type'].split('.')[-1],condition.get('Param1'),
                     condition.get('Param2'),t['FinishValue'],t['GuideID'],chapter['ID']==27])
assert len(rows)==24
chain=[]
for node in source('guidetask'):
    i=node['ID']
    if i!=1000040 and node['GroupID'] not in (1058,1061,1071):
        continue
    actual=guides[str(i)]
    command=node['Action']
    if command=='Navigation':
        assert node['ActionParam']==['Bro_60021/Collider']
        expected='Navigate(60021)'
    elif command=='GuideFinger':
        expected='GuideFinger('+json.dumps(node['ActionParam'][0])+')'
    else:
        expected=command+'('+','.join(node['ActionParam'])+')'
    assert node['GuideType']['name']=='Weak' and not node['NeedSave']
    assert actual['ActionExpression']==expected and actual['NextID']==node['NextID']
    assert actual['FailureNextID']==node['FNextID']==0
    chain.append([i,expected,node['NextID']])
assert len(chain)==15
for name,headers,records in [('conditions',['chapter','position','task','condition','shape','p1','p2','target','guide','issuedIn27'],rows),
                             ('guides',['node','expression','next'],chain)]:
    with (here/f'{name}.csv').open('w',encoding='utf-8-sig',newline='') as file:
        csv.writer(file,lineterminator='\n').writerows([headers,*records])
print('Verified',len(rows),'tasks and',len(chain),'guide steps')
