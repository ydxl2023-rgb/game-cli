"""MW076 supplemental whole candidate. Restore only the documented complete natural inputs."""
from run076 import *
from pathlib import Path
import inspect

FIRST=ARCH.parent.parent/'HomeStructure/runtime-review/fresh-first-recruit-typed-checkpoint.json'
HOSP=ARCH/'20261209-195103-party-hospital-main'
PAID=HOSP/'actual-paid-primary-legacy-preferences.json'
INN=HOSP/'primary-natural-hospital-through60105-hand-claim-preferences.json'
CALL=MID/'040-60325-claimed-natural-preferences.json'
RANDOM=ARCH/'20261211-133730-party-explore-early/actual-natural-village3-restarted-preferences.json'
hashes={
 FIRST:'66f99502f2ff062a66b2252b317dbc51e010f24801cacd63c154f1e8b83d1cfe',
 PAID:'689a874c19ee90f79f13675a855080ca10359dc5414cc788098fb49a74cc486f',
 INN:'06c82f013bcec53ab0c3d3fca339a39e070e2bc3c81d99886ea8061b89810d2e',
 CALL:'bb83f3a6689340d69ccb220e9465cfb32c77f14c0caef84237f1ac1902bb94e1',
 RANDOM:'fd35bfda4da5f1df4e4d1175fa2cd5895ca5b300e9d1d092bfe32b05396c28f0'}
for p,digest in hashes.items():
    assert hashlib.sha256(p.read_bytes()).hexdigest()==digest,p

def probe(r,name):
    return json.loads(r.call('Chapter076Observer','Pointer',name,0,False))

def wait_hit(r,name,timeout=22):
    return r.wait(lambda:probe(r,name),'actual top '+name,timeout)

def talk(r,group):
    texts=[q['Content'] for q in runner.read(ROOT/'research/config-study/tables/tbconversation.json') if q['GroupID']==group]
    assert texts
    for i,text in enumerate(texts):
        r.wait(lambda:any(t['name']=='Dialogue' and t['text']==text for t in r.observe()['texts']),'line '+str(group),35)
        r.note('line-'+str(i),page(r))
        time.sleep(.35)
        press(r,'ContinueClick')
    time.sleep(.75)

def verify_group(r,identity,receipt):
    done=snapshot(r,'confirmed')
    check=next(t for t in done['tasks'] if t['id']==identity)
    assert check['status']=='Completed' and identity not in done['save']['receipts']
    restored=restart(r)
    archive=json.loads(r.call('MiniwowChapterProbe','CapturePreferences'))
    data=json.loads(archive['task.taskcollectionentity.chapterid'])
    assert data['guideGroups'].count(receipt)==1 and identity not in data['pendingDialogues']
    assert next(t for t in restored['tasks'] if t['id']==identity)==check
    assert not page(r)['talk']

def repair(r):
    hotel=r.group=='inn'
    before=snapshot(r,'before')
    building='60017' if hotel else '60018'
    assert not before['save']['buildings'].get(building)
    with r.video('repair-'+building):
        if hotel:
            open_tasks(r)
            r.call('Chapter076Observer','Scroll','Tasks',-455)
            time.sleep(.6)
            r.note('scrolled',page(r))
            press(r,'JumpClick',60107)
        else:
            press(r,'TaskClick')
        wait_hit(r,'RepairClick',32)
        press(r,'RepairClick')
        r.wait(lambda:r.observe()['save']['buildings'].get(building)==1,'real repair',32)
        time.sleep(.6)
        v=r.note('after-repair',page(r))
        if (v['inn'] or v['hospital']) and not v['talk']:
            press(r,'CloseClick')
        after=snapshot(r,'paid')
        assert after['save']['items']['70001']==before['save']['items']['70001']-280
        talk(r,3038 if hotel else 3034)
    verify_group(r,60107 if hotel else 60101,8025 if hotel else 8023)

def treatment(r):
    with r.video('treatment'):
        def current_health():
            data=json.loads(r.call('Chapter076Observer','CurrentHealth'))
            return data if data['current']==data['maximum'] and data['maximum']>0 else None
        health=r.note('health',r.wait(current_health,'current HP after legacy treatment',55))
        state=snapshot(r,'healed')
        talk(r,3035)
    verify_group(r,60104,8024)
    original=json.loads(json.loads(PAID.read_bytes())['home.homeentity.village'])
    hero=str(health['hero'])
    for saved in [state['save'],snapshot(r,'restarted-health')['save']]:
        assert saved['heroGold']==original['heroGold']
        assert saved['healthPoints'][hero]==health['maximum']
        record=saved['hospital']['visits'][hero]
        assert record['endTicks']==original['healingEndTicks']
        assert saved['hospital']['treatmentReceipts'].count(record['visitId'])==1
        assert record['recoveredHealth']==health['maximum']-(health['maximum']*original['healthPercent']+99)//100

def recruitment(r):
    before=snapshot(r,'before')
    with r.video('recruit'):
        press(r,'TaskClick')
        deadline=time.monotonic()+35
        while not probe(r,'DrawClick') and time.monotonic()<deadline:
            for name in ['HornClick','RecruitCloseClick','RecruitClick','ContinueClick']:
                if probe(r,name):
                    press(r,name)
                    time.sleep(.8)
                    break
            else: time.sleep(.3)
        for i in range(2):
            if i and probe(r,'ChangeClick'):
                press(r,'ChangeClick')
                time.sleep(.6)
                if probe(r,'AbandonConfirmClick'):press(r,'AbandonConfirmClick')
            wait_hit(r,'DrawClick')
            press(r,'DrawClick')
            r.wait(lambda:r.observe()['save']['recruit']['regularCount']==i+2,'completed recruit',25)
            drawn=snapshot(r,'draw'+str(i))['save']['recruit']
            token=drawn['pendingCallReceipt']
            if token and any(e.get('callReceipt')==token for e in drawn.get('pendingRewards') or []):
                r.wait(lambda:page(r)['heroes']==1,'actual new hero',45)
                time.sleep(1.5)
                press(r,'CloseClick')
            wait_hit(r,'ResultCloseClick',45)
            press(r,'ResultCloseClick')
            r.wait(lambda:not r.observe()['save']['recruit']['pendingCall'],'result ack',12)
            time.sleep(.7)
        press(r,'CloseClick')
        talk(r,3048)
    after=snapshot(r,'paid')
    assert before['save']['items']['81001']-after['save']['items'].get('81001',0)==2
    verify_group(r,60327,8027)

def random_map(r):
    before=snapshot(r,'before')
    assert before['tracked']==60330 and before['save']['explore']['randomEvents']
    with r.video('discovery'):
        press(r,'TaskClick')
        time.sleep(.9)
        press(r,EXPLORE)
        time.sleep(1.5)
        r.note('identified',page(r))
        press(r,'Level/ExploreMapPage/BossLayer/201001/Button')
        time.sleep(.8)
        r.note('gather',wait_hit(r,'RandomGatherClick'))
        press(r,'RandomEntranceClose')
        time.sleep(.6)
        close_map(r)
    after=snapshot(r,'after')
    assert after['tracked']==60330 and after['save']['receipts']==before['save']['receipts']

def replacement(r):
    before=snapshot(r,'before')
    with r.video('replace'):
        open_tasks(r)
        r.call('Chapter076Observer','TraceStart',EXPLORE)
        press(r,'JumpClick',60330)
        time.sleep(.85)
        r.note('finger',page(r))
        press(r,'TaskChapterPlate')
        view=ready(r,'chapter',lambda v:v['chapter'] and not v['masks'] and not v['fingers'])
        r.note('replaced',view)
        trace=r.note('frame-hits',json.loads(r.call('Chapter076Observer','TraceEnd')))
        press(r,'JumpClick',60432)
        for text in LINES:line(r,text)
        time.sleep(1.3)
        state=r.note('after-late-callback',page(r))
        assert not state['masks'] and not state['fingers'] and not state['map']
    after=snapshot(r,'after')
    assert task(before)['progress']==0 and task(after)['progress']==1 and 60432 not in after['save']['receipts']
    assert any(t['blocked'] for t in trace) and any(not t['blocked'] for t in trace)

def hud(r):
    with r.video('hud-double'):
        press(r,'TaskClick')
        for text in LINES:line(r,text)
        pending=r.wait(lambda:v if task(v:=r.observe())['status']=='Completed' else None,'manual ready',18)
        r.note('pending',pending)
        time.sleep(.7)
        taps=r.note('double',json.loads(r.call('Chapter076Observer','DoubleTap','TaskClick')))
        for m in taps:
            if m:r.marks.append(m)
        assert all(m and m['accepted'] for m in taps)
        time.sleep(1.2)
        after=snapshot(r,'paid')
        v=r.note('after-taps',page(r))
        assert not v['map'] and not v['masks'] and not v['fingers']
        assert taps[0]['frame']==taps[1]['frame']
        press(r,'TaskClick')
        time.sleep(.75)
        r.note('later-click',wait_hit(r,EXPLORE))
        press(r,'TaskChapterPlate')
        ready(r,'cancelled',lambda v:v['chapter'] and not v['masks'])
        press(r,'BackClick')
        time.sleep(.55)
    assert after['tracked']==60330 and after['save']['receipts'].count(60432)==1
    for k,n in [('76001',30),('76002',15)]:
        assert after['save']['items'][k]-pending['save']['items'].get(k,0)==n
    again=restart(r)
    assert again['save']['receipts'].count(60432)==1 and again['tracked']==60330

EXTRA=[('hud',SOURCE,hud),('treatment',PAID,treatment)]

def load_case(r,path):
    if path!=PAID:
        enter(r,path,'observer8')
        return
    r.arguments.observer=ROOT/'client/Library/GameCLI/MW076/observer8/HeroReview.dll'
    r.login()
    r.call('MiniwowPrebattleProbe','RestoreUser',str(path))
    time.sleep(2.5)
    r.full_restart()
    r.load_observer()
    r.wait_read(lambda:r.observe()['input'] or page(r)['talk'],'actual Home or migrated dialogue',45)

def batch(r):
    result={}
    for group,path,case in EXTRA:
        r.group=group
        start=time.monotonic()
        try:
            load_case(r,path)
            case(r)
            result[group]={'ran':True}
        except Exception:
            result[group]={'ran':False,'detail':traceback.format_exc()}
            r.note('failure',result[group])
            try:
                r.note('at-failure',page(r))
                r.cli('screenshot','--dst',str(r.output/(group+'-failure.png')))
            except Exception:
                r.note('failure-capture',traceback.format_exc())
        finally:
            result.setdefault(group,{})['seconds']=time.monotonic()-start
            r.save('groups',result)
            print(group,result[group],flush=True)
        if r.capture_failure:
            break
        r.login()
        time.sleep(2.5)
    r.note('console',r.cli('console','--type','error','--count','100'))

if __name__=='__main__':
    assert not any(inspect.isgeneratorfunction(case) for _,_,case in EXTRA)
    main(batch,'round05')
