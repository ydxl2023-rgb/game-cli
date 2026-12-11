"""Compare the integrated tables with both parents, allowing only declared text-ID moves."""
from pathlib import Path
import json
import subprocess

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'client/Library/MW024Merge'
MAIN = 'f3439906'
BRANCH = '488c155'
PREFIX = 'GameCLI/examples/unitys/miniwow/'


def previous(ref, path):
    return json.loads(subprocess.check_output(['git', 'show', ref + ':' + PREFIX + path]))


def current(path):
    return json.loads((ROOT / path).read_text(encoding='utf-8'))


plan = current('client/Library/MW024Merge/text-merge-plan.json')
mapping = {int(key): value for key, value in plan['idRemap'].items()}
common = current('client/Assets/Data/Jsons/Excels/CommonTextConfig.bytes')['data']
language = current('client/Assets/Data/Jsons/Excels/LanguageConfig.bytes')['data']
for alias, number, text in plan['additions']:
    value = common[str(number)]['Context']
    assert language.get(value, value) == text, alias
main = previous(MAIN, 'client/Assets/Data/Jsons/Excels/CommonTextConfig.bytes')['data']
main_language = previous(MAIN, 'client/Assets/Data/Jsons/Excels/LanguageConfig.bytes')['data']
for number, row in main.items():
    value = row['Context']
    expected = main_language.get(value, value)
    actual = common[number]['Context']
    assert language.get(actual, actual) == expected, number
checked = 0
for table in ('FightLane', 'FightRule', 'FightWave', 'FightModel', 'FightPlay', 'BattleEntry'):
    path = 'client/Assets/Data/Jsons/Excels/' + table + 'Config.bytes'
    before = previous(BRANCH, path)['data']
    after = current(path)['data']
    assert before.keys() == after.keys(), table
    for key, row in before.items():
        for field, value in row.items():
            expected = mapping.get(value, value) if field.endswith('TextID') and type(value) is int else value
            assert after[key][field] == expected, (table, key, field)
            checked += 1
report = {'passed': True, 'publishedMainTextsPreserved': len(main),
          'battleTextsRemapped': len(plan['additions']), 'battleConfigFieldsCompared': checked,
          'commonTextRows': len(common), 'languageRows': len(language),
          'mainParent': MAIN, 'battleParent': BRANCH,
          'sourceExport': 'normal export-scene-config with all existing verifiers',
          'numericPolicy': 'published309xxx preserved; branch-only battle319xxx'}
(OUT / 'integration-config-verification.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
print(json.dumps(report))
