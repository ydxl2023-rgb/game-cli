"""Validate the real chapter pointer, viewport, safe-area and hero DTO branch before handoff."""
import sys, time, json, hashlib
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from mw076_preflight import ROOT,main,runner

INPUT=ROOT/'client/Library/GameCLI/MultiPartyBattle/acceptance/20261206-184623-party-dungeon-natural/237-60753-before-real-receipt-natural-preferences.json'


def enter(r,path,observer):
    if path == INPUT:
        assert hashlib.sha256(INPUT.read_bytes()).hexdigest().upper()=='9DB4C403DCC049EE5A1D6087ABD00011424025F3AEE748526123CF7EEEA5F51B'
    r.arguments.observer=ROOT/'client/Library/GameCLI/MW076'/observer/'HeroReview.dll'
    r.login()
    r.call('MiniwowPrebattleProbe','RestoreUser',str(path))
    time.sleep(2.5)
    r.full_restart()
    r.load_observer()
    r.wait_read(lambda:r.observe()['input'],'actual Home',45)

def page(r):
    return json.loads(r.call('Chapter076Observer','Page'))

def press(r,name,identity=0):
    def read(send):
        return json.loads(r.call('Chapter076Observer','Pointer',name,identity,send))
    r.wait(lambda:read(False),'top raycast '+name,12)
    mark=r.note('click-'+name.replace('/','-'),read(True))
    assert mark and mark['accepted'] and type(mark['stamp'])==int and mark['stamp']>2**53
    r.marks.append(mark)

def viewport(r,height,safe):
    r.call('MiniwowHomeProbe','SetResolution',1080,height)
    r.wait(lambda:page(r)['height']==height,'height',15)
    r.note('insets',json.loads(r.call('EquipmentReviewObserver','ApplySafeArea',safe)))
    time.sleep(.5)
    result=r.note('geometry'+str(height),page(r))
    assert result['width']==1080 and result['height']==height and result['chapter']
    return result

def branch(r):

    enter(r,INPUT,'observer2')
    r.note('pending',r.observe())
    with r.video('chapter-branch',True):
        press(r,'TaskChapterPlate')
        r.wait(lambda:page(r)['chapter'],'chapter')
        viewport(r,2400,True)
        r.note('scroll',r.call('Chapter076Observer','Scroll','Chapters',-3))
        time.sleep(.4)
        r.note('scroll-result',page(r))
        press(r,'ReceiveClick',60753)
        r.wait(lambda:page(r)['popup'],'popup',10)
        time.sleep(1.3)
        r.note('popup',page(r))
        press(r,'CloseClick')
        r.wait(lambda:page(r)['heroes']==1,'hero',12)
        time.sleep(1.2)
        r.note('activation',r.observe())
        press(r,'CloseClick')
        time.sleep(.7)
        r.note('returned',page(r))
        viewport(r,1920,False)
        press(r,'BackClick')
        time.sleep(.4)
    r.note('after',r.observe())
    r.login()
    time.sleep(2.5)

if __name__=='__main__':
    main(branch,'branch-check')
