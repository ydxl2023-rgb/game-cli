"""Seal offline independent preparation. Never loads a DLL into Unity or starts Play."""
import argparse
import json
from pathlib import Path
import py_compile
import re
import struct
import natural_resume
import run_batch
import suite

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
LIB = ROOT / 'client/Library/GameCLI'
CANDIDATE = LIB / 'HeroSystem/completion/candidate-total-05.json'
CANDIDATE_SHA = '68751ecfda81265715c84f648ce664a0e775443246af781ce4037f46da13b0bb'


def read(path):
    return json.loads(path.read_bytes())


def ref(path):
    return {'path': str(path), 'sha256': natural_resume.digest(path)}


def write(name, value):
    (HERE/name).write_text(json.dumps(value, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')


def main():
    assert natural_resume.digest(CANDIDATE) == CANDIDATE_SHA
    frozen = read(CANDIDATE)
    changed = [row['path'] for row in frozen['files']
               if not (ROOT/row['path']).is_file() or natural_resume.digest(ROOT/row['path']) != row['sha256']]
    assert not changed, changed
    diff_path = LIB / 'HeroSystem/completion/candidate-total-05-diff.json'
    diff = read(diff_path)
    assert len(diff['added']) == 90 and len(diff['changed']) == 28 and not diff['removed']
    old_session = LIB/'MultiPartyBattle/acceptance/20261213-123936-party-hero-completion-batch'
    prior = read(old_session/'independent-resource-consumers-total04.json')['rows']
    extra = read(LIB/'MultiPartyBattle/acceptance/20261213-132040-party-hero-completion-batch/independent-additional-resource-consumers.json')['rows'][0]
    source = Path(extra['source'])
    extra['scriptGuid'] = re.search(r'(?m)^guid: (\w+)$', Path(str(source)+'.meta').read_text()).group(1)
    catalogs=[]
    for row in prior+[extra]:
        asset=Path(row['asset'])
        body=next(block for block in re.split(r'(?m)^--- ', asset.read_text(encoding='utf-8-sig'))
                  if 'guid: '+row['scriptGuid'] in block)
        value=re.search(r'(?m)^  '+row['field']+r': ([0-9a-f]+)$',body).group(1)
        ids=list(struct.unpack('<'+'i'*(len(value)//8),bytes.fromhex(value)))
        required={132,145,152,153,155,158,161,157} if row['field']=='portraitKeys' else {145}
        assert required <= set(ids) and ids[:len(row['ids'])] == row['ids']
        catalogs.append({'asset':ref(asset),'componentGuid':row['scriptGuid'],'field':row['field'],
                         'ids':ids,'required':sorted(required),'oldPrefixPreserved':True})
    bindings=read(LIB/'HeroSystem/completion/fixes/resources-apply-final.json')['consumerBindings']
    assert len(bindings)==34 and sum(len(row['required']) for row in bindings)==267
    source_paths=[ROOT/path for path in diff['changed'] if path.endswith('.cs')]
    report={
        'passed':True,'candidateSha256':CANDIDATE_SHA,'signature':'independent-source-and-conventions-only',
        'unityCalled':False,'runtimeOrMediaPassed':False,'candidate':ref(CANDIDATE),
        'manualScope':'Actually read changed runtime SetCandidates/ShowCandidateModel/PlayCalling, RecruitCallingView SetCandidates/RefreshMainQuality/ReleaseMainQuality/ReleaseStage and original model scale authoring; UIInn.RefreshHeroes and UIBlacksmith.RefreshHeroes; resource author Key/BindServiceMounts/ReadCatalog and real original consumers. Prior exact original method/FUI source reads and ten verifier review resolutions remain scoped evidence. Not all337 manually read.',
        'mechanisms':[
            {'area':'Recruitment','original':'Original HeroCallMain model223x360, Calling count controller, raw quality effects and 原换一批 label',
             'current':'One source UI→camera/pixel scale applied to skeleton child only; ordinary UI mounts remain one; owned candidate GameObjects explicitly activated/deactivated; RawImages disabled before release and textures cleared; no pool RNG/economy/receipt changes. Dynamic visual correctness awaits final media.'},
            {'area':'World/service choices','original':'Existing actual actors and ownedHero service requests; previously paid deadlines remain authoritative',
             'current':'Inn choices WorldReady OR existing unfinished visit; Blacksmith WorldReady OR pending order OR current equipment confirmation selection. No second wallet, actor, reward source or new paid deadline.'},
            {'area':'Native resources','original':'Actual parallel key/reference arrays consumed by Array.IndexOf; actual originals per hero',
             'current':'Key appends preserve old arrays. Business145 service mounts point to actual configured actor13. Isolated eight native identities gain own portraits/models/basic/active dependencies; no added natural ownership or business resource qualification for other representatives.'}],
        'actualSourceFiles':[ref(p) for p in source_paths],
        'priorOriginalReads':[ref(HERE/'SOURCE-READS.json'),ref(HERE/'ORIGINAL-UI-READS.json')],
        'independentSevenCatalogReads':catalogs,
        'authorReadback':{'record':ref(LIB/'HeroSystem/completion/fixes/resources-apply-final.json'),
                          'catalogs':34,'requiredEntries':267,'notNativeRuntimeEvidence':True},
        'staticToolInputs':[ref(LIB/'HeroSystem/completion/fixes/runtime-verification-summary.json'),
                           ref(LIB/'HeroSystem/completion/fixes/architecture-all-owned-final.json'),
                           ref(LIB/'HeroSystem/completion/fixes/author-verification-final.json')],
        'reviewFindingsDisposition':'Nine null sites have explicit false/Locked/Invalid/MissingRewardReceiver outcomes; GamePlugin preprocessor branch Editor-only local setup versus explicit unsupported player-local route. Four OX015 in authors are editor-only assembly/asset preparation. No runtime fallback fabricated.',
        'limitations':'This signs targeted code/conventions and saved resource contracts only. Actual UI/native lifecycle, fresh user restoration and no Console errors must independently pass total05. Final delivery remains unaccepted until then.'}
    write('CONVENTIONS-TOTAL05.json',report)
    plan=read(HERE/'TOTAL05-IMPACT-PROPOSAL.json')
    selected=sorted(set(plan['selected'])|{'R11'},key=lambda key:('RTELBQ'.index(key[0]),int(key[1:])))
    args=argparse.Namespace(reuse_results=HERE/'REVIEWED-CASES-TOTAL04.json',
        reuse_checkpoints=HERE/'TOTAL05-REUSE-CHECKPOINTS.json',cases=selected)
    previous,selected_set=run_batch.validate_final_scope(args)
    for source in HERE.glob('*.py'):
        py_compile.compile(str(source),doraise=True)
    suite.validate()
    # Necessary missing-precondition paths must stop before any CLI/input/fixture access.
    for identity in ('E04','E09','E10','Q05'):
        dummy=suite.Cases(object())
        try:
            getattr(dummy,identity)()
            raise AssertionError('Missing guard '+identity)
        except suite.EvidenceIncomplete:
            pass
    dll=LIB/'HeroCompletion/independent-observers/round5-tool-preparation-03/CompletionReview.dll'
    observer=run_batch.verify_observer(dll)
    final_plan={
        'round':5,'roundStarted':False,'leaseReceived':False,'candidate':ref(CANDIDATE),'diff':ref(diff_path),
        'selected':selected,'selectedCount':len(selected),'reuse':[key for key in previous if key not in selected_set],
        'reviewedPriorResults':ref(args.reuse_results),'reuseCheckpoints':ref(args.reuse_checkpoints),
        'conventionsReview':ref(HERE/'CONVENTIONS-TOTAL05.json'),'observer':observer,
        'sourceImpact':'31 prior planned failures/affected +R11 Calling cancellation/skip/close affected by RawImage release. B03 includes hospital/world, actual145 inn/payment/restart/recovery and real forge/filter/counter/result feedback. L01–06 inputs unchanged by exact candidate diff and reused; native rooms/resource-dependent cases and Q gates repeated.',
        'noPreflightPlay':True,'noNewBusinessRound':True,'candidateFileCount':len(frozen['files']),
        'candidateDrift':changed,'offlineChecks':['all Python py_compile','55 callable handlers',
            'reviewed55 scope/failed mandatory selection','exact13 provenance and13 real frozen encounters',
            'four early missing-dependency guards','current observer external csc exit0/source/reference hashes',
            'all9429 frozen file hashes','independent seven saved catalogs with preserved old prefix'],
        'nativeViewport':'Uses actual UISystem.SetTopWidget (same NotifyOpenWidget contract), never forces alpha/order/graphics. Reads activeInHierarchy/topWidget/canvases/groups/raw textures/culling before accepting visible playback. Actual MP4 still required; failure ends scope without tool rerun.',
        'naturalInput':'E01 fixed natural-resume key immune to R05 natural checkpoint updates; starts trace at cold Login before actual Home business resumes, cumulative14+level2, no repeated8+8preparation.',
        'executionCommandAfterExplicitLease':'python run_batch.py --execute --lease-received --round 5 --manifest <candidate-total-05.json> --observer <aboveDLL> --protection <fresh063614 protection.json> --delivery-index <delivery-index-total-05.json> --conventions-review CONVENTIONS-TOTAL05.json --reuse-results REVIEWED-CASES-TOTAL04.json --reuse-checkpoints TOTAL05-REUSE-CHECKPOINTS.json --impact-note <this-plan-path+SHA> --cases '+' '.join(selected)}
    write('TOTAL05-EXECUTION-PLAN.json',final_plan)
    current={'task':'MW-070','stage':'final-total05-prepared-not-started','formalRoundStarted':False,
        'round4ClosedFailed':True,'unityCalledDuringPreparation':False,'observer':observer,
        'sources':{p.name:natural_resume.digest(p) for p in HERE.iterdir() if p.suffix in ('.py','.cs')},
        'executionPlan':ref(HERE/'TOTAL05-EXECUTION-PLAN.json'),'currentCandidate':ref(CANDIDATE)}
    write('CURRENT-TOOLS.json',current)
    write('TOTAL05-OFFLINE-CHECKS.json',{'passed':True,'unityTouched':False,'roundStarted':False,
        'observer':observer,'candidate':ref(CANDIDATE),'selectedCount':len(selected),'reusedCount':55-len(selected),
        'executionPlan':ref(HERE/'TOTAL05-EXECUTION-PLAN.json'),'currentTools':ref(HERE/'CURRENT-TOOLS.json')})
    print(json.dumps({'prepared':True,'unityTouched':False,'selected':len(selected),'reuse':55-len(selected),
                     'observer':observer,'conventions':ref(HERE/'CONVENTIONS-TOTAL05.json')},indent=2))


if __name__=='__main__':
    main()
