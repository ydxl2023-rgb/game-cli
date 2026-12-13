"""Resolve only hero-page art and measured controller states from the supplied FGUI packages."""
import argparse
import hashlib
import json
from pathlib import Path
import sys

from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT / 'tools/first-battle/fidelity/exact'))
sys.path.insert(0, str(ROOT / 'tools/opening'))
import decode_ui
from audit_original_ui import package

UI = ROOT / 'extracted-resources'
FG = UI / 'fairygui'
PREFIX = 'Assets/Data/Widgets/Hero/Images/'


def table(name):
    return json.loads((ROOT / f'research/config-study/tables/tb{name}.json').read_text(encoding='utf8'))


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def prepare(apply):
    sizes = {}
    for name in ['hero', 'common', 'commonicon', 'functionicon']:
        decode_ui.load_package(name)
        source = UI / f'assets/data/ui/atlas/{name}/{name}_fui.bytes'
        for item in package(source, [])['images']:
            if 'scale9Grid' in item:
                x, y, w, h = item['scale9Grid']
                sizes[item['name']] = [x, item['height'] - y - h, item['width'] - x - w, y]
    components = {}
    for entries in decode_ui.ITEMS.values():
        for entry in entries.values():
            if entry['kind'] == 3 and entry['name'] in {
                    'HeroMainPage', 'HeroDeployListCom', 'HeroMainCom', 'HeroDetailPage', 'HeroDetailStarCom',
                    'HeroDetailFragCom', 'TradeSelectButton', 'HeroStar', 'HeroAttrDetailPage', 'HeroUpStarDetailPage',
                    'HeroStarUpPage', 'RewardPanel', 'HeroBottomTab', 'HeroFragmentBar2', 'NewHeroPage'}:
                components[entry['name']] = decode_ui.component(entry)

    def gear(component, child):
        row = components[component]
        key = next(node for node in row['children'] if node['name'] == child)['gears'][0]
        result = []
        for page, _ in row['controllers'][key['controller']]['pages']:
            url = key['values'].get(page, key['default'])
            result.append(decode_ui.ITEMS[url[5:13]][url[13:]]['name'])
        return result

    art = dict(stars=gear('HeroStar', 'icon'), cards=gear('HeroMainCom', 'bg'),
               ribbons=gear('HeroMainCom', 'n40'), qualities=gear('HeroDetailPage', 'qualityIcon'))
    names = set('''hero_bg_29 hero_bg_29_0 hero_bg_8_1 hero_bg_8_2 hero_bg_8_3 hero_bg_16 hero_bg_23
        hero_bg_27 hero_bg_28 hero_bg_28_0 hero_button_1 hero_button_2 hero_icon_6_0 hub_button_4
        common_bg_9_3 common_bg_9_2 common_bg_9_1 common_bg_16 common_bg_14 common_bg_8_0 common_bg_6
        common_bg_6_6 common_bg_26 common_bg_26_0 common_bg_4_5 common_bg_5 common_title_14_11
        common_title_24 common_title_21 common_button_1 common_button_2 common_button_5_1 common_button_7
        common_button_10 common_icon_5_3 common_icon_3_2 common_icon_4 common_icon_12 common_icon_16
        common_icon_19 common_icon_5_5 common_line_1 common_line_5 Function_21 Function_60 Function_61
        Function_66 zhiye_00 common_title_14 card_0_0'''.split())
    for group in art.values():
        names.update(group)
    for value in ['0', '01', '06', '03', '04', '05']:
        names.update(['zhiye_' + value, 'zhiye_' + value + '_1', 'zhiye_' + value + '_0'])
    heroes = table('hero')
    items = {row['Id']: row for row in table('item')}
    portraits = {}
    models = {}
    for row in heroes:
        names.add(row['HalfIcon'].split('/')[-1])
        names.add(row['BodyIcon'].split('/')[-1])
        portraits[str(row['ID'])] = items[row['ChipID']]['Icon'].split('/')[-1]
        names.add(portraits[str(row['ID'])])
        model = row['FightModel'][0].split('/')[0]
        skeleton = f'Assets/Data/Scenes/Town/Spine/{model}/Skeleton.asset'
        if (ROOT / 'client' / skeleton).exists():
            models[str(row['ID'])] = skeleton
    models['138'] = 'Assets/Data/Scenes/FirstBattle/hero_20038/Skeleton.asset'
    models['145'] = 'Assets/Data/Scenes/Town/Spine/hero_20045/Skeleton.asset'
    spine = []
    for suffix in ['.png', '.atlas.txt', '.skel.bytes']:
        file = 'hero_20045' + suffix
        path = UI / 'assets/data/spines/hero_20045' / file
        target = ROOT / 'client' / Path(models['145']).parent / file
        if apply:
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(path.read_bytes())
        spine.append(dict(source=path.relative_to(ROOT).as_posix(), sha256=sha(path),
                          path=target.relative_to(ROOT / 'client').as_posix()))
    names.update(['hero_icon_06', 'hero_icon_11', 'hero_icon_01', 'hero_icon_04'])
    skills = {sid for row in table('herostarmaptoskilllist') for ids in row['StarMapToSkillList'].values() for sid in ids}
    names.update(row['Icon'].split('/')[-1] for row in table('heroskill') if row['ID'] in skills)
    files = {}
    for folder in ['Hero', 'Common', 'CommonIcon', 'CharacterIcon', 'SkillIcon/Hero', 'FunctionIcon']:
        for path in (FG / folder).rglob('*.png'):
            if path.stem in names:
                files[path.stem] = path
    assert not names - files.keys(), sorted(names - files.keys())
    for path in (UI / 'assets/data/ui/background').glob('hero_bg_*.png'):
        files[path.stem] = path
    assets = []
    for name, path in sorted(files.items()):
        row = dict(name=name, source=path.relative_to(ROOT).as_posix(), sha256=sha(path),
                   path=PREFIX + name + '.png', border=sizes.get(name, [0] * 4))
        metadata = json.loads(path.with_suffix('.json').read_text(encoding='utf8')) if FG in path.parents else {}
        sprite = metadata.get('sprite')
        if sprite:
            row.update(sourceId=metadata['id'], offset=sprite['offset'], originalSize=sprite['original_size'])
        if apply:
            target = ROOT / 'client' / row['path']
            target.parent.mkdir(parents=True, exist_ok=True)
            with Image.open(path) as source:
                if sprite and list(source.size) != sprite['original_size']:
                    canvas = Image.new('RGBA', sprite['original_size'])
                    canvas.paste(source.convert('RGBA'), sprite['offset'])
                    canvas.save(target)
                else:
                    target.write_bytes(path.read_bytes())
            row['outputSHA256'] = sha(target)
        assets.append(row)
    generated = ROOT / 'client' / PREFIX / 'hero_bg_3.png'
    assets.append(dict(name='hero_bg_3', source=generated.relative_to(ROOT).as_posix(),
                       origin='User-approved generated terrace, based on hero_bg_2 and hero_bg_4',
                       path=PREFIX+'hero_bg_3.png', sha256=sha(generated), outputSHA256=sha(generated),
                       border=[0,0,0,0]))
    if apply:
        output = HERE / 'hero-assets.json'
        data = dict(assets=assets, spine=spine, models=models, chips=portraits, **art)
        output.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding='utf8')
        evidence = ROOT / 'client/Library/GameCLI/HeroSystem/hero-components.json'
        evidence.parent.mkdir(parents=True, exist_ok=True)
        evidence.write_text(json.dumps(components, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(dict(images=len(assets), models=len(models), skills=len(skills), components=len(components))))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    prepare(parser.parse_args().apply)
