'''Claim only an identified, already earned chapter reward and check its immutable receipt.'''
import sys,time,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent/'orders'))
from play import Player,work
from ledger_check import compare,verify
runner=Player('final')
with runner.record() as runner.recorder:
    runner.call('System.Reflection.Assembly','LoadFrom',str(work/'OrderPointer.dll'))
    if not runner.visible('UIChapterTaskRow'):
        runner.click('UIHome','TaskChapterPlate')
    for i in range(int(sys.argv[1])):
        before=runner.ledger(f'{i}-before')
        ready=[x for x in verify(before) if x['status']==1]
        assert ready
        task=ready[0]['id']
        runner.click('UIChapterTaskRow','ReceiveClick',task)
        time.sleep(.9)
        runner.snap(f'{i}-grant')
        runner.ledger(f'{i}-paid')
        result=compare('claim',runner.output/f'ledger-{i}-before.json',runner.output/f'ledger-{i}-paid.json')
        assert result['added']==[task]
        runner.save(f'claim-{task}',result)
        print('Paid',task,result['gold'],flush=True)
        runner.click('UIChapterReward','CloseClick',u=.1,v=.045)
        time.sleep(.65)
        runner.snap(f'{i}-after')
    runner.ledger('end')
    runner.click('UIChapterTask','BackClick')
    time.sleep(1.2)
    runner.snap('home')
    runner.ledger('home')


