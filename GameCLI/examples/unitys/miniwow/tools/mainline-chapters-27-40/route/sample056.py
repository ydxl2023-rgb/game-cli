"""Protected sample runner. Only the non-target cursor may differ on re-entry."""
import argparse
import json
import time
from pathlib import Path
from route056 import Continuation, r, ready, verify_start, idle, BACKUP, balance

class Sample(Continuation):
    budget=21600
    until=63825
    pending_restart=False
    branch=None
    tower_limit=175

    def enter(self,path):
        old=self.previous[1]
        report=old['tower']['pending']
        if not report:
            return super().enter(path)
        with self.video('resume-71'):
            self.login()
            assert not json.loads(self.call('MiniwowRuntimeProbe','Snapshot'))['instances']
            self.call('MiniwowPrebattleProbe','RestoreUser',str(path.resolve()))
            assert json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))==r.read(path)
            self.call('MiniwowSessionProbe','ClickStart')
            self.wait_read(lambda:self.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true','Home',60)
            self.load_observer()
            self.wait(lambda:self.progress()['top'] in ('UITower','UIFirstRecharge','UISevenDaySign'),'resume',30)
            if self.progress()['top']=='UISevenDaySign':
                self.pointer('CloseClick',owner='UISevenDaySign')
            if self.progress()['top']=='UIFirstRecharge':
                self.close_first()
            self.pointer('Return',owner='UITower',click=False,timeout=115)
            _,end=self.mark('tower-to-10071')
            tower=end['tower']
            assert not tower['pending'] and tower['won'] and tower['currentId']==10072 and tower['clearedId']==10071
            assert tower['victories']=={**old['tower']['victories'],'10071':report['attemptId']}
            seal,=end['totems'].keys()-old['totems'].keys()
            item=end['totems'][seal]
            assert item['receipt']==report['attemptId']
            floor=r.config('TowerFloor')['10071']
            drops=r.config('TowerDrop')
            assert item['defId'] in {j for k in floor['DropItemIDs'] for j in drops[str(k)]['DefIDs']}
            assert balance(end,70047)==balance(old,70047)
            for key,n in zip(floor['FirstItemIDs'],floor['FirstAmounts'],strict=True):
                assert balance(end,key)-balance(old,key)==n
            self.pointer('Return',owner='UITower')
            self.pointer('Exit',owner='UITower')
            self.home()
            self.mark('tower-closed-10071')

    def tower_run(self,i,target):
        assert (i,target) in ((63808,10145),(63818,10175))
        if self.previous[1]['tower']['currentId']!=target:
            task,v=self.mark('before-sample-'+str(target))
            idle(v)
            source=self.checkpoints/f'{self.serial:05}.json'
            assert r.digest(source)==self.parent
            raw=r.read(source)
            current=v['tower']['currentId']
            assert (current,target) in ((10072,10145),(10146,10175))
            assert str(target) not in v['tower']['victories']
            change=dict(v['tower'],currentId=target)
            text=raw[r.vill]
            key='"tower":'
            assert text.count(key)==1
            index=text.index(key)+len(key)
            old,end=json.JSONDecoder().raw_decode(text,index)
            assert old==v['tower']
            out={**raw,r.vill:text[:index]+json.dumps(change,ensure_ascii=False,separators=(',',':'))+text[end:]}
            assert r.roundtrip(out)==(task,{**v,'tower':change})
            folder=self.checkpoints.parent/('sample-'+str(target))
            folder.mkdir()
            path=folder/'preferences.json'
            r.publish(path,out)
            assert r.read(path)==out
            delta=dict(input=self.parent,output=r.digest(path),target=target,delta={'tower.currentId':[current,target]})
            r.publish(folder/'delta.json',delta)
            self.journal('supplements',**delta)
            self.enter(path)
            loaded=self.previous[1]['tower']
            assert loaded['currentId']==target and loaded['victories']==old['victories']
        super().tower_run(i,target)

    def independent(self):
        with self.video('tasks-wheel',True):
            try:
                for h,safe in ((1920,False),(2400,False),(2400,True)):
                    name=str(h)+('-safe' if safe else '')
                    self.call('MiniwowHomeProbe','SetResolution',1080,h)
                    self.wait(lambda:r.page(self)['height']==h,'resolution',15)
                    self.pointer('TaskChapterPlate')
                    r.ready(self,'chapter',lambda p:p['chapter'])
                    self.note('safe-'+name,json.loads(self.call('EquipmentReviewObserver','ApplySafeArea',safe)))
                    time.sleep(.7)
                    self.note('start-'+name,r.page(self))
                    self.note('wheel-'+name,self.call('Chapter076Observer','Scroll','Tasks',-1400))
                    time.sleep(.9)
                    self.note('end-'+name,r.page(self))
                    self.picture('bottom-'+name)
                    self.pointer('BackClick',owner='UIChapterTask')
                    self.wait(lambda:self.progress()['input'],'home input',15)
            finally:
                self.call('EquipmentReviewObserver','ApplySafeArea',False)
                self.call('MiniwowHomeProbe','SetResolution',1080,1920)
                self.wait(lambda:r.page(self)['height']==1920,'original resolution',15)
        self.home()
        _,v=self.mark('wheel-end')
        assert self.original['receipts']==v['receipts']

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--execute')
    parser.add_argument('--wheel',action='store_true')
    args=parser.parse_args()
    verify_start()
    ready(63825)
    folder=r.ROOT/'MW056-R1Continue/20261217-112952-7435ab3f'
    chain=r.links(folder,Path(r.read(folder/'source.json')['path']))
    path=chain[-1]
    assert r.digest(path)=='d234ac8ec345130e3b41e4819b900aec65218a68d4f01524299e33845299495a'
    t,v=r.roundtrip(r.read(path))
    tower=v['tower']
    p=tower['pending']
    assert (p['defId'],p['attemptId'],p['won'],tower['revision'],tower['clearedId'])==(10071,'tower:146',True,146,10070)
    assert tower['team']==[149,147,170,171,153]
    idle({**v,'tower':dict(tower,pending=None)})
    case='MW056-R2'
    if args.wheel:
        case='MW056-SideR2'
        Sample.branch='wheel'
        path=folder/'checkpoints/00035.json'
        assert path in chain
        idle(r.roundtrip(r.read(path))[1])
    if args.execute:
        assert not BACKUP.exists() and not (r.ROOT/case).exists()
        r.execute(Sample,case,args.execute,path,r.digest(path))
