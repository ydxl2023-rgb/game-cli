import sys,json,time,uuid
from pathlib import Path
sys.path.insert(0,'tools/relic-system')
import window
from window import base
work=base.parent/'MW080'
class Run(window.Window):
    def __init__(self):
        self.output=work/(time.strftime('%H%M%S')+'-'+uuid.uuid4().hex[:5])
        self.output.mkdir()
        print(self.output,flush=True)
    def call(self,owner,member,*args):
        if owner=='System.Reflection.Assembly' and args==(str(base/'RelicReviewV2.dll'),) and folder.name.endswith('-hero'):
            args=(str(work/'TrialPointer.dll'),)
        return super().call(owner,member,*args)
    def inspect(self):
        s=json.loads(self.call('RelicWindowProbe','Inspect'))
        if not s['playing'] or Path(s['sandbox'])!=folder: raise RuntimeError(s['sandbox'])
        return s
    def snap(self,index):
        state=self.inspect()
        self.save(index,state)
        print(index,sorted(set(x['owner'] or '-' for x in state['controls'])),flush=True)
if __name__=='__main__':
    op,*args=sys.argv[1:]
    runner=Run()
    if op=='stage':
        sys.path.insert(0,'tools/relic-system/closeout/trial')
        import stage
        dest=base/('trial-'+uuid.uuid4().hex)
        dest.mkdir()
        for mode,label in [('ready','land'),('day2','hero')]:
            stage.stage(dest,mode)
            p=dest/mode/'home.homeentity.village.json'
            v=json.loads(p.read_bytes())
            print(mode,str(v.get('totems'))[:240],{k:v['items'].get(k) for k in ['70001','83031','70062','84001']})
            if label=='hero':
                raw,changes=stage.overlay(p.read_bytes().decode(),-2,['growthTrial'])
                p.write_bytes(raw.encode())
                runner.save('hero-shift',dict(changes=changes,sha=stage.store.digest(p)))
            (dest/mode).rename(work/('isolated-closeout-'+label))
        runner.save('stage',str(dest))
        print(dest)
    elif op=='run':
        folder=work/('isolated-closeout-'+args.pop(0))
        runner.run(args)
    elif op=='cli': print(runner.cli(*args))
