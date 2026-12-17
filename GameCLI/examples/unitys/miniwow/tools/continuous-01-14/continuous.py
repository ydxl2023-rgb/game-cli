"""Instrument the existing protected routes. Raw snapshots remain local."""
import json, os, signal, time, uuid
from collections import Counter
from preflight_chain import Timed, digest, read
from late import config, roundtrip, current, verify_prefix
from media import Media, publish, now

IDS = [i for c in range(1,15) for i in config('TaskChapter')[str(c)]['TaskIDs']]
assert len(IDS)==len(set(IDS))==96


class Continuous(Timed):
    def __init__(self,args,output):
        super().__init__(args,output)
        self.parent=digest(args.source)
        self.previous=roundtrip(read(args.source))
        self.checkpoints=output/'checkpoints'
        self.checkpoints.mkdir()
        self.serial=0
        self.media=Media(self.cli,output)
        self.cleaning=False

    def start(self):
        super().start()
        # The first available Login GameView precedes staging and the first ClickStart.
        with self.media.segment('login-ready'):
            self.media.event('login-capture')

    def journal(self, name, **data):
        with (self.output/(name+'.jsonl')).open('a',encoding='utf8') as stream:
            print(json.dumps(dict(**now(),**data),ensure_ascii=False),file=stream)
            stream.flush()
            os.fsync(stream.fileno())

    def mark(self,name):
        raw=json.loads(super().call('MiniwowChapterProbe','CapturePreferences'))
        tasks,home=verify_prefix(raw)
        self.serial+=1
        path=self.checkpoints/f'{self.serial:05}.json'
        publish(path,raw)
        assert read(path)==raw
        oldTasks,previous=self.previous
        paid=[t['id'] for t in tasks['tasks'] if t['status']==2 and t['id'] in IDS]
        receipts=Counter(home['receipts'])
        delta={i:home['items'].get(i,0)-previous['items'].get(i,0)
               for i in set(home['items'])|set(previous['items'])}
        record=dict(path=str(path),label=name,parent=self.parent,sha256=digest(path),
                    chapter=tasks['chapterId'],claimed=paid,receipts=home['receipts'],
                    newReceipts=list((receipts-Counter(previous['receipts'])).elements()),
                    balances={k:v for k,v in delta.items() if v},
                    pending={k:e['attemptId'] for k,e in home['explore']['randomEvents'].items() if e['status']==1},
                    observer=digest(self.arguments.observer),source=str(self.arguments.source))
        self.journal('transactions',**record)
        self.parent=record['sha256']
        self.previous=tasks,home
        self.note('checkpoint',record)
        assert len(receipts)==len(home['receipts'])
        assert {t['id'] for t in oldTasks['tasks'] if t['status']==2 and t['id'] in IDS}<=set(paid)<=set(IDS)
        assert len(set(paid))==len(paid) and receipts>=Counter(previous['receipts'])
        assert all(receipts[i]==int(i in paid and bool(config('Task')[str(i)]['Rewards'])) for i in IDS)
        return tasks,home

    def video(self,label,resize=False):
        return self.media.segment(label,resize)

    def note(self,label,data):
        if hasattr(self,'media') and self.media.active and not self.cleaning:
            event=dict(group=self.group,sequence=self.sequence+1)
            if isinstance(data,dict):
                for k in ('frame','stamp','tracked','status','chapter','attemptId','eventId','task'):
                    if k in data:
                        event[k]=data[k]
            self.media.event(label,**event)
        return super().note(label,data)

    def pointer(self,name,task=0,click=True,timeout=20,**options):
        self.media.check()
        if self.arguments.case in ('probe','validation') and name=='ReceiveClick':
            self.media.roll('cross-claim')
        if time.monotonic()>self.arguments.deadline:
            raise TimeoutError('Preflight action budget')
        if isinstance(self.media,Media):
            with self.media.lock:
                if self.media.active and time.monotonic()-self.media.active[2]['monotonic']+timeout+5>=225:
                    self.media.roll('before-long-pointer')
                return self._dispatch(name,task,click,timeout,options)
        return self._dispatch(name,task,click,timeout,options)

    def _dispatch(self,name,task,click,timeout,options):
        key=uuid.uuid4().hex
        if not self.media.active:
            raise RuntimeError('Input requires active recording')
        pid=self.media.active[0].process.pid
        request=dict(recorderPid=pid,id=key,name=name,task=task,click=click,timeout=timeout,**options)
        self.journal('actions',request=request,parent=self.parent,group=self.group)
        deadline=time.monotonic()+timeout+2
        def probe(op,payload):
            return json.loads(super(Continuous,self).call('MiniwowPointerProbe',op,payload))
        try:
            result=probe('Begin',json.dumps(request,separators=(',',':')))
            while not result['done']:
                if time.monotonic()>deadline:
                    raise TimeoutError(key)
                time.sleep(.12)
                self.media.check()
                if not self.media.active or self.media.active[0].process.pid!=pid:
                    raise RuntimeError('Recording changed while awaiting dispatch')
                try:
                    result=probe('Poll',key)
                except RuntimeError as error:
                    # Poll is read-only. Keep the original request and recording deadline.
                    if 'The operation was canceled' not in str(error) or time.monotonic()>=deadline:
                        raise
                    self.journal('actions',pollCancelled=key)
                    continue
                if result.get('id')!=key:
                    raise RuntimeError(('different pointer request',key))
        except BaseException:
            self.journal('actions',unknown=key)
            try:
                self.journal('actions',cancel=probe('Cancel',key))
            except BaseException as error:
                self.journal('actions',cancelUnknown=key,error=repr(error))
            raise
        self.journal('actions',result=result)
        assert result['id']==key and result['done']
        if not result['accepted'] or result['dispatched']!=click:
            raise RuntimeError((key,name,result['phase'],result['reason']))
        if click:
            assert result['stamp']>2**53
            self.media.event('dispatch',**result)
        elif self.media.active:
            self.media.event('ready',**result)
        return result

    def call(self,owner,member,*args):
        if not self.cleaning and self.media.active and member not in (
                'IsOpeningReady','CapturePreferences','Snapshot','Observe','Read','ReadEconomy','Route'):
            self.media.check()
        if not self.cleaning and owner=='Chapter076Observer' and member=='Pointer' and args[-1]:
            name,identity,_=args
            return json.dumps(self.pointer(name,identity))
        if not self.cleaning and (member.startswith(('Click','Confirm','Select','Reveal','Scroll','BeginStage'))
                or member in ('ShopPointer','Background','HeroBattleReturn','Press','Drag','EndDrag','StartStick')):
            if member!='ClickStart' or self.arguments.case!='baseline':
                self.media.check()
                if not self.media.active:
                    raise RuntimeError('Missing capture for '+member)
            token=uuid.uuid4().hex
            self.journal('native',token=token,member=member,owner=owner,args=args,parent=self.parent)
            result=super().call(owner,member,*args)
            self.journal('native',token=token,reply=result)
            if self.media.active:
                self.media.event('native',token=token,member=member)
            return result
        return super().call(owner,member,*args)

    def hit(self,name,identity=0,timeout=35):
        return self.note('pointer-'+name.replace('/','-'),self.pointer(name,identity,timeout=timeout))

    def button(self,name,click=True):
        if name=='MapClick':
            page=lambda:json.loads(self.call('Chapter076Observer','Page'))
            view=self.note('map-origin',page())
            assert not view['map']
            if view['fingers']:
                result=self.pointer('Main/MainPage/ExploreBtn',owner='UIHomeEntry',identity=401,click=click)
            else:
                assert not view['masks']
                result=self.pointer('OpenClick',owner='UIHomeEntry',identity=401,click=click)
            if click:
                self.note('map-open',self.wait(lambda:v if (v:=page())['map'] else None,'actual map',20))
            return result
        return self.pointer(name,click=click)

    def parsed(self,member,*args):
        if member=='ClickDeparture':
            state=self.note('departure-before',self.route())
            assert state['active'] and state['attemptId'] and not state['ready'] and not state['finished']
            _,home=self.mark('before-departure')
            from checkpoint import paid
            pending=paid(home)
            if state['eventId']:
                assert pending and pending[:2]==(state['eventId'],state['attemptId'])
                assert pending[2]['stageId']==state['stageId']
            else:
                assert pending is None and state['attemptId'] not in home['fightReceipts']
            return self.pointer('DepartClick',attemptId=state['attemptId'],eventId=state['eventId'] or '')
        return super().parsed(member,*args)

    def full_restart(self):
        from media import wr
        with self.media.segment('domain-restart'):
            self.media.event('restart-begin')
            result=super().full_restart()
            self.media.check()
            with self.media.lock:
                recorder=self.media.active[0]
                selected=wr.capture_selection(self.cli,recorder.pid,recorder.selection['resolutionChanges'])
                if selected['region']!=recorder.selection['region'] or recorder._geometry_issue(recorder._observe_geometry()):
                    raise RuntimeError('GameView region changed through restart')
                self.media.event('restart-verified',region=selected['region'])
            return result

    def cleanup(self):
        self.cleaning=True
        try:
            super().cleanup()
        finally:
            self.media.close()
            assert all(job.done() for _,job in self.media.jobs) and self.media.active is None

    def representative(self):
        if self.arguments.case=='probe':
            return super().representative()
        self.enter(self.arguments.source)
        self.home()
        self.mark('before-interrupt')
        with self.video('interrupt/record'):
            self.pointer('TaskChapterPlate',click=False)
            time.sleep(1)
            if self.arguments.case=='cancel':
                self.hit('TaskChapterPlate')
                target=self.pointer('JumpClick',61201,False,scroll=True)
                self.note('fifth',json.loads(self.call('Chapter076Observer','Page')))
                assert any(e['phase']=='scroll' for e in target['events'])
                signal.raise_signal(signal.SIGINT)
            if self.arguments.case=='fault':
                self.media.active[0].process.terminate()
                self.media.active[0].process.wait(timeout=10)
                time.sleep(1)
                self.media.check()
            raise AssertionError('Expected protective stop')
