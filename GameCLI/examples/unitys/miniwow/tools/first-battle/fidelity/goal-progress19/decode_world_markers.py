"""Read original passive building markers without touching Unity or frozen inputs."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
PRODUCT = HERE.parents[3]
decoder = HERE.parent / 'exact/decode_ui.py'
namespace = {'__file__': str(decoder)}
text = decoder.read_text(encoding='utf-8')
exec(text[:text.index('\ntargets = ')], namespace)
names = {'BuildingTitleBubble', 'BuildingPeopleBubble', 'BuildingResTipsBubble'}
components = []
for entries in namespace['ITEMS'].values():
    for item in entries.values():
        if item['kind'] == 3 and item['name'] in names:
            component = namespace['component'](item)
            reader = namespace['Reader'](item['raw'])
            reader.strings = item['strings']
            assert reader.seek(0, 0)
            start = reader.pos
            size = [reader.read('i'), reader.read('i')]
            limits = [reader.read('i') for _ in range(4)] if reader.read('B') else None
            has_pivot = bool(reader.read('B'))
            pivot = [reader.read('f'), reader.read('f')] if has_pivot else [0.0, 0.0]
            anchor = bool(reader.read('B')) if has_pivot else False
            component['rootGeometry'] = {
                'size': size, 'limits': limits, 'serializedPivot': has_pivot,
                'pivot': pivot, 'pivotAsAnchor': anchor,
                'parsedBlock0Hex': item['raw'][start:reader.pos].hex(),
                'componentRawSha256': hashlib.sha256(item['raw']).hexdigest(),
            }
            components.append(component)
assert {item['name'] for item in components} == names
evidence = {
    'scope': 'Original package geometry/controllers/gears; no Unity changes or acceptance claim',
    'packages': namespace['PACKAGES'],
    'components': components,
    'sourceHashes': {},
}
paths = [
    PRODUCT / 'research/code-study/managed/decompiled/HotUpdate/Zombie/BaseBuildingController.cs',
    PRODUCT / 'research/code-study/managed/decompiled/HotUpdate/Zombie/UIGatherHeroView.cs',
    PRODUCT / 'research/code-study/managed/decompiled/HotUpdate/Zombie/UIMainView.cs',
    PRODUCT / 'research/code-study/managed/decompiled/HotUpdate/Zombie/UIMountCom.cs',
    PRODUCT / 'tools/main-scene/scene.json',
    PRODUCT / 'client/Assets/Scripts/Systems/Home/UI/UIHomeBuildingEntries.cs',
    PRODUCT / 'client/Assets/Scripts/Systems/Home/Scene/HomeScene.cs',
    PRODUCT / 'client/Assets/Scripts/Systems/Home/VM/VMHomeBuildingEntries.cs',
    PRODUCT / 'client/Assets/Scripts/Systems/Home/HomeVillageEntity.cs',
    PRODUCT / 'client/Assets/Scripts/Systems/Hero/HeroEntity.cs',
    HERE / 'video-review/full-frame-000251155ms.png',
    HERE / 'video-review/full-frame-000252218ms.png',
    HERE.parent / 'acceptance/independent-final19-native-presentation/strong-1x/gathering-native1080.png',
    HERE.parent / 'acceptance/independent-final19-native-presentation/strong-1x/gathering-derived720.png',
]
for path in paths:
    evidence['sourceHashes'][path.relative_to(PRODUCT).as_posix()] = hashlib.sha256(path.read_bytes()).hexdigest()
scene = json.loads((PRODUCT / 'tools/main-scene/scene.json').read_text(encoding='utf-8'))
hospital = next(node for node in scene['nodes'] if node['name'] == 'Hospital_60018')
evidence['hospitalMounts'] = [node for node in scene['nodes']
                            if node.get('parent') == hospital['id']
                            and node['name'] in {'Bubble', 'PeopleBubble', 'EntranceBubble'}]
(HERE / 'original-world-markers.json').write_text(
    json.dumps(evidence, ensure_ascii=False, indent=2), encoding='utf-8')
print(json.dumps([{'name': c['name'], 'size': [c['width'], c['height']],
                   'children': len(c['children'])} for c in components]))
