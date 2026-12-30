import sys,json,time,uuid
from pathlib import Path
sys.path.insert(0,'tools/relic-system')
import window
from window import base
work=base.parent/'Joint4282'
class Run(window.Window):
    def __init__(self):
        self.output=work/(time.strftime('%H%M%S')+'-'+uuid.uuid4().hex[:5])
        self.output.mkdir()
        print(self.output,flush=True)
    def call(self,owner,member,*args):
        if owner=='System.Reflection.Assembly' and args==(str(base/'RelicSafePreview.dll'),):
            args=(str(work/'ArenaPreview.dll'),)
        if owner=='RelicSafePreview': owner='ArenaPreview'
        if owner=='RelicReviewPointer':
            if member=='Begin':
                super().call('System.Reflection.Assembly','LoadFrom',str(work/'Pointer.dll'))
            owner='TrialReviewPointer'
        return super().call(owner,member,*args)
    def inspect(self):
        s=json.loads(self.call('RelicWindowProbe','Inspect'))
        if not s['playing'] or Path(s['sandbox'])!=folder: raise RuntimeError(s['sandbox'])
        return s
    def snap(self,index):
        state=self.inspect()
        self.save(index,state)
        for member in ('Bounds','Layers'):
            self.save(member+index,json.loads(self.call('RelicSafePreview',member)))
        self.save('geometry'+index,json.loads(self.call('MiniwowHomeProbe','GameViewGeometry')))
        print(index,sorted(set(x['owner'] or '-' for x in state['controls'])),flush=True)
if __name__=='__main__':
    op,*args=sys.argv[1:]
    runner=Run()
    if op=='run':
        folder=work/('isolated-closeout-'+args.pop(0))
        runner.run(args)
    elif op=='cli': print(runner.cli(*args))
    elif op=='call': print(runner.call(*args))
    elif op=='inspect':
        runner.call('System.Reflection.Assembly','LoadFrom',str(base/'RelicReviewV2.dll'))
        s=json.loads(runner.call('RelicWindowProbe','Inspect'))
        runner.save('inspect',s)
        print({k:v for k,v in s.items() if k!='controls'})
        print([(x['owner'],x['name']) for x in s['controls'] if x['enabled']][-12:])





