"""Run from Miniwow root with the protected historical route and local recording guard."""
import json, sys, time
from pathlib import Path
from collections import Counter
tools = Path(__file__).resolve().parents[2]
sys.path.insert(0,str(tools/'mainline-chapters-27-40/route'))
from reopen056 import terminal, Continuation, r, BACKUP
from late import balance
from route056 import idle

class Batch(Continuation):
    budget=2400
    branch='fixed'

    def stage_list(self):
        self.pointer('OpenClick',owner='UIHomeEntry',identity=401)
        self.pointer('StageClick',owner='UIBattleEntry')
        self.pointer('StageBackClick',owner='UIBattleEntry',click=False)
        self.note('boss-list',r.page(self))

    def fight(self,stage,normal):
        before=self.previous[1]
        assert stage-1 in before['passedStages']
        if any(before['healthPoints'][str(a['ownedHeroId'])]<=0 for a in before['deployment']['slots']):
            self.redeploy()
            before=self.previous[1]
        with self.video('fixed-'+str(stage)):
            self.stage_list()
            self.pointer('SelectClick',owner='UIBattleStage',identity=stage,scroll=True)
            time.sleep(1.2)
            self.pointer('GatherClick',owner='UIBattleEntry')
            gathering=self.note('gather',self.wait(lambda:s if (b:=(s:=self.route()).get('departure'))
                and b['interactable'] and b['hitOwnsCenter'] else None,'fixed gathering',120))
            attempt=gathering['attemptId']
            assert gathering['stageId']==stage and attempt and attempt not in before['fightReceipts']
            assert self.parsed('ClickDeparture')['accepted']
            self.battle_wait(lambda:self.route()['ready'],'battle playback',100)
            if not normal:
                self.hit('ContinueClick')
            self.note('playing',self.route())
            self.battle_wait(lambda:(b:=self.parsed('HeroBattleReturn',False)) and b['active']
                and b['interactable'] and b['hitOwnsCenter'],'settlement return',540)
            self.note('fixed-settlement',self.route())
            _,paid=self.mark('visible-'+str(stage))
            time.sleep(1.3)
            assert self.parsed('HeroBattleReturn',True)['accepted']
            self.wait(lambda:not self.route()['active'],'fight unloaded',80)
            self.home()
            _,after=self.mark('settled-'+str(stage))
            report=after['lastFight']
            assert report['attemptId']==attempt and report['stageId']==stage
            assert paid['lastFight']==report and paid['fightReceipts']==after['fightReceipts']
            assert after['fightReceipts'].count(attempt)==1
            assert before['receipts']==after['receipts']
            if stage in before['passedStages']:
                assert not report['grantedRewards'] and set(before['passedStages'])==set(after['passedStages'])
                for item in (70047,70008,83101):
                    assert balance(paid,item)==balance(after,item)==balance(before,item)
                return report['won']
            if not report['won']:
                assert stage not in after['passedStages'] and not report['grantedRewards']
                return False
            assert report['wins']==3 and set(after['passedStages'])==set(before['passedStages'])|{stage}
            rewards={x['itemId']:x['amount'] for x in report['grantedRewards']}
            assert rewards=={a['Id']:a['Num'] for a in original[stage]['Reward']}
            for item,amount in rewards.items():
                assert balance(paid,item)==balance(after,item)==balance(before,item)+amount
            self.note('confirmed-clear',dict(stage=stage,attemptId=attempt,rewards=rewards))
            return True

    def layout(self):
        with self.video('sizes',True):
            try:
                self.stage_list()
                for height,safe in ((1920,False),(2160,False),(2340,False),(2400,False),(2400,True)):
                    self.call('MiniwowHomeProbe','SetResolution',1080,height)
                    self.wait(lambda:r.page(self)['height']==height,'resolution',15)
                    self.note('safe',json.loads(self.call('EquipmentReviewObserver','ApplySafeArea',safe)))
                    time.sleep(.65)
                    self.picture('boss-'+str(height)+str(safe))
                    if height in (1920,2400):
                        self.pointer('StageBackClick',owner='UIBattleEntry')
                        self.pointer('StageClick',owner='UIBattleEntry')
                self.pointer('StageBackClick',owner='UIBattleEntry')
                self.pointer('CloseClick',owner='UIBattleEntry')
            finally:
                self.call('EquipmentReviewObserver','ApplySafeArea',False)
                self.call('MiniwowHomeProbe','SetResolution',1080,1920)
            self.home()

    def small_team(self):
        with self.video('manual-deployment'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=402)
            self.pointer('DeployClick')
            self.pointer('CloseClick',owner='UIBattleDeployment',click=False)
            slots=self.previous[1]['deployment']['slots']
            keep={149,153,152}
            assert keep<={x['ownedHeroId'] for x in slots}
            for x in reversed(slots):
                hero=x['ownedHeroId']
                if hero not in keep:
                    assert self.parsed('ClickDeploymentRemove',hero)['pointer']['accepted']
            self.note('small-party',self.parsed('Deployment'))
            self.pointer('CloseClick',owner='UIBattleDeployment')
            if self.shown('UIHero'):
                self.button('CloseClick')
            self.home()
            _,v=self.mark('manual')
            assert {x['ownedHeroId'] for x in v['deployment']['slots']}==keep

    def final_checks(self):
        before=self.previous[1]
        self.layout()
        with self.video('preview-review'):
            self.stage_list()
            for index,stage in enumerate((106016,106015,106014,106013,106012,106011,106010,106009,106012,106016)):
                self.pointer('SelectClick',owner='UIBattleStage',identity=stage,scroll=True)
                time.sleep(1.1)
                self.pointer('GatherClick',owner='UIBattleEntry',click=False)
                self.picture(f'preview-{index}-{stage}')
            self.pointer('StageBackClick',owner='UIBattleEntry')
            self.pointer('CloseClick',owner='UIBattleEntry')
            self.home()
            _,v=self.mark('previews')
            for k in ('receipts','fightReceipts','passedStages'):
                assert before[k]==v[k]
        with self.video('single-healer'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=402)
            self.pointer('DeployClick')
            self.pointer('CloseClick',owner='UIBattleDeployment',click=False)
            assert self.parsed('ClickDeploymentRemove',149)['pointer']['accepted']
            self.pointer('HealerClick',owner='UIBattleDeployment')
            time.sleep(.8)
            obs=self.note('healers',self.parsed('Deployment'))
            for chosen in (176,141,143):
                if any(c['heroId']==chosen and c['indexOwnsIdentity'] and c['button']['hitOwnsCenter']
                       for c in obs['visibleCards']):
                    if self.parsed('ClickDeploymentHero',chosen)['pointer']['accepted']:
                        break
            time.sleep(.5)
            self.note('replacement',self.parsed('Deployment'))
            self.pointer('CloseClick',owner='UIBattleDeployment')
            if self.shown('UIHero'):
                self.button('CloseClick')
            self.home()
            _,v=self.mark('manual')
        if {x['lane'] for x in v['deployment']['slots']}!={1,2,3}:
            self.redeploy()
        if not self.fight(106016,False):
            self.redeploy()
            assert self.fight(106016,False)
        idle(self.previous[1])

    def independent(self):
        self.home()
        if label=='R3':
            return self.final_checks()
        with self.video('roster'):
            api=self.note('int64',self.parsed('EquipmentContracts',str(2**53+1)))
            assert api['listing']['item']['id']==2**53+1
            self.note('deployment',self.parsed('Deployment'))
        if not preflight or label=='PreUI':
            self.layout()
        if label=='PreUI':
            self.small_team()
            self.redeploy()
            return
        for stage in range(106009,106010 if preflight else 106017):
            if stage in (106011,106013,106015,106016):
                self.media.roll('returned-home')
            if stage==106016:
                self.small_team()
            if not self.fight(stage,not preflight and stage in (106009,106012,106016)):
                self.redeploy()
                assert self.fight(stage,False)
        before=self.previous[1]
        self.restart()
        after=self.previous[1]
        for key in ('lastFight','fightReceipts','passedStages','receipts'):
            assert before[key]==after[key],key
        for item in (70047,70008,83101):
            assert balance(before,item)==balance(after,item)
        with self.video('restored-map'):
            self.stage_list()
            self.pointer('StageBackClick',owner='UIBattleEntry')
            self.pointer('CloseClick',owner='UIBattleEntry')
            self.home()
            idle(self.mark('restored-map')[1])

if __name__=='__main__':
    original={x['ID']:x for x in r.read(tools.parent/'research/config-study/tables/tbbattle.json')}
    source,sha=terminal()
    assert __debug__ and not BACKUP.exists()
    if len(sys.argv)==1:
        print(sha)
        sys.exit()
    assert sys.argv[1]=='--execute'
    label=sys.argv[2]
    preflight=label.startswith('Pre')
    case='DFIX-'+label
    assert label.isalnum() and not (r.ROOT/case).exists()
    if label=='R3':
        run=r.ROOT/'DFIX-R2/20261218-022305-3140aa53'
        source=run/'checkpoints/00029.json'
        sha='767d4026a0ed5e8e5c8dbe17c9773984ff9aee790adbe1ef85ff0b72a4534cf1'
        assert r.digest(source)==sha and r.read(run/'restoration.json')['exactNamespace']
        idle(r.roundtrip(r.read(source))[1])
    r.execute(Batch,case,'DFIXDNew' if label=='R3' else 'DFIXCNew',source,sha)
