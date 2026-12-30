"""Trace the two guide edges at every reachable chapter-one node."""
import json, hashlib, re
from pathlib import Path
root=Path(__file__).resolve().parents[3]
def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))
def source(name):
    return read(root/'research/config-study/tables'/(name+'.json'))
def table(name):
    return read(root/'client/Assets/Data/Jsons/Excels'/(name+'Config.bytes'))['data']
def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()
home=read(root/'client/Assets/Data/Config/Home.json')
assert digest(root/'config/Home.xlsx')==home['sourceSha256'] and home['profile']['gold']==19000
print('Home.xlsx',home['sourceSha256'],home['profile'])
chapters=table('TaskChapter')
ids=chapters['1']['TaskIDs']
assert len(set(ids))==len(ids)==18 and ids==next(r for r in source('tbchaptertask') if r['ID']==1)['TaskId']
assert chapters['113']['NextChapterID']==0
tasks=table('Task')
raw={r['TaskID']:r for r in source('tbtask')}
items={r['Id']:r for r in source('tbitem')}
buildings={r['ID'] for r in source('tbbuilding')}
conversations={r['GroupID'] for r in source('tbconversation')}
display=table('TaskRewardDisplay')
guides=table('TaskGuide')
origin={r['ID']:r for r in source('tbguidetask')}
icons={}
nodes={}
def visit(key,stack):
    if key<=0:
        return []
    assert key not in stack,stack
    node=guides[str(key)]
    old=origin[key]
    assert node['NextID']==old['NextID'] and node['FailureNextID']==old['FNextID']
    action=node['ActionExpression']
    method,param=re.fullmatch(r'(\w+)\((.*)\)',action).groups()
    param=json.loads(param)
    if method=='Navigate':
        assert param in buildings and f'_{param}/' in old['ActionParam'][0]
    elif method=='ShowDialogue':
        assert param in conversations and param==int(old['ActionParam'][0])
    elif method=='GuideFinger':
        assert param==old['ActionParam'][0]
    else:
        assert method=='Wait' and float(old['ActionParam'][0])==param
    nodes[key]=(action,node['NextID'],node['FailureNextID'])
    return [key]+[idx for edge in ('NextID','FailureNextID') for idx in visit(node[edge],stack+[key])]
for position,key in enumerate(ids,1):
    task=tasks[str(key)]
    assert task['GuideID']==raw[key]['JumpType'] and task['GuideConversationID']==raw[key]['GuideConversationID']
    assert not task['NPCTalkID'] or task['NPCTalkID'] in conversations
    for item in task['Rewards']:
        idx=item['Id']
        assert idx in items and item['Num']>0
        for attr in ('IconPath','QualityFramePath'):
            path=display[str(idx)][attr]
            icons[path]=digest(root/'client'/path)
    print(position,key,raw[key]['TaskDescription'],task['Rewards'],visit(task['GuideID'],[]),visit(task['GuideConversationID'],[]),task['NPCTalkID'])
for key,node in nodes.items():
    print(key,*node)
print('PASS',len(nodes),'nodes',sum(v<=0 for node in nodes.values() for v in node[1:]),'terminal edges')
print(icons)
