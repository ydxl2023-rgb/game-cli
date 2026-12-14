"""Read original data and existing authoring sources. No Unity, DB or workbook writes."""
import csv, subprocess
import json
import re
from collections import Counter, defaultdict
from pathlib import Path
from openpyxl import load_workbook

out = Path(__file__).resolve().parent
root = out.parents[2]
hot = root / 'research/code-study/managed/decompiled/HotUpdate'
data = root / 'research/config-study/tables'
read = lambda p: p.read_text(encoding='utf-8-sig')
pack = lambda x: json.dumps(x, ensure_ascii=False, separators=(',', ':'))
table = lambda name: json.loads(read(data / ('tb' + name + '.json')))

def write(name, fields, rows):
    with (out / (name + '.csv')).open('w', encoding='utf-8-sig', newline='') as stream:
        export = csv.writer(stream, lineterminator='\n')
        export.writerow(fields.split())
        export.writerows(rows)

chapters = table('chaptertask')
tasks = {x['TaskID']: x for x in table('task')}
nodes = {x['ID']: x for x in table('guidetask')}
items = {x['Id']: x for x in table('item')}
lines = table('conversation')
languages = {x['ID']: x['SimpleChinese'] for x in table('language')}
book = load_workbook(root / 'config/propTask.xlsx')
local = lambda name: {r[0]:r for r in list(book[name].values)[3:] if r[0]}
definitions = local('Task')
guides = local('TaskGuide')
order = local('TaskChapter')
rules = list(csv.DictReader(read(out/'consumers.tsv').splitlines(),delimiter='\t'))
by_type = defaultdict(list)
main = []
rewards = defaultdict(list)
roots = defaultdict(lambda:defaultdict(list))
npc = defaultdict(list)
positions = list(csv.DictReader((root/'tools/development-tasks/chapter-task-capabilities.csv').open(encoding='utf-8-sig')))
for chapter in chapters:
    c = chapter['ID']
    assert list(map(int,re.findall(r'\d+',order[c][2]))) == chapter['TaskId']
    for pos,i in enumerate(chapter['TaskId'], 1):
        x = tasks[i]
        reference = positions[len(main)]
        assert tuple(map(int, (reference['chapter'], reference['position'], reference['task_id']))) == (c,pos,i)
        kind = x['FinishConditionType']['name']
        args = x['FinishConditionValues']
        shape = args['$type'].split('.')[-1]
        assert reference['condition']==kind and json.loads(reference['parameters'])==args
        assert json.loads(reference['reward'])==x['Reward']
        excel = definitions[i]
        assert excel[5]==kind and excel[7]==shape and excel[12]==x['FinishValue']
        assert (excel[14],excel[19],excel[23])==(x['JumpType'],x['NPCTalkID'],x['GuideConversationID'])
        if 'List' in args:
            assert list(map(int,re.findall(r'-?\d+',excel[11])))==[y for pair in args['List'] for y in (pair['Id'],pair['Num'])]
        else:
            values=list(args.values())[1:]
            assert list(excel[8:8+len(values)])==values
        assert list(map(int,re.findall(r'-?\d+',excel[15] or '')))==[y for pair in x['Reward'] for y in (pair['Id'],pair['Num'])]
        for field in ['JumpType','GuideConversationID']:
            if x[field]:
                roots['tbtask.'+field][x[field]].append(i)
        if x['NPCTalkID']:
            npc[x['NPCTalkID']].append(i)
        for r in x['Reward']:
            rewards[r['Id']].append(i)
        by_type[kind].append(x)
        main.append((c,pos,i,order[c][3],x['TaskDescription'],kind,shape,pack(args),x['FinishValue'],x['JumpType'],
                     x['GuideConversationID'],x['GuideConversationDelayTime'],x['TipsDelayTime'],x['NPCTalkID'],
                     x['BuildingType']['name'],pack(x['Reward']),x['QuestValue']))
assert len(main)==len(positions) and {r['condition'] for r in rules}==by_type.keys()
write('positions','chapter pos task nextLocal description condition shape params target jump guide delayMs tipsMs npc building rewards questValue',main)
write('conditions','condition positions shape example owner baseline source_or_required_event rule_or_gap',(
    (k,len(rows),','.join(sorted({x['FinishConditionValues']['$type'].split('.')[-1] for x in rows})),
     rows[0]['TaskID'],r['owner'],r['status'],r['source_or_required_event'],r['rule_or_gap'])
    for r in rules for k in [r['condition']] for rows in [by_type[k]]))

dangling = set()
def closure(ids):
    seen = set()
    queue = list(ids)
    while queue:
        i = queue.pop()
        if i<=0 or i in seen:
            continue
        if i not in nodes:
            dangling.add(i)
            continue
        seen.add(i)
        queue.extend((nodes[i]['NextID'],nodes[i]['FNextID']))
    return seen

direct = set().union(*roots.values())
main_nodes = closure(direct)
for t,fields in [('featureunlock',['UnlockGuideID']),('battlearea',['JumpType']),('building',['JumpType','GuideConversationID']),
                 ('buildinglevel',['JumpType']),('global',['HotelGuideConversation','HospitalGuideConversation','ForgeGuideConversation',
                 'DefeatGuideConversation','GatherTipsGuideID'])]:
    for x in table(t):
        for field in fields:
            if x[field]:
                roots['tb'+t+'.'+field][x[field]].append(x.get('ID',1))
for x in table('item'):
    for j in x['Jump']:
        if j['Id']:
            roots['tbitem.Jump'][j['Id']].append([x['Id'],j['Desc']])
for x in tasks.values():
    if x['TaskID'] not in {r[2] for r in main}:
        for field in ['JumpType','GuideConversationID']:
            if x[field]:
                roots['nonchapter.'+field][x[field]].append(x['TaskID'])
for path in sorted(map(Path,subprocess.check_output(['rg','--no-ignore','-l','-F','GuideManager.Instance.StartGuide(',str(hot),'-g','*.cs'],text=True).splitlines())):
    code = read(path)
    for m in re.finditer(r'GuideManager\.Instance\.StartGuide\((\d+),',code):
        roots['literal'][int(m[1])].append(f'{path.name}:{code.count(chr(10),0,m.start())+1}')
for k in ['LoginGuideConversation','ExploreGuideConversation','WokerrCallGuideID']:
    t = 'manorglobal' if k=='WokerrCallGuideID' else 'global'
    roots['unconfirmed.tb'+t+'.'+k][table(t)[0][k]].append(1)
contexts = []
all_nodes = set()
for key, ids in roots.items():
    for i, records in sorted(ids.items()):
        reached = closure([i]) if i in nodes else set()
        all_nodes.update(reached)
        contexts.append((key,i,len(records),pack(records),i in nodes,i in direct,len(reached),len(reached-main_nodes)))
write('entries','source id count sourceRows resolved mainEntry nodes extraNodes',contexts)

targets = defaultdict(list)
assets = root / 'client/Assets'
guid = re.search(r'guid: (\w+)',read(assets/'Scripts/Systems/Task/TaskGuideTarget.cs.meta'))[1]
for path in sorted(map(Path,subprocess.check_output(['rg','--no-ignore','-l','-F',guid,str(assets/'Data'),'-g','*.prefab'],text=True).splitlines())):
    raw = read(path)
    for component in raw.split('--- !u!114'):
        if guid in component:
            for key in re.findall(r'^  targetKey: (.+)$',component,re.M):
                targets[key.strip()].append(path.relative_to(assets).as_posix())
write('guides','id main group mode save action args next failure condition expression serializedTargetPrefabs',(
    (i,i in main_nodes,x['GroupID'],x['GuideType']['name'],x['NeedSave'],x['Action'],pack(x['ActionParam']),
     x['NextID'],x['FNextID'],guides[i][6],guides[i][7],pack(targets.get(x['ActionParam'][0],[])) if x['Action']=='GuideFinger' else '')
    for i in sorted(all_nodes) for x in [nodes[i]]))
write('dialogues','row id group npcTasks guideNodes speaker direction portrait image content',(
    (index,x['ID'],x['GroupID'],pack(npc[x['GroupID']]),pack([i for i in sorted(all_nodes) if nodes[i]['Action']=='Conversation'
    and nodes[i]['ActionParam'][0]==str(x['GroupID'])]),languages.get(x['CharacterName'],x['CharacterName']),x['Direction'],
    x['CharacterImg'],x['ExImage'],languages.get(x['Content'],x['Content'])) for index,x in enumerate(lines,1)))

def receiver(x):
    if x['AutoUse']:
        if x['UseEffect']['$type'].endswith('.HeroActiveEffect'):
            return 'RecruitEntity.ActivateReward / MW-070'
        return '外部 MW-044 圣印授予，普通入包无效'
    return {'HeroFragment':'MW-070 英雄合成升星','Paper':'MW-077 图纸消费待核','Resource':'藏品使用待独立玩法'}.get(x['ItemType']['name'],
        {70041:'MW-042',70042:'MW-042',70043:'MW-045',70047:'MW-043/047',83008:'MW-072',83009:'MW-072',81001:'MW-070'}.get(x['Id'],'HomeVillageEntity.Add 库存'))
write('rewards','id name type icon autoUse effect receiver occurrences taskIds',(
    (i,languages.get(x['Name'],x['Name']),x['ItemType']['name'],x['Icon'],x['AutoUse'],pack(x['UseEffect']),receiver(x),
    len(refs),pack(refs)) for i,refs in rewards.items() for x in [items[i]]))
stats = dict(chapters=len(chapters),positions=len(main),conditions=len(by_type),shapes=Counter(r[6] for r in main),
             entries=len(direct),nodes=len(main_nodes),actions=Counter(nodes[i]['Action'] for i in main_nodes),
             needSave=sorted(i for i in main_nodes if nodes[i]['NeedSave']),positiveFailure=sum(nodes[i]['FNextID']>0 for i in main_nodes),
             conditionsUsed=Counter(guides[i][6] for i in main_nodes),items=len(rewards),rewardSizes=Counter(len(json.loads(r[-2])) for r in main),
             staticFingerMatches=sum(nodes[i]['Action']=='GuideFinger' and nodes[i]['ActionParam'][0] in targets for i in main_nodes),
             distinctFingerTargets=len({nodes[i]['ActionParam'][0] for i in main_nodes if nodes[i]['Action']=='GuideFinger'}),
             taskUnlock=Counter(x['TaskType']['name'] for x in table('taskunlock')),featureRows=len(table('featureunlock')),
             featureGuides=sum(bool(x['UnlockGuideID']) for x in table('featureunlock')),triggerRows=len(table('guidetrigger')),
             triggerOverlap=sum(x['GuideID'] in nodes for x in table('guidetrigger')),conversationGroups=len({x['GroupID'] for x in lines}),
             lines=len(lines),extraImages=sum(bool(x['ExImage']) for x in lines),contextEntries=Counter(r[0] for r in contexts),
             itemReferences=sum(len(x['Jump']) for x in table('item')),allContextNodes=len(all_nodes),
             dangling=sorted(dangling),missingEntries=[r[:2] for r in contexts if not r[4]])
(out/'summary.json').write_text(json.dumps(stats,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
print(pack(stats))

