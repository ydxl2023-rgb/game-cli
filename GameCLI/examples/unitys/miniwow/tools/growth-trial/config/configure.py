"""Build the new MW-040 workbook or verify its formal e2cs output. Never edits shared tables."""
import argparse
import json
from pathlib import Path

import openpyxl
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
BOOK = ROOT / 'config/propGrowthTrial.xlsx'
TABLES = ROOT / 'research/config-study/tables'
# An approved local single period, counted from the day the unlocking reward was claimed.
DURATION = 7
TEXT_START = 18400001
JUMP_TEXT = 18400056


def source(name):
    return json.loads((TABLES / ('tb' + name + '.json')).read_bytes())


def keyed(name, key='ID'):
    rows = source(name)
    result = {r[key]: r for r in rows}
    assert len(rows) == len(result)
    return result


def projected(fields, types, rows):
    schema = fields.split()
    types = types.split()
    assert len(schema) == len(types)
    assert len({row[0] for row in rows}) == len(rows)
    return types, [dict(zip(schema, row, strict=True)) for row in rows]


def pairs(items):
    return [{'Id': item['Id'], 'Num': item['Num']} for item in items]


def cell(value):
    if isinstance(value, list):
        if value and isinstance(value[0], dict):
            return ','.join('{%d,%d}' % (r['Id'], r['Num']) for r in value)
        return '{' + ','.join(map(str, value)) + '}'
    return value


def portrait(hero_id, restore=False):
    package, name = keyed('hero')[hero_id]['HeadIcon'].removeprefix('ui://').split('/')
    original = ROOT / 'extracted-resources/fairygui' / package / 'HeroHead' / (name + '.png')
    metadata = json.loads(original.with_suffix('.json').read_bytes())
    sprite = metadata['sprite']
    assert metadata['name'] == name and metadata['package_name'] == package
    assert not sprite['rotated'] and metadata['crop_orientation'] == 'upright'
    target = Path('Assets/Data/Widgets/GrowthTrial/Images') / original.name
    with Image.open(original) as packed:
        assert list(packed.size) == sprite['rect'][2:]
        canvas = Image.new('RGBA', sprite['original_size'])
        canvas.paste(packed.convert('RGBA'), sprite['offset'])
    file = ROOT / 'client' / target
    if restore and not file.exists():
        file.parent.mkdir(parents=True, exist_ok=True)
        canvas.save(file)
    if file.exists():
        with Image.open(file) as installed:
            assert installed.size == canvas.size and installed.convert('RGBA').tobytes() == canvas.tobytes()
    return target.as_posix()


def project():
    activity, = (r for r in source('activity') if r['ID']['name'] == 'TrialOfGrowth')
    entry, = (r for r in source('mainactivity') if r['Type'] == activity['ID'])
    base, = (r for r in source('activitybase') if r['ActivityType'] == activity['ID'])
    feature, = (r for r in source('featureunlock') if r['ID']['name'] == activity['ID']['name'])
    gate, = feature['UnlockNeedCondition']
    assert gate['Type']['name'] == 'ChapterTask'
    template = keyed('taskorientedactivity')[base['MainId']['MainId']]
    assert template['ID'] == activity['ID']['value'] and template['ActivityType'] == 1
    home = openpyxl.load_workbook(ROOT / 'config/Home.xlsx', read_only=True)
    button, = (r for r in home['Entries'].values if r[6] == 'GrowthTrial')
    assert entry['Icon'].split('/')[-1] == button[3]
    home.close()
    tasks = keyed('task', 'TaskID')
    progress = keyed('progresstask')
    items = keyed('item', 'Id')
    language = keyed('language')
    titles = keyed('trialofgrowth')
    texts = {
        TEXT_START: language['TrialOfGrowth_Title']['SimpleChinese'],
        TEXT_START + 1: language['TrialOfGrowth_Info']['SimpleChinese'],
        TEXT_START + 2: template['ProgressBarDescription']
    }
    for i, (key, title) in enumerate(titles.items(), TEXT_START + 3):
        assert language[key]['SimpleChinese'] == title['SimpleChinese']
        texts[i] = title['SimpleChinese']
    group_text = {k: n for n, k in enumerate(titles, TEXT_START + 3)}
    shared = openpyxl.load_workbook(ROOT / 'config/propTask.xlsx', read_only=True)
    existing = {r[0]: r for r in list(shared['Task'].values)[3:]}
    guides = {r[0] for r in list(shared['TaskGuide'].values)[3:]}
    shared.close()
    days, groups, stages = [], [], []
    rewards = set()
    selected = set()
    for day, day_tasks in template['TaskField'].items():
        ids = day_tasks['List']
        grouped = {}
        for key in ids:
            t = tasks[key]
            x = existing[key]
            assert key not in selected
            selected.add(key)
            args = t['FinishConditionValues']
            condition = t['FinishConditionType']
            assert x[5:11] == (condition['name'], condition['value'], args['$type'].split('.')[-1],
                               args.get('Param1', 0), args.get('Param2', 0), args.get('Param3', 0)), key
            assert (x[2], x[3], x[12], x[14], x[15]) == (
                t['TaskName'], t['TaskDescription'], t['FinishValue'], t['JumpType'], cell(pairs(t['Reward']))), key
            assert not t['JumpType'] or t['JumpType'] in guides, key
            grouped.setdefault(t['TaskName'], []).append(key)
            rewards.update(r['Id'] for r in t['Reward'])
        days.append([int(day), ids, [keys[0] for keys in grouped.values()]])
        for name, keys in grouped.items():
            groups.append([keys[0], name, group_text[name], keys])
    assert len(selected) == 85 and [r[1] for r in groups] == list(titles)
    scores = set()
    for key in template['ProgressBarField']:
        stage = progress[key]
        high = stage['HightCondition']
        assert high['Type']['name'] == 'PayAmount'
        scores.add(stage['ProgressItemID'])
        stages.append([key, stage['ProgressItemID'], stage['ProgressValue'], pairs(stage['Reward']),
                       stage['BoxIcon'], high['Type']['value'], high['Value'], pairs(stage['HightReward'])])
        rewards.update(r['Id'] for r in stage['Reward'] + stage['HightReward'])
    score, = scores
    assert all(any(r['Id'] == score for r in tasks[key]['Reward']) for key in selected)
    item_rows = []
    heroes = keyed('hero')
    for key in sorted(rewards):
        item = items[key]
        assert not item['AutoUse']
        hero_id = item['UseEffect'].get('HeroId', 0)
        if hero_id:
            assert item['UseEffect']['$type'].endswith('.HeroFragment')
            assert heroes[hero_id]['ChipID'] == key
        jump_id = jump_text = 0
        if item['Jump']:
            jump, = item['Jump']
            jump_id = jump['Id']
            jump_text = JUMP_TEXT
            assert jump_id in guides
            assert texts.setdefault(jump_text, jump['Desc']) == jump['Desc']
        item_rows.append([key, item['Name'], item['Icon'], item['Quality']['value'], item['Desc'],
                          item['AutoUse'], hero_id, jump_id, jump_text])
    result = {
        'GrowthTrialSetting': projected(
            'ID FeatureID RequiredTaskID EntryID MainActivityID ActivityBaseID ActivityType ShowHero ShowRelic '
            'TitleBG BG ProgressIDs ProgressBarDescriptionTextID ScoreItemID DayIDs TitleTextID InfoTextID Icon DurationDays '
            'HeadIconPath',
            'int int int int int int int int int string string List<int> int int List<int> int int string int string',
            [[template['ID'], feature['ID']['value'], gate['Value'], button[0], entry['ID'], base['ID'],
              template['ActivityType'], template['ShowHero'], template['ShowRelic'], template['TitleBG'], template['BG'],
              template['ProgressBarField'], TEXT_START + 2, score, [r[0] for r in days], TEXT_START, TEXT_START + 1,
              entry['Icon'], DURATION, portrait(template['ShowHero'])]]),
        'GrowthTrialTask': projected('ID TaskIDs GroupIDs', 'int List<int> List<int>', days),
        'GrowthTrialGroup': projected('ID Name TitleTextID TaskIDs', 'int string int List<int>', groups),
        'GrowthTrialProgress': projected(
            'ID ProgressItemID ProgressValue Rewards BoxIcon HightConditionType HightConditionValue HightRewards',
            'int int int List<int:Id,long:Num> string int int List<int:Id,long:Num>', stages),
        'GrowthTrialItem': projected('ID Name Icon Quality Desc AutoUse HeroID JumpID JumpTextID',
                                     'int string string int string bool int int int', item_rows)
    }
    return result, texts


def write(tables):
    setting, = tables['GrowthTrialSetting'][1]
    portrait(setting['ShowHero'], restore=True)
    book = openpyxl.Workbook()
    book.remove(book.active)
    for name, (types, rows) in tables.items():
        page = book.create_sheet(name)
        page.append(list(rows[0]))
        page.append(list(rows[0]))
        page.append(types)
        for row in rows:
            page.append([cell(v) for v in row.values()])
    book.save(BOOK)


def verify(tables, texts, directory):
    def read(name):
        data = json.loads((directory / (name + 'Config.bytes')).read_bytes())
        assert data['name'] == name[0].lower() + name[1:] + 'Config'
        return data['data']

    language = read('Language')
    common = read('CommonText')
    for key, value in texts.items():
        assert language[common[str(key)]['Context']] == value, key
    for name, (_, rows) in tables.items():
        data = read(name)
        assert set(data) == {str(row['ID']) for row in rows}, name
        for row in rows:
            actual = data[str(row['ID'])]
            if name == 'GrowthTrialItem':
                for key in ('Name', 'Desc'):
                    actual[key] = language.get(actual[key], actual[key])
            assert actual == row, (name, row, actual)
    task = read('Task')
    original = keyed('task', 'TaskID')
    original_guides = keyed('guidetask')
    guides = read('TaskGuide')
    display = read('TaskRewardDisplay')
    for row in tables['GrowthTrialItem'][1]:
        widget = display[str(row['ID'])]
        assert widget['IconPath'].endswith('/' + row['Icon'].split('/')[-1] + '.png'), row['ID']
        assert widget['QualityFramePath'].endswith('/common_bg_%d.png' % (21 + row['Quality'])), row['ID']
        assert widget['HeroID'] == row['HeroID'], row['ID']
    checked = set()
    for row in tables['GrowthTrialTask'][1]:
        for key in row['TaskIDs']:
            t = task[str(key)]
            src = original[key]
            args = src['FinishConditionValues']
            assert t['Name'] == src['TaskName'] and language[t['Description']] == src['TaskDescription'], key
            assert t['SourceConditionType'] == src['FinishConditionType']['value'], key
            for p in ('Param1', 'Param2', 'Param3'):
                assert t[p] == args.get(p, 0), key
            assert t['FinishValue'] == src['FinishValue'] and t['Rewards'] == pairs(src['Reward']), key
            assert t['GuideID'] == src['JumpType'], key
            guide = t['GuideID']
            while guide > 0 and guide not in checked:
                checked.add(guide)
                target = guides[str(guide)]
                source_guide = original_guides[guide]
                assert target['NextID'] == source_guide['NextID'], guide
                if source_guide['Action'] == 'Navigation':
                    path, = source_guide['ActionParam']
                    building = int(path.split('/')[0].rsplit('_', 1)[1])
                    assert target['ActionExpression'] == f'Navigate({building})', guide
                else:
                    assert target['ActionExpression'].startswith(source_guide['Action'] + '('), guide
                    assert all(arg in target['ActionExpression'] for arg in source_guide['ActionParam']), guide
                guide = target['NextID']
    setting, = tables['GrowthTrialSetting'][1]
    assert (ROOT / 'client' / setting['HeadIconPath']).is_file()
    feature = read('HomeFeature')[str(setting['FeatureID'])]
    assert feature['RequiredTaskID'] == setting['RequiredTaskID']
    print('Verified guide steps:', len(checked))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    opts = parser.add_mutually_exclusive_group()
    opts.add_argument('--write', action='store_true')
    opts.add_argument('--verify', type=Path, help='Directory containing the officially exported bytes')
    args = parser.parse_args()
    tables, texts = project()
    if args.write:
        write(tables)
    elif args.verify:
        verify(tables, texts, args.verify)
    print({name: len(rows) for name, (_, rows) in tables.items()})
