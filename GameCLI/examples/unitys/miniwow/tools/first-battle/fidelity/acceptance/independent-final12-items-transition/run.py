"""Independent final12 actual map/strong route and exact-frame coroutine retirement cases."""
from pathlib import Path
import importlib.util
import json
import shutil
import subprocess
import sys
import time
import zipfile

HERE_ROOT=Path(__file__).resolve().parent
stage=sys.argv[1]
HERE=HERE_ROOT/stage;HERE.mkdir(exist_ok=True)
spec=importlib.util.spec_from_file_location('protected',HERE_ROOT.parent/'independent-final2/run.py')
r=importlib.util.module_from_spec(spec);spec.loader.exec_module(r);r.HERE=HERE
capture=None

def guard(name):
    command=[sys.executable,str(r.ROOT/'tools/first-battle/fidelity/exact/native_prefs_guard.py'),'verify',
        str(r.CLIENT/'Library/MW024Guard/native-d4b-final4-20261201.json'),
        str(r.ROOT/'tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json'),
        '--expected-sha','53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635']
    value=subprocess.run(command,capture_output=True,encoding='utf8');r.save(name,{'exit':value.returncode,'stdout':value.stdout,'stderr':value.stderr});assert value.returncode==0,value.stderr

def strong():
    r.call('MiniwowExploreDispatchProbe','Prepare')
    r.call('MiniwowTaskProbe','EnterGame');time.sleep(2)
    deadline=time.monotonic()+45
    while time.monotonic()<deadline:
        actual=json.loads(r.call('MiniwowExploreDispatchProbe','Snapshot'))
        if len(actual['actual'])==3:break
        time.sleep(.25)
    else:raise RuntimeError('Three real map explorers did not arrive')
    r.save('actual-dispatch',actual);baseline=r.observe('town-baseline')
    r.click('TaskClick');time.sleep(.3)
    assert r.call('MiniwowTaskGuideProbe','ClickGuide','Main/MainPage/ExploreBtn').lower()=='true'
    time.sleep(1.5);r.shot('map-items')
    items=json.loads(r.call('MiniwowBattleMapRewardSetup','RuntimeAudit'));r.save('map-items',items)
    assert len([x for x in items if x['name'].startswith('MapRewardTierText') and x['active'] and x['text']=='10级'])==3
    assert all(x['sprite'].endswith('/common_bg_21.png') for x in items if x['name'].startswith('DropFrame'))
    time.sleep(.7);assert items==json.loads(r.call('MiniwowBattleMapRewardSetup','RuntimeAudit'))
    task=json.loads(r.call('IndependentMapTask','Snapshot'));r.save('map-task',task)
    assert task['visible'] and task['liveStatus']=='Active' and task['liveProgress']==0
    assert task['fontSize']==30 and task['outlineOrShadowCount']==0 and abs(task['rootSize'][0]-task['preferredWidth']-130.5)<.02
    roster=json.loads(r.call('MiniwowBattleMapExplorerSetup','RuntimeAudit'));r.save('map-roster',roster)
    assert sum(roster['occupied'])==3 and sum(m['active'] for m in roster['markers'])==3
    r.click('MapExplorerSelect1');chosen=json.loads(r.call('MiniwowBattleMapExplorerSetup','RuntimeAudit'));r.save('footer-selected',chosen)
    assert chosen['selectedId']==roster['actual'][1]['heroId']
    r.click('StageClick',retry=True);time.sleep(.5);r.click('SelectClick',retry=True);time.sleep(.4);r.click('GatherClick',retry=True)
    r.wait_depart();time.sleep(1.5);r.inspect('gather-three');r.shot('gather')
    r.depart()
    time.sleep(1.3);r.shot('battle-after-fade')
    outcome=r.settle();r.save('battle-result',outcome)
    report=json.loads(r.probe('Report'))['battle'];r.save('battle-report',report)
    assert outcome['wins']==3 and outcome['gold']==19000 and not outcome['claimed']
    assert report['ruleVersion']==2 and [l['encounters'][-1]['rounds'][-1]['actions'][-1]['heroHp'] for l in report['formation']]==[65,58,44]
    time.sleep(1.2);r.shot('settlement');r.click('ContinueClick',retry=True)
    returned=r.town(baseline);r.save('returned',returned);assert returned['gold']==19000
    r.shot('returned-pending');r.click('TaskClick',retry=True);time.sleep(.4)
    claimed=r.observe('claimed');assert claimed['gold']==19400 and claimed['claimed']
    r.probe('RepeatClaim');assert r.observe('duplicate-claim')['gold']==19400

def boundary():
    r.call('MiniwowExploreDispatchProbe','Prepare');r.call('MiniwowTaskProbe','EnterGame');time.sleep(3)
    baseline=r.observe('town-baseline')
    for phase in ['march','focus','fade']:
        r.select();r.wait_depart()
        value=json.loads(r.call('IndependentTransitionBoundary','Begin',phase));r.save(phase+'-begun',value)
        deadline=time.monotonic()+14
        while time.monotonic()<deadline:
            value=json.loads(r.call('IndependentTransitionBoundary','Status'))
            if value['status']=='closed' and value.get('oldDestroyed'):break
            assert value['status']!='failed-to-observe-boundary',value
            time.sleep(.05)
        else:raise RuntimeError('Precise transition boundary was not safely closed')
        r.save(phase+'-closed',value);r.town(baseline)
        assert value['oldDestroyed'] and (phase!='focus' or all(value['running']) and not value['irisAtClose'])
        r.select();r.wait_depart()
        late=json.loads(r.independent('LateEntrance'));r.save(phase+'-retired-events',late)
        assert late['retained'] and late['contextBound'] and late['old']!=late['nextAttempt']
        view=json.loads(late['observed']);assert not view['attempt'] and not view['receipts'] and view['gold']==19000
        deadline=time.monotonic()+1.3
        samples=[]
        while time.monotonic()<deadline:
            current=json.loads(r.call('IndependentTransitionBoundary','Status'));samples.append(current)
            assert current['viewId']!=value['oldViewId'] and not current['departing'] and not current['iris'] and not current['fade'],current
            time.sleep(.1)
        r.save(phase+'-new-page-stable',samples);r.inspect(phase+'-new-party');r.shot(phase+'-new-gather')
        r.click('GatherBack',retry=True);r.town(baseline)

guard('native-before');r.start_play();checkpoint=json.loads(r.probe('Backup'));r.save('backup',checkpoint)
try:
    for name in ['IndependentMapTask','IndependentTransitionBoundary']:
        r.call('System.Reflection.Assembly','LoadFrom',str(HERE_ROOT/(name+'.dll')))
    capture=r.CLIENT/r.call('MiniwowBattleVisualCapture','Begin');(HERE/'source.txt').write_text(str(capture),encoding='utf8')
    {'strong':strong,'boundary':boundary}[stage]()
    errors=r.cli('console','--type','error','--count','12');r.save('console',errors);assert errors['totalCount']==0,errors
    r.save('result-status',{'passed':True,'stage':stage})
finally:
    try:
        if capture:
            r.end_capture();shutil.copyfile(capture/'frames.tsv',HERE/'frames.tsv')
            with zipfile.ZipFile(HERE/'raw-frames.zip','w',zipfile.ZIP_STORED) as archive:
                archive.write(capture/'frames.tsv','frames.tsv')
                for path in sorted(capture.glob('*.jpg')):archive.write(path,path.name)
    finally:r.restore(checkpoint);guard('native-after')
if capture:
    spec=importlib.util.spec_from_file_location('encoder',HERE_ROOT.parent/'record.py');encoder=importlib.util.module_from_spec(spec);spec.loader.exec_module(encoder);encoder.encode(capture,HERE)
print('independent final12 '+stage+' passed')
