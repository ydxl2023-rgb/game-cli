"""D-FIX 174. Default only inspects local evidence. Never runs or drives Unity without --execute."""
import argparse
import ctypes
from datetime import datetime, timezone, timedelta
from collections import Counter
from pathlib import Path
import importlib.util
import json
import re
import shutil
import subprocess
import time

here = Path(__file__).resolve().parent
previous = here.parent / 'area06-106009-106016/live.py'
spec = importlib.util.spec_from_file_location('first_fixed', previous)
first = importlib.util.module_from_spec(spec)
spec.loader.exec_module(first)
r, idle, balance = first.r, first.idle, first.balance
import preflight_chain as pc
import protect_current_user as guard

if not __debug__:
    raise RuntimeError('Assertions must be enabled')
tables = pc.ROOT / 'research/config-study/tables'
original = {b['ID']: b for b in r.read(tables/'tbbattle.json')}
areas = {a['ID']: a for a in r.read(tables/'tbbattlearea.json')}
official = r.config('ExploreArea')
stages = {i: areas[i]['Boss'] for i in range(6, 11)}
stages[6] = stages[6][stages[6].index(106016)+1:]
order = sum(stages.values(), [])
assert len(set(order)) == len(order) == 174 and list(map(len, stages.values())) == [14,40,40,40,40]
predecessor = dict(zip(order, [106016]+order[:-1], strict=True))
wallet = [70047, 70008, *range(83101,83106)]
zone = timezone(timedelta(hours=r.config('ExploreHornSetting')['1']['ResetUtcOffsetHours']))
cache = pc.LEGACY/'cache'
prefix = 'DFIX174-'

def dates(v):
    start = datetime.min.replace(tzinfo=timezone.utc) + timedelta(microseconds=v['explore']['createdDayTicks']//10)
    return {i: start.astimezone(zone) + timedelta(days=official[str(i)]['RequiredServerDay']-1)
            for i in range(6,12)}

def check_config():
    for i in range(6,12):
        src, dst = areas[i], official[str(i)]
        conditions = {x['Type']['name']: x['Value'] for x in src['UnlockNeedCondition']}
        assert src['Boss'] == dst['BossIDs']
        assert dst['RequiredBossIDs'] == [conditions['PassedBoss']] == [areas[i-1]['Boss'][-1]]
        assert conditions['ServerDay'] == dst['RequiredServerDay']
    entries, rules = r.config('BattleEntry'), r.config('FightRule')
    fixed = [b['ID'] for b in entries.values() if b['Mode']==0]
    lanes = Counter(x['StageID'] for x in r.config('FightLane').values())
    missing = [s for s in order if s not in fixed]
    for s in order:
        if s in missing:
            continue
        src, dst, rule = original[s], entries[str(s)], rules[str(s)]
        assert dst['AreaID']==src['AreaId'] and dst['RecommendPower']==src['RecommendPower'], s
        assert lanes[s]==3 and rule['WinsNeeded']==src['PassedNeedWinTeamNum'], s
        assert Path(rule['RoomPath']).stem == src['Scene'], s
        assert dict(zip(rule['RewardItemIDs'],rule['RewardAmounts'],strict=True)) == rewards(s), s
    if not missing:
        assert fixed[fixed.index(106016)+1:]==order
    print('available',174-len(missing),'of',len(order),'maps',dict(Counter(original[s]['Scene'] for s in order)))
    return not missing

def rewards(stage):
    return {x['Id']:x['Num'] for x in original[stage]['Reward']}

def restored(folder):
    end = r.read(folder/'restoration.json')
    assert end['exactTyped'] and end['exactNamespace'] and not end['backupActive']
    assert not end['errors'] and not end['recordingPids']
    assert not any(end['editor'][k] for k in ('isPlaying','isPaused','isPlayingOrWillChangePlaymode'))

def safety():
    assert not first.BACKUP.exists()
    query = """$ErrorActionPreference='Stop'
$workers = Get-CimInstance Win32_Process -Filter "Name='ffmpeg.exe' OR Name='python.exe'" |
    Where-Object {($_.CommandLine -like '*gdigrab*' -or $_.CommandLine -like '*--capture-worker*') -and $_.CommandLine -like '*miniwow*'}
if ($workers) {throw 'Review existing Miniwow capture before starting a session'}"""
    subprocess.run(['pwsh.exe','-NoProfile','-Command',query],check=True)
    native = guard.namespace()
    assert native==guard.namespace(), 'User state changed during read'
    _,actual = r.roundtrip(guard.typed_native(native))
    print('current persisted archive day', (dates(actual)[6]-timedelta(days=official['6']['RequiredServerDay']-1)).date(),
          'last fixed',max(actual['passedStages'],default=0),'existing paid pending',bool(r.paid(actual)),
          'free GiB',round(shutil.disk_usage(r.ROOT).free/1024**3,2),flush=True)

def historical():
    source,_ = first.terminal()
    for name, sha in (
        ('DFIX-R2/20261218-022305-3140aa53','767d4026a0ed5e8e5c8dbe17c9773984ff9aee790adbe1ef85ff0b72a4534cf1'),
        ('DFIX-R3/20261218-023713-fe99c62d','d3c913347460b10c1c33f401f21733a595a1bfd2a536ee48b44ce4a54c52eadd')):
        folder = r.ROOT/name
        restored(folder)
        source = r.links(folder, source)[-1]
        assert r.digest(source)==sha
        t,v = r.roundtrip(r.read(source))
        idle(v)
        f = v['lastFight']
        assert t['chapterId']==40 and len(v['receipts'])==326 and 60101 in v['receipts']
        assert f['stageId']==106016 and f['won'] and f['attemptId'] in v['fightReceipts']
        assert 106016 in v['passedStages'] and not set(order).intersection(v['passedStages'])
    return source

def continuation(formal):
    source = historical()
    if formal:
        sessions = sorted(r.ROOT.glob(prefix+'R*/*'),key=lambda p:p.name)
        for folder in sessions:
            restored(folder)
            checkpoints = r.links(folder, source)
            assert checkpoints, 'Inspect interrupted session before attempting further input'
            source = checkpoints[-1]
            if (folder/'failure.json').exists():
                rows = [json.loads(s) for s in (folder/'transactions.jsonl').read_bytes().splitlines()]
                assert rows[-1]['label']=='interrupted', 'Missing terminal observation'
                assert len(rows)>1 and rows[-1]['sha256']==rows[-2]['sha256'], 'Review changed interruption'
    t,v = r.roundtrip(r.read(source))
    idle(v)
    cleared = [s for s in order if s in v['passedStages']]
    assert t['chapterId']==40 and len(v['receipts'])==326 and cleared==order[:len(cleared)]
    f = v['lastFight']
    assert f['attemptId'] in v['fightReceipts'] and f['stageId'] in [106016]+order
    slots = v['deployment']['slots']
    print('input',r.digest(source),'verified clears',len(cleared),'current area',v['explore']['currentAreaId'],
          'deployed',len(slots),'healthy',sum(v['healthPoints'][str(m['ownedHeroId'])]>0 for m in slots),
          'earliest dates', {i:d.isoformat() for i,d in dates(v).items()},flush=True)
    return source,v

def build(label):
    # Recompile the existing code against the final Unity assemblies, as in hero_route.build.
    assert label.isalnum() and label.startswith('DF174')
    folder = cache/(label+'-route')
    old = cache/'DFIXDNew-route'
    review = r.read(old/'review.json')
    for name,h in review['sources'].items():
        assert r.digest(pc.ROOT/name)==h, name
    dll = folder/'HeroReview.dll'
    cmd = [('/out:'+str(dll)) if x.startswith('/out:') else x for x in r.read(old/'compile.json')['command']]
    assert cmd.count('/out:'+str(dll))==1
    folder.mkdir()
    subprocess.run(cmd,cwd=pc.ROOT,check=True)
    r.publish(folder/'review.json',dict(dll=str(dll),sha256=r.digest(dll),
        sources={a:r.digest(pc.ROOT/a) for a in cmd if a.endswith('.cs')},
        references={a[11:]:r.digest(pc.ROOT/a[11:]) for a in cmd if a.startswith('/reference:')}))
    print('observer',label,r.digest(dll))

def ledger(stage,before,paid,after):
    f = after['lastFight']
    attempt = f['attemptId']
    assert f['stageId']==stage and before['receipts']==paid['receipts']==after['receipts']
    assert paid['lastFight']==f and paid['fightReceipts']==after['fightReceipts']
    assert after['fightReceipts'].count(attempt)==1 and attempt not in before['fightReceipts']
    assert set(after['fightReceipts'])==set(before['fightReceipts'])|{attempt}
    lanes = {x['number']:x['won'] for x in f['formation']}
    assert set(lanes)=={1,2,3} and sum(lanes.values())==f['wins']
    assert f['won']==(f['wins']>=original[stage]['PassedNeedWinTeamNum'])
    expected = rewards(stage) if f['won'] and stage not in before['passedStages'] else {}
    assert set(after['passedStages'])==set(paid['passedStages'])==set(before['passedStages'])|({stage} if f['won'] else set())
    for key,definition in [('firstClearRewards',rewards(stage)),('grantedRewards',expected)]:
        assert sorted((x['itemId'],x['amount']) for x in f[key])==sorted(definition.items())
    for k in wallet:
        assert balance(before,k)+expected.get(k,0)==balance(paid,k)==balance(after,k), (stage,k)
    return dict(stage=stage,previous=predecessor[stage],lanes=lanes,won=f['won'],granted=expected,
                after={i:balance(after,i) for i in wallet},receiptCount=1,unlocked=after['explore']['unlockedAreas'])

# Representative limit approved during R1. Always leave by normal cleanup after return.
sample_limit=20

class Batch(first.Batch):
    budget = 36000

    def room_budget(self):
        self.media.check()
        assert shutil.disk_usage(r.ROOT).free>3*1024**3
        if time.monotonic()-self.media.active[2]['monotonic']>=70:
            self.media.roll('returned-home')

    def challenge(self,s):
        self.room_budget()
        before = self.previous[1]
        assert predecessor[s] in before['passedStages'] and s not in before['passedStages']
        assert before['explore']['currentAreaId']==original[s]['AreaId']
        assert original[s]['AreaId'] in before['explore']['unlockedAreas']
        if not before['deployment']['slots'] or any(before['healthPoints'][str(x['ownedHeroId'])]<=0 for x in before['deployment']['slots']):
            self.redeploy()
        with self.video('fixed-'+str(s)):
            self.stage_list()
            self.pointer('SelectClick',owner='UIBattleStage',identity=s,scroll=True)
            self.pointer('GatherClick',owner='UIBattleEntry',click=False)
            time.sleep(.7)
            self.media.event('preview',stage=s)
            self.pointer('GatherClick',owner='UIBattleEntry')
            view=self.note('gather',self.wait(lambda:state if (b:=(state:=self.route()).get('departure'))
                and b['interactable'] and b['hitOwnsCenter'] else None,'fixed gathering',120))
            attempt=view['attemptId']
            assert view['stageId']==s and attempt and attempt not in before['fightReceipts']
            assert self.parsed('ClickDeparture')['accepted']
            departure = self.previous[1]
            self.media.event('departure',stage=s,attemptId=attempt)
            self.battle_wait(lambda:self.route()['ready'],'battle playback',100)
            self.hit('ContinueClick')
            playing=self.note('playing',self.route())
            assert playing['stageId']==s and playing['attemptId']==attempt
            assert playing['rooms']==[original[s]['Scene']+'(Clone)']*3
            self.battle_wait(lambda:(b:=self.parsed('HeroBattleReturn',False)) and b['active']
                and b['interactable'] and b['hitOwnsCenter'],'settlement return',540)
            self.note('fixed-settlement',self.route())
            _,paid=self.mark('visible-'+str(s))
            time.sleep(1)
            assert self.parsed('HeroBattleReturn',True)['accepted']
            self.wait(lambda:not self.route()['active'],'fight unloaded',80)
            self.home()
            _,after=self.mark('settled-'+str(s))
            assert after['lastFight']['attemptId']==attempt
            self.media.event('returned',stage=s,attemptId=attempt)
            record=ledger(s,departure,paid,after)
            self.journal('fixed',**record,checkpoint=self.serial)
            idle(after)
            return record['won']

    def reopen(self):
        before=self.previous[1]
        self.restart()
        after=self.previous[1]
        for key in ('lastFight','fightReceipts','passedStages','receipts'):
            assert before[key]==after[key],key
        for k in wallet:
            assert balance(before,k)==balance(after,k)
        assert before['explore']['currentAreaId']==after['explore']['currentAreaId']
        with self.video('restored-map'):
            self.stage_list()
            self.pointer('StageBackClick',owner='UIBattleEntry')
            self.pointer('CloseClick',owner='UIBattleEntry')
            self.home()
            idle(self.mark('restored-map')[1])

    def independent(self):
        self.home()
        idle(self.previous[1])
        with self.video('roster'):
            api=self.note('int64',self.parsed('EquipmentContracts',str(2**53+1)))
            assert api['listing']['item']['id']==2**53+1
            self.note('deployment',self.parsed('Deployment'))
        for i,ids in stages.items():
            before=self.previous[1]
            remaining=[s for s in ids if s not in before['passedStages']]
            if not remaining:
                continue
            if dates(before)[i]>datetime.now(zone):
                self.journal('gates',area=i,reason='date',earliest=dates(before)[i].isoformat())
                break
            assert predecessor[remaining[0]] in before['passedStages']
            assert i in before['explore']['unlockedAreas'],('area not unlocked',i)
            self.room_budget()
            if before['explore']['currentAreaId']!=i:
                self.set_area(i)
                _,arrived=self.mark('selected-area-'+str(i))
                assert arrived['explore']['currentAreaId']==i
                assert arrived['explore']['areaSelections'][str(i)]==before['explore']['areaSelections'].get(str(i),0)+1
            if self.preflight or remaining[0]==ids[0]:
                with self.video('list-extremes'):
                    self.stage_list()
                    for s in (ids[-1],areas[i]['Boss'][0],remaining[0]):
                        self.pointer('SelectClick',owner='UIBattleStage',identity=s,click=False,scroll=True)
                    self.pointer('StageBackClick',owner='UIBattleEntry')
                    self.pointer('CloseClick',owner='UIBattleEntry')
                    self.home()
            for s in remaining:
                if not self.challenge(s):
                    self.redeploy()
                    if not self.challenge(s):
                        raise RuntimeError(('defeat after redeployment',s))
                if self.preflight:
                    self.media.roll('returned-home')
                    self.reopen()
                    return
                if len(set(order).intersection(self.previous[1]['passedStages']))>=sample_limit:
                    return
            self.reopen()

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--build')
    parser.add_argument('--execute',metavar='SESSION')
    parser.add_argument('--observer')
    args=parser.parse_args()
    if args.build:
        assert not args.execute
        return build(args.build)
    safety()
    available=check_config()
    formal=not (args.execute or '').startswith('Pre')
    source,v=continuation(formal)
    if not args.execute:
        return
    assert available and re.fullmatch(r'Pre[0-9]+|R[123][A-Z]?',args.execute)
    assert args.observer and re.fullmatch(r'DF174[A-Za-z0-9]+',args.observer)
    case=prefix+args.execute
    assert not (r.ROOT/case).exists() and not first.BACKUP.exists()
    assert not formal or len(set(order).intersection(v['passedStages']))<sample_limit
    next_stage=next(s for s in order if s not in v['passedStages'])
    assert dates(v)[original[next_stage]['AreaId']]<=datetime.now(zone)
    assert shutil.disk_usage(r.ROOT).free>3*1024**3
    Batch.preflight=not formal
    state=ctypes.windll.kernel32.SetThreadExecutionState
    try:
        state(0x80000003)
        r.execute(Batch,case,args.observer,source,r.digest(source))
        folder,=(r.ROOT/case).iterdir()
        restored(folder)
        safety()
        assert not first.BACKUP.exists() and not r.read(folder/'final-console.json')['totalCount']
    finally:
        state(0x80000000)

if __name__=='__main__':
    main()

