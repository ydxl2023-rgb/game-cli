"""Protected MW052 checkpoints only. No synthetic preferences, grants or gameplay events."""
import ctypes,json,sys,time
from pathlib import Path
from collections import Counter
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here.parent/'mainline-chapters-27-40/route'))
from route056 import Continuation, r, idle, BACKUP
from late import balance
from cold056 import last,prepare
from reopen056 import terminal
ids=r.config('TaskChapter')['41']['TaskIDs']

def sources():
    assert __debug__ and not BACKUP.exists()
    p,h=terminal()
    src=last('R2')
    assert r.digest(src)=='dcace9403195d87eac15be2127e01e399041bdf87d9f1d750a84455612cba300'
    parent=last('R3A')
    assert prepare(src,10145,False)==Path(r.read(parent.parents[1]/'source.json')['path'])
    assert p==r.links(p.parents[1],prepare(parent,10175,False))[-1]
    b=p.with_name('00057.json')
    assert r.digest(b)=='18f14f6ba922699b7fa3549a8deb29b77fe4ec21331a8b14c5943f489f784b4b'
    run,=(r.ROOT/'DFIX-R2').iterdir()
    c=r.links(run,p)[-1]
    assert r.digest(c)=='767d4026a0ed5e8e5c8dbe17c9773984ff9aee790adbe1ef85ff0b72a4534cf1'
    # Adjacent successful settlements preserve eligibility and isolate replay of 106012.
    a=c.with_name('00010.json')
    c=c.with_name('00013.json')
    assert r.roundtrip(r.read(a))[1]['passedStages'][-1]==106011
    assert r.roundtrip(r.read(c))[1]['passedStages'][-1]==106012
    inputs=dict(A=a,B=b,C=c)
    for k,path in inputs.items():
        task,v=r.roundtrip(r.read(path))
        idle(v)
        assert task['chapterId']==40 and not set(ids).intersection(x['id'] for x in task['tasks'])
        assert r.current(task,63825)['status']==(1 if k=='B' else 2)
        assert v['receipts'].count(63825)==int(k!='B')
        assert (106012 in v['passedStages'])==(k=='C')
        assert len(v['fightReceipts'])==len(set(v['fightReceipts']))
        print(k,r.digest(path),len(v['receipts']),v['items']['70001'],v['settlementLevel'])
    return inputs

class Boundary(Continuation):
    branch='boundary'
    budget=420
    def mark(self,label):
        raw=json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))
        t,v=r.roundtrip(raw)
        old,before=self.previous
        self.serial+=1
        path=self.checkpoints/f'{self.serial:05}.json'
        r.publish(path,raw)
        assert r.read(path)==raw
        added=list((Counter(v['receipts'])-Counter(before['receipts'])).elements())
        delta=balance(v,70001)-balance(before,70001)
        self.journal('transactions',label=label,path=str(path),parent=self.parent,sha256=r.digest(path),
                     chapter=t['chapterId'],newReceipts=added,receipts=v['receipts'],goldDelta=delta,
                     chapterTasks=[x for x in t['tasks'] if x['id'] in [63825,*ids]])
        self.parent=r.digest(path)
        self.previous=t,v
        print(label,t['chapterId'],added,delta,self.parent,flush=True)
        assert v['fightReceipts']==before['fightReceipts'] and v['passedStages']==before['passedStages']
        assert len(set(v['receipts']))==len(v['receipts']) and set(before['receipts'])<=set(v['receipts'])
        assert added==([int(label.split('-')[1])] if label.startswith('claimed-') else [])
        assert delta==10000*len(added)
        assert t['chapterId']==(41 if 63825 in v['receipts'] else 40)
        active=[x['id'] for x in t['tasks'] if x['id'] in ids]
        assert active==(ids if t['chapterId']==41 else [])
        assert all(v['receipts'].count(i)==int(r.current(t,i)['status']==2) for i in [63825,*active])
        assert not any(x['id'] in range(64221,64228) for x in t['tasks'])
        return t,v

    def display(self,label):
        with self.video(label):
            self.note(label+'-hud',self.progress())
            self.picture(label+'-hud')
            view=self.visible_task(63826)
            self.note(label+'-rows',view)
            assert sorted(x['id'] for x in view['rows'])==sorted(ids)
            row=next(x for x in view['rows'] if x['id']==63826)
            assert row['claimed']==(63826 in self.previous[1]['receipts'])
            assert not row['claim'] or not row['claimed']
            time.sleep(.7)
            self.picture(label+'-list')
            self.pointer('BackClick',owner='UIChapterTask')
            self.home()

    def independent(self):
        k=self.kind
        if k=='return':
            assert self.progress()['tracked']==63826
            self.layout()
            self.navigation()
            return
        if k=='B':
            assert self.progress()['tracked']==63825
            self.collect(63825)
        assert self.previous[0]['chapterId']==41
        assert r.current(self.previous[0],63826)['status']==int(k=='C')
        self.display('first41')
        if k=='C':
            self.collect(63826)
        if k=='A':
            self.layout()
        self.restart()
        self.display('restored41')
        self.mark('stable')
        if k=='A':
            self.navigation()

    def layout(self):
        def resize(height,safe):
            try:
                self.call('MiniwowHomeProbe','SetResolution',1080,height)
            except RuntimeError as error:
                if 'canceled' not in str(error): raise
            self.wait(lambda:r.page(self)['height']==height,'size',15)
            self.note('safe-'+str(height),json.loads(self.call('EquipmentReviewObserver','ApplySafeArea',safe)))
            time.sleep(.8)
        with self.video('heights',True):
            try:
                self.visible_task(63826)
                for height in ((2400,) if self.kind=='return' else (2400,2340,2160,1920)):
                    resize(height,height in (1920,2400))
                    self.note('geometry-'+str(height),r.page(self))
                    self.picture('height-'+str(height))
                    self.pointer('BackClick',owner='UIChapterTask',click=False)
                self.pointer('BackClick',owner='UIChapterTask')
                self.wait(lambda:self.progress()['input'] and not r.page(self)['chapter'],'back at height',15)
                self.note('returned-hud',self.progress())
                self.picture('returned-hud')
            finally:
                resize(1920,False)
        self.home()
        if self.kind=='return': return
        with self.video('scroll'):
            self.visible_task(ids[-1])
            self.picture('bottom')
            self.pointer('BackClick',owner='UIChapterTask')
            self.home()

    def navigation(self):
        with self.video('guide-63826'):
            self.jump(63826)
            self.hit('Main/MainPage/ExploreBtn')
            self.hit('Level/ExploreMapPage/BossLayer/106001/Button')
            self.pointer('Level/BossListPage/List/11',scroll=True)
            self.wait(lambda:not self.progress()['masks'],'guide release',12)
            view=self.note('selected',r.page(self))
            assert [row['stageId'] for row in view['stage'] if row['Selected']]==[106012]
            self.pointer('GatherClick',owner='UIBattleEntry',click=False)
            self.picture('selected')
            self.pointer('StageBackClick',owner='UIBattleEntry')
            self.note('map-after-list',r.page(self))
            time.sleep(.6)
            self.pointer('CloseClick',owner='UIBattleEntry')
            self.home()
            self.note('after-cancel',self.progress())
            self.picture('after-cancel')
            self.mark('navigation-only')

if __name__=='__main__':
    inputs=sources()
    if len(sys.argv)==1: sys.exit()
    _,k,case=sys.argv
    inputs['return']=inputs['A']
    assert case.startswith('MW052-') and not (r.ROOT/case).exists()
    Boundary.kind=k
    state=ctypes.windll.kernel32.SetThreadExecutionState
    try:
        state(0x80000003)
        r.execute(Boundary,case,'JointArenaBNew',inputs[k],r.digest(inputs[k]))
    finally:
        state(0x80000000)
