"""Protected MW-074 real-time chain using the existing window capture and restoration."""
import hashlib, json, sys, time, traceback
from pathlib import Path
from types import SimpleNamespace
root=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(root/'tools/random-dungeon-system'))
from smoke import Review, protect_current_user, verify_original

def checkpoint(r,label):
    state=r.record(label)['save']
    print(label,state['idle'],state['tax']['balance'],state['items'].get('70001'),flush=True)
    return state

def chain(r,path):
    r.call('MiniwowPrebattleProbe','RestoreUser',str(path))
    r.full_restart()
    r.wait_read(lambda:r.observe()['input'],'actual Home input')
    first=checkpoint(r,'first')
    assert first['idle']['stageId']==101001
    with r.video('income'):
        try:
            r.save('placement',json.loads(r.call('MiniwowFacilityProbe','PlaceAtResident',60020)))
            r.button('TaxClick')
            checkpoint(r,'opened')
            r.button('InfoClick')
            time.sleep(.65)
            r.button('InfoCloseClick')
            r.button('ReceiveButton',False)
            before=checkpoint(r,'before')
            r.button('ReceiveButton')
            after=checkpoint(r,'after')
            time.sleep(1.2)
            r.button('CloseClick')
            r.button('ReportClick')
            time.sleep(.65)
            r.button('CloseClick')
            time.sleep(.6)
            r.button('CloseClick')
            time.sleep(.6)
        finally:
            r.call('MiniwowFacilityProbe','RestorePlayer')
    r.return_login('income')
    r.full_restart()
    r.wait_read(lambda:r.observe()['input'],'restarted Home input')
    final=checkpoint(r,'restarted')
    assert final['idle']['receipts']==after['idle']['receipts']
    amount,=after['idle']['receipts'].values()
    assert after['items']['70001']-before['items']['70001']==amount
    assert final['idle']['throughMs']>=after['idle']['throughMs']
    r.return_login('restarted')

def main():
    record=next(r for r in json.loads((root/'tools/growth-capability-batch/NEXT-INPUTS.json').read_bytes())['inputs']
                if r['key']=='natural-green-complete')
    path=root/record['path']
    assert len(path.read_bytes())==record['bytes'] and hashlib.sha256(path.read_bytes()).hexdigest()==record['sha256']
    args=SimpleNamespace(mode='074-'+sys.argv[1],protection=Path(protect_current_user()['protection']))
    verify_original(args.protection)
    r=Review(args)
    print(r.output,flush=True)
    r.save('source',record)
    start=time.monotonic()
    try:
        r.start()
        chain(r,path)
    except BaseException:
        r.save('failure',dict(traceback=traceback.format_exc()))
        raise
    finally:
        try:
            r.cleanup()
        finally:
            r.save('duration',dict(seconds=time.monotonic()-start))

if __name__=='__main__':
    main()
