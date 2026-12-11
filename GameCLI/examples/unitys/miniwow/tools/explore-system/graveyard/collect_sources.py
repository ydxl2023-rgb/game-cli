"""Read the original sanctuary methods, table rows and authored FairyGUI data only."""
import hashlib
import importlib.util
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent


def main():
    location = ROOT / 'tools/first-battle/fidelity/exact/decode_ui.py'
    spec = importlib.util.spec_from_file_location('existing_original_ui_decoder', location)
    decoder = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(decoder)
    for package in ['common', 'building', 'main', 'hero']:
        source = ROOT / f'extracted-resources/assets/data/ui/atlas/{package}/{package}_fui.bytes'
        if source.is_file():
            decoder.load_package(package)
    decoder.ROOT = HERE / 'recovery'
    if (decoder.ROOT / 'extracted-resources/assets/data/ui/atlas/graveyard/graveyard_fui.bytes').is_file():
        decoder.load_package('graveyard')
    targets = {'GraveyardMainPage', 'GraveyardItem', 'GraveyardUpgradePage', 'BuildingPanel',
               'HeroBehaviorBubble', 'HeroHeadPro', 'CommonButtonBig', 'CommonButtonSmall'}
    components = [decoder.component(row) for rows in decoder.ITEMS.values() for row in rows.values()
                  if row['kind'] == 3 and (row['name'] in targets or 'Graveyard' in row['name'])]
    tables = {}
    table_root = ROOT / 'research/config-study/tables'
    for name, predicate in [
        ('tbbuilding', lambda row: row['ID'] == 60005),
        ('tbbuildinglevel', lambda row: 60005001 <= row['ID'] <= 60005010),
        ('tbfeatureunlock', lambda row: row['ID']['value'] == 1041),
        ('tbglobal', lambda row: True),
    ]:
        path = table_root / (name + '.json')
        rows = json.loads(path.read_text(encoding='utf8'))
        tables[name] = {'sha256': hashlib.sha256(path.read_bytes()).hexdigest(),
                        'rows': [row for row in rows if predicate(row)]}
    source_root = ROOT / 'research/code-study/managed/decompiled/HotUpdate/Zombie'
    names = ['BuildingHeroAI', 'BuildingHero', 'BuildingHeroStateGotoRebirth', 'BuildingHeroStateRebirth',
             'GraveyardProxy', 'UIGraveyardMainView', 'UIGraveyardItem', 'UIGraveyardUpgradeView',
             'UIHeroBehaviorBubble', 'ItemProxy']
    sources = {name: {'path': str((source_root / (name + '.cs')).relative_to(ROOT)),
                      'sha256': hashlib.sha256((source_root / (name + '.cs')).read_bytes()).hexdigest()}
               for name in names}
    result = {'scope': 'Original source evidence, not product acceptance or recovered server algorithms',
              'sources': sources, 'tables': tables, 'packages': decoder.PACKAGES,
              'components': components}
    output = HERE / 'source-evidence.json'
    output.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps({'output': str(output), 'components': [row['name'] for row in components],
                      'levels': len(tables['tbbuildinglevel']['rows'])}, ensure_ascii=False))


if __name__ == '__main__':
    main()
