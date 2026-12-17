"""One protected MW-076 whole-candidate run. No progress writes, direct business calls or retry of clicks."""
import json, time, traceback, hashlib, sys
from branch import ROOT, INPUT, enter, page, press, viewport, main, runner
from mw076_preflight import SOURCE, LINES, task

ARCH=ROOT/'client/Library/GameCLI/MultiPartyBattle/acceptance'
MID=ARCH/'20261206-184623-party-dungeon-natural'
EDGE=MID/'159-hero133-actual-equipment-natural-preferences.json'
LAST=MID/'334-60756-before-real-receipt-natural-preferences.json'
LEVEL=ARCH/'20261205-170702-party-chapter3-natural/60321-claimed-natural-preferences.json'
def snapshot(r,label):
    data=r.note(label,r.observe())
    archive=json.loads(r.call('MiniwowChapterProbe','CapturePreferences'))
    r.note(label+'-tasks',json.loads(archive['task.taskcollectionentity.chapterid']))
    return data

def ready(r,title,fn):
    return r.wait(lambda:v if fn(v:=page(r)) else None,title,12)

def open_tasks(r):
    press(r,'TaskChapterPlate')
    ready(r,'chapter page',lambda v:v['chapter'] and v['rows'])
    time.sleep(.45)
    return r.note('opened',page(r))

def popup(r,identity):
    press(r,'ReceiveClick',identity)
    ready(r,'reward',lambda v:v['popup'])
    time.sleep(1.5)
    r.note('bundle',page(r))
    press(r,'CloseClick')
    ready(r,'dismissed',lambda v:not v['popup'])
    time.sleep(.6)

def line(r,text):
    r.wait(lambda:any(t['name']=='Dialogue' and t['text']==text for t in r.observe()['texts']),'original line',28)
    time.sleep(.35)
    press(r,'ContinueClick')

def restart(r):
    r.login()
    time.sleep(2.5)
    r.full_restart()
    r.load_observer()
    r.wait_read(lambda:r.observe()['input'],'restarted Home',40)
    return snapshot(r,'restart')

def layout(r):
    with r.video('layout',True):
        open_tasks(r)
        for h in (1920,2160,2340,2400):
            v=viewport(r,h,h==2400)
            assert v['rows'][0]['id']==60432 and len(v['rows'])==5
            assert v['areas'][0]['rect'][1]>v['areas'][1]['rect'][3]
            r.cli('screenshot','--dst',str(r.output/f'layout-{h}.png'))
        press(r,'InspectClick',60432)
        r.note('material-preview',ready(r,'preview',lambda v:v['preview']))
        time.sleep(1)
        press(r,'PreviewClose')
        ready(r,'preview dismissed',lambda v:not v['preview'])
        for name in ('Tasks','Chapters'):
            r.note('wheel-'+name,r.call('Chapter076Observer','Scroll',name,-130))
            time.sleep(.45)
            moved=r.note('moved-'+name,page(r))
            assert next(a for a in moved['areas'] if a['name']==name)['y']>0
            if name=='Chapters':
                r.call('Chapter076Observer','Scroll',name,-1400)
                time.sleep(.5)
                tail=r.note('reused',page(r))
                assert sorted(x['instance'] for x in tail['labels'])==sorted(x['instance'] for x in moved['labels'])
                assert {x['Title'] for x in tail['labels']}!={x['Title'] for x in moved['labels']}
        press(r,'BackClick')
        time.sleep(.5)
        open_tasks(r)
        viewport(r,1920,True)
        press(r,'BackClick')
        time.sleep(.5)
        open_tasks(r)
        viewport(r,1920,False)
        press(r,'BackClick')
        time.sleep(.5)

def journey(r):
    before=snapshot(r,'start')
    assert before['tracked']==60432 and task(before)['status']=='Active'
    with r.video('journey'):
        open_tasks(r)
        press(r,'JumpClick',60432)
        for text in LINES:
            line(r,text)
        r.wait(lambda:task(r.observe())['status']=='Completed','business confirmation',12)
        pending=snapshot(r,'pending')
        assert task(pending)['progress']==1 and 60432 not in pending['save']['receipts']
        view=open_tasks(r)
        assert view['rows'][0]['id']==60432 and view['rows'][0]['claim']
        popup(r,60432)
        r.note('refreshed',page(r))
        press(r,'BackClick')
        time.sleep(.6)
        paid=snapshot(r,'paid')
        assert paid['tracked']==60330 and paid['save']['receipts'].count(60432)==1
        for key,amount in [('76001',30),('76002',15)]:
            assert paid['save']['items'][key]-pending['save']['items'].get(key,0)==amount
    restored=restart(r)
    assert task(restored)==task(paid) and restored['tracked']==60330
    assert restored['save']['receipts'].count(60432)==1

EXPLORE='Main/MainPage/ExploreBtn'

def map_ready(r):
    result=ready(r,'map',lambda v:v['map'])
    time.sleep(1.7)
    return r.note('visible-map',page(r))

def close_map(r):
    press(r,'CloseClick')
    r.note('closed',ready(r,'map returned',lambda v:not v['map'] and not v['masks']))

def finger(r):
    before=snapshot(r,'start')
    with r.video('finger'):
        open_tasks(r)
        press(r,'JumpClick',60330)
        time.sleep(1.4)
        press(r,EXPLORE)
        view=map_ready(r)
        state=snapshot(r,'battle-map')
        assert state['tracked']==before['tracked'] and task(state)==task(before)
        if view['fingers']:
            press(r,'Level/ExploreMapPage/BossLayer/201001/Button')
        else:
            assert not state['save']['explore']['randomEvents']
        close_map(r)

def boss(r):
    with r.video('boss'):
        open_tasks(r)
        press(r,'JumpClick',60543)
        time.sleep(1.2)
        press(r,EXPLORE)
        map_ready(r)
        press(r,'Level/ExploreMapPage/BossLayer/101001/Button')
        time.sleep(1.3)
        r.note('stage-list',page(r))
        press(r,'Level/BossListPage/List/2')
        time.sleep(.8)
        stage=r.note('selection',page(r))
        assert any(x['stageId']==101003 and x['Selected'] for x in stage['stage'])
        press(r,'StageBackClick')
        time.sleep(.5)
        close_map(r)

def source(r):
    before=snapshot(r,'start')
    with r.video('source'):
        open_tasks(r)
        press(r,'JumpClick',60434)
        press(r,'Forge/EquipmentShopPage/paperCom/paperList/3')
        time.sleep(.8)
        materials=r.note('materials',page(r))
        assert 76002 in materials['materials']
        press(r,'MaterialClick',76002)
        time.sleep(.8)
        press(r,'SourceGo')
        map_ready(r)
        close_map(r)
    after=snapshot(r,'returned')
    assert before['tracked']==after['tracked'] and after['save']['receipts']==before['save']['receipts']

def activation(r):
    before=snapshot(r,'start')
    with r.video('activation',True):
        open_tasks(r)
        viewport(r,2400,True)
        press(r,'InspectClick',60753)
        r.note('hero-preview',ready(r,'hero preview',lambda v:v['heroPreview']))
        time.sleep(1)
        press(r,'PreviewClose')
        ready(r,'preview dismissed',lambda v:not v['preview'])
        popup(r,60753)
        ready(r,'hero activation',lambda v:v['heroes']==1)
        time.sleep(1.6)
        activated=snapshot(r,'activated')
        press(r,'CloseClick')
        time.sleep(.8)
        r.note('returned',page(r))
        viewport(r,1920,False)
        press(r,'BackClick')
        time.sleep(.5)
    after=snapshot(r,'after')
    assert 138 not in before['save']['recruit']['heroes'] and activated['save']['recruit']['heroes'].count(138)==1
    assert activated['save']['recruit']['pendingRewards'][0]['itemId']==30138
    assert not after['save']['recruit']['pendingRewards']
    assert after['save']['items']['70001']==before['save']['items']['70001']+10
    assert after['save']['receipts'].count(60753)==1 and after['tracked']==60754

def boundary(r):
    before=snapshot(r,'start')
    identity=before['tracked']
    assert identity in (60435,60756)
    with r.video('claim-'+str(identity)):
        open_tasks(r)
        popup(r,identity)
        after=snapshot(r,'after')
        r.note('rebound',page(r))
        press(r,'BackClick')
        time.sleep(.5)
    assert after['save']['items']['70001']==before['save']['items']['70001']+(10 if identity==60435 else 3000)
    assert after['chapter']==(5 if identity==60435 else 6)
    restored=restart(r)
    assert restored['chapter']==after['chapter'] and restored['save']['receipts'].count(identity)==1
    assert restored['tracked']==after['tracked']

def dialogue(r):
    text=next(x['Content'] for x in runner.read(ROOT/'research/config-study/tables/tbconversation.json') if x['GroupID']==3047)
    before=snapshot(r,'start')
    with r.video('level'):
        press(r,'LeaderPlate')
        press(r,'UpgradeClick')
        time.sleep(2.2)
        pending=snapshot(r,'upgrade')
        press(r,'ResultCloseClick')
        time.sleep(.6)
        press(r,'CloseClick')
        r.wait(lambda:any(t['name']=='Dialogue' and t['text']==text for t in r.observe()['texts']),'before interrupt',20)
        snapshot(r,'interrupted')
    r.login()
    time.sleep(2.5)
    r.full_restart()
    r.load_observer()
    r.wait(lambda:any(t['name']=='Dialogue' for t in r.observe()['texts']),'actual resumed presentation',30)
    with r.video('resume'):
        r.note('restored-line',page(r))
        time.sleep(1)
        line(r,text)
        time.sleep(1)
        done=snapshot(r,'dialogue')
    assert pending['save']['settlementLevel']==2 and before['save']['settlementLevel']==1
    assert done['tracked']==60325 and done['status']=='Completed'
    assert 60325 not in done['save']['receipts']
    restored=restart(r)
    assert restored['tracked']==60325 and restored['status']=='Completed'
    archive=json.loads(r.call('MiniwowChapterProbe','CapturePreferences'))
    committed=json.loads(archive['task.taskcollectionentity.chapterid'])
    assert committed['guideGroups'].count(8026)==1 and not committed['pendingDialogues']

def portrait(r):
    with r.video('portrait'):
        open_tasks(r)
        press(r,'JumpClick',60432)
        ready(r,'portrait',lambda v:any('conversation_forgingtable' in (s or '') for s in v['portrait']))
        r.note('speaker',page(r))
        for text in LINES:
            line(r,text)
        r.wait(lambda:task(r.observe())['status']=='Completed','confirmed',12)
        after=snapshot(r,'confirmation')
        assert 60432 not in after['save']['receipts']


STAGE=MID/'164-60435-claimed-natural-preferences.json'
FORGE=MID/'134-60431-claimed-natural-preferences.json'


CASES=[('activation',INPUT,activation),('portrait',SOURCE,portrait),('interruption',LEVEL,dialogue)]

def batch(r):
    assert hashlib.sha256(FORGE.read_bytes()).hexdigest().upper()=='0CCEE7779148DD53B803522279CBB182EC236DDA463F6EE26F2FF4ADDF886F53'
    assert hashlib.sha256(STAGE.read_bytes()).hexdigest().upper()=='D6918A8007CD8581EF43E20CBFA52A9B55F498ED3215931B18F18527869C6D42'
    for src,digest in [(EDGE,'36880869688f1e8357d01fd7dbe1267a5f8019ce0fff842a8dd0748e78326c4c'),
        (LAST,'a7c3cd9eba5c614a0ff78033ee8c120854b896c872a54a129650b78caa043497'),
        (LEVEL,'46d02407ad8d3ae3436d83a8d66f8f4a983b41edebe695aae727038b7806debf')]:
        assert hashlib.sha256(src.read_bytes()).hexdigest()==digest
    result={}
    for group,path,case in CASES:
        r.group=group
        start=time.monotonic()
        try:
            enter(r,path,'observer6')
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
    main(batch,'round03')
