'''Record login and close only the expected daily offers on a verified sandbox.'''
import sys,time
from session81 import Run
runner=Run(sys.argv[1])
with runner.record() as rec:
    runner.call('MiniwowHomeProbe','SetResolution',1080,1920)
    time.sleep(1)
    runner.pointer(rec,'UILogin','EnterClick',0)
    time.sleep(4)
    for i in range(6):
        state=runner.inspect()
        runner.save('page-'+str(i),state)
        owners={x['owner'] for x in state['controls'] if x['enabled']}
        popup=next((k for k in ('UISevenDaySign','UIFirstRecharge') if k in owners),None)
        if popup:
            runner.pointer(rec,popup,'CloseClick',0)
        elif 'UIHome' in owners:
            break
        time.sleep(1.3)
    else:raise RuntimeError(owners)
    runner.snap('home')
    t,v=runner.ledger('home')
    print(t['chapterId'],[x for x in t['tasks'] if 150001<=x['id']<=150006],len(v['receipts']))
