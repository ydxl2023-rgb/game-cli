"""Decode actual original actor and Boss HUD components without touching frozen inputs."""
from pathlib import Path
import json

HERE = Path(__file__).resolve().parent
source_decoder = HERE.parent / 'battle-text-source/decode.py'
environment = {'__file__': str(HERE / 'decode_health.py')}
script = source_decoder.read_text('utf8')
exec(script[:script.index('components = [')], environment)
names = {'HpBar', 'BattleCharacterAttr', 'BossHpBar', 'BossHpCom', 'GroupBattleCom'}
components = [environment['scope']['component'](row)
              for rows in environment['items'].values() for row in rows.values()
              if row['kind'] == 3 and row['name'] in names]
assert {row['name'] for row in components} == names
output = {'scope': 'Actual decoded original component geometry/tracks only; no Unity rendering acceptance',
          'packages': environment['package_records'], 'components': components}
(HERE / 'health-components.json').write_text(json.dumps(output, ensure_ascii=False, indent=2), encoding='utf8')
print(json.dumps([{'name': row['name'], 'size': [row['width'], row['height']],
                   'children': len(row.get('children', [])),
                   'transitions': [track['name'] for track in row.get('transitions', [])]}
                  for row in components], ensure_ascii=False))
