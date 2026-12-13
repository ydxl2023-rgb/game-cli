"""Collate the STOPPED unique total05; no Unity calls, business replay or product writes."""
from copy import deepcopy
import hashlib
import json
from pathlib import Path
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
OUT = ROOT/'client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-144432-party-hero-completion-batch'
LIB = ROOT/'client/Library/GameCLI'
CANDIDATE = LIB/'HeroSystem/completion/candidate-total-05.json'


def read(path):
    return json.loads(path.read_bytes())


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def ref(path):
    return {'path': str(path), 'sha256': sha(path)}


def write(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')


def main():
    assert sha(CANDIDATE)=='68751ecfda81265715c84f648ce664a0e775443246af781ce4037f46da13b0bb'
    # Independently review ACTUAL current R02 observations; never waive an old assertion by name.
    sys.path.insert(0,str(ROOT/'tools/hero-system/acceptance'))
    from reconcile_pending import reconcile
    before=read(OUT/'0005-R02-v2-restored.json')['save']
    restart=read(OUT/'0006-R02-v2-full-restart.json')['save']
    after=read(OUT/'0009-R02-v2-acknowledged.json')['save']
    assert before['recruit']==restart['recruit']
    old,new=before['recruit'],after['recruit']
    assert len(new['refreshReceipts'])==1 and not old['refreshReceipts']
    initial=new['refreshReceipts']['pool:1']
    assert initial['kind']==5 and initial['costCount']==initial['costItemId']==0
    assert initial['poolSequence']==new['callPoolSequence']==old['callPoolSequence']+1==1
    assert len(set(initial['candidates']))==3 and initial['candidates']==new['callCandidates']
    assert initial['randomBefore']==old['randomState'] and initial['randomAfter']==new['randomState']
    assert new['callExpiresAt']==initial['time']+1800000
    assert new['callDay']==initial['day']==(initial['time']+8*3600000)//86400000
    assert new['callFreeRefreshes']==3 and new['callLevel']==1 and old['callLevel']==0
    expected={**old,'pendingCall':0,'pendingCallNewHero':False,'pendingCallReceipt':'','pendingCallRuleVersion':0}
    initial_fields={'randomState','callLevel','callCandidates','callPoolSequence','callExpiresAt','callDay','callFreeRefreshes','refreshReceipts'}
    assert {k:v for k,v in new.items() if k not in initial_fields}=={k:v for k,v in expected.items() if k not in initial_fields}
    normalized=deepcopy(after)
    normalized['recruit']=expected
    passive=reconcile(before,normalized)
    post={'round':5,'candidateSha256':sha(CANDIDATE),'readOnlyPostcheck':True,'unityCalled':False,
        'passed':True,'rawFailurePreserved':True,'oldReconcilerUnmodified':True,
        'scope':'Actual pending recruit exactly survives Stop/Play. ACK clears only four pending fields; exactly one free Initial pool is recorded, level0→1/day/free3 and1800000ms expiry with receipt-correlated random transition. All other recruit/history fields exact. Unmodified passive reconciler then validates complete other original fields; payment=None, no inventory/wallet/reward reissue.',
        'initialPool':initial,'passive':passive,
        'sources':[ref(OUT/name) for name in ['0005-R02-v2-restored.json','0006-R02-v2-full-restart.json','0008-R02-pointer-UIRecruitCall-ResultCloseClick.json','0009-R02-v2-acknowledged.json']]}
    write(OUT/'R02-independent-readonly-postcheck.json',post)
    raw=read(OUT/'case-results.json')
    prior=read(HERE/'REVIEWED-CASES-TOTAL04.json')
    plan=read(HERE/'TOTAL05-EXECUTION-PLAN.json')
    selected=set(plan['selected'])
    restoration=read(OUT/'Q07-actual-post-restore.json')
    assert restoration['typedAndCompleteNamespaceMirrorsExact'] and not restoration['activeBackup']
    assert not any(restoration['editor'][k] for k in ('isPaused','isPlaying','isPlayingOrWillChangePlaymode'))
    assert read(OUT/'final-console.json')['totalCount']==0
    assert restoration['candidate']['fileCount']==9429 and not restoration['candidate']['changed']
    numeric=read(OUT/'independent-current-semantic-and-speed/results.json')
    if isinstance(numeric,list):numeric={'cases':numeric}
    assert numeric['cases'] and all(case['passed'] for case in numeric['cases'])
    natural=read(OUT/'natural-final-preferences.json')
    saved=json.loads(natural['home.homeentity.village'])
    receipts={key:row for key,row in saved['heroExperienceReceipts'].items() if row['heroId']==129}
    assert saved['growth']['129']=={'star':1,'level':2,'exp':840} and len(receipts)==14
    assert (OUT/'natural-final-preferences.json').read_bytes()==(OUT/'natural-battled-preferences.json').read_bytes()
    natural_proof={
        'round':5,'candidate':ref(CANDIDATE),'heroId':129,'growth':saved['growth']['129'],
        'actualSources':14,'priorEarnedSources':13,'currentNewSources':1,'syntheticExperience':0,'seedSelection':False,
        'checkpoint':ref(OUT/'natural-final-preferences.json'),'grownCheckpoint':ref(OUT/'natural-grown-preferences.json'),
        'battleCheckpoint':ref(OUT/'natural-battled-preferences.json'),'receipts':receipts,
        'priorExactInput':ref(HERE/'TOTAL05-REUSE-CHECKPOINTS.json'),
        'newRealSource':ref(OUT/'0245-E01-natural-new-experience-source.json'),
        'currentTrace':ref(OUT/'natural-experience-native.jsonl'),
        'currentAllSourceHashes':ref(OUT/'0248-E01-cumulative-real-source-final-hashes.json'),
        'memberConsumer':ref(OUT/'0257-E09-actual-member-growth-consumer.json'),
        'actualSettle':ref(OUT/'0260-E09-actual-settled-report.json'),
        'restartedFinalEqualsBattled':True,'Q05StandaloneFinalHrefFlowExecuted':False,
        'businessChain':'Prior legal recruit chain→exact earned13 resume→one actual new hunt60→129level2→attributes→actual deployment/new battle/result/town→normal full Stop/Play. Temporary acceptance source only; real user profile restored separately.'}
    write(OUT/'NATURAL-14-PROVENANCE.json',natural_proof)
    # Preserve the independent media snapshot at this collation time if its live index later gains a diagnostic addendum.
    media=HERE/'UI-DYNAMIC-TOTAL05.json'
    report=HERE/'UI-DYNAMIC-TOTAL05.md'
    for original,snapshot in [(media,OUT/'independent-media-report-at-stop.json'),
                              (report,OUT/'independent-media-report-at-stop.md')]:
        if not snapshot.exists():snapshot.write_bytes(original.read_bytes())
    offline_q={
        'Q01':{'status':'passed','execution':'offline-after-safe-stop','evidence':[ref(OUT/'Q01-offline-formal-source-projection.json'),ref(LIB/'HeroSystem/completion/delivery-index-total-05.json')],
               'scope':'Independent current formal fields:57heroes/3420levels/100calllevels/41pools and specified original FightPlay fields. Frozen source/export/binding logs linked; not new authoring.'},
        'Q02':{'status':'passed','execution':'cleanup-read-and-frozen-compile-evidence','evidence':[ref(OUT/'final-console.json'),ref(LIB/'HeroSystem/completion/delivery-index-total-05.json')],
               'scope':'Error totalCount0 after same-session cleanup; delivery index preserves current Unity compile. No Console cleared.'},
        'Q03':{'status':'passed','execution':'independent-dotnet-offline-after-safe-stop','evidence':[ref(OUT/'independent-current-code-and-architecture/verification.json')],
               'scope':'Actual337 non-generated current source files; code/architecture exit0 and0error. Existing10review manual disposition bound in conventions.'},
        'Q04':{'status':'passed','execution':'pre-execution-manual-source-signature-readonly-bound','evidence':[ref(HERE/'CONVENTIONS-TOTAL05.json')],
               'scope':'Targeted code/original mechanisms/saved resource conventions signature only, not dynamic pass.'},
        'Q05':{'status':'incomplete','execution':'not-run-after-root-stop','evidence':[ref(OUT/'NATURAL-14-PROVENANCE.json')],
               'scope':'E01/E04/E09/E10 actual129 business chain preserved. Q05 standalone final combined125href+restart handler not executed; unchanged L evidence stays its own scope.'},
        'Q06':{'status':'failed','execution':'independent-readonly-media-signature','evidence':[ref(OUT/'independent-media-report-at-stop.json'),ref(OUT/'independent-media-report-at-stop.md')],
               'scope':'Recruitment fixes/natural129/B02 representative visible; required isolated native/feedback boundaries incomplete. No extra recording.'},
        'Q07':{'status':'passed','execution':'same-output-recovery-only-no-new-Session-or-Play','evidence':[ref(OUT/'Q07-actual-post-restore.json'),ref(OUT/'restoration-summary.json'),ref(OUT/'interruption-control.json')],
               'scope':'Original Ctrl+C killed launcher without finally. Reattach existing output/backups only, End/EndTrace, mature restore_latest, all7/typed mirrors exact, Stopped/unpaused/no backup, Console0,9429unchanged.'}}
    write(OUT/'Q-OFFLINE-AND-RESTORATION-REVIEW.json',offline_q)
    rows=[]
    for old_case in prior['cases']:
        identity=old_case['id']
        terminal=raw.get(identity)
        status=terminal.get('status') if terminal else 'not-run'
        category='executed-functional'
        if identity not in selected:
            status='passed';category='unchanged-input-reuse'
        if identity=='R02':status='passed';category='actual-output-readonly-postcheck-raw-tool-failure-retained'
        if identity=='B03':status='incomplete';category='serial-tool-window-miss-and-unrun-forge'
        if identity in ('B08','B09'):status='incomplete';category='internal-state-passed-original-media-not-visible'
        if identity=='B10':status='incomplete';category='root-interrupted-same-visibility-dependency'
        if identity in ('B11','B12'):status='incomplete';category='not-run-shared-native-precondition-blocked'
        if identity in offline_q:status=offline_q[identity]['status'];category=offline_q[identity]['execution']
        rows.append({'id':identity,'reviewedStatus':status,'category':category,'selectedForFinalRound':identity in selected,
                     'rawStatus':terminal.get('status') if terminal else 'not-run',
                     'rawResult':terminal,'priorUnchangedEvidence':old_case if identity not in selected else None,
                     'offlineReview':offline_q.get(identity),
                     'uiDynamicSignedByFunctionStatus':False})
    assert len(rows)==55
    ledger={'round':5,'completionRound':2,'status':'failed','candidate':ref(CANDIDATE),'rawRecordsUnmodified':True,
            'selected32OriginalPlan':ref(HERE/'TOTAL05-EXECUTION-PLAN.json'),'cases':rows,
            'originalPlanDescriptionCorrection':'R11 handler is detached request rejection, not Calling cancellation. Plan/source and hash remain original; R06skip/R12StopPlay carry actual affected presentation evidence.',
            'noFurtherAcceptanceRoundAuthorized':True}
    write(HERE/'REVIEWED-CASES-TOTAL05.json',ledger)
    tools=[
        {'id':'TOOL05-01','issue':'Initial runpy launcher omitted completion sys.path; stopped before Session/Unity. Normal script entry launched the sole144432 Session.','resolved':True},
        {'id':'TOOL05-02','issue':'Old R02 passive reconciler rejects legitimate first Initial pool after old-v2 ACK.','resolvedByReadOnlyActualEvidence':ref(OUT/'R02-independent-readonly-postcheck.json'),'rawFailurePreserved':True},
        {'id':'TOOL05-03','issue':'B03 navigated/opened/closed Inn before waiting short Dining window. Actual145 debit17 and later NoFood seen, handler timed out; serial forge part never reached.','notProductFailureEstablished':True},
        {'id':'TOOL05-04','issue':'Cold-Login isolated native visibility scalar reportedtrue while original B08/B09 videos remainLogin. Exact root cause unresolved; normal actual battle visible.','sharedRequiredEvidenceBlocked':True},
        {'id':'TOOL05-05','issue':'Runner had no asynchronous media-block inlet, automatically queued B09/B10 after common visual failure. Root required stop; no source/handler modification or further replay.','independentToolSchedulingDefect':True},
        {'id':'TOOL05-06','issue':'Originalexec Ctrl+C ended Python/FFmpeg without running finally; B10 capture.json remainsrecording/exitunknown and MP4 moov absent.','safeRecovery':ref(OUT/'Q07-actual-post-restore.json'),'lastCapture':ref(OUT/'B10-interrupted-original-video-readonly-validation.json')},
        {'id':'TOOL05-07','issue':'R11 impact narrative mislabeled detached rejection as Calling cancel; corrected in reviewed ledger only, original plan hash retained.','noInventedR11Movie':True}]
    gaps=[
        {'id':'GAP05-01','cases':['B03'],'detail':'Hospital samevisit paid/restart/712→1425/Actor13/original145 and world departure-return valid; identifiable+713 original feedback not visually signed.'},
        {'id':'GAP05-02','cases':['B03'],'detail':'Inn actual entry/debit17 observed; exact full same-visit restart/recovery visual chain incomplete. Forge buyer/filter/counter/result feedback not executed because serial tool flow stopped, not because Inn product blocked.'},
        {'id':'GAP05-03','cases':['B08','B09','B10','B11','B12'],'detail':'Multi-animation/multiplecast/Hide/Lightning/157 delegated child-play/elementals/speeds/replay/no-reroll and audio advancing samples/cleanup remain incomplete in actual native visible proof. B08/B09 internal completion/no-commit is retained separately. B10partial interrupted; B11/B12 never began.'},
        {'id':'GAP05-04','cases':['Q05'],'detail':'Natural129 chain E01/E04/E09/E10 completed, but Q05 independent combined finalhref/restart handler not executed after root stop.'}]
    defects={'round':5,'candidate':ref(CANDIDATE),'overall':'failed-required-evidence-incomplete',
             'newConfirmedProductDefects':[],'productBoundary':'No new product defect established by independent final media at this collation. Prior04 UI repairs are only closed within actual visible/source scope; not a whole-delivery pass.',
             'toolFailures':tools,'evidenceGaps':gaps,
             'newUserInstruction':{'quote':'重启看下又没损失','owner':'root','scope':'One bounded Editor restart diagnosis authorized after acceptance stopped; not a reset/new acceptance round or full replay. Independent media still seesLogin/Loading throughout9.429s. Restart did not eliminate this observed isolated display problem; exact root cause unresolved. Independent reviewer does not operate Unity.',
                'independentMedia':ref(HERE/'UI-DYNAMIC-EDITOR-RESTART-DIAGNOSTIC.json')}}
    write(HERE/'DEFECTS-TOTAL05.json',defects)
    evidence=[]
    for path in sorted(OUT.glob('*.json')):
        if path.name not in ('EVIDENCE-INDEX-TOTAL05.json',):evidence.append(ref(path))
    for path in [HERE/'CONVENTIONS-TOTAL05.json',HERE/'TOTAL05-REUSE-CHECKPOINTS.json',HERE/'REVIEWED-CASES-TOTAL04.json',
                 OUT/'independent-current-code-and-architecture/verification.json',OUT/'independent-current-semantic-and-speed/results.json',
                 HERE/'UI-DYNAMIC-TOTAL05.json',HERE/'UI-DYNAMIC-TOTAL05.md',
                 HERE/'UI-DYNAMIC-EDITOR-RESTART-DIAGNOSTIC.json',HERE/'UI-DYNAMIC-EDITOR-RESTART-DIAGNOSTIC.md']:
        evidence.append(ref(path))
    for path in sorted((OUT/'user-requested-editor-restart').glob('*.json')):
        evidence.append(ref(path))
    write(HERE/'EVIDENCE-INDEX-TOTAL05.json',{'round':5,'soleSessionOutput':str(OUT),'records':evidence,
          'lastB10NotClosed':True,'userAuthorizedRootDiagnosticSeparateFromAcceptance':True})
    verdict={'round':5,'completionRound':2,'status':'failed','passed':False,'deliveryComplete':False,
             'candidate':ref(CANDIDATE),'soleSessionOutput':str(OUT),'roundStartedUtc':read(OUT/'round-start.json')['utc'],
             'closed':True,'unityLeaseReturned':True,'safeStopUtc':restoration['editor']['respondedAtUtc'],
             'restoration':restoration,'errorConsoleCount':0,'noRemainingPythonOrRecorderProcess':True,
             'natural129':ref(OUT/'NATURAL-14-PROVENANCE.json'),'numeric144Passed':len(numeric['cases']),
             'reviewedCases':ref(HERE/'REVIEWED-CASES-TOTAL05.json'),'issues':ref(HERE/'DEFECTS-TOTAL05.json'),
             'evidence':ref(HERE/'EVIDENCE-INDEX-TOTAL05.json'),'mediaSnapshot':ref(OUT/'independent-media-report-at-stop.json'),
             'rawCaseResultsLeftUnchanged':True,'noSixthRound':True,
             'postAcceptanceUserRestartDiagnostic':{'independentMedia':ref(HERE/'UI-DYNAMIC-EDITOR-RESTART-DIAGNOSTIC.json'),
                'rootRestoration':ref(OUT/'user-requested-editor-restart/restoration-summary.json'),
                'rootFinalEditor':ref(OUT/'user-requested-editor-restart/final-editor.json'),
                'candidateAfterRestart':ref(OUT/'user-requested-editor-restart/candidate-after-editor-restart.json'),
                'separateFromAcceptanceRound':True,'businessRerun':False},
             'diagnosis':'Actual natural and145 business battles visible; isolated coldLogin movies showLogin despite internal visibletrue. User-authorized root-only bounded Editor restart diagnosis also remainedLogin/Loading throughout9.429s; restart did not eliminate that observed isolated display problem. Exact root cause unresolved; no complete acceptance inference.'}
    write(HERE/'VERDICT-TOTAL05.json',verdict)
    print(json.dumps({'status':'failed','reviewedCases':len(rows),'passed':sum(row['reviewedStatus']=='passed' for row in rows),
        'incomplete':sum(row['reviewedStatus']=='incomplete' for row in rows),'failed':sum(row['reviewedStatus']=='failed' for row in rows),
        'verdict':ref(HERE/'VERDICT-TOTAL05.json')},ensure_ascii=False,indent=2))


if __name__=='__main__':
    main()
