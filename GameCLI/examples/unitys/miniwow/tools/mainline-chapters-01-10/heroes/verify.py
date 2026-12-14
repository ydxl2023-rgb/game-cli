"""Read-only native closure and exported-values check for the two selected IDs."""
import json
from pathlib import Path
from math import isclose
from recover import ROOT,WORK,native
from prepare_playback_config import exported

def equal(actual, wanted):
    if isinstance(wanted,list):
        return isinstance(actual,list) and len(actual)==len(wanted) and all(equal(a,b) for a,b in zip(actual,wanted))
    if isinstance(wanted,float):
        return isclose(actual,wanted,rel_tol=1e-6,abs_tol=1e-7)
    return actual==wanted

def read(name):
    return json.loads((WORK/name).read_bytes())

def verify():
    assert __debug__
    actors={137,141}
    report=read('representative-resources.json')
    result=read('native.json')
    assert result['ok'] and result['rooms'] and {r['heroId'] for r in result['geometry']}==actors
    tables={}
    for name in ('world.json','ready.json'):
        for part in read(name)['sheets']:
            sheet=part['sheet']
            rows=exported(sheet)
            for expected in part['rows']:
                row=rows[expected['ID']]
                for key,value in expected.items():
                    assert equal(row[key],value),(sheet,expected['ID'],key,value,row[key])
            tables[sheet]=[v['ID'] for v in part['rows']]
    inputs=report['consumerImports']+report['audioImports']+report['effectImports']['assets']
    for model in report['models']: inputs.extend(model['imports'])
    assets={}
    for item in inputs:
        dst=ROOT/'client'/item['destination']
        assert item['sha256']==native.digest(dst),dst
        assets[item['destination']]=item['sha256']
    for key in report['particles']:
        dst=ROOT/'client/Assets/Data/Widgets/Battle/RecoveredSkills'/(key.split('/')[-1]+'.prefab')
        assert dst.is_file(),dst
        assets[dst.relative_to(ROOT/'client').as_posix()]=native.digest(dst)
    consumers=result['consumerBindings']
    for page,field in [('UIHero','models'),('UIRecruitCall','models'),('UIHeroReward','skeletons')]:
        consumer=next(c for c in consumers if c['component']==page)
        for identity in actors:
            r=next(v for v in consumer['required'] if v['id']==str(identity))
            assert r[field]==exported('RecruitHero')[identity]['SkeletonPath'],(page,r)
    evidence=dict(scope='Source, formal generated rows, asset hashes and native consumer readback only',
        inputs={name:native.digest(WORK/name) for name in ('world.json','ready.json','representative-resources.json','native.json')},
        bundles={p.name:native.digest(p) for p in sorted((WORK/'recovery/research/downloaded-bundles').glob('*.bundle'))},
        original={f:native.digest(ROOT/'research/config-study/tables'/('tb'+f+'.json')) for f in (
            'hero','herocalllevel','herocallpool','heroskill','herostarmaptoskilllist','herolevel','skillplay','chaptertask','task')},
        nativeConsumers=len(consumers),rooms=result['rooms'],geometry=result['geometry'],assets=assets,tables=tables)
    print(json.dumps(evidence,ensure_ascii=False,indent=2))
if __name__=='__main__': verify()
