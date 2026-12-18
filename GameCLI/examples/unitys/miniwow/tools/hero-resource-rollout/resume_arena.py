"""Resume only the already committed arena result. No challenge or purchase input."""
from hero_route import HeroRoute, r, idle, BACKUP, json, time, sys

source=r.ROOT/'HeroBatch2Arena/20261218-043845-1dcd7ed2/checkpoints/00002.json'
sha='a3eb3f331ccf437a4ecdb1ae5bc6676fe20feac4289bc31e3fb7de6374845f6b'

class Resume(HeroRoute):
    def representative(self):
        self.arguments.deadline=time.monotonic()+420
        self.misses=0
        self.row_samples={}
        self.original=before=self.previous[1]
        with self.video('resume-committed-result'):
            self.login()
            assert not json.loads(self.call('MiniwowRuntimeProbe','Snapshot'))['instances']
            self.call('MiniwowPrebattleProbe','RestoreUser',str(source.resolve()))
            assert json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))==r.read(source)
            self.call('MiniwowSessionProbe','ClickStart')
            self.wait_read(lambda:self.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true','Home',60)
            self.load_observer()
            self.pointer('ResultExit',owner='UIArena',timeout=115)
            self.pointer('RankExit',owner='UIArena')
            self.home()
            self.mark('acknowledged')
        self.restart()
        after=self.previous[1]
        idle(after)
        assert before['items']['70041']==after['items']['70041']==9
        for key in ('participation','records','attack','points'):
            assert after['arena'][key]==before['arena'][key],key

if __name__=='__main__':
    assert __debug__ and r.digest(source)==sha and not BACKUP.exists()
    assert r.read(source.parents[1]/'restoration.json')['exactNamespace']
    t,v=r.roundtrip(r.read(source))
    a=v['arena']
    assert a['pending']==a['records'][0]['id']==8 and not a['records'][0]['history']
    assert a['participation']==8 and a['attack']==[160,166] and 'points' in a
    idle(r.roundtrip(r.read(source.with_name('00001.json')))[1])
    if sys.argv[1:]==['--execute']:
        assert not (r.ROOT/'HeroBatch3').exists()
        r.execute(Resume,'HeroBatch3','HeroBatch2Arena',source,sha)
