"""Check the bounded historical reuse set against raw transactions and frozen artifacts."""
from pathlib import Path
import csv
import json
import hashlib
from functools import lru_cache

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[1]
TOOLS = ROOT / 'tools'
OLD = TOOLS / 'mainline-chapters-27-40'
PRE = TOOLS / 'mainline-preflight-mw053'
FIXED = TOOLS / 'fixed-battle-expansion/area06-106009-106016'
LIB = ROOT / 'client/Library/GameCLI'
DATA = LIB / 'Continuous'


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read(path):
    return json.loads(path.read_bytes())


def rows(path):
    with path.open(encoding='utf-8-sig', newline='') as file:
        return list(csv.DictReader(file))


def emit(name, records):
    with (OUT / name).open('w', encoding='utf-8-sig', newline='') as file:
        output = csv.DictWriter(file, fieldnames=records[0], lineterminator='\n')
        output.writeheader()
        output.writerows(records)


rules = {
    'PassedBattleId': ('DungeonProxy.FinishGroupBattles', 'SettleFight→BattleSystem.ReportPassed',
                       '仅固定关胜利写 passedStages，首奖一次，重复 attempt 拒绝。核新 106012 首通回放与列表跳转。'),
    'AreaExploreLevelTo': ('LevelProxy.RequestAdventureRandomEventLevelUp', 'ExploreEntity.UpgradeLevel→ExploreSystem.ReportProgress',
                           '按指定地区读等级，扣当前行材料并发目标奖励。满级、余额不足、过期报价拒绝。'),
    'BuildingUpLevelTo': ('BuildingProxy.OnBuildingUpgradeFinish', 'BuildingEntity.Upgrade→HomeVillageEntity.UpgradeBuilding→VillageTaskObservations.ReportProgress',
                          '60017、60018 本段全为零秒，按目标等级逐级付费，提交后计。旧等级、重复收据拒绝，不进入定时队列。'),
    'ForgeAnyEquipment': ('ForgeProxy.ForgeEquipment', 'BlacksmithEntity.Forge→ActivateForgeTasks→VillageTaskObservations.ReportEquipment',
                          '激活前件数排除，激活后按成功件数。取消、售出、材料不足不增。历史只核实际打造，新增章内实例由隔离脚本核。'),
    'GuildLevelTo': ('PlayerProxy.RequestGuildLevelUpgrade', 'HomeVillageEntity.UpgradeSettlement→VillageTaskObservations.ReportProgress',
                     '按已达等级，前置关与金币校验，成功记录目标等级收据。旧报价、余额不足拒绝。'),
    'ClearDesignatedDungeonChapter': ('DungeonProxy.FinishDungeonBattle', 'HomeVillageEntity.FinishTower→TowerProgressFor→VillageTaskObservations.ReportProgress',
                                      '按 victories 指定层，挑战不扣钥匙。SweepTower 每次扣 70047×1，不增胜层。取消、失败、零余额见 tools/tower-system/ROUNDS.md。'),
    'ManorGatherResourceTimes': ('ManorProxy.RequestCarryResource', 'HomeVillageEntity.DeliverManor→RecordManorGather→RecordManorTask→ManorProgressFor',
                                 '原领取通知 OnManorAddItemNotice。(-1,0) 激活后本人采集到账逐点计，派工、抢夺、同点多工及重复观察不增。64220 仅同机制加隔离。'),
    'CumulativeAdventureSelectArea': ('LevelProxy.RequestAdventureSelectArea', 'ExploreEntity.TrySelectArea→ExploreSystem.ReportProgress',
                                      '已选过的地区按 areaSelections，锁定、取消、重复选当前区不增。切换后转场，尾键沿 MW-076 DEFERRED。')
}

current = read(PRE / 'R3.json')['files']
changes = []
for key, old in current.items():
    if key.startswith('client/Assets/Scripts/Systems/') and key.endswith('.cs'):
        if sha(ROOT / key) != old:
            changes.append(key)
assert not changes, changes
assert sha(ROOT / 'client/Assets/Scripts/Systems/Blacksmith/BlacksmithEntity.cs') == read(
    TOOLS / 'forge-task-verification/R1.json')[0]['Hash'].lower()
scope = [row for row in rows(PRE / 'chapter-041-114.csv') if 41 <= int(row['chapter']) <= 113]
assert {x['condition'] for x in scope} == set(rules)
consumers = []
for kind, (original, target, limit) in rules.items():
    name, method = original.split('.')
    path = ROOT / 'research/code-study/managed/decompiled/HotUpdate/Zombie' / (name+'.cs')
    assert method + '(' in path.read_text(encoding='utf-8-sig')
    matches = [x for x in scope if x['condition'] == kind]
    consumers.append(dict(condition=kind, count=len(matches), shape='|'.join(sorted({x['shape'] for x in matches})),
                          first=matches[0]['task_id'], last=matches[-1]['task_id'], original=original,
                          original_sha256=sha(path), consumer=target, basis=matches[0]['basis'],
                          restore=matches[0]['restore'], difference_and_limit=limit,
                          unchanged_since='tools/mainline-preflight-mw053/R3.json#client/Assets/Scripts/Systems/*.cs'))
emit('consumers.csv', consumers)

files = {row['relativePath']:row['sha256'] for row in rows(OLD/'evidence/cli.csv')}
events = {(row['case'],int(row['index'])):row['sha256'] for row in rows(OLD/'evidence/events.csv')}
old_claim = {int(x['task']):x for x in rows(OLD/'evidence/delivery.csv')}
history = []
clips = {}


@lru_cache(None)
def video(path, n):
    record = read(path / 'recordings-000001/video-index.json')['clips'][n-1]
    mp4 = Path(record['video'])
    assert mp4.is_relative_to(path) and mp4.parent.parent.name == f'clip-{n:06}'
    assert sha(mp4) == record['sha256'] and sha(mp4.with_name('video-timestamps.tsv')) == record['ptsSha256']
    clips[(path.name,n)] = record['sha256']
    return f"{n}:{record['sha256']}"


def difference(a,b):
    return {int(k):b['items'].get(k,0)-a['items'].get(k,0) for k in set(a['items']) | set(b['items'])
            if b['items'].get(k,0) != a['items'].get(k,0)}


def verify(case_id, start, end, clip_ids, pts, notes):
    row = old_claim.get(case_id)
    if row:
        key = row['case']
        run = row['run']
        kind = row['condition']
        candidate = OLD / 'candidates' / ('R1.json' if key.endswith('Continue') else 'R3.json')
        media = OLD / 'independent/media' / ('R1-sample.md' if key.endswith('Continue') else 'R3.md')
        final = int(row['claimed'])
    elif case_id == 106012:
        key,run,kind = 'DFIX-R2','20261218-022305-3140aa53','PassedBattleId'
        candidate, media, final = FIXED/'R2.json', FIXED/'REVIEW.md', end
    else:
        assert case_id == 'forge'
        key,run,kind = 'MW051-R1','20261218-014649-be9d4171','ForgeAnyEquipment'
        candidate = TOOLS / 'forge-task-verification/R1.json'
        media, final = candidate.with_name('REVIEW.md'), end
    folder = DATA / key / run
    hashes, state, tasks = {}, {}, {}
    for n in range(start,final+1):
        file = folder/'checkpoints'/f'{n:05}.json'
        hashes[n] = sha(file)
        if row:
            assert hashes[n] == events[key,n]
        raw = read(file)
        state[n] = json.loads(raw['home.homeentity.village'])
        tasks[n] = {x['id']:x for x in json.loads(raw['task.taskcollectionentity.chapterid'])['tasks']}
    a,b = state[start],state[end]
    restored = read(folder/'restoration.json')
    assert restored['exactTyped'] and restored['exactNamespace'] and not restored['backupActive']
    for name in ['actions.jsonl','restoration.json']:
        path = folder/name
        if row:
            assert sha(path) == files[path.relative_to(LIB).as_posix()]
    payment = ''
    if row:
        assert hashes[end] == row['before_sha256'] and hashes[final] == row['after_sha256']
        assert tasks[end][case_id]['progress'] == int(row['target']) and tasks[end][case_id]['status'] == 1
        assert tasks[final][case_id]['status'] == 2 and case_id not in b['receipts']
        assert sorted(state[final]['receipts']) == sorted(b['receipts']+[case_id])
        grant = int(row['rewards'].split('x')[1])
        assert difference(b,state[final]) == {70001:grant}
        payment = row['reward']
    if kind == 'PassedBattleId':
        stage = 106012 if not row else int(row['p1'])
        report = b['lastFight']
        assert report['won'] and report['stageId'] == stage
        assert set(b['passedStages']) - set(a['passedStages']) == {stage}
        assert set(b['fightReceipts']) - set(a['fightReceipts']) == {report['attemptId']}
        assert difference(a,b) == {70047:2,70008:100,83101:1}
        notes += ' ' + report['attemptId']
    elif kind == 'AreaExploreLevelTo':
        assert (a['explore']['areaLevels']['6'],b['explore']['areaLevels']['6']) == (52,53)
        assert difference(a,b) == {83101:-1,70008:50}
    elif kind == 'BuildingUpLevelTo':
        building = row['p1']
        assert (a['buildings'][building],b['buildings'][building]) == (41,51)
        assert len(set(b['buildingUpgradeReceipts'])-set(a['buildingUpgradeReceipts'])) == 10
        assert difference(a,b) == {70001:-96310}
    elif kind == 'ClearDesignatedDungeonChapter':
        assert b['tower']['victories']['10175'] == 'tower:150' and '10175' not in a['tower']['victories']
        assert a['tower']['sweeps']==b['tower']['sweeps'] and difference(a,b) == {70008:10}
    elif kind == 'ManorGatherResourceTimes':
        assert b['manor']['gathered'] - a['manor']['gathered'] == 5
        for count,num in enumerate([33,36,39,43,46],1):
            saved = state[num]['manor']
            grant, = saved['grants']
            assert saved['activeCounts']['63821'] == count
            assert difference(state[num-1],state[num]) == {grant['itemId']:grant['amount']}
            assert tasks[num-1][63821]['progress'] == count-1 and tasks[num][63821]['progress'] == count
            assert tasks[num+1][63821]['progress'] == count
    elif kind == 'GuildLevelTo':
        assert b['settlementLevel'] == 16 and difference(a,b) == {70001:-70000}
        assert set(b['settlementUpgradeReceipts']) - set(a['settlementUpgradeReceipts']) == {16}
    elif kind == 'CumulativeAdventureSelectArea':
        assert (a['explore']['currentAreaId'],b['explore']['currentAreaId']) == (5,6)
        assert '6' not in a['explore']['areaSelections'] and b['explore']['areaSelections']['6'] == 1
    else:
        assert difference(a,state[2]) == {70001:-67,76001:-12,76002:-5}
        assert difference(state[5],state[6]) == {70001:-201,76001:-36,76003:-15}
        assert [sum(state[n]['blacksmith']['forged'].values()) for n in range(1,10)] == [121]+[122]*4+[125]*4
        assert state[2]['blacksmith']==state[4]['blacksmith']==state[5]['blacksmith']
        assert state[6]['blacksmith']==state[9]['blacksmith']
    history.append(dict(condition=kind, case=case_id, input='历史辅助，分档，未推定前置自然取得',
                        path=folder.relative_to(ROOT).as_posix(), candidate=candidate.relative_to(ROOT).as_posix(),
                        candidate_sha256=sha(candidate), checkpoints=f'{start:05}→{end:05}→{final:05}' if row else f'{start:05}→{end:05}',
                        first_sha256=hashes[start], before_claim_sha256=hashes[end], final_sha256=hashes[final],
                        event=notes, inventory_delta=json.dumps(difference(a,b)), reward=payment,
                        actions_sha256=sha(folder/'actions.jsonl'), restoration_sha256=sha(folder/'restoration.json'),
                        media_review=media.relative_to(ROOT).as_posix(), clip_pts=pts,
                        clip_sha256='|'.join(video(folder,n) for n in clip_ids),
                        applicability='复用交易与观察。TaskEntity 新过滤仅助威/招募/PVP，采集短路保持，TaskSystem 奖励预热与圣印定位不改收据。新章节显示及手领另核。' if row else '复用真实玩法结果。新章节观察另核，不计作新增章内领取。'))

verify(63824,54,55,[4],'4/54.669–97.862','106008 三路首通')
verify(106012,11,13,[4],'4/62.460–116.221','106012 三路首通')
verify(63825,56,57,[4],'4/102.526–115.705','地区6等级2→3')
verify(63819,5,16,[1],'1/50.700–81.100','旅店41→51，十张升级收据')
verify(63820,18,29,[1],'1/87.900–116.100','医院41→51，十张升级收据')
verify('forge',1,9,[1,2,3],'1/25.600–29.800；2/11.500–18.658；3/12.300','单件、取消、批三，forged 121→122→125，分段重启')
verify(63806,82,83,[4],'4/96.600–101.200','村庄16，另见 MW056 独立 R5 首屏修复')
verify(63818,1,3,[1],'1/10.900–41.300','175胜，tower:150，扫荡与钥匙未变')
verify(63821,31,47,[1,2,3],'1/121.900–180.100；2/0.300–181.839；3/74.400–162.700','逐笔33/36/39/43/46到账，派工与确认不增')
verify(63817,35,36,[3],'3/126.746–136.500','换区5→6，6区计数首次为1')
assert set(x['condition'] for x in history) == set(rules)
emit('evidence-reuse.csv', history)
print(f'{len(consumers)} consumers, {len(history)} historical samples, {len(clips)} unique clips verified')
