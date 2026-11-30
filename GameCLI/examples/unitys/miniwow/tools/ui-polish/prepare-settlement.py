"""Retain original settlement configuration and provenance for the village preview."""
from pathlib import Path
import hashlib
import json
import shutil

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).parent
source = json.loads((OUT / 'settlement-source.json').read_text(encoding='utf8'))
original = json.loads((ROOT / 'research/config-study/tables/tbguildlevel.json').read_text(encoding='utf8'))
source['columns'] = source['columns'][:6] + [
    ['NamePath', 'string', '原等级名称图片'], ['RankPath', 'string', '原等级背景'],
    ['RankLevelPath', 'string', '原等级标识']]
source['columns'][5][1] = 'int'
for slot in range(1, 4):
    source['columns'] += [[f'Benefit{slot}Path', 'string', '原晋升预览图标'],
                          [f'Benefit{slot}TextID', 'int', '晋升预览语言ID']]
source['languages'] = [row for row in source['languages'] if row[0] < 309153]
imports = []

def resource(uri):
    package, name = uri.removeprefix('ui://').split('/')
    files = list((ROOT / 'extracted-resources/fairygui' / package).rglob(name + '.png'))
    assert len(files) == 1, uri
    path = files[0]
    target = 'Assets/Data/Widgets/Home/Settlement/' + name + '.png'
    destination = ROOT / 'client' / target
    destination.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(path, destination)
    imports.append(dict(source=path.relative_to(ROOT).as_posix(), destination=target,
                        sha256=hashlib.sha256(path.read_bytes()).hexdigest(), use='Original settlement preview'))
    return target

for row, definition in zip(source['rows'], original):
    assert row[0] == definition['ID']
    row[6:] = [resource(definition[key]) for key in ['Name', 'RankIcon', 'RankLevelIcon']]
    for slot in range(3):
        if slot >= len(definition['Icons']):
            row += ['', 0]
            continue
        benefit = definition['Icons'][slot]
        text_id = 309200 + definition['ID'] * 3 + slot
        row += [resource(benefit['Icon']), text_id]
        source['languages'].append([text_id, f'TEXT_SETTLEMENT_BENEFIT_{definition["ID"]}_{slot+1}', benefit['Title']])
source['languages'] += [
    [309153, 'TEXT_SETTLEMENT_TITLE', '村庄晋升'],
    [309154, 'TEXT_SETTLEMENT_PREVIEW', '晋升预览'],
    [309155, 'TEXT_SETTLEMENT_REQUIREMENTS', '晋升条件'],
    [309156, 'TEXT_SETTLEMENT_UPGRADE', '晋升'],
    [309157, 'TEXT_SETTLEMENT_TASK', '完成章节任务{0}'],
    [309158, 'TEXT_SETTLEMENT_BOSS', '通关关卡{0}'],
    [309159, 'TEXT_SETTLEMENT_UNMET', '条件未达成'],
    [309160, 'TEXT_SETTLEMENT_GOLD', '金币不足，请前往税收获取'],
    [309161, 'TEXT_BUILDING_TASK_REQUIREMENT', '升级条件: <color=#FD2B2B>完成章节任务{0}</color>']]
(OUT / 'settlement-source.json').write_text(json.dumps(source, ensure_ascii=False, indent=2), encoding='utf8')
(OUT / 'settlement-imports.json').write_text(json.dumps(imports, ensure_ascii=False, indent=2), encoding='utf8')
print(f'Prepared {len(original)} original settlement previews.')
