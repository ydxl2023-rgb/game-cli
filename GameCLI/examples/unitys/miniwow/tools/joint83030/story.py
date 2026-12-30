import window_run as w
from window_run import Run,work,base,json,sys,time,window
w.folder=work/('isolated-closeout-'+sys.argv.pop(1))
r=Run()
r.call('System.Reflection.Assembly','LoadFrom',str(base/'RelicReviewV2.dll'))
r.inspect()
r.call('System.Reflection.Assembly','LoadFrom',str(work/'OpeningPreview.dll'))
r.call('System.Reflection.Assembly','LoadFrom',str(work/'OpeningEvidence.dll'))
rec=window.start_capture(r.cli,r.output/'capture',True)
def sample(i):
 s=r.inspect()
 r.save('state-'+i,s)
 for p,m in [('Session','Snapshot'),('Town','Snapshot'),('Opening','CleanupSnapshot')]:
  r.save(p+i,json.loads(r.call('Miniwow'+p+'Probe',m)))
 if any(x['owner']=='UIHome' for x in s['controls']):
  r.save('ui-'+i,json.loads(r.call('OpeningEvidence','Inspect')))
  if json.loads((r.output/('Opening'+i+'.json')).read_bytes())['movies']<=1:
   snap=json.loads(r.call('MiniwowOpeningProbe','Snapshot'))
   print(i,snap['phase'],snap['water'],flush=True)
   r.save('phase-'+i,snap)
  r.save('ledger-'+i,json.loads(r.call('MiniwowChapterProbe','CapturePreferences')))
 return s
try:
 time.sleep(.7)
 sample('before')
 for i,a in enumerate(sys.argv[1:]):
  if a=='return': print(r.call('MiniwowSessionProbe','Return'))
  elif a=='begin':
   r.call('System.Reflection.Assembly','LoadFrom',str(work/'CampEvidence.dll'))
   r.call('CampEvidence','Start')
  elif a=='finish':
   r.save('transition',json.loads(r.call('CampEvidence','Read')))
  elif a=='capture':
   for m in ['VerifyPointerCapture','VerifyCancellation']:
    result=r.call('MiniwowPlayerProbe',m)
    r.save(m, result)
    assert result.lower()=='true'
  elif a=='drag':
   r.call('System.Reflection.Assembly','LoadFrom',str(work/'VillageDrag.dll'))
   r.call('VillageDrag','Start')
   for j in range(45):
    v=json.loads(r.call('VillageDrag','Read'))
    if v and v[-1].startswith(('up','blocked')): break
    time.sleep(.2)
   r.save('drag-'+str(i),v)
   print(v[-1])
  elif a=='walk': r.call('MiniwowOpeningProbe','WalkToWater')
  elif a.startswith('+'): time.sleep(float(a[1:]))
  else:
   end=time.monotonic()+35
   while True:
    b=next((x for x in r.inspect()['controls'] if x['name'] in a.split('/') and x['enabled']),None)
    if b:break
    if time.monotonic()>end:raise RuntimeError(a)
    time.sleep(.35)
   r.pointer(rec,b['owner'],b['name'],0)
  time.sleep(1.4)
  sample(str(i))
finally:
 window.finish_capture(rec,r.output/'manifest.json')
