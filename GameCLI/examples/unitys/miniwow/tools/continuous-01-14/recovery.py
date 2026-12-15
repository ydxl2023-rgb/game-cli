"""Resume a paid encounter by its retained event. No recruitment, search or gather on this path."""
from checkpoint import paid, read, roundtrip
from verified_session import Session
from late import balance, config, check_delivery, require


def check_horns(source,loaded):
    from time import time_ns
    settings=config('ExploreHornSetting')['1']
    key=settings['ItemID']
    assert key==83008
    first,last=[h['explore']['horn'] for h in (source,loaded)]
    before,after=[balance(h,key) for h in (source,loaded)]
    same=(first==last and before==after)
    if same:
        return
    due=first['nextRefreshTicks']
    span=settings['RefreshSeconds']*10_000_000
    cap=settings['Capacity']
    # idle.throughMs is the persisted UTC observation, never advance any clock.
    now=621355968000000000+loaded['idle']['throughMs']*10000
    elapsed=1+(now-due)//span
    expected=min(cap,before+elapsed*settings['RefreshAmount'])
    deadline=0 if expected==cap else due+elapsed*span
    if (not due or elapsed<=0 or before>=cap or now>621355968000000000+time_ns()//100
            or last!={**first,'nextRefreshTicks':deadline} or after!=expected
            or balance(source,settings['CostItemID'])!=balance(loaded,settings['CostItemID'])):
        raise RuntimeError('Horn timer, receipts or balance inconsistent')


def reconcile_attempt(source,loaded):
    expected=paid(source)
    if expected is None:
        if paid(loaded):
            raise RuntimeError('Unexpected paid encounter')
        return 'none'
    event,attempt,assembly,horns=expected
    check_horns(source,loaded)
    if loaded['fightReceipts'].count(attempt)==1:
        report=loaded['lastFight']
        if report['attemptId']==attempt and report['eventId']==event:
            return 'settled'
        raise RuntimeError('Receipt exists without matching latest outcome')
    if not paid(loaded) or paid(loaded)[:3]!=expected[:3] or source['fightReceipts']!=loaded['fightReceipts']:
        raise RuntimeError('Loaded paid transaction or inventory changed')
    return 'assembled'


class Recovery(Session):
    def enter(self,path):
        super().enter(path)
        self.source_home=roundtrip(read(path))[1]
        self.pending=paid(self.source_home)
        self.recovery_state=reconcile_attempt(self.source_home,self.previous[1])
        self.note('payment-reconciliation',dict(status=self.recovery_state,
                  attempt=self.pending[1] if self.pending else None))
        if self.recovery_state=='settled':
            raise RuntimeError('Already settled. Inspect settlement and delivery, do not depart again.')

    def resume_paid(self):
        if not self.pending:
            return
        event,attempt,assembly,horns=self.pending
        assert self.recovery_state=='assembled'
        with self.segment('resume-paid'):
            assert reconcile_attempt(self.source_home,self.money())=='assembled'
            route=self.route()
            if not route['active']:
                assert self.event('existing',event)==event
            def same_route():
                state=self.route()
                if state['attemptId'] and (state['attemptId']!=attempt or state['eventId']!=event):
                    raise RuntimeError('Different fight owns the active view')
                if state['attemptId']==attempt and state['stageId']==assembly['stageId']:
                    return state
            def departure():
                state=same_route()
                if state and (state['ready'] or state['finished'] or
                              (state['departure'] or {}).get('interactable')):
                    return state
            stage=self.note('resume-route',self.wait(departure,'same paid encounter',110))
            if not stage['ready'] and not stage['finished']:
                assert reconcile_attempt(self.source_home,self.money())=='assembled'
                assert self.parsed('ClickDeparture')['accepted']
                self.wait(lambda:(same_route() or {}).get('ready'),'same rooms ready',90)
                self.button('ContinueClick')
                self.wait(lambda:(same_route() or {}).get('speed')==2,'accelerated playback',40)
            self.wait(lambda:(same_route() or {}).get('finished'),'same encounter terminal',550)
            terminal=self.note('terminal',self.money())
            assert reconcile_attempt(self.source_home,terminal)=='settled'
            report=terminal['lastFight']
            check_horns(self.source_home,terminal)
            assert report['materialDrops']==assembly['materialDrops']
            self.mark('paid-settlement')
            self.wait(lambda:'CloseClick' in self.route()['buttons'],'outcome',35)
            self.capture('paid-outcome')
            self.close_background('paid','UIBattleRandomOutcome')
            self.wait(lambda:not self.route()['active'] and self.progress()['input'],'native return',90)
        with self.segment('paid-return'):
            def submitted():
                data=self.progress(True)['save']
                entries=[v for v in data['tax']['entries'].values() if v['attemptId']==attempt]
                return data if all(v['submitted'] for v in entries if v['tax'] or v['materials']) else None
            delivered=self.note('delivered',self.wait(submitted,'tax delivery',200))
            self.note('real-delivery',check_delivery(terminal,delivered))
            if delivered['tax']['balance']:
                if not self.ready('TaxClick'):
                    self.walk_to(60020)
                self.button('TaxClick')
                self.collect_income()
            if report['won']:
                definition=config('ExploreRandomEvent')[str(assembly['defId'])]
                before=self.money()
                assert self.event('paid-reward',event)==event
                self.wait(lambda:self.progress(True)['save']['explore']['randomEvents'][event]['status']==3,
                          'same reward receipt',25)
                after=self.money()
                for item,n in zip(definition['RewardItemIDs'],definition['RewardAmounts'],strict=True):
                    assert balance(after,item)-balance(before,item)==n
                self.button('CloseClick')
            self.home()
        _,saved=self.mark('paid-returned')
        assert saved['fightReceipts'].count(attempt)==1 and paid(saved) is None
        self.pending=None
        require(report['won'],'Real defeat. Inspect resources before any new attempt.')

    def battle(self,label,identity=None):
        assert not self.pending and paid(self.money()) is None
        return super().battle(label,identity)
