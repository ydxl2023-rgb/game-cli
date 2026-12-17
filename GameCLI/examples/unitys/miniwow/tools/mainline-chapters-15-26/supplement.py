"""MW-055 supplemental isolated UI evidence. Never merge these branches."""
import ctypes
import json
import sys
import time
import traceback
from route055 import Mainline, BASE, config, current, digest, execute, read, roundtrip
from preflight_chain import BACKUP
from run076 import page

cases={62202:(9,40),62608:(9,210),61712:(4,26),137:(7,1),
       61912:(5,72),62001:(5,80),62006:(6,33),62102:(6,61)}
root=BASE/'Continuous'

def source(i):
    rnd,n=cases[i]
    p,=(root/f'MW055-R{rnd}').glob(f'*/checkpoints/{n:05}.json')
    folder=p.parents[1]
    restore=read(folder/'restoration.json')
    assert restore['exactTyped'] and restore['exactNamespace']
    sha=digest(p)
    log=[json.loads(s) for s in (folder/'transactions.jsonl').read_bytes().splitlines()]
    assert any(x['sha256']==sha and x['path']==str(p) for x in log)
    t,v=roundtrip(read(p))
    if i==137:
        assert v['recruit']['pendingCall']==137 and v['recruit']['pendingCallReceipt']
    else:
        assert current(t,i)['status']==int(i not in (61712,62202,62608)) and i not in v['receipts']
    return p,sha

class Supplemental(Mainline):
    def restore_draw(self):
        click=self.heroes.click
        def capture(owner,name,*args,**kw):
            result=click(owner,name,*args,**kw)
            if name=='ResultCloseClick':
                time.sleep(1.3)
                self.picture('probabilities')
            return result
        self.heroes.click=capture
        super().restore_draw()

    def representative(self):
        self.misses=0
        i=self.subject
        self.current_case=self.group='supplement-'+str(i)
        start,original=self.previous
        self.enter(self.arguments.source)
        if i==137:
            assert self.previous[1]['receipts']==original['receipts']
            return
        t,v=self.previous
        if i not in (62202,62608,61712):
            self.collect(i)
            assert self.previous[1]['receipts']==v['receipts']+[i]
            return
        with self.video(str(i)):
            self.jump(i)
            if i==62202:
                for step in range(1031001,1031006):
                    name=config('TaskGuide')[str(step)]['ActionExpression'].split('"')[1]
                    self.pointer(name,click=False,timeout=12)
                    self.note('guide-'+str(step),page(self))
                    self.picture('guide-'+str(step))
                    self.hit(name)
                time.sleep(.75)
                self.picture('seal')
                self.pointer('BackClick',owner='UIStatue')
            elif i==62608:
                for key in ('Main/MainPage/ExploreBtn','Level/ExploreMapPage/SwitchMapBtn',
                            'Level/ExploreBigMapPage/3'):
                    self.hit(key)
                self.wait(lambda:current(self.progress(),i)['status']=='Completed','area 3',30)
                self.picture('swamp')
                self.pointer('CloseClick',owner='UIBattleEntry')
            else:
                bosses=config('ExploreArea')['2']['BossIDs']
                self.hit('Main/MainPage/ExploreBtn')
                self.hit('Level/ExploreMapPage/BossLayer/'+str(bosses[0])+'/Button')
                self.pointer('Level/BossListPage/List/'+str(bosses.index(102003)),scroll=True)
                self.wait(lambda:not self.progress()['masks'],'guide release',12)
                self.pointer('GatherClick',owner='UIBattleEntry')
                time.sleep(1.25)
                self.picture('refusal')
                self.pointer('StageBackClick',owner='UIBattleEntry')
                self.pointer('CloseClick',owner='UIBattleEntry')
            self.home()
            self.note('returned',self.progress())
            self.picture('returned')
            task,end=self.mark('returned-'+str(i))
            assert v['receipts']==end['receipts'] and v['fightReceipts']==end['fightReceipts']
            assert v['passedStages']==end['passedStages']
            if i==62608:
                assert end['explore']['currentAreaId']==3 and current(task,i)['status']==1
                assert end['explore']['areaSelections']['3']==v['explore']['areaSelections'].get('3',0)+1
            elif i==61712:
                assert current(task,i)['status']==0 and end['assemblies']==v['assemblies']
            else:
                assert v['statueUpgrades']==end['statueUpgrades']
                print('seal state',current(task,i),flush=True)
                assert current(task,i)['status']==1

if __name__=='__main__':
    assert __debug__ and not BACKUP.exists()
    targets=list(map(int,sys.argv[2:])) or list(cases)
    inputs={i:source(i) for i in targets}
    print('verified',list(inputs),flush=True)
    if len(sys.argv)==1: sys.exit()
    assert sys.argv[1]=='--execute'
    state=ctypes.windll.kernel32.SetThreadExecutionState
    try:
        state(0x80000003)
        for i,args in inputs.items():
            case='MW055-R11-'+str(i)
            assert not BACKUP.exists() and not (root/case).exists()
            Supplemental.subject=i
            try:
                execute(Supplemental,case,'PlunderMW055HNew',*args)
            except Exception:
                traceback.print_exc()
            folder,=(root/case).iterdir()
            end=read(folder/'restoration.json')
            assert end['exactNamespace'] and end['exactTyped'] and not end['backupActive']
            assert not end['recordingPids'] and not end.get('errors') and not BACKUP.exists()
            assert not read(folder/'final-console.json')['totalCount']
            if not (folder/'completed.json').exists():
                assert (folder/'checkpoints/00001.json').exists()
                print('Incomplete isolated branch',i,flush=True)
    finally:
        state(0x80000000)
