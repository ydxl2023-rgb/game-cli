"""Run from any directory after e2cs export. Requires Python 3, no packages."""
from collections import Counter
from pathlib import Path
import json
import re
import zipfile
import xml.etree.ElementTree as xml

root = Path(__file__).resolve().parents[3]
errors = []


def check(ok, message):
    if not ok:
        errors.append(message)


def load(name):
    filename = name + 'Config.bytes'
    data = (root / 'config/data/json' / filename).read_bytes()
    unity = (root / 'client/Assets/Data/Jsons/Excels' / filename).read_bytes()
    check(data == unity, filename + ' differs from the Unity copy')
    return {int(i): t for i, t in json.loads(data)['data'].items()}


def rows(book, sheet):
    with zipfile.ZipFile(root / 'config' / ('prop' + book + '.xlsx')) as archive:
        strings = []
        if 'xl/sharedStrings.xml' in archive.namelist():
            strings = [''.join(s.itertext()) for s in xml.fromstring(archive.read('xl/sharedStrings.xml'))]
        doc = xml.fromstring(archive.read(f'xl/worksheets/sheet{sheet}.xml'))
        for row in doc.findall('.//{*}row'):
            values = {}
            for cell in row.findall('{*}c'):
                key = cell.get('r').rstrip('0123456789')
                text = ''.join(cell.itertext())
                values[key] = strings[int(text)] if cell.get('t') == 's' else text
            if values.get('A', '').isdigit():
                yield int(values['A']), values


tasks = load('Task')
buildings = load('Building')
groups = load('WorldSpawn')
spawn_rows = dict(rows('WorldSpawn', 1))
for group_id, group in groups.items():
    target = group['TargetBuildingId']
    check(target == int(spawn_rows[group_id]['J']), f'{group_id}: spawn target differs from workbook')
    check(not target or target in buildings and buildings[target]['CampId'] != group['CampId'],
          f'{group_id}: invalid spawn target {target}')
rules = load('TaskDirector')
chapters = load('TaskChapter')
source = dict(rows('Task', 1))
order = dict(rows('Task', 2))
director = dict(rows('TaskDirector', 1))
for name, sheet, data in [('Task',source,tasks),('TaskChapter',order,chapters),('TaskDirector',director,rules)]:
    check(set(sheet) == set(data), f'{name}: workbook/export ID mismatch')
ids = [i for c in chapters.values() for i in c['TaskIDs']]
active = set(ids)
check(len(ids) == len(active), 'A task occurs in multiple chapter slots')
for k, chapter in chapters.items():
    check([int(x) for x in re.findall(r'\d+', order[k]['C'])] == chapter['TaskIDs'], f'Chapter {k}: order differs')
for k, rule in rules.items():
    row = director[k]
    check(rule['TaskId'] in active, f'Rule {k}: missing chapter entry')
    for col, field in zip('CDEFGHI', ('TaskId','Priority','Condition','Mode','CooldownMinutes','DailyLimit','Interrupt')):
        check(str(rule[field]) == row[col], f'Rule {k}: stale {field}')
    p = json.loads(tasks[rule['TaskId']]['Parameters'])
    for key in ('senderRecruitId','completionTaskId'):
        if key in rule['Condition']:
            check(p.get(key) in active, f'Rule {k}: missing {key}')
for k, count in Counter(x['TaskId'] for x in rules.values()).items():
    check(count == 1, f'{k}: multiple director rules for one task')

params = {i: json.loads(tasks[i]['Parameters']) for i in active}
for key in ('binding','workerRole','letterId'):
    for value, count in Counter(p[key] for p in params.values() if p.get(key)).items():
        check(count == 1, f'Duplicate {key}: {value}')
bindings = {p['binding']: i for i, p in params.items() if p.get('binding')}
for key in ('SpiritGuide','BoardSupply','FuelSupply','Hearth','Refill','Logging','TimberMarket'):
    check(key in bindings, f'Missing Home binding: {key}')
guides = set('Tree Board Mailbox Pickup Hearth Field Description Caption Raid Skill Approach'.split())
for i, p in params.items():
    row, task = source[i], tasks[i]
    group_id = p.get('raidGroupId', 0)
    target = p.get('raidBuildingId', 0)
    check(not group_id or group_id in groups, f'{i}: unknown raid group {group_id}')
    if target:
        check(task['Condition'] == 'DefendVillage' and group_id in groups and target in buildings
              and buildings[target]['CampId'] != groups[group_id]['CampId'],
              f'{i}: invalid raid objective {target}')
    check(json.loads(row['G']) == p and row['E'] == task['Condition'] and int(row['F']) == task['Target'],
          f'{i}: source parameters, condition or target differ from export')
    for field in ('guide','shortageGuide'):
        check(not p.get(field) or p[field] in guides, f'{i}: unknown {field}')
    for linked in p.get('followUps', []):
        check(linked in active, f'{i}: missing follow-up {linked}')
    for key in ('senderRecruitId','helperRecruitId','deathTaskId','completionTaskId','paymentTaskId','earlyMailId'):
        if p.get(key):
            check(p[key] in active, f'{i}: unresolved {key}')
    if task['Condition'] == 'ServeCustomers' and p.get('senderRecruitId'):
        menu = params.get(bindings.get('HeroMeals'), {})
        for key in ('facilityId', 'materialId'):
            check(p.get(key) and p[key] == menu.get(key), f'{i}: invited sale must match HeroMeals {key}')
    if task['Condition'] == 'CollectMail':
        check(p.get('letterId', 0) > 0, f'{i}: invalid letter')
    if p.get('guide') == 'Mailbox':
        check(p.get('guideRadius', 0) > 0, f'{i}: missing mailbox radius')
    if p.get('senderRecruitId') or p.get('helperRecruitId'):
        for key in ('senderRecruitId','helperRecruitId'):
            if p.get(key):
                check(tasks.get(p[key], {}).get('Condition') == 'ReceiveFreeHero', f'{i}: {key} must refer to recruitment')
    if p.get('customerId'):
        check(tasks.get(p.get('paymentTaskId'), {}).get('Condition') == 'WaitPayment', f'{i}: missing payment task')
    if task['Condition'] == 'StockOrder':
        check(any(t.get('letterId') == p.get('orderLetterId') and t.get('customerId') for t in params.values()),
              f'{i}: missing buyer letter')
        check(any(x['id'] == p.get('resource') for x in p.get('costs', [])), f'{i}: missing delivery cost')
    if task['Condition'] == 'SowCrop':
        check(task['Target'] > 0, f'{i}: invalid sowing target')

# Generated Config classes are intentionally excluded from the business-code check.
numeric = re.compile(r'\b(?:' + '|'.join(str(i) for i in sorted(active)) + r')\b')
singleton = re.compile(r'\.(?:First|Single)(?:OrDefault)?\([^;]*?=>\s*\w+\.Condition\s*==')
for path in (root / 'client/Assets/Scripts/Systems').rglob('*.cs'):
    for n, line in enumerate(path.read_text(encoding='utf-8-sig').splitlines(), 1):
        code = line.split('//', 1)[0]
        if numeric.search(code) or singleton.search(code):
            errors.append(f'{path.name}:{n}: check hard-coded task or first-match lookup: {code.strip()}')
if errors:
    raise SystemExit('\n'.join(errors))
print(f'PASS: {len(active)} chapter tasks, {len(rules)} rules, {len(bindings)} Home bindings, source/export/Unity parity and task references.')

