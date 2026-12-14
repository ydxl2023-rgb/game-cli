"""Offline replay of the accounting assertions only. No Unity or save operations."""
from collections import Counter
from pathlib import Path
import hashlib
import json
import sys

ROOT = Path(__file__).resolve().parents[3]
RUNS = ROOT / 'client/Library/GameCLI/EquipmentSystem/runs'


def read(path):
    return json.loads(path.read_bytes())


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def reconcile(before,after,manual=None):
    """Attribute only exact area-1 dispatch rewards. Fail on any unexplained item delta."""
    config = ROOT/'client/Assets/Data/Jsons/Excels/ExploreDispatchEventConfig.bytes'
    rules = [row for row in read(config)['data'].values() if row['AreaID']==1]
    assert set(before['dispatchAreas']+after['dispatchAreas'])=={1}
    assert before['ticks']<=after['ticks']
    counts=Counter(after['counts'])
    counts.subtract(before['counts'])
    totals=Counter({str(k):v for k,v in (manual or {}).items()})
    events=[]
    for kind,n in counts.items():
        if not n:
            continue
        matches=[row for row in rules if str(row['EventType'])==kind]
        assert n>0 and len(matches)==1, (kind,n)
        row=matches[0]
        reward=row['RewardItemID']
        amount=n*row['RewardAmount']
        if reward:
            totals[str(reward)]+=amount
        events.append(dict(event=row['ID'],area=1,kind=kind,before=before['counts'].get(kind,0),
                           after=after['counts'][kind],count=n,item=reward,amount=amount))
    actual=Counter(after['items'])
    actual.subtract(before['items'])
    assert actual==totals, (actual,totals)
    return dict(fromTicks=before['ticks'],toTicks=after['ticks'],events=events,
                delta={k:v for k,v in totals.items() if v},tableSha256=digest(config))


def inspect(label):
    folder=RUNS/label
    assert folder.resolve().parent==RUNS.resolve() and label.endswith('-preflight')
    def one(prefix):
        paths=list(folder.glob(prefix+'*.json'))
        assert len(paths)==1, prefix
        return read(paths[0])
    start,shop,forge,claim,end=[one(n+'-single-forge-') for n in ['002','012','019','023','026']]
    proof=[]
    previous=start
    for step,expected in [(shop,{'70001':-120,'76001':12}),
                          (forge,{'76001':-12,'76002':-5,'70001':-67}),
                          (claim,{'70001':976})]:
        left,right=step['before'],step['committed']
        assert step['owns'] and step['result']['accepted'] and left['frame']==right['frame']==step['frame']
        assert left['heroGold']==right['heroGold'] and left['heroGoldById']==right['heroGoldById']
        proof.append(reconcile(previous,left))
        proof.append(reconcile(left,right,expected))
        previous=right
    proof.append(reconcile(previous,end))
    ledger=previous['blacksmith']
    assert ledger==end['blacksmith']==dict(forge['committed']['blacksmith'],revenue=0)
    assert start['blacksmith']['nextId']==9 and ledger['nextId']==10
    assert ledger['shelf']==start['blacksmith']['shelf']+[dict(id=9,recipeId=110001,level=0,affixes=[],locked=False)]
    assert ledger['forged']['110001']==start['blacksmith']['forged']['110001']+1
    assert ledger['sold']==start['blacksmith']['sold']
    assert start['heroGold']==end['heroGold'] and start['heroGoldById']==end['heroGoldById']
    receipt=shop['committed']['materialTrades'][-1]
    assert receipt['offerId']==6011 and receipt['packs']==12 and receipt['cost']==120 and receipt in end['materialTrades']
    restored=one('restoration')
    assert restored['exactTyped'] and restored['exactNamespace'] and not restored['backupActive']
    assert not restored['recordingPids'] and not restored['errors'] and not one('final-console')['totalCount']
    assert not any(restored['editor'][k] for k in ('isPlaying','isPaused','isPlayingOrWillChangePlaymode'))
    manifest=one('one-forge-manifest')
    video=next(row for row in manifest['files'] if row['name']==manifest['video'])
    assert manifest['captureKind']=='window-video' and manifest['capture']['status']=='closed'
    assert manifest['validation']['decodeExit']==manifest['capture']['exit']==0
    assert digest(Path(manifest['source'])/video['name'])==video['sha256']
    pts=one('one-forge-pts')
    assert pts['changed'] and pts['frames']>2
    return dict(label=label,rawError=one('failure').splitlines()[-1],classification='incorrect-static-inventory-oracle',
                offlineOnly=True,executionRepeated=False,formalVerdict=False,ledgerReconciled=True,
                intervals=proof,overall=reconcile(start,end,{'70001':789,'76001':0,'76002':-5}),
                id=9,recipe=110001,claim=976,receipt=receipt,restored=restored,video=video,
                pts=[(mark['name'],mark['nearestVideoPts']) for mark in pts['pointers']],
                seconds=one('duration')['seconds'],files={p.name:digest(p) for p in folder.glob('*.json')})


if __name__=='__main__':
    assert __debug__
    print(json.dumps(inspect(sys.argv[1]),ensure_ascii=False,indent=2))
