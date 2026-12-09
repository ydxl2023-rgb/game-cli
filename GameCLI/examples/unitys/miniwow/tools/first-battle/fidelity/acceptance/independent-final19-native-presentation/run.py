"""Independent final19 real strong/weak, source hit-color and death/ownership evidence."""
from pathlib import Path
import hashlib
import importlib.util
import json
import shutil
import subprocess
import sys
import time
import traceback
import zipfile
import protected19_helpers as safe

from PIL import Image

BASE=Path(__file__).resolve().parent
stage=sys.argv[1]
HERE=BASE/stage
HERE.mkdir(exist_ok=True)
spec=importlib.util.spec_from_file_location('protected',BASE.parent/'independent-final2/run.py')
r=importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE=HERE
safe.install_token_refresh(r)
derived=[]


def guard(label):
 command=[sys.executable,str(r.ROOT/'tools/first-battle/fidelity/exact/native_prefs_guard.py'),'verify',str(r.CLIENT/'Library/MW024Guard/native-d4b-final4-20261201.json'),str(r.ROOT/'tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json'),'--expected-sha','53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635']
 result=subprocess.run(command,capture_output=True,encoding='utf8')
 r.save(label,{'exit':result.returncode,'stdout':result.stdout,'stderr':result.stderr})
 assert result.returncode==0,result.stderr


def shot(label):
 name='independent-final19-'+str(time.monotonic_ns())
 r.independent('Capture',name)
 source=r.CLIENT/'Library/MW024'/(name+'.png')
 deadline=time.monotonic()+8
 while not source.exists() and time.monotonic()<deadline:time.sleep(.05)
 target=HERE/(label+'-native1080.png')
 shutil.copyfile(source,target)
 with Image.open(target) as image:
  assert image.size==(1080,2400),image.size
  image.resize((720,1600),Image.Resampling.BILINEAR).save(HERE/(label+'-derived720.png'))
 derived.append({'native':target.name,'nativeSha256':hashlib.sha256(target.read_bytes()).hexdigest(),'derived':label+'-derived720.png','derivation':'Pillow bilinear1080x2400->720x1600'})
 (HERE/'derived-images.json').write_text(json.dumps(derived,indent=2)+'\n',encoding='utf8')


def hit(label=None):
 state=json.loads(r.call('IndependentHitAudit19','Snapshot'))
 if label:r.save(label,state)
 return state


def numbers(label):
 value=json.loads(r.call('MiniwowBattleNumberProbe','Snapshot'))
 r.save(label,value)
 return value


def settle(previous=None):
 deadline=time.monotonic()+130
 captured_boss=False
 while time.monotonic()<deadline:
  outcome=r.observe()
  if outcome['attempt'] and outcome['attempt']!=previous:return outcome
  state=hit()
  if not captured_boss and len(state['lanes'])==3 and all(lane['bossPresent'] and lane['bossHealth']>0 for lane in state['lanes']):
   bars=json.loads(r.independent('BossBars'))
   if len(bars)==3 and all(row['bossHudActive'] for row in bars):
    assert all(row['enemySmallBarInstances']==0 and row['activeEnemySmallBars']==0 and row['heroSmallBarActive'] for row in bars),bars
    r.save('actual-live-boss-only-large',bars)
    r.save('actual-boss-hit-state',state)
    shot('actual-boss-only-large')
    captured_boss=True
  time.sleep(.3)
 raise RuntimeError('Actual battle did not commit')


def strong():
 r.call('MiniwowExploreDispatchProbe','Prepare')
 r.call('MiniwowTaskProbe','EnterGame')
 time.sleep(2)
 deadline=time.monotonic()+65
 while time.monotonic()<deadline:
  owners=json.loads(r.call('MiniwowExploreDispatchProbe','Snapshot'))
  if len(owners['actual'])==3:break
  time.sleep(.35)
 else:raise RuntimeError('Three real dispatch owners did not arrive')
 r.save('actual-dispatches',owners)
 baseline=r.observe('town-baseline')
 r.click('TaskClick')
 time.sleep(.3)
 assert r.call('MiniwowTaskGuideProbe','ClickGuide','Main/MainPage/ExploreBtn').lower()=='true'
 time.sleep(1.5)
 shot('map')
 r.click('StageClick',retry=True)
 time.sleep(.5)
 r.click('SelectClick',retry=True)
 time.sleep(.4)
 r.click('GatherClick',retry=True)
 r.wait_depart()
 time.sleep(1.5)
 gathering=json.loads(r.call('MiniwowBattleDeploymentProbe','Inspect'))
 r.save('gathering',gathering)
 assert gathering['render']=={'width':1080,'height':2400}
 party=[item for item in gathering['world'] if item['renderer'] and any(key in item['source'] for key in ['20025','20029','20033'])]
 assert len(party)==3 and all('NativeGathering' in item['path'].split('/') for item in party)
 shot('gathering')
 entered=r.depart()
 r.save('entered-uncommitted',entered)
 assert not entered['attempt'] and not entered['receipts'] and entered['gold']==19000
 r.save('runtime-native-bindings',json.loads(r.call('IndependentRoomFlow19','Bindings')))
 r.save('fresh-native-curve-samples',json.loads(r.call('MiniwowBattleRouteSetup','Audit')))
 if stage=='strong-mixed':
  exercise_speed_phases()
 if stage=='strong-2x':
  r.click('ContinueClick',retry=True)
  assert hit('actual-2x-initial')['runtimeSpeed']==2
 time.sleep(1.8)
 assert hit('actual-playback-state')['runtimeSpeed']==(2 if stage=='strong-2x' else 1)
 shot('actual-playback-early')
 time.sleep(2.5)
 assert hit('actual-speed-stable')['runtimeSpeed']==(2 if stage=='strong-2x' else 1)
 shot('actual-playback-stable')
 result=settle()
 r.save('result',result)
 report=json.loads(r.probe('Report'))['battle']
 r.save('report',report)
 hp=[lane['encounters'][-1]['rounds'][-1]['actions'][-1]['heroHp'] for lane in report['formation']]
 assert report['ruleVersion']==2 and hp==[65,58,44]
 assert result['wins']==3 and result['gold']==19000 and not result['claimed'] and result['passed']==[101001]
 time.sleep(.8)
 shot('settlement')
 r.click('ContinueClick',retry=True)
 returned=r.town(baseline)
 r.save('returned-unclaimed',returned)
 assert returned['gold']==19000
 assert hit('returned-actor-cleanup')['actors']==[]
 assert numbers('returned-number-cleanup')['items']==[]
 shot('returned-unclaimed')
 r.click('TaskClick',retry=True)
 time.sleep(.4)
 assert r.observe('manual-claim')['gold']==19400
 r.probe('RepeatClaim')
 assert r.observe('duplicate-claim')['gold']==19400
 print('final19 actual strong65/58/44, return/manual400/duplicate passed',flush=True)


def boundary():
 r.probe('Prepare',False)
 r.call('MiniwowTaskProbe','EnterGame')
 time.sleep(3)
 baseline=r.observe('town-baseline')
 r.select()
 r.depart()
 time.sleep(1.8)
 hit('weak-1x')
 r.click('ContinueClick',retry=True)
 assert hit('weak-2x')['runtimeSpeed']==2
 result=settle()
 report=json.loads(r.probe('Report'))['battle']
 r.save('weak-result',result)
 r.save('weak-report',report)
 assert result['wins']==1 and result['gold']==19000 and not result['passed'] and not result['claimed']
 assert [lane['encounters'][-1]['rounds'][-1]['actions'][-1]['heroHp'] for lane in report['formation']]==[0,0,44]
 previous=result['attempt']
 assert len(result['receipts'])==1
 hit('weak-hero-death-and-result')
 r.probe('RepeatClaim')
 assert r.observe()['gold']==19000
 time.sleep(.6)
 shot('weak-settled')
 r.click('ContinueClick',retry=True)
 r.town(baseline)
 assert hit('weak-cleanup')['actors']==[]
 print('final19 actual weak0/0/44/unpassed19000 passed',flush=True)
 # Actual gathering cancellation and replay of its retired open/finish/close callbacks.
 r.select()
 old=json.loads(r.independent('RememberEntrance'))
 r.save('old-entrance',old)
 r.click('GatherBack',retry=True)
 r.town(baseline)
 r.select()
 r.wait_depart()
 early=json.loads(r.independent('LateEntrance'))
 r.save('early-retired-entrance-callbacks',early)
 assert early['retained'] and early['contextBound'] and early['old']!=early['nextAttempt']
 entered=r.depart()
 time.sleep(1.8)
 deadline=time.monotonic()+10
 while time.monotonic()<deadline:
  active=numbers('before-active-pending-close')
  if any(item['active'] for item in active['items']):break
  time.sleep(.05)
 else:raise RuntimeError('No real active indicator before synchronous retirement')
 closed=json.loads(r.call('MiniwowBattleNumberProbe','RememberAndClose'))
 r.save('active-and-pending-closed',closed)
 assert closed['pendingShowsQueuedBeforeSynchronousClose']==3
 r.town(baseline)
 assert hit('closed-actor-effects')['actors']==[]
 assert numbers('closed-numbers')['items']==[]
 r.select()
 fresh=r.depart()
 time.sleep(1.8)
 late=json.loads(r.call('MiniwowBattleNumberProbe','LateNumbers'))
 r.save('old-completion-twice',late)
 assert late['oldObjectsAbsent']
 current=r.observe('fresh-after-old-completion')
 assert current['active']==fresh['active'] and current['attempt']==previous and current['rooms']==3 and current['gold']==19000 and len(current['receipts'])==1
 # Explicit display-only Apply(+1) sample on a live hero already playing battle_idle.
 deadline=time.monotonic()+6
 while time.monotonic()<deadline:
  healed=json.loads(r.call('IndependentHitAudit19','TryPositiveHeal'))
  if healed['status']=='applied':break
  time.sleep(.1)
 else:raise RuntimeError('No live battle_idle hero available for positive synthetic Apply sample')
 r.save('synthetic-positive-apply',healed)
 assert healed['syntheticOnly'] and healed['delta']==1 and healed['sameTrackEntry'] and healed['before']==healed['after']=='battle_idle'
 time.sleep(.25)
 hit('after-synthetic-positive-apply')
 numbers('after-synthetic-heal-number')
 shot('fresh-and-synthetic-positive-heal')
 stable=r.observe('fresh-after-synthetic-visual-only')
 assert stable['active']==fresh['active'] and stable['attempt']==previous and len(stable['receipts'])==1 and stable['gold']==19000
 r.independent('Close')
 r.town(baseline)
 clean=hit('final-actor-effect-cleanup')
 assert clean['actors']==[] and clean['effects']==[] and clean['lanes']==[]
 clean_numbers=numbers('final-number-cleanup')
 assert clean_numbers['items']==[] and clean_numbers['presenters']==[]
 print('early/late retired callbacks, synthetic heal-no-hit and cleanup passed',flush=True)



def birth_boundary():
 r.probe('Prepare',True)
 r.call('MiniwowTaskProbe','EnterGame')
 time.sleep(3)
 baseline=r.observe('town-baseline')
 previous_ids=[]
 previous_lanes=[]
 for phase in ['hidden','mix']:
  r.select()
  fresh=r.depart()
  if phase=='mix':r.click('ContinueClick',retry=True)
  time.sleep(1.5)
  current=r.observe(phase+'-fresh-uncommitted')
  assert current['active']==fresh['active'] and current['gold']==19000 and not current['attempt'] and not current['receipts']
  state=hit(phase+'-fresh-actors')
  assert all(actor['id']not in previous_ids for actor in state['actors'])
  owners=json.loads(r.call('IndependentEffectOwner19','Snapshot'))
  current_lanes=[lane['id']for lane in json.loads(r.call('IndependentEntranceAudit19','Snapshot'))['lanes']]
  r.save(phase+'-fresh-effect-owners',{'effects':owners,'currentLaneIds':current_lanes,'retiredLaneIds':previous_lanes})
  assert all(effect['ownerLaneId']in current_lanes and effect['ownerLaneId']not in previous_lanes for effect in owners)
  r.call('IndependentEntranceAudit19','ArmClose',phase)
  deadline=time.monotonic()+100
  while time.monotonic()<deadline:
   value=json.loads(r.call('IndependentEntranceAudit19','Closed'))
   if value['status']=='closed':break
   time.sleep(.15)
  else:raise RuntimeError('Actual Boss '+phase+'phase never closed')
  r.save(phase+'-actual-close',value)
  assert value['phase']==phase
  previous_ids += [a['id']for lane in value['beforeClose']['lanes']for a in lane['actors']]
  previous_lanes += [lane['id']for lane in value['beforeClose']['lanes']]
  r.town(baseline)
  clean=hit(phase+'-town-cleanup')
  assert clean['actors']==[] and clean['effects']==[] and clean['lanes']==[]
  assert numbers(phase+'-number-cleanup')['items']==[]
  shot(phase+'-returned-town')
 r.select()
 fresh=r.depart()
 time.sleep(2)
 state=hit('third-fresh-after-old-births')
 assert all(actor['id']not in previous_ids for actor in state['actors'])
 owners=json.loads(r.call('IndependentEffectOwner19','Snapshot'))
 current_lanes=[lane['id']for lane in json.loads(r.call('IndependentEntranceAudit19','Snapshot'))['lanes']]
 r.save('third-fresh-effect-owners',{'effects':owners,'currentLaneIds':current_lanes,'retiredLaneIds':previous_lanes})
 assert all(effect['ownerLaneId']in current_lanes and effect['ownerLaneId']not in previous_lanes for effect in owners)
 current=r.observe('third-fresh-uncommitted')
 assert current['active']==fresh['active'] and current['gold']==19000 and not current['attempt'] and not current['receipts'] and current['rooms']==3
 shot('third-fresh-real-battle')
 r.independent('Close')
 r.town(baseline)
 assert hit('final-birth-cleanup')['actors']==[]
 assert numbers('final-birth-number-cleanup')['items']==[]
 print('actual hidden1x and visible birth-mix2x close, fresh real rooms/owners passed',flush=True)

def exercise_speed_phases():
 captured_boss=False
 for phase in ('entrance','effects','clear','jump','birth','exit'):
  deadline=time.monotonic()+110
  while time.monotonic()<deadline:
   frame=json.loads(r.call('IndependentRoomFlow19','Snapshot'))
   speed_state=json.loads(r.call('IndependentSpeedAudit19','Snapshot')) if phase=='effects' else None
   matched=False
   for room in frame['rooms']:
    actors=[actor for actor in frame['actors'] if actor['room']==room['id']]
    hero=next(actor for actor in actors if '/hero_' in actor['model'])
    entrance=room['entranceSequence']
    complete=room['roomSequence']
    if phase=='entrance' and entrance and .8<entrance['elapsed']<2.5:matched=True
    if phase=='effects' and any(effect['lane'] for effect in speed_state['effects']):matched=True
    if phase=='clear' and complete and complete['elapsed']<.45:matched=True
    if phase=='jump' and hero['track']=='jump':matched=True
    if phase=='birth' and any('moster_3_chailangren' in actor['model'] and
       (actor['track']=='birth' or actor['mixingFrom']=='birth') for actor in actors):matched=True
    if phase=='exit' and complete and room['outcomeReady'] and hero['track']=='run':matched=True
   if not captured_boss and len(frame['rooms'])==3 and all(
      room['boss'] and room['bossHealth']>0 for room in frame['rooms']):
    bars=json.loads(r.independent('BossBars'))
    if all(row['bossHudActive'] for row in bars):
     assert all(row['enemySmallBarInstances']==0 and row['activeEnemySmallBars']==0 for row in bars)
     r.save('actual-live-boss-only-large',bars)
     shot('actual-boss-only-large')
     captured_boss=True
   if matched:
    changed=json.loads(r.call('IndependentSpeedAudit19','ClickAndRead',phase))
    r.save('speed-'+phase+'-same-call',changed)
    assert changed['clicked']
    assert changed['before']['frame']==changed['after']['frame']
    expected=2 if changed['before']['runtimeSpeed']==1 else 1
    assert changed['after']['runtimeSpeed']==expected
    if phase!='effects' or any(effect['lane'] for effect in changed['before']['effects']):break
   time.sleep(.025)
  else:raise RuntimeError('Actual control speed phase not observed: '+phase)
  print('Independent actual speed control: '+phase,flush=True)
 state=json.loads(r.call('IndependentSpeedAudit19','Snapshot'))
 if state['runtimeSpeed']!=1:
  r.save('speed-normalize-to1',json.loads(r.call('IndependentSpeedAudit19','ClickAndRead','normalize-to1')))

capture=None
checkpoint=None
started=False
own=False
root_hit=False
number=False
safe.verify_frozen(r, 'frozen-before')
guard('native-before')
assert safe.quiescent(r)
try:
 started=True
 r.start_play()
 r.call('MiniwowHomeProbe','SetResolution',1080,2400)
 checkpoint=json.loads(r.probe('Backup'))
 r.save('backup',checkpoint)
 r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentSpeedAudit19.dll'))
 r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentRoomFlow19.dll'))
 r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentHitAudit19.dll'))
 r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentEntranceAudit19.dll'))
 r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentLoadingAudit19.dll'))
 r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentEffectOwner19.dll'))
 r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentBossHud19.dll'))
 r.call('IndependentBossHud19','Begin')
 capture=r.CLIENT/r.call('MiniwowBattleVisualCapture','Begin')
 (HERE/'source.txt').write_text(str(capture),encoding='utf8')
 r.call('IndependentSpeedAudit19','Begin')
 r.call('IndependentRoomFlow19','Begin','independent-final19-'+stage)
 r.call('IndependentHitAudit19','Begin');own=True
 r.call('IndependentEntranceAudit19','Begin','independent-final19-'+stage)
 r.call('IndependentLoadingAudit19','Begin')
 r.call('MiniwowBattleHitReactionProbe','Begin');root_hit=True
 r.call('MiniwowBattleNumberProbe','Begin');number=True
 {'strong-1x':strong,'strong-mixed':strong,'strong-2x':strong,'boundary':boundary,'birth-boundary':birth_boundary}[stage]()
 errors=r.cli('console','--type','error','--count','12')
 r.save('console',errors)
 assert errors['totalCount']==0,errors
 r.save('result-status',{'passed':True,'stage':stage})
except BaseException:
 (HERE/'FAILURE.txt').write_text(traceback.format_exc(),encoding='utf8')
 raise
finally:
 try:
  try:
   if own:
    r.save('boss-hud-observer-end',json.loads(r.call('IndependentBossHud19','End',str(HERE))))
    speed_ended=json.loads(r.call('IndependentSpeedAudit19','End',str(HERE)))
    r.save('speed-observer-end',speed_ended)
    assert speed_ended['errors']==0,speed_ended
    flow_ended=json.loads(r.call('IndependentRoomFlow19','End',str(HERE)))
    r.save('room-flow-observer-end',flow_ended)
    assert flow_ended['errors']==0,flow_ended
    loading_ended=json.loads(r.call('IndependentLoadingAudit19','End',str(HERE)))
    r.save('loading-observer-end',loading_ended)
    ended=json.loads(r.call('IndependentEntranceAudit19','End',str(HERE)))
    r.save('entrance-observer-end',ended)
    r.save('own-observer-end',json.loads(r.call('IndependentHitAudit19','End',str(HERE/'independent-hit-frames.json'))))
    assert ended['errors']==0 and loading_ended['errors']==0,(ended,loading_ended)
  finally:
   try:
    if root_hit:
     ended=json.loads(r.call('MiniwowBattleHitReactionProbe','End','independent-final19-'+stage))
     shutil.copyfile(r.CLIENT/ended['path'],HERE/'delivered-probe-hit-frames.json')
   finally:
    try:
     if number:
      ended=json.loads(r.call('MiniwowBattleNumberProbe','End','independent-final19-'+stage))
      shutil.copyfile(r.CLIENT/ended['path'],HERE/'number-frames.json')
    finally:
     if capture:
      r.end_capture()
      assert r.call('MiniwowBattleVisualCapture','Ready').lower()=='true'
      shutil.copyfile(capture/'frames.tsv',HERE/'timestamps.tsv')
      with zipfile.ZipFile(HERE/'original-frames.zip','w',zipfile.ZIP_STORED) as archive:
       for path in sorted(capture.iterdir()):archive.write(path,path.name)
 finally:
  if checkpoint:r.restore(checkpoint)
  elif started:r.cli('run','stop')
  assert safe.quiescent(r)
  safe.wait_stopped(r)
  guard('native-after')
  safe.verify_frozen(r, 'frozen-after')
if capture:
 if (HERE/'independent-entrance-images.json').exists():
  for row in json.loads((HERE/'independent-entrance-images.json').read_text(encoding='utf8')):
   original=r.CLIENT/row['path']
   if original.exists():shutil.copyfile(original,HERE/original.name)
 stamps=(HERE/'timestamps.tsv').read_text(encoding='utf8').splitlines()
 summary={'rawFrames':len(stamps),'duration':float(stamps[-1].split('\t')[0]),'rawZipSha256':hashlib.sha256((HERE/'original-frames.zip').read_bytes()).hexdigest(),'render':[1080,2400],'capture':[720,1600]}
 (HERE/'summary.json').write_text(json.dumps(summary,indent=2)+'\n',encoding='utf8')
print('independent final19 '+stage+' passed',flush=True)
