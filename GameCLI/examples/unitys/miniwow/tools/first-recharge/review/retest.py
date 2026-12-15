"""Only affected interactions on the unedited claimed chapter-ten archive."""
import hashlib,json,time,traceback
from run import source,state,entry,archive,ready,shot,press,listen

claimed=source.with_name('0402-claimed-61194-natural-preferences.json')
assert hashlib.sha256(claimed.read_bytes()).hexdigest()=='ea6e56a64ecb90d6d00630376bf438618deffa8127e5116989a5c717d979c5d8'

def retest(r):
    r.call('MiniwowPrebattleProbe','RestoreUser',str(claimed))
    time.sleep(2.5)
    r.full_restart()
    listen(r)
    auto=ready(r,'automatic')
    old=archive(r,'claimed')
    failures=[]
    def check(name):
        time.sleep(.48)
        data=state(r,name)
        shot(r,name)
        return data
    def ray(name):
        return json.loads(r.call('Chapter076Observer','Pointer',name,0,False))
    def click(name):
        if not ray(name):
            failures.append(('ray',name))
            return False
        press(r,name)
        return True
    def case(name,fn):
        try:fn()
        except Exception:failures.append((name,traceback.format_exc()))
    def interrupt():
        r.call('FirstRechargeObserver','Arm')
        try:
            entry(r)
            time.sleep(1.1)
        finally:
            early=r.note('early',json.loads(r.call('FirstRechargeObserver','Disarm')))
        data=state(r,'interrupted')
        if data['open']:click('CloseClick')
        assert early and not early['ready'] and not data['events'] and not data['open']
    def terms():
        links=r.note('links',json.loads(r.call('FirstRechargeObserver','Links')))
        link=next(x for x in links['rows'] if x['hit'] and x['ownsRaycast'])
        result=r.note('glyph',json.loads(r.call('FirstRechargeObserver','ClickText',link['instance'],float(link['point']['x']),float(link['point']['y']))))
        check('term')
        assert result['accepted']
        click('LinkDismissClick')
    def skills():
        if not click('InfoClick'):return
        time.sleep(.45)
        if click('FirstSkill'):
            check('skill')
            case('term',terms)
            if ray('LinkDismissClick'):click('LinkDismissClick')
            r.note('scroll',r.call('Chapter076Observer','Scroll','BubbleNext',-150))
            time.sleep(.5)
            check('bottom')
            click('BubbleDismissClick')
        click('PreviewClose')
    def price(label):
        if not click('ChargeClick'):return
        pending=check('price'+label)
        for button in ('Day5','InfoClick','CloseClick','ChargeClick'):
            if r.note('blocked-'+button,ray(button)):failures.append(('passthrough',button))
        click('CloseFeedbackClick')
        after=check('back'+label)
        assert pending['details']['FeedbackVisible'] and not after['details']['FeedbackVisible']
        assert [x['name'] for x in pending['artwork'] if x['name'].startswith('Selected')]==[x['name'] for x in after['artwork'] if x['name'].startswith('Selected')]
    def resize(height,safe):
        r.call('MiniwowHomeProbe','SetResolution',1080,height)
        r.wait(lambda:state(r)['height']==height,'viewport',15)
        r.note('insets',json.loads(r.call('EquipmentReviewObserver','ApplySafeArea',safe)))
        label=str(height)+str(safe)
        check('size'+label)
        if height==2400:
            case('price'+label,lambda:price(label))
            if click('Day4' if safe else 'Day5'):check('tall'+label)
    with r.video('affected',True):
        press(r,'CloseClick')
        time.sleep(.7)
        case('interruption',interrupt)
        time.sleep(.6)
        entry(r)
        ready(r,'manual')
        time.sleep(2.6)
        state(r,'effects')
        case('skills',skills)
        for n in (2,3,4,5,6,7,1):
            case('day'+str(n),lambda:click('Day'+str(n)) and check('day'+str(n)))
        case('price',lambda:price('1920'))
        for h,safe in [(2160,False),(2340,False),(2400,False),(2400,True),(1920,False)]:
            case(str(h),lambda:resize(h,safe))
        click('CloseClick')
        time.sleep(.85)
    r.note('failures',failures)
    end=state(r,'closed')
    last=archive(r,'after')
    assert not auto['events'] and not end['open'] and len(end['events'])==1 and end['events'][0]['rendered']
    for k in ('tasks','day','heroes'):assert old[k]==last[k],k
    assert old['save']['receipts']==last['save']['receipts']
