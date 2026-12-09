"""Independent current dispatch, pause/relogin, weak retry, legacy claim and actual meal acceptance."""
from pathlib import Path
import importlib.util
import json
import shutil
import subprocess
import sys
import time
import zipfile

ROOT_HERE=Path(__file__).resolve().parent
stage=sys.argv[1]
HERE=ROOT_HERE/stage
HERE.mkdir(exist_ok=True)
spec=importlib.util.spec_from_file_location('protected_helpers',ROOT_HERE.parent/'independent-final2/run.py')
r=importlib.util.module_from_spec(spec);spec.loader.exec_module(r);r.HERE=HERE
events=[]
capture=None
captures=[]

def diagnostic(method,*args):
    return r.call('IndependentDispatchAcceptanceV2',method,*args)

def native_verify(name):
    command=[sys.executable,str(r.ROOT/'tools/first-battle/fidelity/exact/native_prefs_guard.py'),'verify',
        str(r.CLIENT/'Library/MW024Guard/native-d4b-final4-20261201.json'),
        str(r.ROOT/'tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json'),
        '--expected-sha','53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635']
    result=subprocess.run(command,capture_output=True,encoding='utf8')
    r.save(name,{'command':command,'exit':result.returncode,'stdout':result.stdout,'stderr':result.stderr})
    assert result.returncode==0,result.stderr

def snapshot(label):
    value=json.loads(r.call('MiniwowExploreDispatchProbe','Snapshot'))
    full=json.loads(diagnostic('Snapshot'))
    event={'label':label,'time':time.time(),'data':value,'full':full}
    events.append(event)
    (HERE/'events.json').write_text(json.dumps(events,indent=2),encoding='utf8')
    return value,full

def start_capture():
    global capture
    capture=r.CLIENT/r.call('MiniwowBattleVisualCapture','Begin')
    (HERE/f'source-{len(captures)+1}.txt').write_text(str(capture),encoding='utf8')

def finish_capture():
    global capture
    if not capture:return
    r.end_capture()
    out=HERE/f'capture-{len(captures)+1}';out.mkdir(exist_ok=True)
    shutil.copyfile(capture/'frames.tsv',out/'frames.tsv')
    with zipfile.ZipFile(out/'raw-frames.zip','w',zipfile.ZIP_STORED) as archive:
        archive.write(capture/'frames.tsv','frames.tsv')
        for path in sorted(capture.glob('*.jpg')):archive.write(path,path.name)
    captures.append((capture,out));capture=None

def stop_play():
    r.cli('run','stop')
    for _ in range(40):
        if not r.cli('run','status')['isPlaying']:return
        time.sleep(.1)
    raise RuntimeError('Play did not stop')

def relogin():
    finish_capture();stop_play();r.start_play()
    r.call('System.Reflection.Assembly','LoadFrom',str(ROOT_HERE/'IndependentDispatchAcceptanceV2.dll'))
    start_capture();r.call('MiniwowTaskProbe','EnterGame');time.sleep(2)

def stable_service_fields(saved):
    fields=['receipts','innMeals','innCrafts','innRevenue','recruit','heroGold','recovery','healthPercent']
    return {k:saved.get(k) for k in fields}

def actual_dispatch():
    r.save('detached-final-rules',json.loads(r.call('MiniwowExploreDispatchProbe','VerifyRules')))
    r.call('MiniwowExploreDispatchProbe','Prepare');start_capture();r.call('MiniwowTaskProbe','EnterGame')
    time.sleep(.6)
    expected=None;departing=False;deadline=time.monotonic()+45
    while time.monotonic()<deadline:
        value,full=snapshot('real-world-routes')
        if expected is None:expected=stable_service_fields(full['saved'])
        assert stable_service_fields(full['saved'])==expected
        assert value['gold']==19000 and not value['receipts'] and not value['passed']
        departing|=any(h['phase']==1 for h in value['dispatches'])
        for h in value['dispatches']:
            assert h['staminaCapacity']==5
            if h['phase']==1:assert h['heroId'] not in {x['heroId'] for x in value['actual']}
        if len(value['actual'])==3:break
        time.sleep(.2)
    else:raise RuntimeError('Three actual actors never arrived')
    assert departing and {x['heroId'] for x in value['actual']}=={125,129,133}
    assert all(x['hiddenByDispatch'] for x in value['world'])
    assert not [m for m in full['models'] if m['renderer']],full['models']
    r.save('arrived-three',value)
    duplicate=json.loads(r.call('MiniwowExploreDispatchProbe','ReplayRetiredArrivals',json.dumps(value['dispatches'])))
    r.save('duplicate-arrivals',duplicate);assert duplicate['unchanged']
    executing=any(any(h["heroId"]==125 and h["phase"]==3 and h["stamina"]==5 and h["pendingStamina"]==4 for h in e["data"]["dispatches"]) and e["data"]["energyPercent"]==100 for e in events);deadline=time.monotonic()+30
    while time.monotonic()<deadline:
        value,full=snapshot('real-event-power-commit')
        primary=next(x for x in value['dispatches'] if x['heroId']==125)
        assert value['gold']==19000 and stable_service_fields(full['saved'])==expected
        if primary['phase']==3 and primary['stamina']==5:
            executing=True;assert primary['pendingStamina']==4 and value['energyPercent']==100
        if value['energyPercent']==80:
            assert primary['stamina']==4
            break
        time.sleep(.2)
    else:raise RuntimeError('Current pending stamina was not committed at real event completion')
    assert executing,'Actual execution interval must be observed before debit'
    before_reload=value
    relogin()
    value,full=snapshot('actual-relogin-restored-dispatches')
    old={x['heroId']:x for x in before_reload['dispatches']}
    assert len(value['actual'])==3
    for h in value['dispatches']:
        assert h['dispatchId']==old[h['heroId']]['dispatchId'] and h['stamina']<=old[h['heroId']]['stamina']
        assert h['staminaCapacity']==5 and h['sequence']>=old[h['heroId']]['sequence']
    assert not [m for m in full['models'] if m['renderer']]
    baseline=r.observe('town-baseline')
    r.click('TaskClick');time.sleep(.3)
    assert r.call('MiniwowTaskGuideProbe','ClickGuide','Main/MainPage/ExploreBtn').lower()=='true'
    time.sleep(1.5);r.shot('three-real-map')
    audit=json.loads(r.call('MiniwowBattleMapExplorerSetup','RuntimeAudit'));r.save('actual-map',audit)
    assert sum(audit['occupied'])==3 and sum(m['active'] for m in audit['markers'])==3
    assert sorted(m['powerCount'] for m in audit['markers'] if m['active'])==sorted(h['stamina'] for h in audit['actual'])
    r.click('MapExplorerSelect1');assert json.loads(r.call('MiniwowBattleMapExplorerSetup','RuntimeAudit'))['selectedId']==audit['actual'][1]['heroId']
    r.click('StageClick',retry=True);time.sleep(.4);r.click('SelectClick',retry=True);time.sleep(.3)
    old=snapshot('before-real-gather')[0]['dispatches']
    r.click('GatherClick',retry=True);r.wait_depart()
    paused,full=snapshot('actual-gather-paused')
    assert all(h['phase']==6 for h in paused['dispatches']) and not paused['actual']
    r.inspect('gather-party');r.shot('gather-party')
    assert len([m for m in full['models'] if m['renderer']])==3
    assert all('NativeGathering' in m['path'] for m in full['models'] if m['renderer'])
    time.sleep(.4)
    repeated=snapshot('paused-remains-paused')[0]
    assert paused['dispatches']==repeated['dispatches']
    r.click('GatherBack',retry=True);r.town(baseline);time.sleep(.3)
    resumed=snapshot('cancel-restarts-owned-routes')[0]
    assert all(h['dispatchId']!=next(x['dispatchId'] for x in old if x['heroId']==h['heroId']) for h in resumed['dispatches'])
    late=json.loads(r.call('MiniwowExploreDispatchProbe','ReplayRetiredArrivals',json.dumps(old)));r.save('retired-arrivals',late);assert late['unchanged']
    r.select();r.wait_depart();r.inspect('gather-reentry');r.shot('gather-reentry')
    assert all(h['phase']==6 for h in snapshot('reentry-pauses-fresh-routes')[0]['dispatches'])
    r.click('GatherBack',retry=True);r.town(baseline)

def weak_retry():
    r.probe('Prepare',False);start_capture();r.call('MiniwowTaskProbe','EnterGame');time.sleep(2)
    baseline=r.observe('weak-town-baseline');attempts=[]
    for index in range(2):
        r.select();r.depart();r.click('ContinueClick');result=r.settle(attempts[-1] if attempts else None);r.save('weak-result-'+str(index),result)
        report=json.loads(r.probe('Report'))['battle'];r.save('weak-report-'+str(index),report)
        assert result['wins']==1 and not result['passed'] and not result['claimed'] and result['gold']==19000
        assert [lane['encounters'][-1]['rounds'][-1]['actions'][-1]['heroHp'] for lane in report['formation']]==[0,0,44]
        assert report['ruleVersion']==2 and len(result['receipts'])==index+1
        assert result['attempt'] not in attempts;attempts.append(result['attempt'])
        r.probe('RepeatClaim');assert r.observe()['gold']==19000
        snapshot('weak-settled-'+str(index));r.shot('weak-result-'+str(index));r.click('ContinueClick',retry=True);r.town(baseline)
    assert attempts[0]!=attempts[1]

def legacy_claim():
    attempt=r.independent('InstallLegacy')
    ctor=json.loads(diagnostic('ConstructorReadOnly'));r.save('constructor-read-only',ctor)
    assert ctor=={'exactSavedBytesUnchanged':True,'optionalDispatchFieldAbsent':True}
    start_capture();r.call('MiniwowTaskProbe','EnterGame');time.sleep(2)
    for index in range(2):
        value=r.observe('legacy-loaded-'+str(index))
        assert value['attempt']==attempt and value['actions'] and value['claimed'] and value['gold']==19400 and 101001 in value['passed']
        r.probe('RepeatClaim');assert r.observe()['gold']==19400
        snapshot('legacy-claimed-'+str(index));r.shot('legacy-town-'+str(index))
        if index==0:relogin()

def normal_meal():
    diagnostic('PrepareMeal');ctor=json.loads(diagnostic('ConstructorReadOnly'));r.save('constructor-read-only',ctor)
    assert ctor['exactSavedBytesUnchanged'] and ctor['optionalDispatchFieldAbsent']
    start_capture();r.call('MiniwowTaskProbe','EnterGame');time.sleep(1.5)
    before,full=snapshot('others-away-primary-hungry');saved=full['saved'];receipts=saved['receipts'];recruit=saved['recruit']
    assert before['energyPercent']==0 and {h['heroId'] for h in before['dispatches']}=={129,133}
    diagnostic('OpenInn');time.sleep(.5);r.click('RestClick',retry=True)
    during,full=snapshot('real-meal-started');assert full['saved']['innRestEndTicks']>0 and full['saved']['innMeals']==0
    assert full['saved']['items']['77111']==0 and full['saved']['heroGold']<saved['heroGold']
    deadline=time.monotonic()+20
    while time.monotonic()<deadline:
        value,full=snapshot('real-postmeal-departure')
        assert full['saved']['receipts']==receipts and full['saved']['recruit']==recruit and full['saved']['recovery']==saved['recovery']
        assert value['gold']==19000 and not value['receipts'] and not value['passed']
        if full['saved']['innMeals']==1 and any(h['heroId']==125 for h in value['dispatches']):break
        time.sleep(.2)
    else:raise RuntimeError('Real meal did not enable primary departure')
    assert full['saved']['innRestEndTicks']==0 and full['saved']['innRevenue']==saved['heroGold']-full['saved']['heroGold']
    counts={key:full['saved'][key] for key in ['innMeals','innRevenue','heroGold']}
    r.click('RestClick',retry=True);after=snapshot('repeat-meal-rejected-while-away')[1]['saved']
    assert {key:after[key] for key in counts}==counts and after['receipts']==receipts
    r.shot('postmeal-dispatch');diagnostic('CloseInn')

native_verify('native-before-round')
r.start_play();checkpoint=json.loads(r.probe('Backup'));r.save('backup',checkpoint)
try:
    r.call('System.Reflection.Assembly','LoadFrom',str(ROOT_HERE/'IndependentDispatchAcceptanceV2.dll'))
    {'dispatch':actual_dispatch,'weak':weak_retry,'legacy':legacy_claim,'meal':normal_meal}[stage]()
    errors=r.cli('console','--type','error','--count','12');r.save('console',errors);assert errors['totalCount']==0,errors
    r.save('result-status',{'passed':True,'stage':stage})
finally:
    try:finish_capture()
    finally:
        r.restore(checkpoint)
        native_verify('native-after-round')
for source,out in captures:
    spec=importlib.util.spec_from_file_location('encoder',ROOT_HERE.parent/'record.py');encoder=importlib.util.module_from_spec(spec);spec.loader.exec_module(encoder);encoder.encode(source,out)
print('independent current '+stage+' passed')
