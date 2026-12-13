"""Prepare only the existing representatives' original portrait consumer bindings.

Use the established native HeroHead mask, loader offset and quality controller,
without writing Assets, generated configuration or changing business readiness.
"""
import hashlib
import json
from pathlib import Path
import sys

from PIL import Image, ImageChops

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
WORK = ROOT / 'client/Library/GameCLI/HeroSystem/completion/fixes/consumer-bindings'
sys.path.insert(0, str(ROOT / 'tools/first-battle/fidelity/exact'))
import decode_ui


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    WORK.mkdir(parents=True, exist_ok=True)
    source = ROOT / 'extracted-resources/fairygui'
    imports = []
    identities = []

    def native(path):
        meta = json.loads(path.with_suffix('.json').read_bytes())
        assert meta['crop_orientation'] == 'upright', path
        sprite = meta['sprite']
        canvas = Image.new('RGBA', sprite['original_size'])
        with Image.open(path) as packed:
            canvas.alpha_composite(packed.convert('RGBA'), tuple(sprite['offset'][:2]))
        identities.append(dict(path=str(path), sha256=sha(path), metadataSha256=sha(path.with_suffix('.json'))))
        return canvas

    def stage(image, name):
        output = WORK / name
        image.save(output)
        destination = 'Assets/Data/Widgets/Common/Icons/' + name
        imports.append(dict(source=str(output), destination=destination, sha256=sha(output)))
        return destination

    decode_ui.load_package('common')
    head = next(decode_ui.component(row) for package in decode_ui.ITEMS.values() for row in package.values()
                if row['kind'] == 3 and row['name'] == 'HeroHead')
    backing = next(row for row in head['children'] if row['name'] == 'n0')
    gear = backing['gears'][0]
    frames = []
    for page, _ in head['controllers'][0]['pages']:
        url = gear['values'].get(page, gear['default'])
        name = decode_ui.ITEMS[url[5:13]][url[13:]]['name']
        frames.append(name)

    resource = HERE / 'representative-resources.json'
    report = json.loads(resource.read_bytes())
    heroes = {row['ID']: row for row in json.loads((ROOT / 'research/config-study/tables/tbhero.json').read_bytes())}
    mask = native(source / 'Common/images/hero_head_01.png')
    qualities = {heroes[row['heroId']]['HeroQuality']['value'] for row in report['models']}
    frame_paths = {quality: stage(native(source / 'Common/images' / (frames[quality] + '.png')),
                                 'hero_head_quality_' + str(quality) + '_native.png') for quality in qualities}
    rows = []
    for model in report['models']:
        hero = heroes[model['heroId']]
        name = hero['HeadIcon'].split('/')[-1]
        raw = native(source / 'CharacterIcon/HeroHead' / (name + '.png'))
        raw_path = stage(raw, name + '_raw.png')
        raw.putalpha(ImageChops.multiply(raw.getchannel('A'), mask.getchannel('A')))
        icon = Image.new('RGBA', (head['width'], head['height']))
        loader = next(row for row in head['children'] if row['name'] == 'icon')
        icon.alpha_composite(raw, (loader['x'], loader['y']))
        footer = stage(icon, name + '_native.png')
        body = 'Assets/Data/Widgets/Hero/Images/' + hero['BodyIcon'].split('/')[-1] + '.png'
        assert (ROOT / 'client' / body).is_file()
        mesh = next(row for row in model['nodes'] if any(item['type'] == 'MeshRenderer' for item in row['components']))
        rows.append(dict(heroId=hero['ID'], quality=hero['HeroQuality']['value'], head=footer, raw=raw_path,
                         frame=frame_paths[hero['HeroQuality']['value']], body=body,
                         bodySha256=sha(ROOT / 'client' / body), gatheringPartScale=mesh['scale']['y']))
    report['consumerImports'] = imports
    report['consumerPortraits'] = rows
    resource.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf8')
    head_paths = {row['heroId']: row['raw'] for row in rows}
    frame_paths_by_hero = {row['heroId']: row['frame'] for row in rows}
    installed = json.loads((ROOT / 'client/Assets/Data/Jsons/Excels/BlacksmithHeroConfig.bytes').read_bytes())['data']
    source_rows = []
    for hero in heroes.values():
        body = 'Assets/Data/Widgets/Hero/Images/' + hero['BodyIcon'].split('/')[-1] + '.png'
        assert (ROOT / 'client' / body).is_file()
        row = dict(ID=hero['ID'], BodyIconPath=installed[str(hero['ID'])].get('BodyIconPath') or body)
        if hero['ID'] in head_paths:
            row['HeadIconPath'] = head_paths[hero['ID']]
            row['HeadFramePath'] = frame_paths_by_hero[hero['ID']]
        source_rows.append(row)
    plan = dict(sheets=[dict(file='propBlacksmith.xlsx', sheet='BlacksmithHero', fields=[], rows=source_rows)],
                source='Original own BodyIcon; reuse the 57 already imported MW-069 Hero/Images assets. '
                       'Own raw HeadIcon for the existing eight native representatives only.',
                assetRollout=False)
    (WORK / 'static-consumers-plan.json').write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding='utf8')
    evidence = dict(sourceComponent=head, qualityFrames=frames, sourceImages=identities, imports=imports, rows=rows,
                    scope='Existing eight native representatives only; business flags unchanged',
                    reference='build_layout.py native_sprite and HeroHead (-33,-34), 160x160; original HeroHead quality gear')
    (WORK / 'source-and-bindings.json').write_text(json.dumps(evidence, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps(dict(portraits=len(rows), imports=len(imports), output=str(WORK))))


if __name__ == '__main__':
    main()
