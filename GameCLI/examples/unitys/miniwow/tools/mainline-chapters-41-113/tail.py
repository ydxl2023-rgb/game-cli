"""Explicitly synthetic R3 task prefixes. Never install outside protected Continuous sessions."""
import ctypes,json,time,sys
from pathlib import Path
from collections import Counter
from boundary import here,Continuation,r,idle,BACKUP,terminal,balance
from late import task_key
from decimal import Decimal
from math import ceil

base=r.BASE/'MW052'/'synthetic'
cfg=r.config('TaskChapter')
tasks=r.config('Task')
def chapter(n): return cfg[str(n)]['TaskIDs']
tail=chapter(113)
assert __debug__ and tail[-1]==64220 and chapter(112)[-1]==64215
assert cfg['113']['NextChapterID']==0
def make(n):
    parent,h=terminal()
    raw=r.read(parent)
    t,v=r.roundtrip(raw)
    idle(v)
    assert t['chapterId']==40 and not t['pendingDialogues']
    assert '64220' not in v['manor']['activeCounts']
    appended=[i for k in range(41,n+1) for i in chapter(k)]
    assert not set(appended).intersection(x['id'] for x in t['tasks'])
    assert not set(appended).intersection(v['receipts'])
    stubs=[dict(id=i,progress=tasks[str(i)]['FinishValue'],status=2) for i in appended[:-1]]
    stubs.append(dict(id=appended[-1],progress=int(n==112),status=int(n==112)))
    t2={**t,'chapterId':n,'tasks':t['tasks']+stubs}
    receipts=v['receipts']+appended[:-1]
    items=dict(v['items'])
    settings=r.config('ManorGlobal')['1']
    key=str(settings['RefreshItem'])
    land=v['manor']
    if n==113 and len(land['points'])<5:
        items[key]=max(items.get(key,0),ceil(Decimal(str(settings['RefreshCostA']))**land['refreshCount']))
    text=raw[r.vill]
    for name,value in [('receipts',receipts),('items',items)]:
        token='"'+name+'":'
        import re
        matches=[]
        for m in re.finditer(token,text):
            old,length=json.JSONDecoder().raw_decode(text[m.end():])
            if old==v[name]: matches.append((m.end(),length))
        (start,length),=matches
        text=text[:start]+json.dumps(value,separators=(',',':'))+text[start+length:]
    clone={**raw,task_key:json.dumps(t2,separators=(',',':')),r.vill:text}
    assert r.roundtrip(clone)==(t2,{**v,'receipts':receipts,'items':items})
    folder=base/str(n)
    folder.mkdir(parents=True,exist_ok=True)
    f=folder/'preferences.json'
    if not f.exists():r.publish(f,clone)
    assert r.read(f)==clone
    delta=dict(synthetic=True,source=str(parent),parent=h,sha256=r.digest(f),
               chapterId=[40,n],appendedTasks=stubs,syntheticReceipts=appended[:-1],
               items={k:[v['items'].get(k),x] for k,x in items.items() if v['items'].get(k)!=x})
    d=folder/'delta.json'
    if not d.exists():r.publish(d,delta)
    assert r.read(d)==delta
    print(n,len(stubs),len(receipts),delta['items'],r.digest(f),flush=True)
    return f

class Tail(Continuation):
    branch='tail'
    budget=1200
    def mark(self,label):
        raw=json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))
        t,v=r.roundtrip(raw)
        old,before=self.previous
        self.serial+=1
        path=self.checkpoints/f'{self.serial:05}.json'
        r.publish(path,raw)
        assert r.read(path)==raw
        added=list((Counter(v['receipts'])-Counter(before['receipts'])).elements())
        gold=balance(v,70001)-balance(before,70001)
        land=v['manor']
        deliveries=list(set(land['receipts'].values())-set(before['manor']['receipts'].values()))
        count=land['activeCounts'].get('64220',0)
        self.journal('transactions',label=label,path=str(path),parent=self.parent,sha256=r.digest(path),
                     chapter=t['chapterId'],newReceipts=added,goldDelta=gold,deliveries=deliveries,count=count,
                     chapterTasks=[x for x in t['tasks'] if x['id'] in [64215,*tail]])
        self.parent=r.digest(path)
        self.previous=t,v
        print(label,t['chapterId'],added,gold,count,deliveries,self.parent,flush=True)
        assert v['fightReceipts']==before['fightReceipts'] and v['passedStages']==before['passedStages']
        assert len(set(v['receipts']))==len(v['receipts']) and set(before['receipts'])<=set(v['receipts'])
        assert added==([int(label.split('-')[1])] if label.startswith('claimed-') else [])
        assert gold==10000*len(added)
        assert t['chapterId']==(113 if 64215 in v['receipts'] else 112)
        issued=[x['id'] for x in t['tasks']]
        assert len(issued)==len(set(issued)) and set(issued).isdisjoint(chapter(114))
        assert [i for i in issued if i in tail]==(tail if t['chapterId']==113 else [])
        if t['chapterId']==113:
            assert r.current(t,64220)['progress']==count
            assert all(v['receipts'].count(i)==int(r.current(t,i)['status']==2) for i in tail)
        return t,v

    def inspect_chapter(self,label):
        with self.video(label):
            self.note(label+'-hud',self.progress())
            self.picture(label+'-hud')
            self.pointer('TaskChapterPlate')
            r.ready(self,'chapter',lambda p:p['chapter'] and p['rows'])
            time.sleep(.8)
            view=self.note(label+'-rows',r.page(self))
            self.picture(label+'-list')
            assert sorted(row['id'] for row in view['rows'])==sorted(tail)
            if self.n==113:
                assert not self.progress()['tracked']
                assert all(x['claimed'] and not x['claim'] and not x['jump'] for x in view['rows'])
                self.call('Chapter076Observer','Scroll','Tasks',-1400)
                time.sleep(.9)
                self.picture(label+'-end')
                self.note(label+'-end',r.page(self))
            self.pointer('BackClick',owner='UIChapterTask')
            self.home()

    def independent(self):
        if self.n==112:
            assert self.progress()['tracked']==64215
            self.collect(64215)
            assert self.previous[0]['chapterId']==113
        else:
            assert self.progress()['tracked']==64220
            self.harvest(64220,5)
            assert r.current(self.previous[0],64220)['status']==1
            self.collect(64220)
        self.inspect_chapter('issued113')
        self.restart()
        self.inspect_chapter('restored113')
        _,v=self.mark('verified')
        idle(v)

if __name__=='__main__':
    assert not BACKUP.exists()
    inputs={n:make(n) for n in (112,113)}
    if len(sys.argv)==1:sys.exit()
    assert sys.argv[1:]==['--execute']
    import traceback
    failures=[]
    state=ctypes.windll.kernel32.SetThreadExecutionState
    try:
        state(0x80000003)
        for n,f in inputs.items():
            case='MW052-R3-'+str(n)
            assert not BACKUP.exists() and not (r.ROOT/case).exists()
            Tail.n=n
            try:
                r.execute(Tail,case,'PlunderMW052TailNew',f,r.digest(f))
            except Exception:
                traceback.print_exc()
                failures.append(n)
            run,=(r.ROOT/case).iterdir()
            s=r.read(run/'restoration.json')
            assert s['exactTyped'] and s['exactNamespace'] and not any((s['backupActive'],s['errors'],s['recordingPids'],s['editor']['isPlaying'],s['editor']['isPaused'],BACKUP.exists()))
    finally:
        state(0x80000000)
    assert not failures, failures
