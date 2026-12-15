"""Independent controls and real raycasts on the unpaid offer only."""
import json,time,traceback

def matrix(r):
    from run import state,press,shot
    failures=[]
    def check(label):
        time.sleep(.53)
        data=state(r,label)
        shot(r,label)
        return data
    def click(name,identity=0):
        value=json.loads(r.call('Chapter076Observer','Pointer',name,identity,False))
        if not value:
            failures.append(('raycast',name,identity))
            return False
        press(r,name,identity)
        return True
    def dismiss():
        for field,button in [('BubbleVisible','BubbleDismissClick'),('PreviewVisible','PreviewClose'),
                             ('StatueVisible','StatueClose')]:
            value=state(r)['details']
            if value and value[field]:click(button)
    def info():
        if click('InfoClick'):
            check('hero')
            for name in ['FirstSkill','SecondSkill','ThirdSkill']:
                if click(name):
                    check(name)
                    click('BubbleDismissClick')
            dismiss()
    def day(n):
        if not click('Day'+str(n)):return
        data=check('day'+str(n))
        if not data['ready']:failures.append(('day-not-ready',n))
        if n in (1,2,3,7) and click('InspectClick',1):
            check('detail'+str(n))
            dismiss()
    def resize(height,safe):
        r.call('MiniwowHomeProbe','SetResolution',1080,height)
        r.wait(lambda:state(r)['height']==height,'viewport',15)
        r.note('insets',json.loads(r.call('EquipmentReviewObserver','ApplySafeArea',safe)))
        check('size'+str(height)+str(safe))
        if height==2400:
            click('Day4' if safe else 'Day5')
            check('tall'+str(safe))
            if safe:
                click('InfoClick')
                check('safe-hero')
                dismiss()
    def price():
        if click('ChargeClick'):check('pending')
    def run_case(label,fn):
        try:fn()
        except Exception:
            failures.append((label,traceback.format_exc()))
            dismiss()
    run_case('info',info)
    for n in [2,3,4,5,6,7,1]:
        run_case('day'+str(n),lambda:day(n))
    run_case('price',price)
    for height,safe in [(2160,False),(2340,False),(2400,False),(2400,True),(1920,False)]:
        run_case('size'+str(height),lambda:resize(height,safe))
    r.note('interaction-failures',failures)
