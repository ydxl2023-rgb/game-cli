"""Independent remaining service consumers. No production edits, seeds, warps or direct VM actions."""
from contextlib import contextmanager
from copy import deepcopy
import json
from pathlib import Path
import time
import traceback

from routes import VILLAGE, sha, EvidenceIncomplete


class SubcaseFailures(Exception):
    def __init__(self, results):
        self.results = results
        super().__init__(json.dumps(results, ensure_ascii=False))


class RemainingCases:
    def B03(self):
        jobs = [('hospital-visible', self.hospital_visible145), ('hospital-restart', self.hospital_restart145),
                ('inn-visible', self.inn_visible145), ('inn-restart', self.inn_restart145),
                ('forge-independent', self.forge_remaining145)]
        results = []
        for label, action in jobs:
            self.r.check_control()
            if self.kept.get('remaining-service-invalid-input'):
                results.append({'subcase': label, 'functionStatus': 'incomplete', 'category': 'shared-invalid-tool-input',
                    'reason': self.kept['remaining-service-invalid-input'], 'homeLoaded': False})
                self.note('independent-services-progress', results)
                continue
            try:
                action()
                results.append({'subcase': label, 'functionStatus': 'passed', 'mediaStatus': 'pending'})
            except Exception as error:
                results.append({'subcase': label, 'functionStatus': 'incomplete' if isinstance(error, EvidenceIncomplete) else 'failed',
                    'category': 'evidence-gap' if isinstance(error, EvidenceIncomplete) else 'actual-contract-or-tool-review',
                    'reason': str(error), 'traceback': traceback.format_exc()})
                self.note(label + '-original-console', self.r.cli('console', '--type', 'error', '--count', '100'))
            finally:
                self.r.call('CompletionReviewObserver', 'EndTrace')
                self.note('independent-services-progress', results)
        self.kept['remaining-service-results'] = results
        if any(row['functionStatus'] != 'passed' for row in results):
            raise SubcaseFailures(results)

    @contextmanager
    def traced_home_input(self, path, label, declared):
        """Record/trace at cold Login BEFORE Home can begin any short paid phase."""
        path = Path(path)
        self.validate_service_input(path)
        if self.r.call('MiniwowPrebattleProbe', 'IsLoginReady').lower() != 'true':
            self.r.return_login('before independent ' + label)
        self.note(label + '-input', {'path': str(path), 'sha256': sha(path), 'declared': declared,
            'natural': False, 'seedSelected': False, 'serviceDeadlineEdited': False})
        self.r.call('MiniwowPrebattleProbe', 'RestoreUser', str(path))
        self.r.cli('run', 'stop')
        self.r.wait_read(lambda: not (value := self.r.cli('run', 'status'))['isPlaying']
            and not value['isPlayingOrWillChangePlaymode'], 'cold stopped service boundary', 35)
        self.r.cli('run', 'play')
        self.r.wait_read(lambda: self.r.call('MiniwowPrebattleProbe', 'IsLoginReady').lower() == 'true', 'cold Login service boundary', 60)
        self.r.load_observer()
        exact = json.loads(self.r.call('MiniwowChapterProbe', 'CapturePreferences'))
        assert exact == json.loads(path.read_bytes()), 'Exact source changed before business resumed'
        self.note(label + '-exact-typed-at-Login', exact)
        trace = self.r.output / (label + '-native.jsonl')
        self.r.call('CompletionReviewObserver', 'BeginTrace', str(trace))
        try:
            with self.video(label):
                self.r.check_control()
                self.r.call('MiniwowSessionProbe', 'ClickStart')
                self.r.wait_read(lambda: self.r.call('MiniwowPrebattleProbe', 'IsOpeningReady').lower() == 'true', 'Home with recorder already running', 45)
                yield trace
        finally:
            self.r.call('CompletionReviewObserver', 'EndTrace')
            if trace.exists():
                self.files.append(trace.name)
                self.note(label + '-trace-source', {'path': str(trace), 'sha256': sha(trace), 'recorderPrecededBusiness': True})

    def isolated_service145(self, service):
        path = self.representative_fixture('remaining-' + service + '-145')
        typed = json.loads(path.read_bytes())
        state = json.loads(typed[VILLAGE])
        ids = sorted(set(state['recruit']['heroes']) | {state['heroId']})
        contracts = {str(hero): self.call('Resources', str(path), hero) for hero in ids}
        maxima = {key: value['maxHealth'] for key, value in contracts.items()}
        definitions = self.call('Configuration', 'exploreDispatchHeroConfig')
        ready = {hero for hero in ids if str(hero) in definitions and contracts[str(hero)]['world']
                 and contracts[str(hero)]['battle']}
        if 145 not in ready:
            self.kept['remaining-service-invalid-input'] = '145 lacks actual world/battle readiness or formal dispatch definition'
            raise EvidenceIncomplete(self.kept['remaining-service-invalid-input'])
        state['healthPoints'] = maxima
        if service == 'hospital':
            state['healthPoints']['145'] = maxima['145'] // 2
        state['heroGoldById']['145'] = 1000
        state['items'].update({'77101': 0, '77111': 0, '77001': max(20, state['items'].get('77001', 0)),
                              '77011': max(20, state['items'].get('77011', 0))})
        state['hospital'].update(visits={}, automatic=False)
        state['inn'].update(visits={}, automatic=False)
        state['deployment'] = {'version': 1, 'slots': []}
        state['innEnergyInitialized'] = True
        state['energyPercent'] = 100  # InnEntity.ReadPower primary hero authority is percent, not its dispatch.stamina.
        state['explore']['dispatches'] = {str(hero): {'heroId': hero, 'phase': 0, 'stamina': 0 if hero == 145 and service == 'inn' else 5,
                                                     'staminaCapacity': 5} for hero in ids if hero in ready}
        actual_power = {hero: {'value': state['energyPercent'] if hero == state['heroId'] else state['explore']['dispatches'][str(hero)]['stamina'], 'capacity': 100 if hero == state['heroId'] else state['explore']['dispatches'][str(hero)]['staminaCapacity']} for hero in sorted(ready)}
        if service == 'inn':
            assert [hero for hero, row in actual_power.items() if row['value'] < row['capacity']] == [145], 'Only145 may need this isolated meal'
        self.note(service + '-actual-power-authorities', actual_power)
        typed[VILLAGE] = json.dumps(state, ensure_ascii=False)
        path.write_text(json.dumps(typed, ensure_ascii=False), encoding='utf-8')
        self.note(service + '-exact-isolation', {'path': str(path), 'sha256': sha(path), 'health145': state['healthPoints']['145'],
            'maximum145': maxima['145'], 'wallet145': 1000, 'materialInputs': {'77001': state['items']['77001'], '77011': state['items']['77011']},
            'finishedStocks': {'77101': 0, '77111': 0}, 'phase0Power': state['explore']['dispatches'],
            'dispatchEligibleIDs': sorted(ready), 'excludedOwnedIDs': sorted(set(ids)-ready),
            'actualResourceContracts': contracts,
            'noPaidVisitInjected': True, 'noRewardOrNaturalOwnershipClaim': True, 'seedSelected': False})
        self.validate_service_input(path)
        return path

    def validate_service_input(self, path):
        """Reject an invalid tool-created world record BEFORE RestoreUser/Play/Home."""
        saved = json.loads(json.loads(Path(path).read_bytes())[VILLAGE])
        definitions = self.call('Configuration', 'exploreDispatchHeroConfig')
        invalid = []
        for key, dispatch in (saved['explore'].get('dispatches') or {}).items():
            hero = dispatch['heroId']
            contract = self.call('Resources', str(path), hero)
            if str(hero) not in definitions or not contract['world'] or not contract['battle'] or int(key) != hero:
                invalid.append({'key': key, 'hero': hero, 'definition': str(hero) in definitions,
                                'world': contract['world'], 'battle': contract['battle']})
        self.note('service-input-world-domain-check', {'path': str(path), 'sha256': sha(path),
            'invalid': invalid, 'beforeRestoreUserOrHome': True})
        if invalid:
            self.kept['remaining-service-invalid-input'] = json.dumps(invalid, ensure_ascii=False)
            raise EvidenceIncomplete('Tool input rejected before Home: ' + self.kept['remaining-service-invalid-input'])

    def prepare_one_real_material(self, owner):
        building, entry, product = (60018, 'EnterClick', 77101) if owner == 'Hospital' else (60017, 'HotelClick', 77111)
        self.r.walk_to(building)
        self.click('UIHomeBuildingEntries', entry)
        self.wait_page('UI' + owner)
        if owner == 'Inn':
            rows = self.note('145-inn-actual-choices', self.call('ServiceRows', 'Inn'))
            assert any(row['heroId'] == 145 for row in rows['rows'])
        ready = self.r.wait(lambda: value if (value := self.call('CraftReady', owner, product)).get('pagePresent')
            and value['recipeUnlocked'] and value['buildingAvailable'] and value['materialStock'] >= value['materialCount']
            and value['vmSelectInteractable'] and not value['hasCooldown'] and not value['productionPresent']
            and all(value['button'][key] for key in ('active', 'interactable', 'ownsRaycast')) else None,
            'one actual available material input', 30)
        self.note(owner + '-single-material-ready', ready)
        value = self.note(owner + '-single-real-material-pointer', self.call('Craft', owner, product))
        assert value['pointer']['accepted']
        # Close before observing any 4s service, not after cooldown/encoding/navigation.
        self.close('UI' + owner)

    def service_world(self, label):
        return self.note(label, self.call('World', 145))

    def wait_world(self, predicate, label, timeout=120):
        return self.r.wait(lambda: value if predicate(value := self.call('World', 145)) else None, label, timeout)

    def assert_float_recorded(self, trace, owner, amount):
        self.r.call('CompletionReviewObserver', 'EndTrace')
        frames = [json.loads(line) for line in trace.read_text(encoding='utf-8').splitlines()]
        matches = [{'frame': row['frame'], 'utc': row['utc'], 'float': item}
            for row in frames for view in row.get('serviceFeedback', []) if view['owner'] == owner
            for item in view['floats'] if item['heroId'] == 145 and item['active']
            and any(text['text'] == '+' + str(amount) and text['active'] for text in item['texts'])]
        self.note(owner + '-original-float-handles', {'matches': matches, 'trace': str(trace), 'sha256': sha(trace),
            'nativeHandleEvidenceOnly': True, 'independentMP4SignatureStillRequired': True})
        if not matches:
            raise EvidenceIncomplete('Original145 mounted +' + str(amount) + ' caption was not observed in current advancing frame trace')

    def hospital_visible145(self):
        path = self.isolated_service145('hospital')
        with self.traced_home_input(path, 'remaining145-hospital-visible', ['half145HP, no medicine, genuine material production triggers first paid visit']) as trace:
            self.prepare_one_real_material('Hospital')
            paid = self.note('hospital-first-real-paid', self.wait_world(lambda row: row.get('visit')
                and row['visit']['phase'] == 3 and row['visit']['paidGold'] > 0, 'first real hospital payment'))
            assert paid['actorId'] == 13 and paid['gold'] == 1000 - paid['visit']['paidGold']
            self.checkpoint('remaining145-hospital-paid')
            done = self.note('hospital-real-recovered', self.wait_world(lambda row: row.get('visit')
                and row['visit']['visitId'] == paid['visit']['visitId'] and row['visit']['phase'] == 5, 'same hospital visit recovery'))
            assert done['health'] == done['maximum'] and done['visit']['recoveredHealth'] > 0
            self.r.wait(lambda: not any(item['heroId'] == 145 for view in self.call('ServiceFeedback')['views']
                if view['owner'] == 'HomeHospitalWorldView' for item in view['floats']), 'original health float finished', 10)
            self.assert_float_recorded(trace, 'HomeHospitalWorldView', done['visit']['recoveredHealth'])

    def hospital_restart145(self):
        self.service_restart145('hospital', 'visit', 'health', 'maximum')

    def inn_visible145(self):
        path = self.isolated_service145('inn')
        with self.traced_home_input(path, 'remaining145-inn-visible', ['zero145power, no food, genuine material production triggers first paid meal']) as trace:
            self.prepare_one_real_material('Inn')
            paid = self.note('inn-first-real-paid', self.wait_world(lambda row: row.get('innVisit')
                and row['innVisit']['phase'] == 3 and row['innVisit']['paidGold'] > 0, 'first real inn payment'))
            assert paid['actorId'] == 13 and paid['gold'] == 1000 - paid['innVisit']['paidGold']
            self.checkpoint('remaining145-inn-paid')
            done = self.note('inn-real-recovered', self.wait_world(lambda row: row.get('innVisit')
                and row['innVisit']['visitId'] == paid['innVisit']['visitId'] and row['innVisit']['phase'] == 5, 'same real inn visit recovery'))
            assert done['power'] == done['powerCapacity'] and done['innVisit']['recoveredPower'] > 0
            self.r.wait(lambda: not any(item['heroId'] == 145 for view in self.call('ServiceFeedback')['views']
                if view['owner'] == 'HomeInnWorldView' for item in view['floats']), 'original power float finished', 10)
            self.assert_float_recorded(trace, 'HomeInnWorldView', done['innVisit']['recoveredPower'])

    def inn_restart145(self):
        self.service_restart145('inn', 'innVisit', 'power', 'powerCapacity')

    def service_restart145(self, service, field, current_key, maximum_key):
        key = 'remaining145-' + service + '-paid'
        self.require_kept(key)
        path = self.kept[key]
        saved = json.loads(json.loads(path.read_bytes())[VILLAGE])
        visit = saved[service]['visits']['145']
        assert visit['phase'] == 3 and visit['paidGold'] > 0
        with self.traced_home_input(path, 'remaining145-' + service + '-paid-restart',
                ['exact previously real paid checkpoint; no edited deadline or re-payment; recorder active before resumed Home']):
            done = self.note(service + '-same-paid-restart-complete', self.wait_world(lambda row: row.get(field)
                and row[field]['visitId'] == visit['visitId'] and row[field]['phase'] == 5, 'same paid ' + service + ' completes after true restart'))
            for name in ('visitId', 'heroId', 'startTicks', 'endTicks', 'paidGold', 'productId'):
                assert done[field][name] == visit[name]
            assert done[current_key] == done[maximum_key]
            assert done['gold'] == saved['heroGoldById']['145']

    def forge_remaining145(self):
        # Independent input and entry: no reliance on any hospital/inn subcase succeeding.
        path = self.isolated_service145('forge')
        typed = json.loads(path.read_bytes());saved = json.loads(typed[VILLAGE])
        definitions = self.call('Configuration', 'blacksmithHeroConfig')
        recipes = self.call('Configuration', 'blacksmithRecipeConfig')
        recipe = min((row for row in recipes.values() if row['Trade'] in (999, definitions['145']['Trade'])), key=lambda row: row['ID'])
        for cost in self.call('Configuration', 'blacksmithCostConfig').values():
            if cost['RecipeID'] == recipe['ID']:
                saved['items'][str(cost['ItemID'])] = max(saved['items'].get(str(cost['ItemID']), 0), cost['Amount'])
        typed[VILLAGE] = json.dumps(saved, ensure_ascii=False);path.write_text(json.dumps(typed, ensure_ascii=False), encoding='utf-8')
        with self.traced_home_input(path, 'remaining145-forge-independent', ['own145 fullHP, personal1000, minimum original recipe materials; no stock/order/equipment injected']) as trace:
            self.r.walk_to(60002);self.click('UIHomeBuildingEntries', 'ForgeClick');self.wait_page('UIBlacksmith')
            catalog = self.note('forge-actual-unlocked', self.call('ServiceRows', 'Blacksmith'))
            if recipe['ID'] not in {row['ID'] for row in catalog['recipes']}:
                raise EvidenceIncomplete('Matching original recipe not actually unlocked; no gate override')
            self.click('UIBlacksmith', 'RecipesClick')
            assert self.r.call('MiniwowBlacksmithProbe', 'ClickEntry', recipe['ID'], False).lower() == 'true'
            before = self.state('before-real-forge');self.click('UIBlacksmithConfirm', 'ConfirmClick');after = self.state('after-real-forge')
            added = {item['id'] for item in after['blacksmith']['shelf']} - {item['id'] for item in before['blacksmith']['shelf']}
            assert len(added) == 1;equipment = next(iter(added))
            self.click('UIBlacksmith', 'HeroClick')
            rows = self.note('forge-actual-owned-portraits', self.call('ServiceRows', 'Blacksmith'))
            assert any(row['heroId'] == 145 for row in rows['rows'])
            for _ in range(8):
                self.r.check_control()
                row = next(row for row in self.call('ServiceRows', 'Blacksmith')['rows'] if row['heroId'] == 145)
                if any(all(button[key] for key in ('active', 'interactable', 'ownsRaycast')) for button in row['buttons']):break
                assert self.r.call('EquipmentReviewObserver', 'ScrollBuyers').lower() == 'true'
                self.r.wait(lambda: json.loads(self.r.call('EquipmentReviewObserver', 'BuyerDragResult')), 'buyer native drag', 15)
            else:raise EvidenceIncomplete('145 original buyer unreachable after finite native drags')
            assert self.r.call('MiniwowEquipmentProbe', 'ClickHeroEntry', 145).lower() == 'true'
            assert self.call('ServiceRows', 'Blacksmith')['selectedHero'] == 145
            assert self.r.call('MiniwowBlacksmithProbe', 'ClickEntry', equipment, True).lower() == 'true'
            self.click('UIBlacksmithConfirm', 'ConfirmClick');self.close('UIBlacksmith')
            reservation = self.note('145-real-reserved-purchase', self.call('World', 145))
            assert any(order['heroId'] == 145 and order['equipmentId'] == equipment for order in reservation['purchases'])
            def settled(row):
                current = row['equipped'].get('145')
                results = any(any(item['heroId'] == 145 for item in view['results']) for view in row['purchaseFeedback'])
                return current and current['id'] == equipment and not results and not any(order['heroId'] == 145 for order in row['purchases'])
            done = self.note('145-counter-actual-equipped-and-cleaned', self.wait_world(settled, '145 actual counter route/commit/2s+4s feedback cleanup', 180))
            assert done['gold'] == 1000 - recipe['Price']
            self.r.call('CompletionReviewObserver', 'EndTrace')
            stages = [item for raw in trace.read_text(encoding='utf-8').splitlines() for view in json.loads(raw)['purchaseFeedback']
                      for item in view['results'] if item['heroId'] == 145]
            assert any(item['attributesActive'] for item in stages) and any(item['equipmentActive'] for item in stages)
            self.note('145-original-counter-result-stages', {'stages': stages, 'trace': str(trace), 'sha256': sha(trace),
                'actualEquipment': equipment, 'actualRecipe': recipe['ID'], 'independentMovieReviewRequired': True})
