"""Protected continuous chapter run. Default mode only checks inputs, never controls Unity."""
import argparse
from collections import Counter
import json
from pathlib import Path
import time

from play import Plunder, r, check, source
from late import balance, check_delivery, equip, require, wallet
from late_routes import purchases

cfg = r.config
chapters = {n: cfg('TaskChapter')[str(n)]['TaskIDs'] for n in range(28,34)}
order = [i for n in chapters for i in chapters[n]][11:]
tasks = cfg('Task')
assert len(order)==59 and order[-5:]==[63301,63302,63011,63012,62908]
assert not cfg('TaskChapter')['33']['NextChapterID']
recovery_chain=[
    ('Plunder-MainCheck/20261217-060310-11a47e92/checkpoints/00013.json','1745124f2130dc561dff7d8b178957d114027b7b4411b2da3a0220e72932022d'),
    ('Plunder-R1Main/20261217-061136-054e26c4/checkpoints/00006.json','2797ecb8a8903e1e00e8ce731331117b81d73adee759109d348f5806b7af00c5'),
    ('Plunder-R2Main/20261217-063753-d2e4f935/checkpoints/00034.json','5ccddf3a1ee728447bd9dcdeee9bc4a30ed6252d70c67c1c77de798e5f87b0e6')]
buyers=(125,127,129)
target_star=24
growth,stars,maps=[cfg(k) for k in ('HeroGrowth','HeroStar','HeroSkillMap')]


def star_row(hero,level):
    return stars[str(growth[str(hero)]['StarGroup']*1000+level)]


def skills(hero,level):
    return maps[str(hero*1000+level)]['Skills']


def star_inputs(parent,write):
    assert r.digest(parent)==recovery_chain[-1][1]
    task,v=r.roundtrip(r.read(parent))
    f=v['lastFight']
    assert f['stageId']==103007 and not f['won'] and v['fightReceipts'].count(f['attemptId'])==1
    assert r.current(task,62815)['status']==0 and v['manor']['auraLevel']==29
    assert not v['manor']['rewards'] and not v['hospital']['workId']
    assert not any(p['workers'] for p in v['manor']['points'])
    assert not any(p['attacker']==1 for y in v['manor']['rivals'] for p in y['points'])
    resources,abilities,actions,plays,effects=[cfg(k) for k in ('HeroResource','HeroAbility','FightSkill','FightPlay','FightSkillEffect')]
    need=Counter()
    for hero in buyers:
        key=str(hero)
        assert resources[key]['BattleReady'] and resources[key]['WorldReady']
        assert growth[key]['MaxStar']==target_star and v['healthPoints'][key]>0
        start=v['growth'][key]['star']
        for level in range(start,target_star+1):
            for skill in skills(hero,level):
                action=actions[str(skill)]
                assert (Path(__file__).resolve().parents[2]/'client'/abilities[str(skill)]['Icon']).is_file()
                assert not action['PlayID'] or str(action['PlayID']) in plays
                assert all(str(effect) in effects for effect in action['EffectIDs'])
            if level<target_star:
                assert f'{hero}:{level}' not in v['heroReceipts']
                need[growth[key]['ChipID']]+=star_row(hero,level)['CostValue']
        # Four 80% crossings during star progression plus two later gear tiers per owner.
        need[77101]+=6
    assert set(need)=={31125,31127,31129,77101}
    return item_copy(parent,r.BASE/'ManorPlunderCheer/assisted-stars/preferences.json',need,write)


def provision(write):
    check()
    raw = r.read(source)
    task, v = r.roundtrip(raw)
    assert len(r.roster.intersection({v['heroId'], *v['recruit']['heroes']})) >= 15
    assert v['settlementLevel']==8 and v['explore']['currentAreaId']==3
    assert v['tower']['clearedId']==10015 and not v['tower']['pending']
    assert v['manor']['auraLevel']==2
    print('Ready heroes and wallets',[(i,wallet(v,i)) for i in sorted({v['heroId'], *v['recruit']['heroes']})])
    need = Counter()
    # One more white item per slot, five green and five blue per slot, and orange armor.
    costs = cfg('BlacksmithCost').values()
    for quality, units in [(0,1),(1,5),(2,5),(4,1)]:
        for part in ([11] if quality == 4 else [1,11,21]):
            recipe = 310000 + quality*100 + part
            for row in costs:
                if row['RecipeID']==recipe:
                    need[row['ItemID']]+=row['Amount']*units
    # The mandatory orange encounter pays its own paper and two materials on manual claim.
    for reward in tasks['63002']['Rewards']:
        if reward['Id'] in need:
            need[reward['Id']]-=reward['Num']
    for level in range(v['manor']['auraLevel']+1,31):
        definition = cfg('ManorAura')[str(level)]
        for item,amount in zip(definition['NeedItemIDs'],definition['NeedAmounts'],strict=True):
            need[item]+=amount
    for row in cfg('HomeBuildingCost').values():
        shop, level = divmod(row['LevelID'],1000)
        if shop in (60002,60003,60016,60017,60018) and v['buildings'][str(shop)]<level<=(31 if shop in (60017,60018) else 9):
            need[row['ItemID']]+=row['Amount']
    need[70001]+=sum(cfg('HomeSettlement')[str(i)]['Cost'] for i in (9,10))
    return item_copy(source,r.BASE/'ManorPlunderCheer/assisted/preferences.json',need,write)


def item_copy(source,path,need,write):
    raw=r.read(source)
    task,v=r.roundtrip(raw)
    items = dict(v['items'])
    delta = {}
    for key,total in sorted(need.items()):
        before=balance(v,key)
        if before<total:
            delta[str(key)]=dict(before=before,added=total-before,after=total)
            items[str(key)]=total
    original=raw[r.vill]
    start=original.index('"items":{')+len('"items":')
    previous,end=json.JSONDecoder().raw_decode(original,start)
    assert previous==v['items']
    copy={**raw,r.vill:original[:start]+json.dumps(items,separators=(',',':'))+original[end:]}
    assert r.roundtrip(copy)==(task,{**v,'items':items})
    print('Only changed village.items',delta,flush=True)
    if write:
        path.parent.mkdir(parents=True,exist_ok=True)
        if not path.exists():
            r.publish(path,copy)
        assert r.read(path)==copy
        report=dict(source=str(source),parent=r.digest(source),sha256=r.digest(path),onlyChanged='village.items',delta=delta)
        index=path.with_name('delta.json')
        if not index.exists():
            r.publish(index,report)
        assert r.read(index)==report
        print(report['parent'],report['sha256'],flush=True)
    return path


class Mainline(Plunder):
    def press(self,owner,name='',identity=0,click=True,timeout=16):
        # Resolve the current VM, top raycast and event within one frame. Never retry a mutation.
        if identity and owner in ('UIBlacksmithEntry','UIBlacksmithHero','UIDealItem','UIForgeStock'):
            return self.pointer(name,owner=owner,identity=identity,click=click,timeout=timeout,scroll=True)
        return super().press(owner,name,identity,click,timeout)

    def strengthen(self,hero):
        key=str(hero)
        chip=growth[key]['ChipID']
        start=self.previous[1]['growth'][key]['star']
        if start==target_star:
            return
        def click(name,**options):
            return self.pointer(name,owner='UIHero',**options)
        with self.video(f'hero-{hero}-open'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=402)
            trade=cfg('BlacksmithHero')[key]['Trade']
            click(f'Filter{trade+1}Click')
            time.sleep(.5)
            self.pointer('SelectClick',owner='UIHeroCard',identity=hero,scroll=True)
            click('BackClick',click=False)
            self.picture(f'hero-{hero}-before')
        for first in range(start,target_star,6):
            stop=min(first+6,target_star)
            with self.video(f'hero-{hero}-to-{stop}'):
                for old in range(first,stop):
                    before=self.previous[1]
                    cost=star_row(hero,old)['CostValue']
                    assert before['growth'][key]['star']==old and balance(before,chip)>=cost>0
                    click('UpgradeClick')
                    if skills(hero,old)!=skills(hero,old+1):
                        click('ConfirmClick')
                    click('ResultClick',click=False)
                    _,after=self.mark(f'star-{hero}-{old+1}')
                    assert after['growth'][key]['star']==old+1
                    assert balance(before,chip)-balance(after,chip)==cost
                    receipt=dict(star=old+1,dedicated=cost,general=0)
                    assert after['heroReceipts']=={**before['heroReceipts'],f'{hero}:{old}':receipt}
                    time.sleep(.95)
                    if old+1==stop:
                        self.picture(f'hero-{hero}-{stop}')
                    click('ResultClick')
        with self.video(f'hero-{hero}-close'):
            click('BackClick')
            click('CloseClick')
            self.home()

    def recover_stars(self):
        task,before=self.previous
        assert r.current(task,62815)['status']==0 and self.progress()['tracked']==62815
        assert not self.route()['active'] and not r.paid(before)
        defeat=before['lastFight']
        assert defeat['stageId']==103007 and not defeat['won'] and before['manor']['auraLevel']==29
        thresholds={}
        for hero in buyers:
            attrs=next(m['attributes'] for lane in defeat['formation'] for m in lane['members']
                       if m['ownedHeroId']==hero)
            # Invert the original star multiplier for unchanged white gear and level-one base.
            divisor=10000+star_row(hero,attrs['star'])['Health']
            total=attrs['baseHealth']+attrs['equipmentHealth']
            raw=(total*10000+divisor-1)//divisor
            assert raw*divisor//10000==total
            thresholds[str(hero)]=raw*(10000+star_row(hero,target_star)['Health'])//10000*80//100
            self.strengthen(hero)
        def treated():
            state=self.progress(True)['save']
            for key,limit in thresholds.items():
                visit=state['hospital']['visits'].get(key)
                if state['healthPoints'][key]<=limit or not visit or visit['phase']!=5:
                    time.sleep(.75)
                    return False
                assert visit['visitId'] in state['hospital']['treatmentReceipts']
            return True
        with self.video('hospital-after-stars'):
            try:
                self.wait(treated,'real hospital payments and recovery above 80 percent',150)
            except RuntimeError as error:
                if not str(error).startswith('Timed out: real hospital'):
                    raise
                print('Hospital target not reached. Retaining actual HP and checking deployment eligibility.')
            task,after=self.mark('lake-party-ready')
            self.note('actual-healing',{k:after['hospital']['visits'].get(k) for k in thresholds})
            assert r.current(task,62815)['status']==0 and after['lastFight']==defeat
            for name in ('fightReceipts','passedStages','receipts'):
                assert before[name]==after[name]
            for key,limit in thresholds.items():
                assert after['growth'][key]['star']==target_star and after['healthPoints'][key]>0

    def progress_task(self,i):
        row=tasks[str(i)]
        if row['SourceConditionType']==72:
            if row['Param3']==-1:
                self.orange_armor(i)
            else:
                self.gear(i)
        elif row['Param1'] in cfg('ExploreArea')['3']['BossIDs']:
            return super().progress_task(i)
        elif i in (62901,63001,63101,63201):
            with self.segment('area-level'):
                before=self.money()
                self.jump(i)
                self.hit('Main/MainPage/ExploreBtn')
                self.hit('Level/ExploreMapPage/ExploreLevelBtn')
                self.hit('Level/ExploreUpgradeLevelPage/UpgradeBtn')
                self.form('UIExploreLevelTips','CloseClick',True)
                self.form('UIExploreLevel','CloseClick')
                self.pointer('CloseClick',owner='UIBattleEntry')
                self.home()
                assert balance(before,83005)-balance(self.money(),83005)==1
        elif row['Param1'] in (60002,60016,60003):
            shop=row['Param1']
            with self.segment('shop-'+str(shop)):
                before=self.money()
                self.jump(i)
                self.wait(lambda:self.shown('UIBlacksmith'),'guided equipment store',60)
                self.pointer('Forge/EquipmentShopPage/panel/upgradeBtn',owner='UIBlacksmith')
                self.shop_result(shop,row['FinishValue'],before)
        elif i in (63005,63202):
            with self.segment('settlement'):
                self.jump(i)
                self.hit('Main/MainPage/LeaderCom')
                self.hit('Main/GuildMainPage/UpgradeBtn')
                self.button('ResultCloseClick')
                if self.shown('UIHomeSettlement'):
                    self.form('UIHomeSettlement','CloseClick')
                self.home()
        elif i in (63006,63203):
            self.redeploy()
            assert len(self.previous[1]['deployment']['slots'])>=row['FinishValue']
        elif i in (63214,63215):
            self.upgrade_facility(row)
        else:
            self.special(i,row)
        self.mark('progress-'+str(i))
        return True

    def orange_event(self):
        rule=cfg('ExploreSearch')['1']
        ticket,cost=rule['TicketID'],rule['Cost']
        definition=cfg('ExploreRandomEvent')['12']
        assert (definition['AreaID'],definition['Quality'],definition['BattleID'])==(3,4,203005)
        searches=0
        while True:
            before=self.money()
            assert before['explore']['currentAreaId']==3
            events=before['explore']['randomEvents']
            identity=next((k for k,e in events.items() if e['areaId']==3 and e['defId']==12 and not e['status']),None)
            if identity is not None:
                break
            require(searches<100,'Lake search limit reached')
            searches+=1
            require(balance(before,ticket)>=cost,'No ticket for another lake search')
            with self.segment('lake-search'):
                self.button('MapClick')
                self.button('MapMotion_SearchBtn')
                self.button('SearchBtn')
                old=purchases(before)
                self.wait(lambda:len(purchases(self.money()))>len(old),'paid lake discovery',20)
                _,after=self.mark('lake-search')
                new=purchases(after)
                assert old.keys()<=new.keys()
                request,=new.keys()-old.keys()
                receipt=new[request]
                assert (receipt['areaId'],receipt['ticketId'],receipt['amount'])==(3,ticket,cost)
                assert balance(before,ticket)-balance(after,ticket)==cost
                assert receipt['discoveries'] and all(e['areaId']==3 for e in receipt['discoveries'])
                self.note('lake-search-receipt',receipt)
                self.button('CloseBtn')
                self.pointer('CloseClick',owner='UIBattleEntry')
                self.home()
        self.redeploy()
        self.horn()
        label=f'{self.sequence:04}-orange'
        event,report,terminal=self.battle(label,identity)
        assert event==identity and report['attemptId'] not in before['fightReceipts']
        assert terminal['fightReceipts'].count(report['attemptId'])==1
        self.mark('paid-orange')
        with self.segment('orange-return'):
            keys=[k for k,v in terminal['tax']['entries'].items()
                  if v['attemptId']==report['attemptId'] and (v['tax'] or v['materials'])]
            def returned():
                state=self.money()
                return state if all(state['tax']['entries'][k]['submitted'] for k in keys) else None
            delivered=self.wait(returned,'real hero returns to tax point',200)
            self.note('delivery-ledger',check_delivery(terminal,delivered))
            if delivered['tax']['balance']:
                if not self.ready('TaxClick'):
                    self.walk_to(60020)
                self.button('TaxClick')
                self.collect_income()
            if report['won']:
                before=self.money()
                self.event(label+'-reward',event)
                self.wait(lambda:self.money()['explore']['randomEvents'][event]['status']==3,'event receipt',25)
                after=self.money()
                for item,amount in zip(definition['RewardItemIDs'],definition['RewardAmounts'],strict=True):
                    assert balance(after,item)-balance(before,item)==amount
                self.button('CloseClick')
            self.home()
        self.mark('orange-returned')
        require(report['won'],'Lost 203005')

    def orange_armor(self,i):
        assert i==63003
        state=self.money()
        recipe=cfg('BlacksmithRecipe')['310411']
        store=recipe['BuildingID']
        hero=next(h for h in sorted(({state['heroId'],*state['recruit']['heroes']}) & r.roster)
                  if state['healthPoints'].get(str(h),1)>0 and wallet(state,h)>=recipe['Price'])
        self.equipment_open=True
        try:
            with self.segment('orange-armor'):
                self.open_store(store)
                piece=equip.produce(self,recipe['ID'])
                self.sell(piece,hero,recipe)
                self.collect_store(store)
        finally:
            self.equipment_open=False
        _,end=self.mark('worn-orange')
        assert end['blacksmith']['armor'][str(hero)]['id']==piece['id']

    def guided_land(self,i):
        self.jump(i)
        self.pointer('Main/MainPage/WorldBtn',owner='UIHomeEntry',identity=406)
        self.wait(lambda:self.view()['open'],'manor',15)
        time.sleep(1.4)

    def finger(self,node,**options):
        action=cfg('TaskGuide')[str(node)]['ActionExpression']
        assert action.startswith('GuideFinger("')
        self.pointer(action.split('"')[1],**options)

    def bless_to(self,previous,target,guided=False):
        start=previous['manor']['auraLevel']+1
        assert start<=target<=tasks['63302']['FinishValue']
        for level in range(start,target+1):
            definition=cfg('ManorAura')[str(level)]
            costs=list(zip(definition['NeedItemIDs'],definition['NeedAmounts'],strict=True))
            require(all(balance(previous,key)>=amount for key,amount in costs),'Missing aura materials')
            if guided and level==start:
                self.finger(1061005)
            else:
                self.ui('BlessClick')
            time.sleep(1.2)
            _,after=self.mark('aura-'+str(level))
            assert after['manor']['auraLevel']==level
            for key,amount in costs:
                assert balance(previous,key)-balance(after,key)==amount
            previous=after
        self.picture('aura-'+str(target))
        self.dismiss(8)
        self.leave()

    def recover_lake(self):
        task,before=self.previous
        defeat=before['lastFight']
        assert task['chapterId']==28 and r.current(task,62815)['status']==0
        assert not defeat['won'] and defeat['stageId']==103007 and not r.paid(before)
        assert before['fightReceipts'].count(defeat['attemptId'])==1
        assert 103006 in before['passedStages'] and 103007 not in before['passedStages']
        assert self.progress()['tracked']==62815 and not self.route()['active']
        target=tasks['63302']['FinishValue']-1
        if before['manor']['auraLevel']<target:
            with self.video('recover-lake-7'):
                self.open_land()
                self.ui('AuraClick')
                time.sleep(.9)
                self.bless_to(before,target)
        self.home()
        task,after=self.mark('recovered-home')
        assert after['manor']['auraLevel']==29 and r.current(task,62815)['status']==0
        assert after['fightReceipts']==before['fightReceipts'] and after['passedStages']==before['passedStages']
        assert after['receipts']==before['receipts'] and after['lastFight']==defeat
        # Mystic.lake opens deployment and uses FastClick immediately before each real attempt.

    def special(self,i,row):
        if i==63002:
            self.orange_event()
        elif i==63213:
            before=self.money()
            assert 103030 in before['passedStages']
            with self.segment('area-4'):
                self.jump(i)
                for key in ('Main/MainPage/ExploreBtn','Level/ExploreMapPage/SwitchMapBtn','Level/ExploreBigMapPage/4'):
                    self.hit(key)
                self.wait(lambda:r.current(self.progress(),i)['status']=='Completed','selected area 4',45)
                self.picture('area-4')
                self.pointer('CloseClick',owner='UIBattleEntry')
                self.home()
            after=self.money()['explore']
            assert after['currentAreaId']==4
            assert after['areaSelections']['4']==before['explore']['areaSelections'].get('4',0)+1
        elif i==63301:
            with self.video('talk-3051'):
                self.jump(i)
                self.wait(lambda:self.shown('UIRecruit'),'brother dialogue',60)
                lines=r.read(Path(__file__).resolve().parents[2]/'research/config-study/tables/tbconversation.json')
                expected=next(x['Content'] for x in lines if x['ID']==3051001)
                self.wait(lambda:any(x['text']==expected for x in self.progress()['texts']),'full line 3051001',25)
                self.picture('brother-3051')
                self.pointer('ContinueClick',owner='UIRecruit')
                self.home()
                self.wait(lambda:r.current(self.progress(),i)['status']=='Completed','talk committed',12)
                assert self.money()['recruit']['completed'].count(i)==1
        elif i==63302:
            with self.video('aura-30'):
                self.guided_land(i)
                self.finger(1061004)
                time.sleep(.9)
                self.bless_to(self.money(),row['FinishValue'],guided=True)
        elif i==63011:
            with self.video('gather-33'):
                self.guided_land(i)
                _,before=self.mark('before-gather')
                assert before['manor']['activeCounts'].get(str(i),0)==0
                point=min((p for p in before['manor']['points'] if not p['workers'] and not p.get('attacker')),
                          key=lambda p:p['position']/cfg('ManorResource')[str(p['defId'])]['SpeedWeight'])
                self.slot('locations',point['index'])
                self.ui('DefendClick')
                self.ui('QuickClick')
                self.ui('DispatchClick')
                task,sent=self.mark('sent')
                target=r.at(sent['manor'],point['index'])
                assert target['workers'] and r.current(task,i)['status']==0
                assert r.count(sent['manor'])==r.count(before['manor'])
                self.delivery(sent,target)
                assert self.previous[1]['manor']['activeCounts'][str(i)]==1
                self.leave()
        elif i==63012:
            before=self.money()
            while before['tower']['clearedId']<row['Param1']:
                stop=min(row['Param1'],before['tower']['clearedId']+5)
                with self.video('tower-to-'+str(stop)):
                    require(self._tower(before,i,dict(row,Param1=stop)),'Tower defeat')
                before=self.money()
                assert before['tower']['clearedId']==stop
        elif i==62908:
            self.first_raid(i)
        else:
            raise AssertionError(('unexpected active condition',i,row['SourceConditionType']))

    def delivery(self,previous,point):
        expected=r.count(previous['manor'])+1
        timeout=(point['endTime']-point['startTime'])/1000+20
        self.wait(lambda:r.count(self.money()['manor'])>=expected,'63011 actual delivery',timeout)
        self.wait(lambda:self.view()['pages'][12],'delivery popup',12)
        time.sleep(.65)
        self.picture('grant-63011')
        task,paid=self.mark('delivered-63011')
        land=paid['manor']
        assert r.current(task,63011)['status']==1 and land['activeCounts']['63011']==1
        assert r.count(land)==expected and not any(p['id']==point['id'] for p in land['points'])
        assert not any(set(p['workers']) & set(point['workers']) for p in land['points'])
        prefix=f"Delivery/{point['id']}/{point['endTime']}/"
        receipt,=(x for x in land['receipts'].values() if x.startswith(prefix))
        item,amount=map(int,receipt.split('/')[-2:])
        definition=cfg('ManorResource')[str(point['defId'])]
        index=definition['DropItemIDs'].index(item)
        assert definition['DropMins'][index]<=amount<=definition['DropMaxs'][index]
        assert balance(paid,item)-balance(previous,item)==amount
        self.action(14)
        self.wait(lambda:not self.view()['pages'][12],'dismissed reward',5)
        _,after=self.mark('acknowledged-63011')
        assert not after['manor']['rewards'] and r.count(after['manor'])==expected
        assert balance(after,item)==balance(paid,item)

    def first_raid(self,i):
        with self.video('guided-raid'):
            self.guided_land(i)
            self.finger(9014004)
            _,before=self.mark('neighbors')
            uid=before['manor']['neighborIds'][0]
            self.finger(9014005,owner='UIManorRival',identity=uid)
            time.sleep(.8)
            land=self.money()['manor']
            points=next(y['points'] for y in land['rivals'] if y['uid']==uid)
            guided=next((q for q in points if q['index']==3),None)
            if guided:
                self.finger(9014006)
                self.picture('guided-resource')
            else:
                self.note('missing-guided-resource',points)
                self.wait(lambda:not self.progress()['masks'],'missing point guide released',20)
            for cycle in range(3):
                land=self.money()['manor']
                points=next(y['points'] for y in land['rivals'] if y['uid']==uid)
                free=[p for p in points if not p['attacker']]
                available=[p for p in free if p['protectUntil']<=land['now']]
                require(len(free)>cfg('ManorGlobal')['1']['ResProtect'] and available,'No unprotected point')
                target=next((p for p in available if guided and p['id']==guided['id']),None)
                if not target:
                    if guided and self.view()['pages'][1]:
                        self.note('occupied-guided-resource',guided)
                        self.dismiss(1)
                    target=max(available,key=lambda p:(cfg('ManorResource')[str(p['defId'])]['MaxWorkerCount'],p['position']))
                    self.slot('locations',target['index'])
                if self.raid_attempt(i,uid,target,cycle):
                    break
                guided=None
            else:
                raise RuntimeError('Three real raids lost')
            self.ui('LeaveClick')
            time.sleep(.6)
            self.leave()

    def raid_attempt(self,i,uid,target,cycle):
        assert self.media.active
        self.tap(3)
        self.ui('QuickClick')
        self.picture(f'raid-preview-{cycle}')
        task,preview=self.mark('raid-preview')
        assert r.current(task,i)['status']==0
        assert not any(q['attacker']==1 for y in preview['manor']['rivals'] for q in y['points'])
        self.ui('DispatchClick')
        task,sent=self.mark('raid-started')
        job,=(q for y in sent['manor']['rivals'] for q in y['points'] if q['attacker']==1)
        assert job['owner']==uid and job['id']==target['id'] and job['workers']
        assert r.current(task,i)['status']==0 and sent['manor']['activeCounts'].get(str(i),0)==0
        self.picture(f'raid-started-{cycle}')
        def active(v):
            return next((q for y in v['manor']['rivals'] if y['uid']==uid for q in y['points']
                         if q['id']==target['id'] and q['attacker']==1),None)
        if job['speed']>=0 or job['endTime']-job['startTime']>120000:
            self.slot('locations',job['index'])
            self.tap(4)
            _,updated=self.mark('raid-invitation')
            job=active(updated)
            if job and self.view()['pages'][1]:
                self.dismiss(1)
            if job and not job['endTime']:
                # A tie has no deadline. Use an actual boost through the worker panel.
                rule=cfg('ManorPlunder')['1']
                card=rule['PowerCard']
                self.slot('locations',job['index'])
                self.tap(3)
                self.tap(10)
                self.tap(18)
                if not balance(updated,card):
                    require(balance(updated,rule['DiamondId'])>=rule['PowerPrice'],'Insufficient diamonds')
                    self.tap(14)
                    _,bought=self.mark('raid-card-bought')
                    assert balance(bought,card)==1
                    assert balance(updated,rule['DiamondId'])-balance(bought,rule['DiamondId'])==rule['PowerPrice']
                    self.tap(18)
                self.ui('DispatchClick')
                _,boosted=self.mark('raid-card-used')
                job=active(boosted)
                assert not job or job['cards']==1
        def settled():
            land=self.progress(True)['save']['manor']
            return next((x for x in land['results'] if x['resourceId']==target['id']
                         and x['owner']==uid and x['attacker']==1),None)
        require(not job or job['endTime']>job['startTime'],'Raid still tied with no deadline')
        timeout=(job['endTime']-job['startTime'])/1000+30 if job else 30
        result=self.wait(settled,'local raid result',timeout)
        task,paid=self.mark('raid-result')
        prefix=f"ContestResult/{target['id']}/{result['time']}/{uid}/1/{result['winner']}/"
        assert sum(x.startswith(prefix) for x in paid['manor']['receipts'].values())==1
        self.note('raid-result',result)
        self.picture(f'raid-result-{cycle}')
        if result['winner']!=1:
            assert result['winner']==uid and r.current(task,i)['status']==0
            assert not paid['manor']['activeCounts'].get(str(i),0)
            assert balance(paid,result['itemId'])==balance(sent,result['itemId'])
            return False
        assert r.current(task,i)['status']==1 and paid['manor']['activeCounts'][str(i)]==1
        item=result['itemId']
        assert balance(paid,item)-balance(sent,item)==result['amount']
        self.wait(lambda:self.view()['pages'][12],'raid reward',12)
        self.action(14)
        self.wait(lambda:not self.view()['pages'][12],'raid reward dismissed',5)
        return True

    def representative(self):
        self.arguments.deadline=time.monotonic()+self.budget
        self.misses=0
        self.row_samples={}
        self.original=self.previous[1]
        try:
            self.run_chapters()
        except BaseException:
            try:
                self.picture('stopped')
                self.inspect('stop-state')
            except Exception as error:
                print('Stop observation unavailable',repr(error),flush=True)
            raise

    def run_chapters(self):
        self.enter(self.arguments.source)
        if self.arguments.case.endswith('LossMain'):
            before=self.original
            def inventory(v):
                return next(y for y in v['manor']['rivals'] if y['uid']==93)['inventory'].get('83041',0)
            def verify(v):
                land=v['manor']
                result,=[x for x in land['results'] if x['resourceId']==78]
                assert (result['owner'],result['attacker'],result['winner'],result['helpTarget'])==(67,93,93,67)
                assert result['time']==1797499211742 and result['itemId']==83041 and result['amount']==26
                assert inventory(v)-inventory(before)==26
                assert balance(v,83041)==balance(before,83041) and not land['rewards']
                assert not land['activeCounts'].get('64224',0) and not land['activeCounts'].get('62908',0)
                assert not any(q['id']==78 or q['workers'] for y in land['rivals'] for q in y['points'])
                prefix='ContestResult/78/1797499211742/67/93/93/'
                assert sum(value.startswith(prefix) for value in land['receipts'].values())==1
                print('verified lost aid',result,flush=True)
                return result
            with self.video('loss-ledger'):
                self.open_land()
                _,v=self.mark('offline-loss')
                outcome=verify(v)
                self.tap(19)
                time.sleep(.6)
                self.picture('aid-history')
                self.tap(20)
                self.leave()
            self.restart()
            _,again=self.mark('loss-reloaded')
            assert verify(again)==outcome
            return
        if self.arguments.case.endswith('AidMain'):
            with self.video('upgrade-for-offers'):
                self.open_land()
                self.action(2)
                for level in range(2,8):
                    self.action(8)
                    time.sleep(.65)
                    _,v=self.mark('upgrade-'+str(level))
                    assert v['manor']['level']==level+1
                self.dismiss(6)
                self.tap(0)
                self.tap(2)
                _,updated=self.mark('new-neighbors')
                assert updated['manor']['searchAt']>v['manor']['searchAt']
                self.tap(1)
                self.leave()
            self.support()
            return
        if self.arguments.case.startswith('Plunder-GatherCheck'):
            with self.video('gather-latency'):
                self.pointer('OpenClick',owner='UIHomeEntry',identity=401)
                self.pointer('StageClick',owner='UIBattleEntry')
                self.pointer('SelectClick',owner='UIBattleStage',identity=103015,scroll=True)
                result=self.pointer('GatherClick',owner='UIBattleEntry')
                print('gather latency',result['workMs'],flush=True)
                state=self.wait(lambda:s if (b:=(s:=self.route()).get('departure'))
                    and b['interactable'] and b['hitOwnsCenter'] else None,'gather readiness',120)
                assert state['stageId']==103015
                self.picture('gather-ready')
            return
        if self.recover_r1:
            self.recover_lake()
        if self.recover_r2:
            self.recover_stars()
        for index in range(260):
            state=self.inspect('tracking-'+str(index))
            i=state['tracked']
            if not i:
                break
            assert i in order
            if state['status']=='Completed':
                self.collect(i)
                if i==self.until and self.until!=62908:
                    return
            else:
                before=r.current(self.previous[0],i)['progress']
                stages=len(self.previous[1]['passedStages'])
                assert self.progress_task(i),('battle defeat',i)
                t,v=self.previous
                assert r.current(t,i)['progress']>before or len(v['passedStages'])>stages,('no progress',i)
        assert all(r.current(self.previous[0],i)['status']==2 for i in order)
        self.restart()
        t,v=self.mark('33-5-restored')
        assert all(r.current(t,i)['status']==2 and v['receipts'].count(i)==1 for i in order)
        assert not self.progress()['tracked']


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--case',default='Plunder-Main')
    parser.add_argument('--execute',metavar='OBSERVER')
    parser.add_argument('--until',type=int,choices=order,default=62908)
    parser.add_argument('--seconds',type=int,default=14400)
    parser.add_argument('--resume',type=Path,action='append',default=[])
    options=parser.parse_args()
    path=provision(bool(options.execute))
    if options.execute or options.resume:
        Mainline.recover_r1=False
        Mainline.recover_r2=False
        for index,selected in enumerate(options.resume):
            selected=selected.resolve()
            assert selected.is_relative_to(r.ROOT) and selected.parent.parent.parent.name.startswith('Plunder-')
            if selected.parent.parent.parent.name=='Plunder-R5AidMain':
                assert index==5 and options.case.endswith('LossMain')
                assert r.digest(path)=='ac40f7d75032e516953e43daf39c378f28f4f8eeea046b1b8ddb9ae54ba3d086'
                path=item_copy(path,r.BASE/'ManorPlunderCheer/assisted-aid/preferences.json',{83031:2340},False)
                assert r.digest(path)=='56028fb57197e0d1eca2fe8798e089c63dc339c18b6eb26357e57aac7713bba0'
                assert r.digest(selected)=='743bccc5487346b3dd9fe416e0952e5fd067f2f3aa6feb2899e9f35943f6051f'
                job,=[p for y in r.roundtrip(r.read(selected))[1]['manor']['rivals'] for p in y['points'] if p['workers']]
                assert job['id']==78 and job['workers']==[1] and job['helpTarget']==67
                assert job['endTime']<time.time()*1000 and job['speed']<0
            if selected.parent.parent.parent.name=='Plunder-R5Main':
                assert index==5 and options.case.endswith('ForgeMain') and options.until==63211
                assert r.digest(selected)=='fb325b4f6ad5b27b272ef7ff507ba679b7fba28e61d0efa6a3b4742c52978000'
            assert selected in r.links(selected.parent.parent,path)
            path=selected
            if selected.parent.parent.parent.name=='Plunder-R1Main':
                assert selected.name=='00006.json'
                assert r.digest(path)=='2797ecb8a8903e1e00e8ce731331117b81d73adee759109d348f5806b7af00c5'
                Mainline.recover_r1=True
            t,v=r.roundtrip(r.read(path))
            assert not r.paid(v) and not v['tower']['pending'] and not v['arena']['pending']
            assert not v['campaign']['pending'] and not v['mysticRealm']['run']['pending']
            assert not any(v['recruit'][k] for k in ('pendingHorn','pendingRewards','pendingCall','pendingCallReceipt'))
            if selected.parent.parent.parent.name=='Plunder-R2Main':
                assert index==len(recovery_chain)-1
                for actual,(relative,digest) in zip(options.resume[:index+1],recovery_chain,strict=True):
                    assert actual.resolve()==r.ROOT/relative and r.digest(actual)==digest
                path=star_inputs(selected,bool(options.execute))
                Mainline.recover_r2=True
            if selected.parent.parent.parent.name=='Plunder-R4Main':
                assert index==4 and selected.name=='00020.json'
                assert r.digest(selected)=='ac40f7d75032e516953e43daf39c378f28f4f8eeea046b1b8ddb9ae54ba3d086'
                assert r.current(t,63017)['status']==0 and len(v['receipts'])==227
                assert v['lastFight']['stageId']==103014 and not v['manor']['rewards']
            if selected.parent.parent.parent.name=='Plunder-R3Main':
                assert index==len(recovery_chain) and selected.name=='00224.json'
                assert r.digest(selected)=='5102fcff619f4a80be079e078da55c80e0a72aa5dfc2ed0167589f6edefa0366'
                assert r.current(t,63014)['progress']==4 and r.current(t,63014)['status']==0
                assert v['blacksmith']['equipped']['132']['id']==102 and not v['blacksmith']['listings']
                assert 103014 in v['passedStages'] and len(v['receipts'])==224
                assert not v['manor']['rewards'] and not any(p['workers'] for p in v['manor']['points'])
                assert not any(p['workers'] for y in v['manor']['rivals'] for p in y['points'])
        if Mainline.recover_r1:
            Mainline.recover_r1=v['lastFight']['stageId']==103007 and not v['lastFight']['won'] and v['manor']['auraLevel']<29
        if Mainline.recover_r2:
            Mainline.recover_r2=v['lastFight']['stageId']==103007 and not v['lastFight']['won']
    if options.case.endswith('AidMain'):
        assert path.name=='00020.json' and path.parent.parent.parent.name=='Plunder-R4Main'
        need=Counter()
        for level in range(2,8):
            row=cfg('ManorLevel')[str(level)]
            for item,cost in zip(row['NeedItemIDs'],row['NeedAmounts'],strict=True):
                need[item]+=cost
            need[row['NeedItem2ID']]+=row['NeedAmount2']
        path=item_copy(path,r.BASE/'ManorPlunderCheer/assisted-aid/preferences.json',need,bool(options.execute))
    if options.execute:
        assert options.case.startswith('Plunder-') and options.case.replace('-','').isalnum()
        assert not (r.ROOT/options.case).exists()
        assert 0<options.seconds<=21600
        Mainline.budget=options.seconds
        Mainline.until=options.until
        r.execute(Mainline,options.case,options.execute,path,r.digest(path))
