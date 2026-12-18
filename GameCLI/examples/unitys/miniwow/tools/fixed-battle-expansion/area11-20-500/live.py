"""Protected legacy interface regression. No changes to stage eligibility or progress."""
import importlib.util, sys, time, json, ctypes
from pathlib import Path
here=Path(__file__).resolve().parent
spec=importlib.util.spec_from_file_location('previous',here.parent/'area06-10-174/live.py')
old=importlib.util.module_from_spec(spec)
spec.loader.exec_module(old)
r,restored,ledger,predecessor,original,wallet,balance=old.r,old.restored,old.ledger,old.predecessor,old.original,old.wallet,old.balance
prefix='DFIX500-'
def historical():
    source,v=old.continuation(True)
    assert r.digest(source)=='0ccc0a7a6a0b72df7d5d949adf79a9898356d6aae0d8706e60a44f7db60435b3'
    assert 107006 in v['passedStages'] and 107007 not in v['passedStages']
    return source

class Regression(old.Batch):
    def samples(self):
        before=self.mark('before-lanes')
        for stage in ([111001] if self.preflight else [111001,111005,112026,113050,114025,115026,116050,117001,118026,119025,120050]):
            self.room_budget()
            tag='lanes-'+str(stage)
            with self.video(tag):
                self.media.event('camera-start',stage=stage)
                assert int(self.call('MiniwowFixedLaneProbe','StartSample',stage))==3
                try:
                    started=time.monotonic()
                    while True:
                        time.sleep(4)
                        status=self.note(tag,json.loads(self.call('MiniwowFixedLaneProbe','ObserveSample',False)))
                        if status['failure'] or not all(x['rendered'] for x in status['lanes']):
                            self.journal('camera-failure',stage=stage,status=status)
                            break
                        if all(x['finished'] for x in status['lanes']):
                            break
                        if self.preflight and time.monotonic()-started>=12:
                            break
                        if time.monotonic()-started>=600:
                            self.journal('camera-timeout',stage=stage)
                            break
                        if time.monotonic()-self.media.active[2]['monotonic']>=70:
                            self.media.roll('lane-playback')
                finally:
                    self.note(tag+'-end',json.loads(self.call('MiniwowFixedLaneProbe','ObserveSample',True)))
                self.media.event('camera-end',stage=stage)
                time.sleep(.5)
                assert self.call('MiniwowFixedLaneProbe','ObserveSample',False)=='null'
        after=self.mark('after-lanes')
        for key in ('passedStages','fightReceipts','lastFight','receipts','assemblies'):
            assert before[1][key]==after[1][key],key
        assert before[0]==after[0]
        for k in wallet+list(range(83106,83116)):
            assert balance(before[1],k)==balance(after[1],k)

    def independent(self):
        self.home()
        old.idle(self.previous[1])
        with self.video('roster'):
            api=self.note('int64',self.parsed('EquipmentContracts',str(2**53+1)))
            assert api['listing']['item']['id']==2**53+1
            self.note('deployment',self.parsed('Deployment'))
        if not self.preflight:
            self.layout()
        if self.preflight:
            self.samples()
        try:
            height=1920 if self.preflight else 2400
            self.call('MiniwowHomeProbe','SetResolution',1080,height)
            self.wait(lambda:r.page(self)['height']==height,'resolution',15)
            self.challenge(107007)
            self.media.roll('returned-home')
        finally:
            self.call('MiniwowHomeProbe','SetResolution',1080,1920)
            self.wait(lambda:r.page(self)['height']==1920,'original resolution',15)
        self.reopen()
        if not self.preflight:
            self.samples()

if __name__=='__main__':
    assert __debug__
    old.safety()
    source=historical()
    native=old.guard.namespace()
    v=r.roundtrip(old.guard.typed_native(native))[1]
    assert not r.paid(v) and not any((v.get(k) or {}).get('pending') for k in ('tower','arena','campaign'))
    assert not ((v.get('mysticRealm') or {}).get('run') or {}).get('pending')
    assert v['lastFight']['attemptId'] in v['fightReceipts']
    assert not any(v['recruit'].get(k) for k in ('pendingHorn','pendingRewards','pendingCall','pendingCallReceipt'))
    print('Historical assemblies without settlement, never resubmit:',{k:len(set(a)-set(v['fightReceipts'])) for k,a in v['assemblies'].items()})
    if sys.argv[1:]==['--build']:
        old.build('DF174For500D')
    elif len(sys.argv)>1:
        name=sys.argv[1]
        assert name in ('Pre1','Pre2','Pre3','Pre4','R1') and not (r.ROOT/(prefix+name)).exists()
        Regression.preflight=name.startswith('Pre')
        set_state=ctypes.windll.kernel32.SetThreadExecutionState
        try:
            set_state(0x80000003)
            r.execute(Regression,prefix+name,'DF174For500D',source,r.digest(source))
            folder,=(r.ROOT/(prefix+name)).iterdir()
            restored(folder)
            old.safety()
            assert not r.read(folder/'final-console.json')['totalCount']
        finally:
            set_state(0x80000000)




