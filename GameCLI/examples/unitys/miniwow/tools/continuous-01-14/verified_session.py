"""Fast waits on detached projections. Settlement and recovery always read the complete document."""
import json, sys, time
from direct_login import DirectLogin
from preflight_chain import Timed, execute, BASE, HERE, digest, read
from media import publish


class Session(DirectLogin):
    def progress(self,economy=False):
        method='ReadEconomy' if economy else 'Read'
        snapshot=json.loads(self.call('MiniwowProgressProbe',method))
        self.journal('progress',method=method,snapshot=snapshot)
        return snapshot

    def home(self):
        def available():
            state=self.progress()
            return state['input'] and (not state['tracked'] or self.ready('TaskChapterPlate'))
        self.wait(available,'unobstructed Home',45)

    def wait(self,predicate,description,timeout=60):
        start=time.monotonic()
        count=0
        ok=False
        try:
            while time.monotonic()<start+timeout:
                count+=1
                value=predicate()
                if value:
                    ok=True
                    return value
                time.sleep(.25)
            raise RuntimeError('Timed out: '+description)
        finally:
            self.journal('waits',condition=description,seconds=time.monotonic()-start,
                         observations=count,met=ok,limit=timeout)

    def representative(self):
        Timed.representative(self)
        econ=self.progress(True)
        whole=self.observe()
        assert econ['tasks']==whole['tasks'] and econ['tracked']==whole['tracked']
        for field in ('items','receipts','blacksmith','buildings','passedStages'):
            assert econ['save'][field]==whole['save'][field],field
        self.note('projection-confirmed',dict(fields=['tasks','tracked','items','receipts','blacksmith','buildings','passedStages']))


def freeze(label,build):
    directory=BASE/'Continuous'
    manifest=read(HERE.parent/'mainline-chapters-01-10/route/cache'/f'{build}-route/review.json')
    product=BASE/'MW078/c3.json'
    assert digest(product)=='b0dd81847c66378f7a00431e5b87cf605ceddeb4c4ff892da27d9b394e90806a'
    for row in read(product)['files']:
        assert digest(HERE.parents[1]/row['path'])==row['sha256'],row['path']
    path=directory/(label+'.json')
    assert not path.exists()
    publish(path,dict(observer=manifest['sha256'],label=build,old=digest(product),
                files={p.name:digest(p) for p in HERE.iterdir() if p.suffix in ('.cs','.py')}))
    print(label,digest(path),flush=True)


def verify(label):
    manifest=read(BASE/'Continuous'/(label+'.json'))
    assert manifest['files']=={p.name:digest(p) for p in HERE.iterdir() if p.suffix in ('.cs','.py')}
    assert manifest['observer']==read(HERE.parent/'mainline-chapters-01-10/route/cache'/
        (manifest['label']+'-route/review.json'))['sha256']
    if 'drivers' in manifest:
        assert manifest['drivers']=={p.name:digest(p) for p in (HERE/'product').glob('*.py')}
        if 'recorder' in manifest:
            assert manifest['recorder']==digest(HERE.parent/'editor-background/window_recording.py')
        check_candidate(manifest['label'])
    return manifest['label']


def check_candidate(build):
    from collections import Counter
    folder=BASE/'Continuous'
    assert digest(folder/'P0.json')=='d98100275fcca36e6bb7190be1f529ec21d39f23e136fa47b5758bc7a08e6d11'
    p0=read(folder/'P0.json')
    assert build==p0['observer'] and digest(folder/'P0-core.json')==p0['core']
    for item in read(folder/'P0-core.json')['files']:
        assert digest(HERE.parents[1]/item['path'])==item['sha256'],item['path']
    cache=HERE.parent/'mainline-chapters-01-10/route/cache'
    a,b=[read(cache/(k+'-route/review.json')) for k in (read(folder/'T1.json')['label'],build)]
    assert b['sha256']==p0['dll'] and Counter(a['sources'].values())==Counter(b['sources'].values())
    return p0


def seal_continuation(label,build):
    assert __debug__ and label.isalnum()
    product=check_candidate(build)
    path=BASE/'Continuous'/(label+'.json')
    assert not path.exists()
    publish(path,dict(observer=product['dll'],label=build,core=product['core'],
        recorder=digest(HERE.parent/'editor-background/window_recording.py'),
        drivers={p.name:digest(p) for p in (HERE/'product').glob('*.py')},
        files={p.name:digest(p) for p in HERE.iterdir() if p.suffix in ('.cs','.py')}))
    print(label,digest(path),flush=True)


if __name__=='__main__':
    if not __debug__:
        raise RuntimeError('Assertions required')
    if sys.argv[1]=='freeze':
        freeze(*sys.argv[2:])
    if sys.argv[1]=='validate' and sys.argv[-1]=='--execute':
        execute(Session,'validation',verify(sys.argv[2]))
