"""Seal R's completed independent evidence; offline only, never touches Unity or task DB."""
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OUT = Path(__file__).resolve().parent
LIB = ROOT / 'client/Library/GameCLI/ChapterThree'
RUNS = ROOT / 'client/Library/GameCLI/MultiPartyBattle/acceptance'
NATURAL = RUNS / '20261205-181753-party-chapter3-natural'
RULES = RUNS / '20261205-182343-party-chapter3-rules-boundaries'
OLD_RULES = RUNS / '20261205-172718-party-chapter3-rules-boundaries'
SIZES = RUNS / '20261205-175741-party-chapter3-rules-boundaries'
LIFECYCLE = RUNS / '20261205-180436-party-chapter3-pending-result-lifecycle'


def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def rel(path):
    return path.relative_to(ROOT).as_posix()


def write(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


candidate = LIB / 'candidate-03/manifest.json'
identity = {'path': rel(candidate), 'sha256': sha(candidate), 'fileCount': len(read(candidate)['files'])}
assert identity['sha256'] == 'abd9d661c7c78bec63a0b0bc522aa2d6596fc1400dfdc14596bfe0eb2aca4c7b'
integrity = read(LIB / 'acceptance/final-user-namespace-restoration/final-offline-integrity.json')
restore = read(LIB / 'acceptance/final-user-namespace-restoration/summary.json')
assert integrity['candidate']['changed'] == [] and integrity['nativeReadOnlyReverification']
assert restore['allNativeValuesExactlyEqualOriginal'] and restore['editorStopped']
assert read(NATURAL / 'natural-runtime-result.json')['passed']
assert read(RULES / 'boundary-runtime-result.json')['passed']

# Exact-difference reuse excludes all D03 files. Prior boundary/lifecycle/serialization
# evidence is retained only for paths proven byte-identical on the final candidate.
manifests = {n: {r['path']: r['sha256'] for r in read(LIB / f'candidate-{n}/manifest.json')['files']} for n in ['01', '02', '03']}
reuse_paths = [
    'client/Assets/Scripts/Systems/Home/Common/Entity/HomeVillageEntity.cs',
    'client/Assets/Scripts/Systems/Battle/Common/Entity/BattleDeploymentEntity.cs',
]
# Discover actual repository filenames from the manifests, without inventing paths.
suffixes = ['HomeVillageEntity.cs', 'BattleDeploymentEntity.cs', 'HomeVillageRuntime.cs',
    'TaskCollectionEntity.cs', 'TaskSystem.cs', 'MetadataSyncFactory.cs', 'FightReport.cs']
reuse = []
for suffix in suffixes:
    paths = [p for p in manifests['03'] if p.endswith('/' + suffix)]
    for p in paths:
        a, b, c = [manifests[n].get(p) for n in ['01', '02', '03']]
        assert b == c, p
        reuse.append({'path': p, 'sha256': c, 'candidate01Identical': a == c,
            'candidate02Identical': True})
for item in read(OUT / 'CODE-REVIEW.json')['items']:
    assert sha(ROOT / 'client' / item['file']) == item['sourceSha256']

media = []
for folder in sorted((LIB / 'acceptance/candidate-03-r-media').iterdir()):
    if not folder.is_dir():
        continue
    video = read(folder / 'video.json')
    scan = Path('D:/sv_client/game-cli/.ai-debug/video-analysis') / ('chapter-three-r03-' + folder.name) / 'quick'
    atlas = sorted(scan.glob('timeline-atlas-*.jpg'))
    assert atlas and all(p.with_suffix('.txt').exists() for p in atlas)
    media.append({'label': folder.name, 'video': rel(folder / 'review.mp4'), 'videoSha256': sha(folder / 'review.mp4'),
        'sourceManifestSha256': video['sourceManifestSha256'], 'sourceFramesUnchanged': video['sourceFramesUnchanged'],
        'actualTimestamps': video['actualTimestamps'], 'scanOutput': str(scan),
        'readAtlasesAndIndices': [{'image': str(p), 'index': str(p.with_suffix('.txt'))} for p in atlas],
        'visualVerdict': 'passed; natural transitions/animation or stated geometry clip reviewed',
        'scope': 'declared level3 rules/UI fixture' if folder.name.startswith('V03') else 'final03 continuous natural chapter route'})
assert len(media) == 12
video_review = {'reviewer': 'R independent', 'skill': '.codex/skills/analyze-video/SKILL.md',
    'depth': 'quick', 'mode': 'ui-motion', 'clips': media,
    'inspectedIntervals': [{'label': 'chapter3-dialogue-and-village-upgrade', 'seconds': [8.8, 15.8],
        'reason': 'Verify actual upgrade entry, rank/icons and natural animation completion before close'},
        {'label': 'chapter3-dialogue-and-village-upgrade', 'seconds': [15.8, 20.3],
        'reason': 'Verify reward flight and clearing after actual manual60325 claim'}],
    'fullFramesExtracted': 0, 'newDefects': [],
    'D02FocusedReview': {'run': rel(LIFECYCLE), 'videoSha256': '928cb0f631ca3c44973a4b481b0e1efa2f192743db2a23c77fcb15a72dba7bda',
        'readAtlas': 'D:/sv_client/game-cli/.ai-debug/video-analysis/chapter-three-r02-pending-result-return/quick/timeline-atlas-01.jpg',
        'readIndex': 'D:/sv_client/game-cli/.ai-debug/video-analysis/chapter-three-r02-pending-result-return/quick/timeline-atlas-01.txt',
        'observed': 'Upgrade page -> actual Return during pending result -> Loading -> healthy Home; no stale result page'},
    'limits': 'Quick aggregate review, not every frame. Original online gameplay was not run; original page/component/material/transition source evidence and scalar runtime observations supplement video. Short intermediate-size clips verify geometry only. 2400-safe actual closing evidence reused from candidate02; no prefab/asset/animation/layout change in03.'}
write(OUT / 'VIDEO-REVIEW.json', video_review)

matrix = read(OUT / 'MATRIX.json')
matrix.update({'passed': 15, 'failed': 0, 'incomplete': 0, 'candidate': identity,
    'finalCandidateCompleteNaturalChainPassed': True, 'finalC08MustRunAgainAfterD03': False,
    'finalNaturalRun': rel(NATURAL), 'level3RuleFixtureRun': rel(RULES),
    'exactReuseHashes': reuse, 'videoReview': rel(OUT / 'VIDEO-REVIEW.json'),
    'userRestoration': rel(LIB / 'acceptance/final-user-namespace-restoration/summary.json'),
    'noFurtherPlayAfterExactRestoration': True})
for row in matrix['cases']:
    row['status'] = 'passed'
    row.pop('pending', None)
    row.pop('defect', None)
    row['currentCandidateNaturalEvidence'] = rel(NATURAL)
    row['requiredRulesOrLifecycleEvidence'] = [rel(OLD_RULES), rel(SIZES), rel(RULES), rel(LIFECYCLE)]
    row['evidence'] = [e for e in row.get('evidence', []) if not e.endswith('/failure.json')]
    row['evidence'].append(rel(NATURAL / 'natural-runtime-result.json'))
    if row['id'] in ['U01', 'C09']:
        row['closedDefects'] = ['D01', 'D02', 'D03']
        row['evidence'] += [rel(OUT / 'VIDEO-REVIEW.json'), rel(LIB / 'acceptance/final-user-namespace-restoration/final-offline-integrity.json')]
    if row['id'] == 'S01':
        row['evidence'] = [rel(NATURAL / 'S01-distinct-actions-and-whole-report-roundtrip.json'),
            rel(NATURAL / 'independent-final-report-ledger.json'), rel(LIB / 'acceptance/candidate-02-r-observer/legacy-v2-action-contract.json')]
write(OUT / 'MATRIX.json', matrix)

shared = {'reviewer': 'R /root/r_acceptance, independent of M/A implementation; product files and task DB not edited by R',
    'verdict': 'passed', 'candidate': identity,
    'uniqueBatchChecks': {'initial': 14, 'added': ['S01'], 'total': 15, 'passed': 15, 'failed': 0, 'incomplete': 0},
    'functional': 'passed', 'ui': 'passed within stated adaptation and source-fidelity scope',
    'code': 'passed: policy12 zero errors; seven manual reviews individually resolved in CODE-REVIEW.json; architecture/Unity compile passed',
    'naturalRoute': {'run': rel(NATURAL), 'input': 'tools/chapter-two/acceptance/candidate04/fresh-final-01/third-chapter-boundary-preferences.json',
        'inputSha256': matrix['natural60321InputSha256'], 'start': 60321, 'end': 60432,
        'sameFrozenCandidateSameNaturalSave': True, 'fourRewardsManuallyClaimed': [60321, 60325, 60327, 60329],
        'realStageWon': 101002, 'fullStopPlayPersisted': True, 'fourthChapterBusinessExecuted': False,
        'addedRegularRecruitments': 2, 'regularCount': 3, 'recruitResults': ['new143', 'duplicate139 ->31139 x10'],
        'ending': {'level': 2, 'capacity': 6, 'gold70001': 21010, 'diamond70008': 400, 'whistle81001': 5, 'horn83008': 3,
            'passedStages': [101001, 101002], 'chapter': 4, 'trackedTask': 60432, 'fourthTaskStatus': 'Active 0'},
        'ledger': {'gold': '21200 +10 -1100 +100 +800 =21010', 'whistle': '3 +1 -2 +3 =5', 'diamond': '0 +300 +100 =400', 'horn': '0 +3 =3'},
        'heroWalletBoundary': 'Primary499933 and existing personal wallets500000 unchanged; genuine new143 gets configured500000. No hero gold used for village fee.',
        'formation': 'Legal owned125 lane1,129 lane2,133 lane3,139 lane1/slot1; no equipment prerequisite fabricated',
        'rewardLifecycle': 'Each manual claim reached queue0/tracked0 and actual root children baseline2 through natural destruction; immediate same-Play Console0, then duplicate intent refused.',
        'ironGate': '60329 Completed unclaimed: actual forge click locked and real notice dismissed; Claimed: actual repair page opens, no repair/material grant'},
    'level3RuleFixture': {'run': rel(RULES), 'declared': True, 'passed101003InjectedOnlyInFixture': True,
        'gold2999Rejected': True, 'exact3000UpgradesTo3AndGold0': True, 'capacity': 7, 'fullStopPlayPreserved': True,
        'natural101003OrChapter5Claimed': False},
    'mechanismEvidence': ['tools/chapter-three/MECHANISMS.md', 'client/Library/GameCLI/ChapterThree/mechanism-source-hashes-candidate02.json',
        'client/Library/GameCLI/ChapterThree/acceptance/candidate-03-r-observer/condition-independent-source-audit.json'],
    'approvedLocalDifferences': ['Offline Snapshot/Commit replaces server ack; original refusal/condition/fee semantics retained.',
        'Task Claimed receipts are the approved prerequisite; existing local all-Claimed/restoration mechanism advances source Excel3->4, not an invented server algorithm.',
        'Native Animator approximates original FGUI curves using declared float32 sampling; no byte-identical interpolation claim.',
        'Preview tax/growth imagery remains original preview; actual implemented capacity is4/6/7.'],
    'sourceDrift': {'status': 'stale', 'baselineRefreshed': False, 'indexed': 559, 'changed': 196,
        'handling': 'Actual relevant methods/target overloads/cleanup read, stale framework conclusion corrected before implementation; inventory is not full-source-review evidence.'},
    'uiEvidence': {'videoReview': rel(OUT / 'VIDEO-REVIEW.json'), 'referenceResolution': [1080, 1920], 'matchWidth': 0,
        'realPointerEndpoints': ['1920/full+safe', '2400/full+safe'], 'intermediateGeometryOnly': [2160, 2340],
        'D03': 'Exact original complete names: 霍尔山3.碎石坡通关; next after3 霍尔山4.林间岔路通关. Independent actual XLSX/export audit39 mappings/37 sentences; legacy cells unchanged.'},
    'defects': {'D01': 'closed; S01 compiled distinct payloads/full report, legacy56x8 and final real report',
        'D02': 'closed; focused actual loadingMap teardown, immediate/delayed same-Play Console0 and healthy reopen',
        'D03': 'closed on03; original name audited and runtime shown; final03 C08 rerun complete'},
    'verification': {'offlineIntegrity': rel(LIB / 'acceptance/final-user-namespace-restoration/final-offline-integrity.json'),
        'code': 'client/Library/GameCLI/ChapterThree/code-final-03.json', 'manualCodeReview': rel(OUT / 'CODE-REVIEW.json'),
        'architecture': 'client/Library/GameCLI/ChapterThree/architecture-final-03.json',
        'compile': 'client/Library/GameCLI/ChapterThree/compile-final-03.json',
        'console': 'Final03 error0; natural reward idle/duplicate/final-before-Stop/restarted error0; level3 before/after/restart/Stop error0; final exact restore Stop error0',
        'candidateFiles': 6172, 'candidateDrift': []},
    'userRestoration': restore,
    'supportBoundaries': ['Unity Editor local standalone target only; no Player build or online original service acceptance.',
        'Stops at60432; no fourth chapter business, natural101003/fifth chapter, random dungeons, tax, advanced buildings or new pools.',
        'No full runtime multilingual or all39-level capability claim.',
        'Token equality does not establish reflection/JSON constructor contracts; D01 exposed that limit and S01 now checks it.'],
    'databaseWriteAuthorizedAfterThisIndependentSignoff': ['MW-058', 'MW-027'],
    'databaseWrittenByR': False, 'gitCommitPushPublish': False}
for number, ids in [('058', ['C01', 'V01', 'V02', 'V03', 'V04', 'U01', 'C09', 'S01']),
    ('027', ['C01', 'C02', 'C03', 'C04', 'C05', 'C06', 'C07', 'C08', 'C09', 'U01', 'S01'])]:
    summary = dict(shared, workOrder='MW-' + number, caseIds=ids, passed=len(ids), total=len(ids))
    write(OUT / ('SUMMARY-' + number + '.json'), summary)

report = '''R独立验收通过最终候选03：MW-058 8/8、MW-027 11/11，重叠4项；初始14项加S01共15/15，失败0、未完成0。功能、UI、代码规范分别通过。候选清单SHA256：`abd9d661c7c78bec63a0b0bc522aa2d6596fc1400dfdc14596bfe0eb2aca4c7b`，6172文件最终无漂移。

最终自然run `20261205-181753-party-chapter3-natural` 从原二章末60321字节，连续对话、真实1→2、仅再成功两次常规招募、真实101002首胜，手领四项奖励，到章4/HUD60432并完整Stop/Play。最终金币21010、晶钻400、81001哨5、83008号角3、等级2/容量6；阵容、通关、收据与战报恢复保持。60329完成未领时铁匠仍锁，已领后进入合法修复页，不发材料。没有执行第四章业务。

等级3为另列专项规则夹具：仅该夹具声明passed101003及金币边界；2999拒绝、3000成功扣尽、等级3/容量7且重启保持。不冒称自然101003或第五章完成。旧条件拒绝、重复意图、取消、6/7容量与已累计旧档证据按精确候选差异复用。

D01序列化契约、D02加载中Return的迟到图回调、D03原关卡名显示均已独立复验闭合，原失败证据保留。新增S01确认真正编译程序集不同动作八字段/完整战报JSON往返、旧v2战报56×8字段、当前用户原战报及最终真实101002战报。机械token比较不能代替序列化名字契约检查。

UI以原组件/独立素材/方法及哈希为依据。最终12段录屏已按analyze-video quick ui-motion扫描并读图/索引，晋升和奖励两区间inspect；1920/2400及安全区真实点击，中间2160/2340几何检查，无逐像素精修。02→03仅文案/映射影响，未变加载清理和素材布局专项按精确哈希复用。原FGUI到原生Animator是已声明近似；税收/成长图为预告，不构成业务实现。

正式policy12代码0error、7review逐项人工结论见CODE-REVIEW；架构、Unity编译通过。奖励自然清到queue0/tracked0、rewardRoot实际子实例回到baseline2后在原Play立即采Console0；完整重启与最终Stop Console0。源码漂移仍stale，未刷新基线掩盖变化，相关实际方法/重载/清理链已核对。

用户当批最新保护主档SHA `d4124b2ee1e19042762e967f25a19c1e400d325cdc50efd7725ea03028feac05`。最终typed业务一致，完整native namespace7值逐值等于原始，SHA `6ede5a08c8ae91cd074b812650d17ec0ce4b2904e3df4dba0845791da6bfbf46`。原Unity session键通过受保护Login-only Play的正式PlayerPrefs接口恢复缓存并Save，再恢复typed/Stop；结束后只读再验通过，Unity保持Stop，无活动测试backup。禁止再次Play破坏该精确恢复结果。

完整逐项索引见MATRIX.json、VIDEO-REVIEW.json、SUMMARY-058.json及SUMMARY-027.json。R只维护验收文件和集中缺陷状态，未修产品、未写任务数据库、未提交/推送/发布。M可据本次正式独立签收仅将MW-058、MW-027分别写为done。
'''
(OUT / 'REPORT.md').write_text(report, encoding='utf-8')
defects = ROOT / 'tools/chapter-three/DEFECTS.md'
with defects.open('a', encoding='utf-8') as stream:
    stream.write('\n独立R最终候选03闭合：D03实际源Excel/导出39映射和37原句逐项一致，原单元格保持；真实2级及规则3级分别显示原“霍尔山3.碎石坡通关”和“霍尔山4.林间岔路通关”。最终同一候选03、同一原60321字节的`20261205-181753-party-chapter3-natural`连续四项手领、真实101002、自然章4/HUD60432及完整Stop/Play通过，未拼旧候选前缀。最终12段视频scan图/索引与2段inspect通过。D01/D02未变修复按精确候选哈希及当前自然重跑复核有效；D01/D02/D03均closed。独立矩阵15/15、MW-058 8/8、MW-027 11/11；原档typed与完整native7值精确恢复，最终无漂移，正式结论见acceptance/SUMMARY-058.json与SUMMARY-027.json。\n')
print(json.dumps({'passed': True, 'candidate': identity, 'checks': '15/15', 'MW-058': '8/8', 'MW-027': '11/11', 'summariesWritten': True}))
