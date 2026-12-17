"""Review sealed MW-056 runs in continuation order. Do not mix side branches."""
import csv
import json
from collections import Counter
from pathlib import Path
import sys

from ledger import BASE, HERE, chapters, checksum, exported, order, read, save, snapshot, source as originals, tasks

assert __debug__
levels = exported('ExploreLevel')
costs = exported('HomeBuildingCost')
settlements = exported('HomeSettlement')
rules = exported('FightRule')


def observed(i,v):
    task = tasks[i]
    kind = task['FinishConditionType']['name']
    key = str(task['FinishConditionValues'].get('Param1',0))
    if kind=='BuildingUpLevelTo':
        return v['buildings'][key]
    if kind=='PassedBattleId':
        return int(int(key) in v['passedStages'])
    if kind=='AreaExploreLevelTo':
        level = levels[str(v['explore']['areaLevels'][key])]
        assert level['AreaID']==int(key)
        return level['Level']
    if kind=='GuildLevelTo':
        return v['settlementLevel']
    if kind=='CumulativeAdventureSelectArea':
        return v['explore']['areaSelections'][key]
    if kind=='FinishTalk':
        return v['recruit']['completed'].count(i)
    if kind=='TaxTime':
        assert v['tax']['collections']==len(v['tax']['collectionReceipts'])
        return v['tax']['collections']
    if kind=='ManorGatherResourceTimes':
        return v['manor']['activeCounts'][str(i)]
    if kind=='ClearDesignatedDungeonChapter':
        return int(key in v['tower']['victories'] and v['tower']['clearedId']>=int(key))
    raise ValueError(kind)


def amount(v,k):
    return v['items'].get(str(k),0)


def changes(a,b):
    billed = Counter()
    for i in set(b['buildingUpgradeReceipts'])-set(a['buildingUpgradeReceipts']):
        rows = [x for x in costs.values() if x['LevelID']==i]
        assert rows and b['buildings'][str(i//1000)]>=i%1000
        for row in rows:
            billed[row['ItemID']] += row['Amount']
    for n in range(a['settlementLevel']+1,b['settlementLevel']+1):
        rule=settlements[str(n)]
        assert rule['RequiredBossID'] in a['passedStages']
        billed[rule['CostItemID']] += rule['Cost']
    for key,total in billed.items():
        assert amount(a,key)-amount(b,key)==total,(key,total)
    fights = set(b['passedStages'])-set(a['passedStages'])
    if fights:
        stage, = fights
        fight=b['lastFight']
        attempt=fight['attemptId']
        assert fight['won'] and fight['stageId']==stage and attempt not in a['fightReceipts']
        assert b['fightReceipts'].count(attempt)==1
        rule=rules[str(stage)]
        assert fight['roomPath']==rule['RoomPath']
        assert [(r['itemId'],r['amount']) for r in fight['firstClearRewards']]==list(zip(rule['RewardItemIDs'],rule['RewardAmounts']))
        gains=Counter()
        for row in fight['grantedRewards']:
            gains[row['itemId']]+=row['amount']
        for key,total in gains.items():
            assert amount(b,key)-amount(a,key)==total
        print('clear',stage,attempt,dict(gains))
    if b['tower']['clearedId']>a['tower']['clearedId']:
        wins = b['tower']['victories']
        added = set(wins)-set(a['tower']['victories'])
        floor = a['tower']['currentId']
        assert floor in (10071,10145,10175) and added=={str(floor)} and b['tower']['clearedId']==floor
        assert len(set(wins.values()))==len(wins) and not b['tower']['pending']
        assert b['tower']['currentId']==floor+1 and b['tower']['won']
        reward = exported('TowerFloor')[str(floor)]
        for k,n in zip(reward['FirstItemIDs'],reward['FirstAmounts'],strict=True):
            assert amount(b,k)-amount(a,k)==n
        seal, = set(b['totems'])-set(a['totems'])
        assert b['totems'][seal]['receipt']==wins[str(floor)]
        if a['tower']['pending']:
            assert a['tower']['pending']['attemptId']==wins[str(floor)]
        if floor==10071:
            assert wins[str(floor)]=='tower:146'
        assert b['totems'][seal]['defId'] in {j for k in reward['DropItemIDs']
                                               for j in exported('TowerDrop')[str(k)]['DefIDs']}
        assert amount(a,70047)==amount(b,70047)
        print('tower',floor,wins[str(floor)],'seal',seal)
    for i in (62907,63811,63821):
        old=a['manor']['activeCounts'].get(str(i),0)
        new=b['manor']['activeCounts'].get(str(i),0)
        if old==new:
            continue
        assert b['manor']['gathered']-a['manor']['gathered']==new-old==1
        assert all(a['manor']['activeCounts'].get(str(other))==b['manor']['activeCounts'].get(str(other))
                   for other in (63011,62907,63811,63821,62908) if other!=i)
        novel=set(b['manor']['receipts'].values())-set(a['manor']['receipts'].values())
        delivery,=[receipt for receipt in novel if receipt.startswith('Delivery/')]
        item,n=map(int,delivery.split('/')[-2:])
        assert amount(b,item)-amount(a,item)==n
        print('gather',i,new,'total',b['manor']['gathered'],delivery)


def check_growth(path, delta, a, b):
    assert delta['parent']=='95462fefa8a1d55e974f419e0a42f3413543860d41c75125b92006265732de5b'
    assert path.parent.parent==BASE.parent/'MW056/growth'
    party = [slot['ownedHeroId'] for slot in a['deployment']['slots']]
    assert len(party)==len(set(party))==15 and party==delta['deployment']
    assert set(party)<={a['heroId'], *a['recruit']['heroes']}
    growth = exported('HeroGrowth')
    expected = {}
    for hero in party:
        key = str(hero)
        for attr, cap in [('level','MaxLevel'),('star','MaxStar')]:
            start = a['growth'][key][attr]
            end = growth[key][cap]
            if start!=end:
                assert start<end
                expected[f'village.growth.{key}.{attr}']={'before':start,'after':end}
                a['growth'][key][attr]=end
    assert a==b and expected==delta['delta']
    print('growth',checksum(path),len(party),'deployed',dict(Counter(k.split('.')[-1] for k in expected)))


def check_squad(run, path, delta, before, after):
    assert path.parent.parent==BASE.parent/'MW056/growth/squad'
    assert delta['parent']=='d38ab9958c51759249de24fb909151e69c8f3bebb7650d0baeb54c11d9878ee8'
    assert delta['sha256']==checksum(path)
    heroes = delta['heroes']
    assert len(set(heroes))==len(heroes)==15
    assert set(heroes)<={row['HeroID'] for row in exported('RecruitCallPool').values()}
    original = before['recruit']['heroes']
    extras = [i for i in heroes if i not in [before['heroId'],*original]]
    assert extras==delta['extra']
    expected = {'village.recruit.heroes':dict(before=original,after=original+extras)}
    before['recruit']['heroes']=original+extras
    growth, resources, professions = map(exported,('HeroGrowth','HeroResource','BlacksmithHero'))
    recipes, enhance, packs, libraries = map(exported,('BlacksmithRecipe','BlacksmithEnhance','BlacksmithAffixPack','BlacksmithAffixLib'))
    highest = max(row['Quality'] for row in growth.values())
    rank = lambda row:(row['Tier'],row['Quality'],row['Stars'])
    start=before['blacksmith']['nextId']
    next_id=start
    for hero in heroes:
        k=str(hero)
        definition=growth[k]
        assert definition['Quality']==highest and resources[k]['BattleReady'] and resources[k]['WorldReady']
        old=before['growth'].get(k)
        new=dict(star=definition['MaxStar'],level=definition['MaxLevel'],exp=old['exp'] if old else 0)
        if old!=new:
            expected['village.growth.'+k]=dict(before=old,after=new)
            before['growth'][k]=new
        for slot, name in enumerate(('armor','equipped','rings')):
            assert k not in before['blacksmith'][name]
            piece=after['blacksmith'][name][k]
            recipe=recipes[str(piece['recipeId'])]
            options=[r for r in recipes.values() if r['Slot']==slot and r['Trade'] in (999,professions[k]['Trade'])]
            assert recipe in options and rank(recipe)==max(map(rank,options))==(6,4,3)
            assert piece['level']==max(r['Level'] for r in enhance.values() if r['RecipeID']==recipe['ID'])==9
            assert piece['id']==next_id and not piece['locked']
            for affix, lib in zip(piece['affixes'],recipe['InitLib']+recipe['UpgradeLib'],strict=True):
                pack=packs[str(affix)]
                assert any(r['Lib']==lib and r['PackID']==pack['Pack'] and r['Weight']>0 for r in libraries.values())
            before['blacksmith'][name][k]=piece
            expected[f'village.blacksmith.{name}.{k}']=dict(before=None,after=piece)
            next_id+=1
    before['blacksmith']['nextId']=next_id
    expected['village.blacksmith.nextId']=dict(before=start,after=next_id)
    assert before==after and delta['delta']==expected
    rows=(run/'transactions.jsonl').read_bytes().splitlines()
    loaded,deployed=[snapshot(json.loads(line))[1] for line in rows[:2]]
    assert loaded['deployment']==after['deployment']
    assert {s['ownedHeroId'] for s in deployed['deployment']['slots']}==set(heroes)
    assert set(loaded['healthPoints'])-set(after['healthPoints'])==set(map(str,extras))
    for k,hp in after['healthPoints'].items():
        assert loaded['healthPoints'][k]==hp
    assert all(loaded['blacksmith'][key]==after['blacksmith'][key] for key in ('equipped','armor','rings','nextId','randomState'))
    assert all(loaded['growth'][str(k)]==after['growth'][str(k)] for k in heroes)
    clicks=[json.loads(row).get('result',{}) for row in (run/'actions.jsonl').read_bytes().splitlines()]
    assert [x['name'] for x in clicks if x.get('dispatched') and x.get('accepted')][:4]==['OpenClick','DeployClick','FastClick','CloseClick']
    print('squad',checksum(path),'quality',highest,'new heroes',len(extras),'gear',next_id-start,'fields',len(expected),'FastClick verified')


def check_run(run, prior, found):
    assert run.parent.name.startswith('MW056-') and 'Side' not in run.parent.name
    source=read(run/'source.json')
    path=Path(source['path'])
    assert path.is_relative_to(BASE.parent) and source['sha256']==checksum(path)
    if prior and source['sha256']!=prior:
        delta=read(path.with_name('delta.json'))
        if path.parent.parent==BASE.parent/'MW056/cold':
            case=run.parent.name
            assert case in ('MW056-R3A','MW056-R3B')
            prior_case='MW056-R2' if case=='MW056-R3A' else 'MW056-R3A'
            journal,=(BASE/prior_case).glob('*/transactions.jsonl')
            parent=Path(json.loads(journal.read_bytes().splitlines()[-1])['path'])
            assert delta['input']==prior and delta['output']==source['sha256']
            delta['parent']=delta['input']
        elif path.parent.parent==BASE.parent/'MW056/growth/squad':
            parent=BASE/'MW056-R1Max/20261217-105132-05fb41bf/checkpoints/00050.json'
        elif path.parent.parent==BASE.parent/'MW056/growth/samples':
            parent=BASE/'MW056-R1Squad/20261217-112236-f180c78b/checkpoints/00021.json'
            assert delta['input']==prior and delta['output']==source['sha256']
            delta['parent']=delta['input']
        else:
            parent=Path(delta['source'])
        assert delta['parent']==prior==checksum(parent)
        a,b=read(parent),read(path)
        key='home.homeentity.village'
        x,y=json.loads(a.pop(key)),json.loads(b.pop(key))
        if path.parent.parent==BASE.parent/'MW056/cold':
            current,target=(10072,10145) if case=='MW056-R3A' else (10146,10175)
            assert delta['delta']=={'tower.currentId':[current,target]} and delta['target']==target
            assert x['tower']['currentId']==current and not x['tower']['pending']
            assert x['tower']['clearedId']==current-1 and str(target) not in x['tower']['victories']
            x['tower']['currentId']=target
            print('cold currentId',current,target,prior,source['sha256'])
        elif path.parent.parent==BASE.parent/'MW056/growth':
            check_growth(path,delta,x,y)
        elif path.parent.parent==BASE.parent/'MW056/growth/squad':
            check_squad(run,path,delta,x,y)
        elif path.parent.parent==BASE.parent/'MW056/growth/samples':
            objectives={tasks[i]['FinishConditionValues']['Param1'] for i in order[78:]
                        if tasks[i]['FinishConditionType']['name']=='PassedBattleId'}
            stages=[j for row in originals('battlearea') if 4<=row['ID']<=6 for j in row['Boss'] if j<=106008]
            skip=[i for i in stages if i not in objectives and i not in x['passedStages']]
            assert len(objectives)==16 and len(skip)==37 and skip==delta['delta']['passedStages.added']
            x['passedStages']+=skip
            print('passedStages only',len(skip),'excluding',len(objectives),'objectives',source['sha256'])
        else:
            assert delta['sha256']==source['sha256']
            for item,d in delta['delta'].items():
                assert x['items'].get(item,0)==d['before'] and d['added']>0
                x['items'][item]=d['before']+d['added']
        assert x==y and a==b
    elif not prior:
        assert source['sha256']=='caa0e63ab090dc34386acbe8817dd87c454e0b9aa91810169b2fb5f1ba33c8a9'
    safety=read(run/'restoration.json')
    assert safety['exactNamespace'] and safety['exactTyped'] and not safety['backupActive']
    assert not safety['recordingPids'] and not safety['errors'] and not safety['editor']['isPaused']
    assert not safety['editor']['isPlaying'] and not safety['editor']['isPlayingOrWillChangePlaymode']
    assert read(run/'protection.json')['completeNamespaceCanonicalSha256']==safety['namespaceHash']
    actions=[json.loads(s).get('result',{}) for s in (run/'actions.jsonl').read_bytes().splitlines()]
    clicks=[x for x in actions if x.get('dispatched') and x.get('accepted')]
    claims=[x for x in clicks if x['name']=='ReceiveClick' and x['request'].get('task') in order[78:]]
    supplements=run/'supplements.jsonl'
    records=[json.loads(line) for line in supplements.read_bytes().splitlines()] if supplements.exists() else []
    prev=source['sha256']
    initial=read(path)
    data=json.loads(initial['task.taskcollectionentity.chapterid'])
    rows={row['id']:row for row in data['tasks']}
    old=(rows,json.loads(initial['home.homeentity.village']),dict(path=str(path),sha256=prev))
    for index,line in enumerate((run/'transactions.jsonl').read_bytes().splitlines()):
        tx=json.loads(line)
        assert Path(tx['path']).parent==run/'checkpoints' and tx['parent']==prev
        prev=tx['sha256']
        t,v=snapshot(tx)
        if index==0 and run.parent.name in ('MW056-R3A','MW056-R3B'):
            assert tx['label']=='loaded' and v['tower']['currentId']==target
            assert v['tower']['victories']==y['tower']['victories'] and v['tower']['clearedId']==current-1
        chapter=tx['chapter']
        assert 33<=chapter<=40
        assert set(t).intersection(order)=={i for n in range(27,chapter+1) for i in chapters[n]}
        assert not set(t).intersection(chapters[41])
        assert all(t[i]['status']==2 and i in v['receipts'] for i in order[:78])
        if old:
            ta,a,previous=old
            for extra in records[:]:
                if extra['input']!=previous['sha256'] or previous.get('label')!='before-sample-'+str(extra['target']):
                    continue
                records.remove(extra)
                raw=read(Path(previous['path']))
                path=run/('sample-'+str(extra['target']))/'preferences.json'
                assert checksum(path)==extra['output']
                delta=read(path.with_name('delta.json'))
                assert all(extra[k]==val for k,val in delta.items())
                changed=read(path)
                key='home.homeentity.village'
                old_v=json.loads(raw.pop(key))
                new_v=json.loads(changed.pop(key))
                target=extra['target']
                assert (old_v['tower']['currentId'],target) in [(10072,10145),(10146,10175)]
                assert delta['delta']=={'tower.currentId':[old_v['tower']['currentId'],target]}
                old_v['tower']['currentId']=target
                assert raw==changed and old_v==new_v and not new_v['tower']['pending']
                assert tx['label']=='loaded'
                if v['tower']['currentId']!=target:
                    assert run.parent.name=='MW056-R2' and target==10145 and v['tower']['currentId']==10072
                    print('cursor not retained after same-session login',v['tower']['currentId'])
                assert v['tower']['victories']==a['tower']['victories'] and v['tower']['clearedId']==a['tower']['clearedId']
                print('only tower.currentId',target,extra['input'],extra['output'])
            assert set(v['receipts'])>=set(a['receipts']) and all(t[i]==row for i,row in ta.items() if row['status']==2)
            changes(a,v)
            for i in set(v['receipts'])-set(a['receipts']):
                assert i in order[78:] and i not in found
                assert ta[i]['status']==1 and t[i]['status']==2
                assert ta[i]['progress']==t[i]['progress']==tasks[i]['FinishValue']<=observed(i,a)
                click,=[x for x in claims if x['request']['task']==i]
                assert click['top']=='UIChapterTask' and click['masks']==0 and click['request']['recorderPid']
                assert any(y['owner']=='UIChapterTaskRow' and y['identity']==i for y in click['owners'])
                assert any(y['phase']=='click' and y['accepted'] for y in click['events'])
                reward=[]
                for x in tasks[i]['Reward']:
                    k=x['Id']
                    assert amount(v,k)-amount(a,k)==x['Num']
                    reward.append(f"{k}={amount(a,k)}+{x['Num']}={amount(v,k)}")
                found[i]=[i,run.parent.name,run.name,Path(previous['path']).stem,Path(tx['path']).stem,
                          ta[i]['progress'],' '.join(reward),previous['sha256'],tx['sha256']]
        old=t,v,tx
    assert not records and set(order[78:]).intersection(v['receipts'])==set(found)
    print(run.parent.name,run.name,'accepted',len(clicks),'claims',len(found),'terminal',tx['label'],prev)
    return prev


if __name__=='__main__':
    label=sys.argv[1]
    assert label in ('R1','R2','R3','preflight')
    result={}
    last=None
    if label in ('R2','R3'):
        with (HERE/'R1-claims.csv').open(encoding='utf-8') as stream:
            rows=csv.reader(stream)
            next(rows)
            result={int(row[0]):row for row in rows}
        assert set(result)==set(order[78:129])
        last='d234ac8ec345130e3b41e4819b900aec65218a68d4f01524299e33845299495a'
        if label=='R3':
            last='dcace9403195d87eac15be2127e01e399041bdf87d9f1d750a84455612cba300'
    previous_ids=set(result)
    for folder in sys.argv[2:]:
        last=check_run(BASE/folder,last,result)
    assert last
    save(label+'-claims.csv',{i:row for i,row in result.items() if i not in previous_ids})
