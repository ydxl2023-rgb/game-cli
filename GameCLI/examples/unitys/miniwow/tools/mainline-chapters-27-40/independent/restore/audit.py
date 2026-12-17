"""Independent data and input integrity checks against the frozen candidate."""
import json
from pathlib import Path
import sys

from ledger import BASE, HERE, ROOT, check_tables, checksum, exported, order, read, snapshot, source

assert __debug__
project = ROOT / 'client'
folder = HERE.parents[1]
logs = project / 'Library/GameCLI/MW056'
label, digest = sys.argv[1:]
manifest = folder / f'candidates/{label}.json'
assert checksum(manifest) == digest
candidate = read(manifest)
changed = [name for name, h in candidate['files'].items() if checksum(ROOT/name) != h]
assert not changed, changed
print('frozen', label, digest, len(candidate['files']))
assert order == read(logs/'56.json')['original_task_ids']
check_tables()

guide = exported('TaskGuide')['1000040']
step = exported('RecruitStep')['63601']
assert (step['BuildingID'], step['RequiredTaskID'], step['AutoClaim'],step['DialogueGroupID']) == (60021,63301,0,3052)
line, = [x for x in source('conversation') if x['GroupID']==3052]
dialogue = exported('RecruitDialogue')[str(line['ID'])]
assert dialogue['Direction']==line['Direction']==0 and dialogue['GroupID']==3052 and line['ID']==3052001
assert dialogue['PortraitPath'].endswith(line['CharacterImg'].replace('Conversation_', 'conversation_') + '.png')
assert (project/dialogue['PortraitPath']).is_file()
text, lang = exported('CommonText'), exported('Language')
for target, ref in [('SpeakerTextID','CharacterName'),('ContentTextID','Content')]:
    assert lang[text[str(dialogue[target])]['Context']] == line[ref]
print('dialogue',guide['ActionExpression'],step['DialogueGroupID'],line['ID'])

entries, rules, areas = map(exported,['BattleEntry','FightRule','ExploreArea'])
battles = {x['ID']:x for x in source('battle')}
maps = {x['ID']:x for x in source('battlearea')}
fixed = []
for n, count in [(4,30),(5,30),(6,8)]:
    row = areas[str(n)]
    assert row['BossIDs']==maps[n]['Boss']
    assert all((project/row[key]).is_file() for key in ['MapPath','DetailScene','IconPath'])
    for i in row['BossIDs'][:count]:
        fixed.append(i)
        src, ent, rule = battles[i], entries[str(i)], rules[str(i)]
        assert ent['Mode']==0 and ent['AreaID']==n and rule['WinsNeeded']==src['PassedNeedWinTeamNum']
        assert rule['RoomPath'].endswith('/'+src['Scene']+'.prefab')
        assert [(x['Id'],x['Num']) for x in src['Reward']]==list(zip(rule['RewardItemIDs'],rule['RewardAmounts']))
assert len(fixed)==68 and '106009' not in entries
assets = read(folder/'battle/battle-assets.json')
for row in assets:
    room = project/row['room']
    assert checksum(room)==row['sha256'] and ('guid: '+row['guid']) in Path(str(room)+'.meta').read_text()
assert {x['stage'] for x in assets} == set(fixed)|set(range(204001,204006))|set(range(205001,205006))|{206001,206002,206004}
archive = read(folder/'battle/provenance.json')
assert all(checksum(project/k)==h for k,h in archive['inputs'].items())
print('rooms',len({x['room'] for x in assets}),'encounters',len(assets),'imports',len(archive['inputs']))

floors, heroes = exported('TowerFloor'), exported('TowerHero')
reference = {x['ID']:x for x in source('dungeon')}
guards = {x['ID']:x for x in source('dungeonheros')}
count = 0
for i in range(10071,10176):
    ref, row = reference[i], floors[str(i)]
    assert ref['Layer']==row['Layer']==i-10000 and ref['Heros']==row['Heros']
    assert row['PreviousID']==i-1 and row['NextID']==i+1
    assert [(x['Id'],x['Num']) for x in ref['FirstReward']]==list(zip(row['FirstItemIDs'],row['FirstAmounts']))
    assert [(x['Id'],x['Num']) for x in ref['RewardPreview']]==list(zip(row['PreviewItemIDs'],row['PreviewWeights']))
    for key in ref['Heros']:
        count+=1
        x, y = guards[key], heroes[str(key)]
        assert all(x[k]==y[k] for k in ['Hero','Lv','Star','Power'])
        assert [(a['AttributeID'],a['AttributeValue']) for a in x['Attribute']]==list(zip(y['AttributeIDs'],y['AttributeValues']))
print('tower',105,'guard rows',count)

preflight = BASE/'MW056-Preflight/20261217-103648-50be0d43'
prev = read(preflight/'source.json')['sha256']
assert prev=='caa0e63ab090dc34386acbe8817dd87c454e0b9aa91810169b2fb5f1ba33c8a9'
for line in (preflight/'transactions.jsonl').read_bytes().splitlines():
    record = json.loads(line)
    assert prev==record['parent']
    ts, v = snapshot(record)
    print(record['label'],ts[63303]['status'],v['items']['70001'],len(v['buildingUpgradeReceipts']),len(v['receipts']))
    prev = record['sha256']
path = Path(read(next((BASE/'MW056-R1Main').glob('*/source.json')))['path'])
delta = read(path.with_name('delta.json'))
assert checksum(path)==delta['sha256'] and prev==delta['parent']==checksum(Path(delta['source']))
a, b = read(Path(delta['source'])),read(path)
key = 'home.homeentity.village'
av, bv = json.loads(a.pop(key)),json.loads(b.pop(key))
assert a==b and av['items'].get('83028',0)==0 and bv['items']['83028']==3
av['items']['83028']=3
assert av==bv
print('only 83028 +3',prev,delta['sha256'])
