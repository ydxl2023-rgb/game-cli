"""Rebuild observed business deltas in commit order. Never infer success from a requested command."""
import csv
import json
import hashlib
from collections import defaultdict


def changes(folder,before,after,notes):
    original={}
    with (folder/'original.csv').open(encoding='utf-8-sig') as file:
        for row in csv.DictReader(file):
            assert int(row['done'])<=int(row['pub'])<=int(row['restored'])
            original[int(row['id'])]=row
    tasks=json.loads((folder/'task.taskcollectionentity.chapterid.json').read_bytes())['tasks']
    selected=('items','buildings','heroGoldById','healthPoints')
    ledger={k:dict(before[k]) for k in selected}
    ledger['status']={str(r['id']):r['status'] for r in tasks}
    ledger['progress']={str(r['id']):r['progress'] for r in tasks}
    receipts=set(before['receipts'])
    section={k:before[k] for k in ('inn','hospital','explore','blacksmith')}
    by_id=defaultdict(list)
    with (folder/'ledger.tsv').open(encoding='utf-8-sig') as journal:
        for line in journal:
            index,key,value=line.rstrip('\n').split('\t',2)
            assert int(index) in original
            category,field=key.split('/',1)
            by_id[int(index)].append((category.removeprefix('ledger_'),field,value))
    assert list(by_id)==sorted(by_id)
    history=[]
    for index,entries in by_id.items():
        applied={}
        events=[]
        numeric={}
        for k,field,value in entries:
            if k=='section':
                applied[field]=json.loads(value)
            elif k in ledger:
                old=ledger[k].get(field)
                new=int(value) if value else None
                if new is None:
                    ledger[k].pop(field,None)
                else:
                    ledger[k][field]=new
                if old!=new:
                    numeric[k+'/'+field]=[old,new]
            elif k=='receipts':
                assert value=='1'
                task=int(field)
                if task not in receipts:
                    events.append(dict(action='claim',task=task))
                    receipts.add(task)
        for event in events:
            assert numeric.get('status/'+str(event['task']))==[1,2]
        for key,(old,new) in numeric.items():
            if key.startswith('buildings/') and new is not None and new>(old or 0):
                events.append(dict(action='upgrade',building=int(key.split('/')[1])))
        for name,receipt,quantity in [('inn','mealReceipts','recoveredPower'),
                                     ('hospital','treatmentReceipts','recoveredHealth')]:
            if name not in applied:
                continue
            old,now=section[name],applied[name]
            prior=set(old[receipt])
            current=set(now[receipt])
            assert prior<=current and len(current)==len(now[receipt])
            for hero,visit in now['visits'].items():
                identity=visit['visitId']
                prev=old['visits'].get(hero,{})
                if identity in current-prior:
                    events.append(dict(action=name,hero=int(hero),
                        sameVisit=identity==prev.get('visitId'),paid=visit['paidGold'],
                        phase=[prev.get('phase'),visit['phase']],gain=visit[quantity],
                        identityHash=hashlib.sha256(identity.encode()).hexdigest()[:12]))
                if visit['paidGold']>0 and (identity!=prev.get('visitId') or prev.get('paidGold',0)==0):
                    events.append(dict(action=name+'Pay',hero=int(hero),paid=visit['paidGold']))
        if 'explore' in applied:
            old,now=section['explore'],applied['explore']
            for area,level in now['areaLevels'].items():
                prev=old['areaLevels'].get(area)
                if prev is not None and level>prev:
                    events.append(dict(action='exploreLevel',area=int(area),level=[prev,level]))
            prior=set(old['eventReceipts'])
            current=set(now['eventReceipts'])
            assert prior<=current and len(current)==len(now['eventReceipts'])
            for hero,prev in old['dispatches'].items():
                if not prev.get('dispatchId'):
                    continue
                receipt=prev['dispatchId']+':'+str(prev['sequence'])
                if receipt in current-prior:
                    move=now['dispatches'][hero]
                    events.append(dict(action='settle',hero=int(hero),event=prev['eventId'],
                        sameDispatch=prev['dispatchId']==move['dispatchId'],
                        sequence=[prev['sequence'],move['sequence']],phase=[prev['phase'],move['phase']],
                        stamina=[prev['stamina'],move['stamina']],
                        newReceipts=len(current-prior),
                        countDelta=sum(now['counts'].values())-sum(old['counts'].values()),
                        receiptHash=hashlib.sha256(receipt.encode()).hexdigest()[:12]))
            for hero,move in now['dispatches'].items():
                if move['dispatchId'] and move['dispatchId']!=old['dispatches'].get(hero,{}).get('dispatchId'):
                    events.append(dict(action='dispatch',hero=int(hero),phase=move['phase']))
        if 'blacksmith' in applied:
            old,now=section['blacksmith'],applied['blacksmith']
            sold=sum(now['sold'].values())-sum(old['sold'].values())
            for slot in ('equipped','armor','rings'):
                for hero,item in now[slot].items():
                    if not item:
                        continue
                    prior=old[slot].get(hero) or {}
                    if item['id']!=prior.get('id') and sold:
                        events.append(dict(action='trade',hero=int(hero),gear=item['id'],sold=sold,
                            recipe=item['recipeId'],wallet=numeric.get('heroGoldById/'+hero)))
                    elif item['id']==prior.get('id') and item['level']>prior.get('level',0):
                        events.append(dict(action='enhance',hero=int(hero),gear=item['id'],
                                           level=[prior['level'],item['level']]))
        section.update(applied)
        if events:
            history.append(dict(id=index,frame=int(original[index]['frame']),events=events,deltas=numeric))

    assert receipts==after['receipts']
    for name,balances in ledger.items():
        assert balances==after[name],(folder.name,name)
    events=[e for tx in history for e in tx['events']]
    find=lambda key:[e for e in events if e['action']==key]
    confirms={}
    claimed=sorted(e['task'] for e in find('claim'))
    if folder.name.startswith(('sqlclaim','sqlfault')):
        confirms['claims']=claimed==[60974,60979]
        confirms['duplicates']=all(notes.count(f'receipt {task} False True')==1
                                   and notes.count(f'receipt {task} True True')==1 for task in (60974,60979))
    if folder.name.startswith('sqltask'):
        confirms['claim']=claimed==[63826]
        confirms['duplicate']=notes.count('before False')==1 and notes.count('before True')==1 and notes.count('after True')==2
        confirms['exploreUpgrade']='upgrade Applied' in notes and any(
            e['area']==6 and e['level']==[53,54] for e in find('exploreLevel'))
    if folder.name.startswith('sqlinn'):
        confirms['upgrades']={60017,60018}<={e['building'] for e in find('upgrade')}
        confirms['enhancements']=len(find('enhance'))>=2
    if folder.name.startswith('sqltrade'):
        confirms['trade']=any(e['hero']==133 and e['gear']==2 and e['sold']==1 and e['wallet']
                              and e['wallet'][0]>e['wallet'][1] for e in find('trade'))
    if folder.name.startswith('sqlmeal'):
        confirms['dining']=any(e['hero']==139 and e['sameVisit'] and e['paid']==22 and e['phase'][0]==3
                               and e['gain']>0 for e in find('inn'))
    if folder.name.startswith('sqlheal'):
        confirms['healing']=any(e['hero']==129 and e['sameVisit'] and e['paid']==65 and e['phase'][0]==3
                                and e['gain']>0 for e in find('hospital'))
    if folder.name.startswith('sqldispatch'):
        confirms['settlement']=any(e['hero']==176 and e['sameDispatch'] and e['event']==7
                                  and e['stamina'][0]>e['stamina'][1] and e['countDelta']==e['newReceipts']
                                  for e in find('settle'))
    return dict(checks=confirms,observed=history)
