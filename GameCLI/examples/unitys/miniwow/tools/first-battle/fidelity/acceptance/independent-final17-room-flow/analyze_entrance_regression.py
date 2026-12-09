"""Independent frozen observer comparisons; no Unity access or delivery writes."""
from pathlib import Path
from collections import defaultdict,Counter
import json,hashlib
BASE=Path(__file__).resolve().parent
def load(p):return json.loads(p.read_text(encoding='utf8'))
def save(p,x):p.write_text(json.dumps(x,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
expected={'run-idle':.2,'jump-idle':.2,'death-idle':.3,'idle-jump':.2}
summary={}
speedResiduals=[]
for case in ['strong-1x','strong-2x','boundary','birth-boundary']:
    folder=BASE/case
    if not(folder/'independent-entrance-frames.json').exists():continue
    frames=load(folder/'independent-entrance-frames.json');actors={};bosses={};ordinary=defaultdict(list);town=defaultdict(set);cache=defaultdict(set);heroMix=Counter();heroActive=Counter();details={};hud={}
    for frame in frames:
        for town_actor in frame['townActors']:
            town[(town_actor['id'],town_actor['dataId'])].add(json.dumps(town_actor['mixes'],sort_keys=True))
        for passage in frame['passages']:
            if len(frame['lanes'])==3 and passage['detailTime']>0:
                d=details.setdefault(passage['id'],{'firstTime':frame['uiTime'],'initialClock':passage['detailTime'],'speedAtFirst':frame['speed']})
                if not any(passage['details']) and 'hiddenUI'not in d:d.update(hiddenUI=frame['uiTime'],clockAtHide=passage['detailTime'])
        for lane in frame['lanes']:
            passage=frame['passages'][0]if frame['passages']else None
            for actor in lane['actors']:
                track=actor['track'];actorid=actor['id'];model=actor['modelId']
                owner=actors.setdefault(actorid,{'id':actorid,'modelId':model,'hero':actor['hero'],'dataId':actor['dataId'],'firstFrame':frame['frame'],'spawnObservedSpeed':actor['speed'],'runtimeAtFirst':frame['speed']})
                assert actor['dataId']==owner['dataId']and not actor['usesSharedData']and actor['defaultMix']==0,actor
                if frame['speed']>0 and lane['index']>=0:
                    
                    if actor['speed']!=frame['speed']:speedResiduals.append({'case':case,'frame':frame['frame'],'actor':actor['id'],'actorSpeed':actor['speed'],'runtimeSpeed':frame['speed']})
                cache[actor['source']].add(json.dumps(actor['cachedMixes'],sort_keys=True))
                if actor['hero']:
                    assert all(abs(actor['mixes'][k]-v)<1e-6 for k,v in expected.items()),actor
                    if track and track['name']=='battle_idle'and track['mixingFrom']and track['mixingFrom']['name']=='run':
                        assert abs(track['mixDuration']-.2)<1e-6
                        heroMix[actorid]+=1
                        if track['mixTime']<track['mixDuration']:heroActive[actorid]+=1
                elif model!=50001 and lane['cursor']>0:
                    if lane['enterTime']>0 or lane['hold']>0:
                        ordinary[actorid].append({'frame':frame['frame'],'entry':lane['enterTime'],'hold':lane['hold'],'track':track})
                if model!=50001:continue
                assert abs(actor['mixes']['birth-idle']-.1)<1e-6
                assert lane['enemySmallBarInstances']==0 and lane['activeEnemySmallBars']==0
                item=bosses.setdefault(actorid,{'id':actorid,'laneId':lane['id'],'index':lane['index'],'startUI':frame['uiTime'],'startFrame':frame['frame'],'initialDelay':lane['bossBirthDelay'],
                    'initialEntry':lane['enterTime'],'initialHold':lane['hold'],'speed':frame['speed'],'hidden':0,'birth':0,'mix':0,'idle':0,'queueDelays':set(),'rawDeltas':[]})
                if 'firstActionUI'not in item:item['rawDeltas'].append(frame['rawDelta'])
                if not actor['renderer']and lane['enteringBoss']==actorid:
                    assert track['name']=='battle_idle',track
                    item['hidden']+=1
                if actor['renderer']and track and track['name']=='birth':
                    item['birth']+=1;item['lastTrack0BirthTime']=track['time']
                    item.setdefault('revealUI',frame['uiTime'])
                    assert not track['loop']and track['next']['name']=='battle_idle'
                    item['queueDelays'].add(track['next']['delay'])
                if actor['renderer']and track and track['mixingFrom']and track['mixingFrom']['name']=='birth':
                    assert track['name']=='battle_idle'and abs(track['mixDuration']-.1)<1e-6
                    item['mix']+=1;item.setdefault('mixUI',frame['uiTime']);item['lastMixTime']=track['mixTime'];item['lastMixFromTime']=track['mixingFrom']['time']
                    if track['mixTime']<track['mixDuration']:item['activeMixSamples']=item.get('activeMixSamples',0)+1
                if actor['renderer']and track and track['name']=='battle_idle'and lane['enteringBoss']!=actorid:
                    item['idle']+=1
                if lane['caster']and 'firstActionUI'not in item:
                    item.update(firstActionUI=frame['uiTime'],firstActionFrame=frame['frame'],entryAtAction=lane['enterTime'],holdAtAction=lane['hold'])
                if passage and 0<=lane['index']<len(passage['bossHud']):
                    index=lane['index'];item.setdefault('initialHUDClock',passage['bossTimes'][index])
                    if passage['bossHud'][index]:
                        item.setdefault('hudUI',frame['uiTime'])
                        if lane['bossHealth']>0:item['aliveHUDSamples']=item.get('aliveHUDSamples',0)+1
    assert len({x['dataId']for x in actors.values()})==len(actors),'Battle actor data shared between instances'
    assert all(len(x)==1 for x in town.values()),'Town mix map changed'
    assert all(len(x)==1 for x in cache.values()),'Shared cached mix map changed'
    continuity=[]
    for actorid,rows in ordinary.items():
        moving=[r for r in rows if r['entry']>0];arrived=[r for r in rows if r['entry']==0]
        assert all(r['track']and r['track']['name']=='battle_idle'for r in rows)
        if moving and arrived:
            a,b=moving[-1],arrived[0]
            assert a['track']['identity']==b['track']['identity'] and b['track']['time']>=a['track']['time'],(a,b)
            continuity.append({'actor':actorid,'before':a,'after':b})
    for item in bosses.values():
        item['queueDelays']=sorted(item['queueDelays']);item['maximumObservedRawDelta']=max(item.pop('rawDeltas'))
        if 'revealUI'in item:item['hiddenToRevealUI']=item['revealUI']-item['startUI'];item['revealResidual']=item['hiddenToRevealUI']-item['initialDelay']/item['speed']
        if 'firstActionUI'in item:
            nominal=max(1.5,1+.6)+.5
            item['entranceToActionUI']=item['firstActionUI']-item['startUI'];item['nominalBattleSeconds']=nominal;item['actionResidualUI']=item['entranceToActionUI']-nominal/item['speed']
            assert item['entryAtAction']==0 and item['holdAtAction']<=0
            assert item['actionResidualUI']>=-.00001,item
        if 'hudUI'in item:item['entranceToHUDUI']=item['hudUI']-item['startUI'];item['hudResidualAfterInitialClock']=item['entranceToHUDUI']-(1.5-item['initialHUDClock'])
    for d in details.values():
        if 'hiddenUI'in d:
            d['observedUIToHide']=d['hiddenUI']-d['firstTime'];d['residualAfterInitialClock']=d['observedUIToHide']-(4-d['initialClock']);assert d['clockAtHide']>=4
    native=[]
    if(folder/'independent-synthetic-hero-mix.json').exists():
        for row in load(folder/'independent-synthetic-hero-mix.json'):
            required=.3 if row['from']=='death'else .2
            assert row['syntheticOnly']and row['realTrackRetained']and not row['usesSharedData']and row['sharedMixesBefore']==row['sharedMixesAfter']
            assert abs(row['configuredMix']-required)<1e-6
            assert row['samples'][0]['track']['mixingFrom']['name']==row['from']and abs(row['samples'][0]['track']['mixDuration']-required)<1e-6
            assert row['samples'][-1]['track']['mixingFrom']is None
            native.append({'asset':row['asset'],'from':row['from'],'to':row['to'],'configuredMix':row['configuredMix'],'realTrackRetained':True,'sharedMapRetained':True})
    result={'frames':len(frames),'uniqueBattleActors':len(actors),'uniqueModels':sorted(set(x['modelId']for x in actors.values())),'independentMixData':True,'actors':list(actors.values()),
        'townDataIdentities':len(town),'townMixMapsRetained':True,'sharedSourceMapsRetained':True,'actualHeroRunIdleMixSamples':dict(heroMix),'actualHeroActiveMixSamples':dict(heroActive),
        'ordinaryIdleContinuity':continuity,'bosses':list(bosses.values()),'details':list(details.values()),'syntheticNativeMixCases':native}
    save(folder/'independent-entrance-comparison.json',result);summary[case]=result
save(BASE/'offline-summary.json',{'cases':summary,'speedPropagationPassed':not speedResiduals,'speedResiduals':speedResiduals})
print(json.dumps({name:{'frames':x['frames'],'actors':x['uniqueBattleActors'],'bosses':x['bosses'],'heroMix':x['actualHeroRunIdleMixSamples'],'idleContinuous':len(x['ordinaryIdleContinuity'])}for name,x in summary.items()},indent=2))
