"""Read-only evidence collation for the CLOSED total04; never calls Unity."""
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[7]
PRODUCT = ROOT / 'examples/unitys/miniwow'
OUT = Path(__file__).resolve().parent
BASE = PRODUCT / 'client/Library/GameCLI/MultiPartyBattle/acceptance'
DATES = ['122958', '123936', '132040', '134930']
SESSIONS = [BASE / f'20261213-{x}-party-hero-completion-batch' for x in DATES]
LAST = SESSIONS[-1]
CANDIDATE = PRODUCT / 'client/Library/GameCLI/HeroSystem/completion/candidate-total-04.json'

def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def ref(path):
    return {'path': str(path), 'sha256': sha(path)}

def write(path, obj):
    path.write_text(json.dumps(obj, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')

assert sha(CANDIDATE) == '6eac1af6125321e38e0e6e937bc2dc498b9d49bcf5b01eb9451775cf3ec3dab6'
checkpoint = LAST / 'fixture-preferences.json'
assert sha(checkpoint) == '3fcce62a66e95b7dfdb354b105437a09b67fab8f30462594ae37f8d78877a652'
typed = read(checkpoint)
village = json.loads(typed['home.homeentity.village'])
receipts = {k: v for k, v in village['heroExperienceReceipts'].items() if v['heroId'] == 129}
assert len(receipts) == 13 and sum(r['credited'] for r in receipts.values()) == 780
assert village['growth']['129'] == {'star': 1, 'level': 1, 'exp': 780}
alias = LAST / 'natural-129-thirteen-real-wins-preferences.json'
alias.write_bytes(checkpoint.read_bytes())
trace = LAST / 'natural-experience-native.jsonl'
first = {}
for line, raw in enumerate(trace.open(encoding='utf-8-sig'), 1):
    row = json.loads(raw)
    for key in receipts:
        if key not in first and key in row['save']['heroExperienceReceipts']:
            first[key] = {'traceLine': line, 'frame': row['frame'], 'utcTicks': row['utc'],
                          'receipt': row['save']['heroExperienceReceipts'][key],
                          'growth': row['save']['growth']['129']}
assert len(first) == 13
notes = [p for p in LAST.glob('*-E01-natural-new-experience-source.json') if read(p)['receipt']['heroId'] == 129]
assert len(notes) == 12
lineage = [
    PRODUCT / 'client/Library/GameCLI/RecruitStarterFix/acceptance/current-native-derived-input-135844.json',
    SESSIONS[0] / 'six-preferences.json', SESSIONS[0] / 'natural-preferences.json',
    LAST / 'natural-paid-preferences.json', LAST / 'natural-preferences.json',
    LAST / '0075-E01-input-provenance.json', LAST / '0076-E01-actual-installed.json',
    LAST / '0103-E01-natural-experience-start.json', trace, checkpoint]
provenance = {
    'round': 4, 'candidate': ref(CANDIDATE), 'status': 'preserved-earned-checkpoint-not-upgraded',
    'checkpoint': ref(alias), 'exactOriginalCapture': ref(checkpoint), 'typedKeys': list(typed),
    'heroId': 129, 'growth': village['growth']['129'], 'receiptCount': 13, 'credited': 780,
    'firstUpgradeVerified': False, 'seedSelection': False, 'syntheticExperience': False,
    'explanation': '12 explicit E01 loop source notes plus 1 genuine win during the same real supply preparation before loop baseline. All 13 first appearances exist in native trace. Other naturally deployed heroes also accrued progress; they are not substituted for hero129.',
    'receiptFirstAppearances': first, 'loopNotes': [ref(p) for p in sorted(notes)],
    'lineage': [ref(p) for p in lineage], 'items': village['items'],
    'personalGold129': village['heroGoldById']['129'], 'health129': village['healthPoints']['129'],
    'inn129': village['inn']['visits']['129'], 'dispatch129': village['explore']['dispatches']['129'],
    'resumeContract': 'Restore this exact three-key typed capture after fresh current-user protection. Preserve earned material quantities, paid service IDs/times, dispatch IDs/seed/phase/stamina. Await actual production/page readiness. One further real winning receipt of 60 should cross the source threshold800; verify actual level and attributes rather than assign XP/clock/materials. Complete same129 deployment/battle/result/town/restart if reachable.',
    'userProfileRestoredSeparately': ref(LAST / 'Q07-actual-post-restore.json')}
write(LAST / 'NATURAL-13-PROVENANCE.json', provenance)

def leaf(row):
    while 'sourceResult' in row:
        row = row['sourceResult']
    return row

raw = read(LAST / 'case-results.json')
post = SESSIONS[1] / 'independent-readonly-postchecks-R02-R04.json'
product = [
    {'id': 'UI04-01', 'cases': ['R03','R05','R07','R09','R12','T07'], 'defect': 'Main recruitment skeletons overlap three slots and cover upper labels; Calling cards do not establish main-page correctness.', 'basis': 'independent original MP4 review'},
    {'id': 'UI04-02', 'cases': ['R05','R07','R09'], 'defect': 'Change label wraps 更换英/雄; original CallChangeBtn is single-line 换一批.', 'basis': 'original FGUI and independent MP4 review'},
    {'id': 'UI04-03', 'cases': ['R12','T07'], 'defect': 'Opaque white rectangle briefly appears during recruitment open/expiry refresh; final T07 66.274s.', 'basis': 'independent original MP4 review'},
    {'id': 'UI04-04', 'cases': ['B02'], 'defect': 'Actual145 deployment opens MapRoster with modelIndex=-1; BattleMapRosterView.Show:142 throws and blocks map entry.', 'basis': 'actual production exception plus serialized asset'},
    {'id': 'UI04-05', 'cases': ['B03'], 'defect': 'Actual145 hospital recovery feedback indexes missing hero anchor at HomeHospitalWorldView.BeginRecovery:158. Paid visit/restart/712→1425 HP/50 personal gold and dispatch-return remain valid partial observations.', 'basis': 'actual production exception, world trace, MP4'},
    {'id': 'UI04-06', 'cases': ['B12'], 'defect': 'Actual157 frozen report cannot initialize native fight: BattleFightHud.BindParty:181 missing portrait index, rooms=0. It is not the earlier cold-Login tool guard.', 'basis': 'expanded production stack and serialized asset'},
    {'id': 'RESOURCE04-01', 'cases': ['B02','B03','B08','B09','B10','B11','B12'], 'defect': 'Seven necessary serialized consumers lack new identities: MapRoster.modelIds; Gathering/Outcome/Hud.portraitKeys; Hospital/Inn.heroIds; EquipmentPurchase.resultHeroIds. First/Hospital/Hud reproduced; other four are exact source/asset defects, not claimed native reproductions.', 'basis': 'independent-resource-consumers-total04.json plus independent-additional-resource-consumers.json'},
    {'id': 'RESOURCE04-02', 'cases': ['B08','B09','B10','B11'], 'defect': 'Imported representatives132/152/153/155/158/161 lack formal Model/ModelSkill; actual132/152/153 FreezeLearnedSkills:192 fail. Five original basic Play rows2005202/5302/5502/5802/6102 absent, with155/161 basic projectile dependencies. Remaining identities are source/config confirmed gaps, not six runtime failures.', 'basis': 'expanded inner exceptions plus frozen formal config closure'}]
tools = [
    ('TOOL04-01','import/module owner, typed envelope, pending-page readiness, author suffix and Horn owner errors','Corrected within same candidate; original failures retained.'),
    ('TOOL04-02','Domain Reload/window guard invalidated capture segments','Preserved failed segments and closed recorders; split Stop/Play outside business clips using original backend/guard.'),
    ('TOOL04-03','Unity value-structure JSON recursion and CLI double/Int64 binding','Scalar x/y/z/corners projections and invariant string→long wrapper corrected; no framework/product edits.'),
    ('TOOL04-04','Stale R02 passive reconcile and R04 Quality schema assertion','Read-only re-evaluation of existing observed outputs passed; raw failed case-results are preserved.'),
    ('TOOL04-05','Independent numeric counter owner / absent unimported numeric Play input / ancient raw Capture schema','Explicit isolated input correction and archived old Capture baseline; not synthetic native resource coverage.'),
    ('TOOL04-06','Wrong hospital NPC lookup created false no-ground error, and old native cold-Login guard','Correct original collider/route and true cold Login used; subsequent actual product exceptions remain failed.'),
    ('TOOL04-07','E01 fixed3.2sec craft click did not wait actual VM/native button readiness','Final0568 rejected with ownsRaycast=true/interactable=false; no definite product cooldown defect established. See CLEAR-READY-TOTAL05.md.'),
    ('TOOL04-08','Queued handlers did not promptly apply known-blocked/收口 instruction','B11/B12 known dependencies were called again; acknowledged scheduling defect. No new round. Central tools must freeze selection/dependencies before next run and skip blocked handlers.'),
    ('TOOL04-09','Earliest Session had hashes but lacked full Python source snapshot','Later sessions preserve full14/15-file snapshots. Do not reconstruct earliest source and call it original.')]
gaps = [
    {'id':'GAP04-01','cases':['E01','E04','E09','E10','Q05'],'detail':'129 real13 wins/780/level1; 14th win/first upgrade/same129 attributes/new battle/result/town/restart not completed. Other heroes level2 are not substituted.'},
    {'id':'GAP04-02','cases':['B02','B08','B09','B10','B11','B12','Q06'],'detail':'145 actual battle and new representative native multi-animation/Hide/Lightning/157 child-play, replay/no-reroll and audio samples/cleanup remain blocked/incomplete. Numeric144 is not native media.'},
    {'id':'GAP04-03','cases':['B03'],'detail':'145 hospital business/actor/restart/recovery and world dispatch-return observed; original hospital feedback failed, inn/purchase extra consumers source-confirmed, not native signed.'},
    {'id':'GAP04-04','cases':['Q04','Q06'],'detail':'Targeted source/conventions and original25 FGUI components read; no claim all337 source files manually read or every type Cartesian combination played. Media final failed, not all55 visually passed.'}]
write(OUT/'DEFECTS-TOTAL04.json', {'round':4,'candidate':ref(CANDIDATE),'productDefects':product,
    'toolFailures':[{'id':i,'issue':issue,'disposition':fix} for i,issue,fix in tools], 'evidenceGaps':gaps})
rows=[]
for identity, item in raw.items():
    original=leaf(item)
    status=original['status']
    category='functional'
    if identity in ['R02','R04']:
        status='passed'; category='readonly-postcheck-of-existing-observations'
    if identity in ['E01','E04','E09','E10','Q05']:
        status='incomplete'; category='natural-chain-precondition-not-completed'
    if identity=='Q04':
        status='failed';category='integration-conventions-closure-failed-targeted-code-review-complete'
    if identity=='Q06':
        status='failed';category='independent-media-final'
    linked=[p['id'] for p in product if identity in p['cases']]
    ui='failed' if identity in ['R03','R05','R07','R09','R12','T07','B02','B03','B12','Q06'] else ('passed-representative' if identity in ['L02','L03','L04','L05','L06'] else 'not-universally-signed')
    overall='failed' if status=='failed' or ui=='failed' else status
    rows.append({'id':identity,'rawTerminalStatus':original['status'],'functionStatus':status,
        'reviewedStatus':overall,'category':category,'uiDynamicStatus':ui,'productDefects':linked,
        'rawCaseResults':ref(LAST/'case-results.json'),
        'postcheck':ref(post) if identity in ['R02','R04'] else None,
        'rawReuseChain':item,'note': 'B11 trace rooms3/finished=true/no-commit is valid state evidence; independent media observed Login, so native visual regression remains incomplete.' if identity=='B11' else ''})
assert len(rows)==55
write(OUT/'REVIEWED-CASES-TOTAL04.json', {'round':4,'candidate':ref(CANDIDATE),
    'originalRawRecordsUnmodified':True,'result':'failed','cases':rows})
selected='R02 R03 R04 R05 R06 R07 R09 R10 R12 T02 T06 T07 E01 E04 E09 E10 B02 B03 B05 B08 B09 B10 B11 B12 Q01 Q02 Q03 Q04 Q05 Q06 Q07'.split()
reuse=[k for k in raw if k not in selected]
write(OUT/'TOTAL05-IMPACT-PROPOSAL.json', {'notAuthorizationToRun':True,'round':5,
    'reviewedRound4Input':ref(OUT/'REVIEWED-CASES-TOTAL04.json'),'selected':selected,'conditionalReuse':reuse,
    'basis':'31 failed/affected cases;24 reusable only if exact relevant frozen production inputs unchanged. Root final candidate diff decides additions/removals with rationale. Q07 always executes. UIHero/Reward/href/font/safe-area changes require affected L cases. Never automatically all55.',
    'naturalCheckpoint':ref(alias),'provenance':ref(LAST/'NATURAL-13-PROVENANCE.json')})
evidence=[]
for session in SESSIONS:
    for name in ['protection.json','round-continuation.json','case-results.json','batch-summary.json',
                 'restoration-summary.json','Q07-actual-post-restore.json','candidate-after.json',
                 'independent-tool-source-hashes.json','media-analysis/independent-media-index.json']:
        p=session/name
        if p.exists(): evidence.append(ref(p))
for p in [post, OUT/'SOURCE-READS.json', OUT/'ORIGINAL-UI-READS.json', OUT/'UI-DYNAMIC-TOTAL04.md',
          SESSIONS[2]/'independent-current-semantic-and-speed/results.json',
          SESSIONS[1]/'independent-resource-consumers-total04.json',
          SESSIONS[2]/'independent-additional-resource-consumers.json',
          SESSIONS[1]/'independent-current-code-and-architecture/verification.json',
          LAST/'NATURAL-13-PROVENANCE.json']:
    assert p.exists(), p
    evidence.append(ref(p))
write(OUT/'EVIDENCE-INDEX-TOTAL04.json', {'round':4,'candidate':ref(CANDIDATE),'sessions':list(map(str,SESSIONS)),
    'allSessionsSameFrozenCandidate':True,'closed':True,'unityLeaseReturned':True,'records':evidence})
write(OUT/'VERDICT-TOTAL04.json', {'round':4,'completionRound':1,'status':'failed','closed':True,
    'candidate':ref(CANDIDATE),'unityLeaseReturned':True,'noMoreUnityOrContinuationsAuthorized':True,
    'natural129':{'wins':13,'exp':780,'level':1,'checkpoint':ref(alias),'firstUpgradeVerified':False},
    'restoration':read(LAST/'Q07-actual-post-restore.json'),
    'consoleClean':False,'productErrorsPreserved':True,
    'functional':'partial-passed-with-product-failures-and-blocked-natural-chain',
    'uiDynamic':'failed-six-independent-UI-defects',
    'conventions':'targeted-code-source-mechanism-review-complete-resource-integration-failed',
    'cases':ref(OUT/'REVIEWED-CASES-TOTAL04.json'),'defects':ref(OUT/'DEFECTS-TOTAL04.json'),
    'evidence':ref(OUT/'EVIDENCE-INDEX-TOTAL04.json'),'nextImpactProposal':ref(OUT/'TOTAL05-IMPACT-PROPOSAL.json')})
print(json.dumps({'closedRound':4,'verdict':'failed','reviewedCases':len(rows),'selectedNext':len(selected),
                  'conditionalReuse':len(reuse),'checkpoint':ref(alias),'provenance':ref(LAST/'NATURAL-13-PROVENANCE.json')},ensure_ascii=False,indent=2))
