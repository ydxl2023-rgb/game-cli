"""MW-056 continuation actions, using the existing protected Plunder/Continuous UI hooks."""
import time
import json
from collections import Counter
from play import r
from late import balance


class ChapterActions:
    def independent(self):
        # This lineage may only feed another isolated review. Never claim or count these tasks in the run.
        start,v = self.previous
        if self.branch in ('layouts','all'):
            self.geometry()
        if self.branch in ('gather','all'):
            active = [x['id'] for x in start['tasks'] if x['status']==0 and x['id'] in (62907,63811,63821)]
            if active:
                i, = active
                self.harvest(i,r.config('Task')[str(i)]['FinishValue'])
                self.restart()
                assert r.current(self.previous[0],i)['status']==1
            else:
                self.note('no-active-gather','No dispatch before activation or repeated dispatch after completion')
        if self.branch in ('tower','all'):
            for target in sorted({min(10145,10000+self.tower_limit),10000+self.tower_limit}):
                if self.previous[1]['tower']['clearedId']<target:
                    self.tower_run(None,target)
        _,after = self.mark('independent-end')
        assert v['receipts']==after['receipts'] and v['passedStages']==after['passedStages']

    def geometry(self):
        with self.video('chapter-layouts',True):
            try:
                for height,safe in ((1920,False),(2160,False),(2340,False),(2400,False),(2400,True)):
                    name = str(height)+('-safe' if safe else '')
                    self.call('MiniwowHomeProbe','SetResolution',1080,height)
                    self.wait(lambda:r.page(self)['height']==height,'resolution',15)
                    self.pointer('TaskChapterPlate')
                    r.ready(self,'chapter',lambda p:p['chapter'])
                    self.note('insets-'+name,json.loads(self.call('EquipmentReviewObserver','ApplySafeArea',safe)))
                    time.sleep(.65)
                    view = self.note('geometry-'+name,r.page(self))
                    assert (view['width'],view['height'])==(1080,height)
                    self.picture('chapter-'+name)
                    if height in (1920,2400):
                        self.note('scroll-'+name,self.call('Chapter076Observer','Scroll','Chapters',-3))
                        time.sleep(.6)
                        self.note('scrolled-'+name,r.page(self))
                    self.pointer('BackClick',owner='UIChapterTask')
                    self.wait(lambda:self.progress()['input'],'home input',15)
                    if height in (1920,2400):
                        self.pointer('OpenClick',owner='UIHomeEntry',identity=401)
                        self.pointer('StageClick',owner='UIBattleEntry')
                        self.pointer('StageBackClick',owner='UIBattleEntry',click=False)
                        self.picture('map-'+name)
                        self.pointer('StageBackClick',owner='UIBattleEntry')
                        self.pointer('CloseClick',owner='UIBattleEntry')
                        self.wait(lambda:self.progress()['input'],'map closed',15)
                        self.pointer('OpenClick',owner='UIHomeEntry',identity=404)
                        self.pointer('TowerEnter',owner='UIArena')
                        self.pointer('Challenge',owner='UITower',click=False)
                        self.picture('tower-'+name)
                        self.pointer('Exit',owner='UITower')
                        self.wait(lambda:self.progress()['input'],'tower closed',15)
            finally:
                self.call('EquipmentReviewObserver','ApplySafeArea',False)
                self.call('MiniwowHomeProbe','SetResolution',1080,1920)
                self.wait(lambda:r.page(self)['height']==1920,'original resolution',15)
        self.home()
        self.mark('layouts')

    def advance(self,i,kind,key,target):
        from route056 import levels, areas, tables
        before = self.previous[1]
        if kind=='PassedBattleId':
            self.first_clear(i,key)
            return
        if kind=='ClearDesignatedDungeonChapter':
            self.tower_run(i,key)
            return
        if kind=='ManorGatherResourceTimes':
            self.harvest(i,target)
            return
        with self.video(f'{i}-{kind}'):
            if kind=='GuildLevelTo':
                village = r.config('HomeSettlement')[str(target)]
                assert before['settlementLevel']==target-1 and village['RequiredBossID'] in before['passedStages']
                self.jump(i)
                self.hit('Main/MainPage/LeaderCom')
                self.hit('Main/GuildMainPage/UpgradeBtn')
                self.button('ResultCloseClick')
                if self.shown('UIHomeSettlement'):
                    self.form('UIHomeSettlement','CloseClick')
                self.home()
                _,after = self.mark('village-'+str(target))
                assert after['settlementLevel']==target
                item = village['CostItemID']
                assert balance(before,item)-balance(after,item)==village['Cost']
            elif kind=='AreaExploreLevelTo':
                current = levels[key,target-1]
                assert before['explore']['currentAreaId']==key
                assert before['explore']['areaLevels'].get(str(key),levels[key,1]['ID'])==current['ID']
                assert balance(before,current['CostItemID'])>=current['CostAmount']
                self.jump(i)
                self.hit('Main/MainPage/ExploreBtn')
                self.hit('Level/ExploreMapPage/ExploreLevelBtn')
                self.hit('Level/ExploreUpgradeLevelPage/UpgradeBtn')
                self.form('UIExploreLevelTips','CloseClick',True)
                self.form('UIExploreLevel','CloseClick')
                self.pointer('CloseClick',owner='UIBattleEntry')
                self.home()
                _,after = self.mark('explore-level-'+str(i))
                assert after['explore']['areaLevels']=={**before['explore']['areaLevels'],str(key):current['NextID']}
                cost = current['CostItemID']
                assert balance(before,cost)-balance(after,cost)==current['CostAmount']
                reward = levels[key,target]
                for item,n in zip(reward['RewardItemIDs'],reward['RewardAmounts'],strict=True):
                    assert balance(after,item)-balance(before,item)==n
            elif kind=='CumulativeAdventureSelectArea':
                assert all(s in before['passedStages'] for s in areas[str(key)]['RequiredBossIDs'])
                self.jump(i)
                for name in ('Main/MainPage/ExploreBtn','Level/ExploreMapPage/SwitchMapBtn',
                             'Level/ExploreBigMapPage/'+str(key)):
                    self.hit(name)
                self.wait(lambda:r.current(self.progress(),i)['status']=='Completed','selected area '+str(key),45)
                self.pointer('CloseClick',owner='UIBattleEntry')
                self.home()
                _,after = self.mark('selected-area-'+str(key))
                assert after['explore']['currentAreaId']==key
                assert after['explore']['areaSelections'][str(key)]==before['explore']['areaSelections'].get(str(key),0)+1
            elif kind=='FinishTalk':
                expected = next(x['Content'] for x in r.read(tables/'tbconversation.json') if x['ID']==3052001)
                self.jump(i)
                self.wait(lambda:self.shown('UIRecruit'),'brother dialogue',60)
                self.wait(lambda:any(x['text']==expected for x in self.progress()['texts']),'full line 3052001',25)
                self.pointer('ContinueClick',owner='UIRecruit')
                self.home()
                self.wait(lambda:r.current(self.progress(),i)['status']=='Completed','talk commit',12)
                _,after = self.mark('conversation-3052001')
                assert i not in before['recruit']['completed'] and after['recruit']['completed'].count(i)==1
            elif kind=='TaxTime':
                # Historical tax can already satisfy this task. Never collect idle income as a substitute.
                assert before['tax']['balance']>0 and before['tax']['collections']<target
                self.jump(i)
                self.wait(lambda:self.shown('UIHomeTax'),'tax page',60)
                self.collect_income()
                self.mark('dungeon-tax')
            else:
                raise ValueError(kind)

    def first_clear(self,i,target):
        from route056 import stages, areas
        before = self.previous[1]
        area = before['explore']['currentAreaId']
        bosses = areas[str(area)]['BossIDs']
        stage = next(s for s in stages if s not in before['passedStages'])
        assert stage in bosses and target in bosses and stage<=target
        assert not r.paid(before)
        party = [a['ownedHeroId'] for a in before['deployment']['slots']]
        if not party or any(before['healthPoints'][str(h)]<=0 for h in party):
            self.redeploy()
            before = self.previous[1]
        with self.video('fixed-'+str(stage)):
            if stage==target:
                self.jump(i)
                self.hit('Main/MainPage/ExploreBtn')
                self.hit('Level/ExploreMapPage/BossLayer/'+str(bosses[0])+'/Button')
                self.pointer('Level/BossListPage/List/'+str(bosses.index(stage)),scroll=True)
                self.wait(lambda:not self.progress()['masks'],'guide release',12)
            else:
                self.pointer('OpenClick',owner='UIHomeEntry',identity=401)
                self.pointer('StageClick',owner='UIBattleEntry')
                self.pointer('SelectClick',owner='UIBattleStage',identity=stage,scroll=True)
            self.pointer('GatherClick',owner='UIBattleEntry')
            gathering = self.note('gather',self.wait(lambda:s if (b:=(s:=self.route()).get('departure'))
                and b['interactable'] and b['hitOwnsCenter'] else None,'fixed gathering',120))
            attempt = gathering['attemptId']
            assert gathering['stageId']==stage and attempt and attempt not in before['fightReceipts']
            assert r.current(self.progress(),i)['status']=='Active'
            assert self.parsed('ClickDeparture')['accepted']
            self.battle_wait(lambda:self.route()['ready'],'battle playback',100)
            self.hit('ContinueClick')
            self.battle_wait(lambda:(b:=self.parsed('HeroBattleReturn',False)) and b['active']
                and b['interactable'] and b['hitOwnsCenter'],'settlement return',540)
            self.note('fixed-settlement',self.route())
            assert self.parsed('HeroBattleReturn',True)['accepted']
            self.wait(lambda:not self.route()['active'],'fight unloaded',80)
            self.home()
            _,after = self.mark('settled-'+str(stage))
            report = after['lastFight']
            assert report['attemptId']==attempt and report['stageId']==stage
            assert after['fightReceipts'].count(attempt)==1
            if not report['won']:
                assert stage not in after['passedStages']
                self.note('defeat',dict(stage=stage,attemptId=attempt,health=after['healthPoints'],party=after['deployment']))
                raise RuntimeError(f'Review defeat and party before retrying {stage}')
            assert set(after['passedStages'])==set(before['passedStages'])|{stage}
            credited = Counter()
            for reward in report['grantedRewards']:
                credited[reward['itemId']] += reward['amount']
            for item,amount in credited.items():
                assert balance(after,item)-balance(before,item)==amount
            self.note('confirmed-clear',dict(stage=stage,attemptId=attempt,rewards=credited))

    def refresh(self,before):
        from decimal import Decimal
        from math import ceil
        land = before['manor']
        assert not any(p['workers'] or p['attacker'] for p in land['points'])
        definition = r.config('ManorGlobal')['1']
        ticket = definition['RefreshItem']
        free = land['now']>=land['freeAt']
        cost = 0 if free else ceil(Decimal(str(definition['RefreshCostA']))**land['refreshCount'])
        assert balance(before,ticket)>=cost, ('refresh tickets required',ticket,cost)
        self.action(1)
        self.action(5 if free else 6)
        _,after = self.mark('manor-refresh')
        assert balance(before,ticket)-balance(after,ticket)==cost
        assert after['manor']['refreshCount']==land['refreshCount']+int(not free)
        assert len(after['manor']['points'])==definition['ResMax']
        return after

    def harvest(self,i,target):
        with self.video('harvest-'+str(i)):
            self.jump(i)
            self.pointer('Main/MainPage/WorldBtn',owner='UIHomeEntry',identity=406)
            self.wait(lambda:self.view()['open'],'manor',15)
            task,before = self.mark('manor-start-'+str(i))
            count = before['manor']['activeCounts'].get(str(i),0)
            assert count==r.current(task,i)['progress']<target
            definitions = r.config('ManorResource')
            while count<target:
                if not before['manor']['points']:
                    before = self.refresh(before)
                point = min((p for p in before['manor']['points'] if not p['workers'] and not p['attacker']),
                            key=lambda p:p['position']*definitions[str(p['defId'])]['SpeedWeight'])
                self.slot('locations',point['index'])
                self.ui('DefendClick')
                self.ui('QuickClick')
                self.ui('DispatchClick')
                task,sent = self.mark('manor-dispatch-'+str(i))
                active = r.at(sent['manor'],point['index'])
                assert active['id']==point['id'] and active['workers'] and active['endTime']>active['startTime']
                assert sent['manor']['activeCounts'].get(str(i),0)==count and r.current(task,i)['status']==0
                expected = r.count(before['manor'])+1
                timeout = (active['endTime']-active['startTime'])/1000+20
                def paid():
                    if r.count(self.progress(True)['save']['manor'])>=expected:
                        return True
                    time.sleep(.75)
                self.wait(paid,'actual delivery '+str(point['id']),timeout)
                self.wait(lambda:self.view()['pages'][12],'grant popup',12)
                task,after = self.mark('manor-delivery-'+str(i))
                land = after['manor']
                count += 1
                assert land['activeCounts'][str(i)]==count and r.count(land)==expected
                assert r.current(task,i)['status']==int(count==target)
                prefix = f"Delivery/{point['id']}/{active['endTime']}/"
                receipt, = (x for x in land['receipts'].values() if x.startswith(prefix))
                assert receipt not in sent['manor']['receipts'].values()
                item,amount = map(int,receipt.split('/')[-2:])
                definition = definitions[str(point['defId'])]
                index = definition['DropItemIDs'].index(item)
                assert definition['DropMins'][index]<=amount<=definition['DropMaxs'][index]
                assert balance(after,item)-balance(sent,item)==amount
                assert not any(p['id']==point['id'] or set(p['workers'])&set(active['workers']) for p in land['points'])
                self.action(14)
                self.wait(lambda:not self.view()['pages'][12],'grant acknowledged',8)
                _,before = self.mark('manor-ack-'+str(i))
                assert not before['manor']['rewards'] and balance(before,item)==balance(after,item)
            self.leave()

    def tower_run(self,i,target):
        floors,drops,totems = [r.config(k) for k in ('TowerFloor','TowerDrop','Totem')]
        before = self.previous[1]
        first = before['tower']['currentId']
        assert 10071<=first<=target<=10175
        assert first==before['tower']['clearedId']+1 or (
            first==target and (before['tower']['clearedId'],target) in ((10071,10145),(10145,10175)))
        assert before['tower']['team'] and not before['tower']['pending'] and before['tower']['won']
        def click(name,**kw):
            return self.pointer(name,owner='UITower',**kw)
        with self.video('tower-entry-'+str(i)):
            if i is None:
                self.pointer('OpenClick',owner='UIHomeEntry',identity=404)
                self.pointer('TowerEnter',owner='UIArena')
                click('Challenge')
            else:
                self.jump(i)
                self.hit('Main/MainPage/Tabs/2')
                self.hit('PlayMode/PlayModePage/list/1/enterBtn')
                self.hit('Dungeon/DungeonMainPage/challengeBtn')
        start = first
        while first<=target:
            stop = min(target,first+(5-first%5)%5)
            with self.video(f'tower-{first}-{stop}'):
                started = time.monotonic()
                for floor in range(first,stop+1):
                    old = before['tower']
                    assert old['currentId']==floor and not old['pending']
                    if floor==start and i is None:
                        click('Start')
                    elif floor==start:
                        self.hit('Dungeon/DungeonSelectHeroPage/startBtn')
                    else:
                        click('Continue')
                    if floor not in (10071,10101,10145,10161,10175):
                        click('Skip',timeout=45)
                    click('Return',click=False,timeout=115)
                    after = self.progress(True)['save']
                    new = after['tower']
                    assert not new['pending'] and balance(before,70047)==balance(after,70047)
                    if not new['won']:
                        self.mark('tower-loss-'+str(floor))
                        assert new['currentId']==floor and new['victories']==old['victories']
                        assert before['totems']==after['totems']
                        raise RuntimeError(f'Tower defeat {floor}, review the recorded party and report')
                    attempt = new['victories'][str(floor)]
                    assert attempt not in old['victories'].values()
                    assert new['victories']=={**old['victories'],str(floor):attempt}
                    assert new['clearedId']==floor and new['currentId']==floor+1 and old['sweeps']==new['sweeps']
                    definition = floors[str(floor)]
                    seal, = after['totems'].keys()-before['totems'].keys()
                    item = after['totems'][seal]
                    assert item['receipt']==attempt and item['defId'] in {
                        j for key in definition['DropItemIDs'] for j in drops[str(key)]['DefIDs']}
                    assert new['rewards'][str(totems[str(item['defId'])]['ItemID'])]==1
                    for key,amount in zip(definition['FirstItemIDs'],definition['FirstAmounts'],strict=True):
                        assert balance(after,key)-balance(before,key)==amount and new['rewards'][str(key)]==amount
                    self.note('tower-victory',dict(floor=floor,attemptId=attempt,team=new['team'],rewards=new['rewards']))
                    before = after
                _,saved = self.mark('tower-to-'+str(stop))
                assert saved['tower']==before['tower'] and saved['totems']==before['totems']
                self.journal('tower',first=first,stop=stop,seconds=time.monotonic()-started,
                             keys=balance(saved,70047),parent=self.parent,claimed=len(saved['receipts']))
                first = stop+1
        with self.video('tower-close-'+str(i)):
            click('Return')
            click('Exit')
            self.home()
            self.mark('tower-closed-'+str(target))
