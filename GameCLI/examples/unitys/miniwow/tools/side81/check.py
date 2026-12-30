import sys,time,json
sys.path.insert(0,'tools/side81/play')
from business import Business,WORK,tasks,ROWS
r=Business(sys.argv[1])
action=sys.argv[2]
with r.record() as r.recorder:
    r.call('System.Reflection.Assembly','LoadFrom',str(WORK/'SideBusinessPointer.dll'))
    before=r.ledger('before')
    if action=='layout':
        try:
            for height in (1920,2160,2340,2400):
                r.call('MiniwowHomeProbe','SetResolution',1080,height)
                time.sleep(.85)
                r.snap(str(height))
                r.save('safe-'+str(height),json.loads(r.call('RelicSafePreview','Apply',True)))
                time.sleep(.65)
                r.snap(str(height)+'-safe')
                r.call('RelicSafePreview','Apply',False)
        finally:
            r.call('RelicSafePreview','Apply',False)
            r.call('MiniwowHomeProbe','SetResolution',1080,1920)
    if action=='unlock':
        unlock=json.loads(open('research/config-study/tables/tbtaskunlock.json',encoding='utf-8-sig').read())
        rule=next(u for u in unlock if any(c['Type']['name']=='ChapterTask' and c['Value']==int(sys.argv[3]) for c in u['UnlockCondition']))
        key=rule['TaskId']
        main=int(sys.argv[3])
        assert key not in tasks(before)
        assert next(x for x in before[0]['tasks'] if x['id']==main)['status']==1
        if not r.visible('UIChapterTaskRow'):
            r.click('UIHome','TaskChapterPlate',settle=1)
        r.snap('before-claim')
        r.click('UIChapterTaskRow','ReceiveClick',main,settle=1.3)
        after=r.ledger('paid')
        print(tasks(after))
        assert main in after[1]['receipts'] and tasks(after)[key]['status']==0 and not tasks(after)[key]['progress']
        for reward in rule['TriggerReward']:
            item=str(reward['Id'])
            print(item,before[1]['items'].get(item,0),after[1]['items'][item])
        if r.visible('UIChapterReward'):
            r.click('UIChapterReward','CloseClick',u=.1,v=.045,settle=.9)
        if r.visible('UIFeatureUnlock'):
            r.click('UIFeatureUnlock','FeatureCloseClick',settle=1.3)
        if r.visible('UIChapterTaskRow'):
            r.click('UIChapterTask','BackClick',settle=1.4)
    if action=='click':
        for arg in sys.argv[3:]:
            owner,name,*keys=arg.split(':')
            r.click(owner,name,int(keys[0]) if keys else 0,settle=1.1)
            r.snap('after-'+name)
    r.snap('end')
    print(tasks(r.ledger('end')))
