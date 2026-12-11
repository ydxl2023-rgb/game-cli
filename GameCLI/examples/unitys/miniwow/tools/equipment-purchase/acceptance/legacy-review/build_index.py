"""Read-only evidence audit; writes only this review directory."""
import datetime
import base64
import hashlib
import json
import subprocess
from pathlib import Path

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[3]
RUN = ROOT / 'client/Library/GameCLI/MultiPartyBattle/acceptance/20261206-174440-party-dungeon-runtime-declared-boundaries'


def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def record(path):
    return dict(path=path.relative_to(ROOT).as_posix(), bytes=path.stat().st_size, sha256=sha(path))


def preserves(source, target):
    if isinstance(source, dict):
        return isinstance(target, dict) and all(k in target and preserves(v, target[k]) for k, v in source.items())
    if isinstance(source, list):
        return isinstance(target, list) and len(source) == len(target) and all(preserves(a, b) for a, b in zip(source, target))
    return source == target


def version_keys(value):
    found = []
    if isinstance(value, dict):
        if 'ruleVersion' in value or 'formatVersion' in value:
            found.append({k: value[k] for k in ('stageId', 'ruleVersion', 'formatVersion') if k in value})
        for item in value.values():
            if isinstance(item, (dict, list)):
                found += version_keys(item)
    elif isinstance(value, list):
        for item in value:
            found += version_keys(item)
    return found


archives = []
for i in range(4):
    path = RUN / f'actual-archive-roundtrip-{i}.json'
    data = read(path)
    source = Path(data['path'])
    source_data = read(source)
    keys = ['stageId', 'ruleVersion', 'formatVersion', 'oldFieldsPreserved', 'canonicalCaptureEqual',
            'playbackActions', 'playbackDefinitionsPresent', 'liveAggregateUnchanged', 'sourceSha256']
    archives.append(dict(output=record(path), source=record(source), historicalResult={k: data[k] for k in keys},
                         sourceHashMatches=sha(source) == data['sourceSha256'],
                         embeddedSourceMatchesInput=data['source'] == source_data,
                         originalFieldsPreservedRechecked=preserves(source_data, data['typed']),
                         canonicalCaptureRechecked=data['typed'] == data['captured'],
                         evidenceKind='retained prior independent Unity run; this audit does not execute Unity'))

manifest_paths = {
    'dungeon05': ROOT / 'client/Library/GameCLI/DungeonTaxBatch/candidate05/manifest.json',
    **{f'equipment0{i}': ROOT / f'client/Library/GameCLI/EquipmentPurchase/candidate0{i}/manifest.json' for i in range(1, 5)}
}
manifests = {k: read(p) for k, p in manifest_paths.items()}
maps = {k: {row['path']: row['sha256'] for row in v['files']} for k, v in manifests.items()}


def diff(a, b):
    left, right = maps[a], maps[b]
    return dict(before=a, after=b, unchanged=sum(left[k] == right[k] for k in left.keys() & right.keys()),
                changed=[dict(path=k, before=left[k], after=right[k]) for k in sorted(left.keys() & right.keys()) if left[k] != right[k]],
                added=sorted(right.keys() - left.keys()), removed=sorted(left.keys() - right.keys()))


current_mismatches = [dict(path=rel, expected=expected, actual=sha(ROOT / rel) if (ROOT / rel).is_file() else None)
                      for rel, expected in maps['equipment04'].items() if not (ROOT / rel).is_file() or sha(ROOT / rel) != expected]

unchanged_contracts = [
    'client/Assets/Scripts/Systems/BattleEntry/FightReport.cs',
    'client/Assets/Scripts/Systems/BattleEntry/FightRuleSnapshot.cs',
    'client/Assets/Scripts/Systems/BattleEntry/FightResolver.cs',
    'client/Assets/Scripts/Systems/Home/HomeVillageEntity.Dungeon.cs',
    'client/Assets/Scripts/Systems/Explore/ExploreEntity.RandomEvent.cs',
    'client/Assets/Scripts/Systems/Explore/ExploreRandomEvent.cs',
    'client/LocalPackages/com.oathx.entity/Runtime/XEntity.cs',
    'client/LocalPackages/com.oathx.entity/Runtime/XEntityManager.cs',
]
contracts = []
for rel in unchanged_contracts:
    contracts.append(dict(path=rel, presentInBoth=rel in maps['dungeon05'] and rel in maps['equipment04'],
                          unchanged=rel in maps['dungeon05'] and maps['dungeon05'].get(rel) == maps['equipment04'].get(rel),
                          dungeon05=maps['dungeon05'].get(rel), equipment04=maps['equipment04'].get(rel)))

current_runs = []
for name in ['20261207-122616-party-equipment-purchase-boundary-postcommit-restart',
             '20261207-115619-party-equipment-purchase-boundary-rest-tax',
             '20261207-121849-party-equipment-purchase-boundary-insufficient']:
    run = ROOT / 'client/Library/GameCLI/MultiPartyBattle/acceptance' / name
    loaded = read(run / 'exact-input-actually-loaded.json')
    restored_native = read(run / 'full-native-namespace-restored.json')
    protected_native = read(ROOT / 'client/Library/GameCLI/EquipmentPurchase/20261207-current-user-protected/full-native-namespace-stopped.json')
    restored_village = base64.b64decode(restored_native['home.homeentity.village_h2293210690']['value']).decode('utf8').rstrip('\0')
    protected_typed = read(ROOT / 'client/Library/GameCLI/EquipmentPurchase/20261207-current-user-protected/typed-after-normal-return.json')
    current_runs.append(dict(run=run.relative_to(ROOT).as_posix(),
                             evidenceKind='parent R retained candidate04 independent execution; read-only audit here',
                             candidateBefore=read(run / 'candidate-before.json'),
                             candidateAfter=read(run / 'candidate-after.json'),
                             loadedLastFightVersions=version_keys(loaded['save'].get('lastFight')),
                             loadedLastFightEqualsProtected=loaded['save'].get('lastFight') == json.loads(protected_typed['home.homeentity.village'])['lastFight'],
                             fullNativeRestoredEqualsProtected=restored_native == protected_native,
                             restoredProductionVillageTextEqualsProtected=restored_village == protected_typed['home.homeentity.village'],
                             restoration=read(run / 'restoration-summary.json'),
                             editor=read(run / 'final-editor-status.json'),
                             scopedResult=read(run / 'scoped-result.json'),
                             files=[record(run / fn) for fn in ['candidate-before.json', 'candidate-after.json',
                                 'exact-input-actually-loaded.json', 'typed-restored.json', 'full-native-namespace-restored.json', 'restoration-summary.json',
                                 'final-editor-status.json', 'scoped-result.json']]))

historical_manifest = ROOT / 'client/Library/GameCLI/DungeonTaxBatch/candidate04/manifest.json'
historical_map = {row['path']: row['sha256'] for row in read(historical_manifest)['files']}
historical_playback_dependencies = [dict(path=k, historical=historical_map[k], current=maps['equipment04'].get(k),
                                       unchanged=historical_map[k] == maps['equipment04'].get(k))
    for k in sorted(historical_map) if any(token in k.lower() for token in ['fightreport.cs', 'fightmodel', 'fightplay'])]


def declaration(text, marker):
    start = text.index(marker)
    opening = text.index('{', start)
    level = 1
    end = opening + 1
    while level:
        level += (text[end] == '{') - (text[end] == '}')
        end += 1
    return text[start:end].replace('\r\n', '\n')


dispatch_rel = 'client/Assets/Scripts/Systems/Explore/ExploreDispatchSave.cs'
historical_dispatch = subprocess.check_output(['git', 'show', 'HEAD:GameCLI/examples/unitys/miniwow/' + dispatch_rel])
current_dispatch = (ROOT / dispatch_rel).read_text(encoding='utf8')
old_enum = declaration(historical_dispatch.decode(), 'public enum ExploreDispatchPhase')
new_enum = declaration(current_dispatch, 'public enum ExploreDispatchPhase')
def enum_names(text):
    return [line.strip().rstrip(',') for line in text.splitlines()[2:-1] if line.strip() and not line.strip().startswith('///')]
old_names, new_names = enum_names(old_enum), enum_names(new_enum)
blacksmith_base = ROOT / 'tools/equipment-purchase/b/workspace/base/BlacksmithEntity.cs'
blacksmith_rel = 'client/Assets/Scripts/Systems/Blacksmith/BlacksmithEntity.cs'
schema_checks = dict(
    historicalDispatchSource=dict(gitRef=subprocess.check_output(['git','rev-parse','HEAD']).decode().strip(),
                                  path=dispatch_rel, sha256=hashlib.sha256(historical_dispatch).hexdigest(),
                                  hashMatchesDungeon05=hashlib.sha256(historical_dispatch).hexdigest() == maps['dungeon05'][dispatch_rel]),
    oldDispatchEnum=old_names, currentDispatchEnum=new_names,
    oldNumericIdentitiesPreserved=new_names[:len(old_names)] == old_names,
    onlyAppendedRecalling=new_names == old_names + ['Recalling'],
    dispatchSaveClassUnchanged=declaration(historical_dispatch.decode(), 'public sealed class ExploreDispatchSave') == declaration(current_dispatch, 'public sealed class ExploreDispatchSave'),
    blacksmithBase=dict(**record(blacksmith_base), hashMatchesDungeon05=sha(blacksmith_base) == maps['dungeon05'][blacksmith_rel]),
    blacksmithSaveClassUnchanged=declaration(blacksmith_base.read_text(encoding='utf8'), 'public sealed class BlacksmithSave') == declaration((ROOT / blacksmith_rel).read_text(encoding='utf8'), 'public sealed class BlacksmithSave'))

review_sources = [
 'tools/next-capability-batch/acceptance/FixedBattleReviewObserver.cs',
 'tools/dungeon-tax-batch/acceptance/run_runtime_cases.py',
 'client/Assets/Scripts/Systems/Home/HomeVillageEntity.cs',
 'client/Assets/Scripts/Systems/Home/HomeVillageEntity.Dungeon.cs',
 'client/Assets/Scripts/Systems/Home/HomeEntity.cs',
 'client/Assets/Scripts/Systems/Home/HomeRuntime.cs',
 'client/Assets/Scripts/Systems/Home/HomeVillageRuntime.cs',
 'client/Assets/Scripts/Systems/Home/HomeTaxRuntime.cs',
 'client/Assets/Scripts/Systems/Home/HomeEquipmentPurchaseRuntime.cs',
 'client/Assets/Scripts/Systems/Actor/ActorEntity.cs',
 'client/Assets/Scripts/Systems/BattleEntry/FightReport.cs',
 'client/Assets/Scripts/Systems/BattleEntry/BattleEntryEntity.cs',
 'client/Assets/Scripts/Systems/Explore/ExploreEntity.Dispatch.cs',
 'client/Assets/Scripts/Systems/Explore/ExploreDispatchSave.cs',
 'client/Assets/Scripts/Systems/Blacksmith/BlacksmithEntity.cs',
 'client/Assets/Scripts/Systems/Blacksmith/BlacksmithSystem.cs',
 'client/LocalPackages/com.oathx.entity/Runtime/XEntity.cs',
 'client/LocalPackages/com.oathx.entity/Runtime/XEntityManager.cs',
 'client/Library/PackageCache/com.unity.nuget.newtonsoft-json@3.2.1/package.json',
 'client/Library/PackageCache/com.unity.nuget.newtonsoft-json@3.2.1/Runtime/Newtonsoft.Json.xml']

protected = ROOT / 'client/Library/GameCLI/EquipmentPurchase/20261207-current-user-protected/typed-after-normal-return.json'
typed = read(protected)
village = json.loads(typed['home.homeentity.village'])
result = dict(schemaVersion=1, auditedUtc=datetime.datetime.now(datetime.timezone.utc).isoformat(),
              scope='rule2/3 format3/4/5 retained evidence reuse under equipment-purchase candidate04',
              noUnityOrNativeNamespaceOperations=True,
              historicalRoundTrips=archives,
              manifests={k: dict(**record(v), files=len(manifests[k]['files'])) for k, v in manifest_paths.items()},
              exactDiffs=[diff('dungeon05', 'equipment04'), diff('equipment01', 'equipment02'),
                          diff('equipment02', 'equipment03'), diff('equipment03', 'equipment04')],
              candidate04CurrentFileMismatches=current_mismatches,
              unchangedContractSources=contracts,
              historicalRunCandidate=dict(**record(historical_manifest), before=read(RUN / 'candidate-before.json'),
                                          after=read(RUN / 'candidate-after.json')),
              historicalPlaybackDependencies=historical_playback_dependencies,
              currentCandidate04Evidence=current_runs,
              schemaChecks=schema_checks,
              reviewedSourceHashes=[record(ROOT / rel) for rel in review_sources],
              protectedInput=dict(**record(protected), lastFightVersions=version_keys(village.get('lastFight')),
                                  blacksmithSaveKeys=sorted(village.get('blacksmith', {})),
                                  runtimeReservationFieldsAbsent='orders' not in village.get('blacksmith', {}),
                                  evidenceKind='read protected file only; restoration execution belongs to parent R'),
              developmentDrift=dict(**record(OUT / 'development-drift.json'), status=read(OUT / 'development-drift.json')['status'],
                                    changedCount=len(read(OUT / 'development-drift.json')['changed']), baselineRefreshed=False))
(OUT / 'INDEX.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf8')
print(json.dumps(dict(archives=[dict(versions=[a['historicalResult']['ruleVersion'],a['historicalResult']['formatVersion']],
                                   actions=a['historicalResult']['playbackActions'], sourceHashMatches=a['sourceHashMatches'],
                                   preserved=a['originalFieldsPreservedRechecked'], canonical=a['canonicalCaptureRechecked']) for a in archives],
                      mismatches=current_mismatches, contracts=contracts,
                      changed=len(result['exactDiffs'][0]['changed']), added=len(result['exactDiffs'][0]['added']),
                      removed=len(result['exactDiffs'][0]['removed']), protected=result['protectedInput']),ensure_ascii=False,indent=2))
