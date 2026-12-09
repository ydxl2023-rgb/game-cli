"""Freeze the complete inherited delivery plus the native item/transition correction for independent review."""
from pathlib import Path
from datetime import datetime, timezone
import hashlib
import json

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
baseline = json.loads((HERE / 'CANDIDATE-native-final11.json').read_text(encoding='utf8'))
previous = {ROOT / row['path'] for row in baseline['files']}
paths = {path for path in previous if path.exists()}
for folder in ('client/Assets/Scripts', 'client/Assets/Editor', 'client/Assets/Data/Jsons/Excels'):
    paths.update(path for path in (ROOT / folder).rglob('*') if path.is_file())
for name in ('common_bg_21', 'shop_title_1', 'common_bg_6_8'):
    for suffix in ('.png', '.png.meta'):
        paths.add(ROOT / 'client/Assets/Data/Widgets/Common/Icons' / (name + suffix))
paths.update(path for path in (HERE / 'map-item-assets').rglob('*') if path.is_file())
for relative in (
        'config/propCommonText.xlsx', 'config/propLanguage.xlsx',
        'tools/shop-ui/design.py', 'tools/shop-ui/imports.json', 'tools/shop-ui/UIShopOffer.materials.json',
        'tools/recruit/design.py', 'tools/recruit/UIBattleEntry.materials.json',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIManager.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UICommonItem.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/MTimers.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UIScreenFocusView.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/SceneManager.cs',
        'research/code-study/managed/decompiled/HotUpdate/Zombie/UILoadingFadeOutView.cs',
        'research/code-study/managed/decompiled/unitask/Cysharp.Threading.Tasks/UniTask.cs'):
    paths.add(ROOT / relative)
for name in ('prepare_map_items.py', 'calibrate_loading.py', 'verify_transition.py', 'encode_capture.py',
             'freeze_map_items.py', 'MAP-ITEM-SOURCE.md', 'MAP-ITEM-IMPLEMENTATION.md',
             'IRIS-PIXEL-SOURCE.md', 'IRIS-OPEN-INDEPENDENT.md'):
    paths.add(HERE / name)
for case in ('dev-map-items-transition-1', 'dev-map-items-transition-2', 'dev-map-items-transition-3',
             'dev-map-items-final', 'dev-map-items-final-regen'):
    paths.add(ROOT / 'tools/first-battle/fidelity/acceptance' / case / 'run.py')
paths.add(HERE / 'map-item-fix/author.py')
for path in paths:
    if not path.is_file():
        raise FileNotFoundError(path)
record = {
    'label': 'native-final12-common-items-and-source-sequential-screenfocus-loading',
    'createdUtc': datetime.now(timezone.utc).isoformat(),
    'originalAccountRecovered': False,
    'wholeGoalAccepted': False,
    'reviewScope': ['Actual map item quality0, tier/crop/list/backing/caption and source motion ownership',
                    'Actual sequential jump/run and queued first-open ScreenFocus',
                    'Source pixel-unit conversion and one-second loading reveal',
                    'Final full strong route and quick reentry during the new asynchronous presentation'],
    'disclosedAdaptations': ['1080 source render width inferred from two independent pixel fits and project design',
                             'Recorded loading hold1.34s replaces unavailable original network/asset latency',
                             'Coroutine queue adapter covers first ScreenFocus open with Main cached; original custom PlayerLoop phase unavailable'],
    'partialPresentation': ['Direct original map curve adapter remains unproven against unavailable external CurveSampler',
                            'Complete attack/hit/VFX frame equivalence remains incomplete',
                            'Non-reference aspect close-button layout limitation remains'],
    'removedPaths': sorted(path.relative_to(ROOT).as_posix() for path in previous if not path.exists()),
    'files': [{'path': path.relative_to(ROOT).as_posix(),
               'sha256': hashlib.sha256(path.read_bytes()).hexdigest()} for path in sorted(paths)]
}
target = HERE / 'CANDIDATE-native-final12.json'
target.write_text(json.dumps(record, indent=2), encoding='utf8')
print(json.dumps({'files': len(record['files']), 'removed': record['removedPaths'],
                  'sha256': hashlib.sha256(target.read_bytes()).hexdigest()}))
