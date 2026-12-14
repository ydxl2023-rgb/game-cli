"""Stage chapter reward artwork from the source tables and reviewed product assets."""
import hashlib
import json
import openpyxl
from pathlib import Path

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[2]
COMMON = Path('Assets/Data/Widgets/Common/Icons')


def read(name):
    return json.loads((ROOT / 'research/config-study/tables' / (name + '.json')).read_bytes())


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def prepare():
    items = {row['Id']: row for row in read('tbitem')}
    tasks = {row['TaskID']: row for row in read('tbtask')}
    rewards = {reward['Id'] for group in read('tbchaptertask') for key in group['TaskId']
               for reward in tasks[key]['Reward']}
    installed = json.loads((ROOT / 'client/Assets/Data/Jsons/Excels/HomeBuildingItemConfig.bytes').read_bytes())['data']
    art = ROOT / 'extracted-resources/fairygui'
    source = ROOT / 'config/propTask.xlsx'
    book = openpyxl.load_workbook(source)
    assert book['TaskSetting']['E2'].value == 'AutoUseItemIDs'
    sheet = book['TaskRewardDisplay'] if 'TaskRewardDisplay' in book else book.create_sheet('TaskRewardDisplay')
    fields = ['ID','IconPath','QualityFramePath','Tier','Star','ShowType']
    rows = [fields, fields, ['int','string','string','int','int','int']]
    entries = []
    for key in sorted(rewards):
        item = items[key]
        package, name = item['Icon'].removeprefix('ui://').split('/')
        candidates = list((art / package).rglob(name + '.png'))
        assert len(candidates) == 1, (key,candidates)
        src = candidates[0]
        info = json.loads(src.with_suffix('.json').read_bytes())
        target = COMMON / src.name
        if str(key) in installed:
            original = installed[str(key)]
            assert original['IconSource'] == item['Icon'], (key, original['IconSource'], item['Icon'])
            target = Path(original['IconPath'])
        frame = COMMON / ('common_bg_' + str(21 + item['Quality']['value']) + '.png')
        assert (ROOT / 'client' / frame).exists()
        local = ROOT / 'client' / target
        entries.append(dict(id=key, sourceId=info['id'], source=src.relative_to(ROOT).as_posix(),
                            sha256=digest(src), destination=target.as_posix(),
                            installedSha256=digest(local) if local.exists() else None, frame=frame.as_posix()))
        rows.append([key,target.as_posix(),frame.as_posix(),item['Tier'],item['Star'],item['ShowType']['value']])
    if sheet['A1'].value:
        assert [list(row) for row in sheet.values] == [row[:sheet.max_column] for row in rows]
    for row, values in enumerate(rows,1):
        for col, value in enumerate(values,1):
            sheet.cell(row,col,value)
    assert len(entries) == 34
    (OUT / 'working').mkdir(exist_ok=True)
    book.save(OUT / 'working/propTask.xlsx')
    (OUT / 'manifest.json').write_text(json.dumps(entries, ensure_ascii=False, indent=2)+'\n',encoding='utf8')
    print('display rows',len(entries),'new images',sum(not e['installedSha256'] for e in entries))


if __name__ == '__main__':
    prepare()
