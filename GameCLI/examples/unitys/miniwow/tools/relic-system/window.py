"""Development window runs. Always use an existing isolated editor and the original pointer and movie tools."""
from pathlib import Path
import sys,time,json,os,uuid
here=Path(__file__).resolve().parent
client=here.parents[1]/'client'
base=client/'Library/GameCLI/RelicSystem'
sys.path[:0]=[str(here.parent/'chapter-one-closeout'),str(here.parent/'editor-background')]
from session import Session
from window_recording import start_capture,finish_capture

class Window(Session):
    def __init__(self):
        self.output=base/('window-'+time.strftime('%Y%m%d-%H%M%S')+'-'+uuid.uuid4().hex[:6])
        self.output.mkdir()
        print(self.output,flush=True)
    def inspect(self):
        state=json.loads(self.call('RelicWindowProbe','Inspect'))
        if Path(state.get('sandbox') or '') not in (base/'isolated-113-ui',base/'isolated-113-convert',base/'isolated-closeout-32',base/'isolated-closeout-113',base/'isolated-closeout-40',base/'isolated-closeout-slider',base/'isolated-closeout-day22',base/'isolated-closeout-day1',base/'isolated-closeout-day2',base/'isolated-closeout-trial') or not state['playing']:
            raise RuntimeError('Unverified test session')
        return state
    def snap(self, index):
        state=self.inspect()
        self.save(index,state)
        self.save('bounds-'+index,json.loads(self.call('RelicSafePreview','Bounds')))
        self.save('geometry-'+index,json.loads(self.call('MiniwowHomeProbe','GameViewGeometry')))
        print(index,[(b['owner'],b['name']) for b in state['controls'] if b['enabled']][-3:],flush=True)
    def pointer(self,recorder,owner,name,identity):
        key=uuid.uuid4().hex
        request=dict(recorderPid=recorder.process.pid,id=key,name=name,owner=owner,click=True,timeout=10,identity=identity)
        if owner=='UIFirstRecharge' and name=='CloseClick': request.update(u=.08,v=.03)
        if owner in ('UIChapterReward','UIDailyTask') and name=='CloseClick': request.update(u=.1,v=.045)
        if name in ('Blocker','BlackBack'): request.update(u=.08,v=.08)
        def probe(op,arg):
            return json.loads(self.call('RelicReviewPointer',op,arg))
        result=probe('Begin',json.dumps(request,separators=(',',':')))
        deadline=time.monotonic()+15
        while not result['done']:
            if time.monotonic()>deadline:
                probe('Cancel',key)
                raise TimeoutError(key)
            time.sleep(.15)
            result=probe('Poll',key)
        self.save('click-'+key,result)
        print(name,result['accepted'],result['reason'],result.get('top'),flush=True)
        if not result['accepted']:
            raise RuntimeError('Pointer not accepted')
    def run(self,steps):
        self.call('System.Reflection.Assembly','LoadFrom',str(base/'RelicReviewV2.dll'))
        self.inspect()
        self.call('System.Reflection.Assembly','LoadFrom',str(base/'RelicSafePreview.dll'))
        if any(step.split(':')[0] in ('tap','up','right','interrupt','observe') for step in steps):
            self.call('System.Reflection.Assembly','LoadFrom',str(base/'RelicGestures.dll'))
        if 'trace' in steps:
            self.call('System.Reflection.Assembly','LoadFrom',str(base/'RelicGuideTrace.dll'))
        self.snap('before')
        if not steps:
            return
        recorder=start_capture(self.cli,self.output/'capture',True)
        try:
            time.sleep(.7)
            for i,arg in enumerate(steps):
                if arg=='interrupt':
                    if Path(self.inspect()['sandbox']) != base/'isolated-closeout-32' or i!=len(steps)-1:
                        raise RuntimeError('Unexpected interruption target')
                    state=json.loads(self.call('RelicGestures','Read'))
                    self.save('interrupt-'+str(i),state)
                    if not any(m['isPlaying'] for m in state['movies']):
                        raise RuntimeError('Movie no longer playing')
                    self.save('stop-'+str(i), self.cli('run','stop'))
                    time.sleep(1.8)
                    break
                elif arg.startswith(('tap:','up:','right:')):
                    op,x,y=arg.split(':')
                    self.save('start-'+str(i),json.loads(self.call('RelicGestures','Read')))
                    self.call('RelicGestures','Begin',recorder.process.pid,op,int(x),int(y))
                    deadline=time.monotonic()+12
                    while True:
                        report=json.loads(self.call('RelicGestures','Read'))
                        if not report['active']:
                            break
                        if time.monotonic()>deadline:
                            raise TimeoutError(op)
                        time.sleep(.12)
                    self.save('input-'+str(i),report)
                    if any('error' in row for row in report['events']):
                        raise RuntimeError(report)
                elif arg=='trace':
                    self.call('RelicGuideTrace','Begin',recorder.process.pid)
                elif arg=='finish-trace':
                    self.save('guide',json.loads(self.call('RelicGuideTrace','End')))
                elif arg=='cache':
                    self.save('cache-'+str(i),json.loads(self.call('RelicOwnershipCheck','Snapshot')))
                elif arg=='observe':
                    self.save('observe-'+str(i),json.loads(self.call('RelicGestures','Read')))
                elif arg=='batch':
                    if Path(self.inspect()['sandbox']) != base/'isolated-113-convert':
                        raise RuntimeError('Not the conversion checkpoint')
                    self.pointer(recorder,'UIRelicDraw','tenExploreBtn',0)
                    time.sleep(2)
                    for j in range(12):
                        controls=self.inspect()['controls']
                        if not any(x['owner']=='UIRelicDraw' and x['name']=='Blocker' for x in controls):
                            break
                        self.pointer(recorder,'UIRelicDraw','Blocker',0)
                        time.sleep(.9)
                    raw=json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))
                    self.save('ledger-'+str(i),raw)
                    v=json.loads(raw['home.homeentity.village'])
                    if v['relicDraw']['pending']:
                        raise RuntimeError('Still pending')
                    print(v['items'].get('180006'), v['items'].get('190004'), flush=True)
                    if v['items'].get('180006',0)>=97:
                        break
                elif arg.startswith('wait='):
                    time.sleep(float(arg[5:]))
                elif arg.startswith('height='):
                    self.call('MiniwowHomeProbe','SetResolution',1080,int(arg[7:]))
                elif arg in ('safe','restore'):
                    self.save('inset-'+str(i),json.loads(self.call('RelicSafePreview','Apply',arg=='safe')))
                elif arg=='ledger':
                    self.save('ledger-'+str(i),json.loads(self.call('MiniwowChapterProbe','CapturePreferences')))
                else:
                    parts=arg.split(':')
                    self.pointer(recorder,parts[0],parts[1],int(parts[2]) if len(parts)>2 else 0)
                time.sleep(.85)
                self.snap('page-'+str(i))
        finally:
            finish_capture(recorder,self.output/'manifest.json')

if __name__=='__main__':
    Window().run(sys.argv[1:])
