"""One protected formal pass. Reuse the existing tax fixture, real stage selector and window-video."""
from live import Review, root, checkpoint, chain, verify_original, protect_current_user
from types import SimpleNamespace
import hashlib, json, sys, time, traceback
from tax_cases import fixture, BLOCKED

observer=root/'client/Library/GameCLI/IdleProduction/observer3/IdleReview.dll'
historic=root/'client/Library/GameCLI/MW054/20261214-105718-late/0368-claimed-60978-natural-preferences.json'

def load(r):
    r.call('System.Reflection.Assembly','LoadFrom',str(observer))

def geometry(r,name):
    data=json.loads(r.call('IdleObserver','Geometry'))
    r.save(name,data)
    return data

def enter(r,path):
    r.call('MiniwowPrebattleProbe','RestoreUser',str(path))
    r.full_restart()
    load(r)
    r.wait_read(lambda:r.observe()['input'],'actual Home input')

def early(r,path):
    load(r)
    r.save('cancel-before',json.loads(r.call('MiniwowSessionProbe','Snapshot')))
    master=r.call('MiniwowSessionProbe','VerifySystemEvent',10012,True)
    try:
        r.wait_read(lambda:r.call('IdleObserver','IncomeReady').lower()=='true','tax module ready',20)
        result=json.loads(r.call('IdleObserver','EarlyClosing'))
        r.save('early-close',result)
        assert result['ready'] and result['missing'] and result['returned'] and result['stillMissing']
        assert result['pages']==0
    finally:
        assert r.call('MiniwowSessionProbe','VerifySystemEvent',10012,False)==master
    assert r.call('MiniwowSessionProbe','CancelEntering',False).lower()=='true'
    r.wait_read(lambda:r.call('MiniwowPrebattleProbe','IsLoginReady').lower()=='true','cancelled Home entry')
    time.sleep(.7)
    state=json.loads(r.call('MiniwowSessionProbe','Snapshot'))
    r.save('cancel-after',state)
    assert state['loginOpen'] and not state['homeOpen'] and not state['townReady']
    r.save('cancel-console',r.cli('console','--type','error','--count','100'))

def combined(r,path):
    prefs,save=fixture(path)
    r.save('declared-bags',prefs)
    enter(r,r.output/'declared-bags.json')
    with r.video('combined'):
        try:
            r.save('tax-camera',json.loads(r.call('MiniwowFacilityProbe','PlaceAtResident',60020)))
            def delivered():
                value=r.observe()['save']
                return value['tax']['balance']>0 and value['idle']['elapsedMs']>=10000 and all(
                    e['submitted'] or e['heroId'] in BLOCKED for e in value['tax']['entries'].values())
            r.wait_read(delivered,'physical tax and material arrival',100)
            before=checkpoint(r,'combined-before')
            r.button('TaxClick')
            geometry(r,'combined-open')
            r.button('ReceiveButton')
            time.sleep(1.3)
            r.button('CloseClick')
            after=checkpoint(r,'combined-after')
            r.button('CloseClick')
            time.sleep(.6)
        finally:
            r.call('MiniwowFacilityProbe','RestorePlayer')
    token,=after['idle']['receipts']
    expected=before['tax']['balance']+after['idle']['receipts'][token]
    assert after['tax']['collectionReceipts'][token]==before['tax']['balance'] and not after['tax']['balance']
    assert after['items']['70001']-before['items']['70001']==expected
    assert before['tax']['entries']==after['tax']['entries']
    r.return_login('combined')

def sizes(r,path):
    prefs=json.loads(path.read_bytes())
    key='home.homeentity.village'
    s=json.loads(prefs[key])
    s['idle']=dict(stageId=101001,throughMs=time.time_ns()//1000000-60000000,elapsedMs=0,
                   pending=0,remainder=0,receipts={})
    prefs[key]=json.dumps(s,ensure_ascii=False)
    r.save('declared-clock',prefs)
    enter(r,r.output/'declared-clock.json')
    errors=[]
    try:
        r.save('sizing-camera',json.loads(r.call('MiniwowFacilityProbe','PlaceAtResident',60020)))
        checkpoint(r,'capped')
        with r.video('sizes',resize=True):
            for height in (1920,2160,2340,2400):
                try:
                    r.call('MiniwowHomeProbe','SetResolution',1080,height)
                    time.sleep(1)
                    if height==1920:
                        geometry(r,'dot-before')
                        r.button('TaxClick')
                    prefix='h'+str(height)
                    time.sleep(.4)
                    geometry(r,prefix)
                    if height in (1920,2400):
                        r.save(prefix+'-insets',json.loads(r.call('EquipmentReviewObserver','ApplySafeArea',True)))
                        time.sleep(.5)
                        geometry(r,prefix+'-safe')
                        r.button('InfoClick')
                        time.sleep(.5)
                        geometry(r,prefix+'-info')
                        r.button('InfoCloseClick')
                        r.call('EquipmentReviewObserver','ApplySafeArea',False)
                except Exception:
                    errors.append([height,traceback.format_exc()])
            r.save('size-errors',errors)
            r.button('ReceiveButton')
            time.sleep(1.3)
            r.button('CloseClick')
            r.button('CloseClick')
            time.sleep(.5)
            geometry(r,'dot-after')
            post=checkpoint(r,'cap-collected')
            assert list(post['idle']['receipts'].values())==[640000]
    finally:
        r.call('MiniwowFacilityProbe','RestorePlayer')
        r.call('MiniwowHomeProbe','SetResolution',1080,1920)
    assert not errors,errors
    r.return_login('sizes')

def promote(r,path):
    assert hashlib.sha256(historic.read_bytes()).hexdigest()=='7fd0315f8ea523eba2fcac4d2c8f56f9f6f687ca631dad8037e234e6885d0131'
    enter(r,historic)
    initial=checkpoint(r,'promotion-start')
    assert 101005 not in initial['passedStages']
    def party(member,*args):
        return json.loads(r.call('PartyReviewObserver',member,*args))
    with r.video('promotion'):
        r.button('MapClick')
        r.button('StageClick')
        r.select_stage(101005)
        r.button('GatherClick')
        r.wait_read(lambda:(v:=party('Route'))['stageId']==101005 and (v['departure'] or {}).get('hitOwnsCenter'),
                    'camp gathering',115)
        r.save('departure',party('Route'))
        assert party('ClickDeparture')['accepted']
        r.wait_read(lambda:party('Route')['ready'],'battle ready',100)
        r.button('ContinueClick')
        r.wait_read(lambda:(v:=party('HeroBattleReturn',False)) and v['interactable'] and v['hitOwnsCenter'],
                    'real settlement',550)
        r.save('settled-route',party('Route'))
        assert party('HeroBattleReturn',True)['accepted']
        r.wait_read(lambda:r.observe()['input'],'return to Home',50)
        post=checkpoint(r,'promotion-end')
        time.sleep(.8)
    assert 101005 in post['passedStages'] and post['idle']['stageId']==101005
    r.return_login('promotion')

def run(label,names):
    record=next(r for r in json.loads((root/'tools/growth-capability-batch/NEXT-INPUTS.json').read_bytes())['inputs']
                if r['key']=='natural-green-complete')
    path=root/record['path']
    assert hashlib.sha256(path.read_bytes()).hexdigest()==record['sha256']
    args=SimpleNamespace(mode='074-'+label,protection=__import__('pathlib').Path(protect_current_user()['protection']))
    verify_original(args.protection)
    r=Review(args)
    print(r.output,flush=True)
    r.save('source',record)
    start=time.monotonic()
    results={}
    try:
        r.start()
        for name in names:
            action=dict(early=early,chain=chain,combined=combined,sizes=sizes,promote=promote)[name]
            step=time.monotonic()
            try:
                action(r,path)
                results[name]=dict(ok=True)
            except Exception:
                results[name]=dict(ok=False,error=traceback.format_exc())
            finally:
                results[name]['seconds']=time.monotonic()-step
                r.save('results',results)
                print(name,results[name],flush=True)
            if not results[name]['ok'] and r.call('MiniwowPrebattleProbe','IsLoginReady').lower()!='true':
                r.return_login('case cleanup')
    finally:
        try:
            r.cleanup()
        finally:
            r.save('duration',dict(seconds=time.monotonic()-start))

if __name__=='__main__':
    run(sys.argv[1],sys.argv[2:])
