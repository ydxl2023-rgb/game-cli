"""Decode actual skill-name and buff text contracts without touching frozen Unity assets."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
source_decoder = HERE.parent / 'battle-text-source/decode.py'
environment = {'__file__': str(HERE / 'decode.py')}
script = source_decoder.read_text(encoding='utf8')
exec(script[:script.index('components = [')], environment)
items = environment['items']
component = environment['scope']['component']
names = ['SkillName', 'BattleText_Buff']
components = [component(row) for package in items.values() for row in package.values()
              if row['kind'] == 3 and row['name'] in names]
numeric_sources = json.loads((HERE.parent / 'battle-text-source/source.json').read_text(encoding='utf8'))
components = [next((source for source in numeric_sources['components'] if source['name'] == row['name']), row)
              for row in components]
output = {'status': 'decoded-original-inputs-only; Unity remains exclusively owned by independent reviewer',
          'packages': environment['package_records'], 'components': components,
          'methods': [{'path': path, 'sha256': hashlib.sha256((ROOT / path).read_bytes()).hexdigest()}
                      for path in ['research/code-study/managed/decompiled/HotUpdate/Battle/BattleUtility.cs',
                                   'research/code-study/managed/decompiled/HotUpdate/Battle/BattleCharacterEntity.cs']]}
(HERE / 'source.json').write_text(json.dumps(output, ensure_ascii=False, indent=2) + '\n', encoding='utf8')
for row in components:
    print(json.dumps(row, ensure_ascii=False))
