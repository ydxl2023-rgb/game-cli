"""Regenerate MW-056's 67-action budget and 105-floor checks from R5Main. No Unity access."""
from route056 import (HERE, SOURCE, SHA, tables, verify_start, tasks, order, conditions, r,
                      chapters, stages, levels, balance, csv, Counter)
from io import StringIO
import argparse


def compare(name,rows,write):
    stream = StringIO(newline='')
    csv.writer(stream,lineterminator='\n').writerows(rows)
    data = stream.getvalue().encode('utf-8-sig')
    path = HERE/name
    if write:
        path.write_bytes(data)
    assert path.read_bytes()==data


def budget(v,write):
    costs = list(r.config('HomeBuildingCost').values())
    settlement = r.config('HomeSettlement')
    battles = {x['ID']:x for x in r.read(tables/'tbbattle.json')}
    assert len(stages)==68 and all(battles[s]['Sequence']==n for n,s in enumerate(stages,55))
    inventory = Counter({int(k):a for k,a in v['items'].items()})
    buildings = dict(v['buildings'])
    index = 0
    tower = v['tower']['clearedId']
    rows = [['chapter','position','task','condition','parameter','target','R5 state','real UI operation or prerequisite',
             'cost item','cost','first-clear exploration income','task rewards on manual claim']]
    spent = Counter()
    for n in range(33,41):
        for pos,i in enumerate(chapters[n],1):
            if i not in order:
                continue
            row = tasks[str(i)]
            p,target,kind = row['Param1'],row['FinishValue'],conditions[i]
            item = cost = 0
            income = ''
            state = 'operation required'
            if kind=='BuildingUpLevelTo':
                start = buildings[str(p)]
                action = f'{p} levels {start+1}..{target}'
                entries = [a for a in costs if a['LevelID']//1000==p and start<a['LevelID']%1000<=target]
                assert len(entries)==target-start and all(a['ItemID']==70001 for a in entries)
                item,cost = 70001,sum(a['Amount'] for a in entries)
                buildings[str(p)] = target
            elif kind=='PassedBattleId':
                end = stages.index(p)+1
                segment = stages[index:end]
                assert segment and stages[index]//1000==p//1000
                action = f'first clears {segment[0]}..{p}, {len(segment)} attempts minimum'
                for stage in segment:
                    for drop in battles[stage]['Reward']:
                        if drop['Id'] in (83006,83007,83101):
                            inventory[drop['Id']] += drop['Num']
                            income += f"{stage} -> {drop['Id']}x{drop['Num']} "
                index = end
            elif kind=='GuildLevelTo':
                definition = settlement[str(target)]
                boss = definition['RequiredBossID']
                assert boss in stages[:index]
                action = f'village level {target} after {boss}'
                item,cost = definition['CostItemID'],definition['Cost']
            elif kind=='AreaExploreLevelTo':
                current = levels[p,target-1]
                assert current['NextID']==levels[p,target]['ID'] and current['AllowUpgrade']
                item,cost = current['CostItemID'],current['CostAmount']
                action = f'area {p} level {target}'
            elif kind=='TaxTime':
                assert v['tax']['collections']==len(v['tax']['collectionReceipts'])==12
                state = 'historical condition met, check dispatch'
                action = 'claim when completed, verify separate dungeon and idle ledgers'
            elif kind=='ManorGatherResourceTimes':
                assert not v['manor']['activeCounts'].get(str(i),0)
                action = f'{target} new delivery receipts after chapter activation'
            elif kind=='ClearDesignatedDungeonChapter':
                assert (p-tower)%5==0
                action = f'clear {tower+1}..{p}, {(p-tower)//5} five-floor segments'
                tower = p
            elif kind=='CumulativeAdventureSelectArea':
                action = f'select area {p} after {stages[index-1]}'
            elif kind=='FinishTalk':
                action = 'navigate to 60021, conversation 3052001, finish'
            else:
                raise ValueError(kind)
            if item:
                inventory[item] -= cost
                assert inventory[item]>=0
                spent[item] += cost
            rewards = ' '.join(f"{x['Id']}x{x['Num']}" for x in row['Rewards'])
            rows.append([n,pos,i,kind,p,target,state,action,item or '',cost,income.strip(),rewards])
    assert index==68 and tower==10175 and len(rows)==68
    print('Costs before any manual rewards',spent,'R5 gold remaining',inventory[70001])
    compare('execution.csv',rows,write)


def floors(v,write):
    floors,guards,attrs,models,maps,skills,plays,effects,drops,totems = [r.config(k) for k in
        ('TowerFloor','TowerHero','TowerAttribute','FightModel','HeroSkillMap','FightSkill','FightPlay',
         'FightSkillEffect','TowerDrop','Totem')]
    old = {x['ID']:x for x in r.read(tables/'tbdungeon.json')}
    enemies = {x['ID']:x for x in r.read(tables/'tbdungeonheros.json')}
    rows = [['task','segment','floor','hero IDs','stars','total guard power','change','skills',
             'first clear','drop IDs','drop weights','review']]
    prev = sum(guards[str(g)]['Power'] for g in floors['10070']['Heros'])
    for i in range(10071,10176):
        row = floors[str(i)]
        assert row['PreviousID']==i-1 and row['NextID']==i+1 and row['Layer']==i-10000
        assert row['Heros']==old[i]['Heros'] and not old[i]['Functions'] and not old[i]['Condition']
        assert list(zip(row['FirstItemIDs'],row['FirstAmounts'],strict=True))==[(x['Id'],x['Num']) for x in old[i]['FirstReward']]
        assert len(row['DropItemIDs'])==len(row['DropWeights']) and all(w>0 for w in row['DropWeights'])
        for j in row['DropItemIDs']:
            assert all(str(k) in totems for k in drops[str(j)]['DefIDs'])
        lineup = [guards[str(g)] for g in row['Heros']]
        actions = set()
        for guard in lineup:
            source = enemies[guard['ID']]
            assert all(source[k]==guard[k] for k in ('Hero','Lv','Star','Power'))
            assert [(a['AttributeID'],a['AttributeValue']) for a in source['Attribute']]==list(zip(
                guard['AttributeIDs'],guard['AttributeValues'],strict=True))
            types = {attrs[str(key)]['TypeID'] for key in guard['AttributeIDs']}
            assert len(types)==len(guard['AttributeIDs']) and 8 in types
            assert str(guard['Hero']) in models
            actions.update(maps[str(guard['Hero']*1000+guard['Star'])]['Skills'])
        for j in actions:
            skill = skills[str(j)]
            assert not skill['PlayID'] or str(skill['PlayID']) in plays
            assert all(str(k) in effects for k in skill['EffectIDs'])
        power = sum(a['Power'] for a in lineup)
        key = 'target' if i in (10145,10175) else 'first' if i==10071 else 'power change' if abs(power-prev)*10>=prev else ''
        rows.append([63808 if i<=10145 else 63818,(i-10071)//5+1,i,
                     ' '.join(str(x['Hero']) for x in lineup),' '.join(str(x['Star']) for x in lineup),power,
                     f'{power/prev-1:.2%}',' '.join(map(str,sorted(actions))),
                     ' '.join(f"{x['Id']}x{x['Num']}" for x in old[i]['FirstReward']),
                     ' '.join(map(str,row['DropItemIDs'])),' '.join(map(str,row['DropWeights'])),key])
        prev = power
    print('Tower review',[(x[2],x[5],x[6]) for x in rows[1:] if x[-1]])
    compare('floors.csv',rows,write)


if __name__=='__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--write',action='store_true')
    args = parser.parse_args()
    _,v = verify_start()
    budget(v,args.write)
    floors(v,args.write)
