"""Complete battle skill data for the source star maps without changing the deployment pool."""
import argparse
import json
from pathlib import Path

import openpyxl

ROOT = Path(__file__).resolve().parents[2]
BOOK = ROOT / 'config/propFight.xlsx'


def table(name):
    path = ROOT / f'research/config-study/tables/tb{name}.json'
    return {r.get('ID', r.get('Id')): r for r in json.loads(path.read_text(encoding='utf-8'))}


def listing(values):
    return '{' + ','.join(map(str, values)) + '}'


def effect(row):
    data = row['Effect'] or {}
    key = data.get('Id', 0)
    attr = key['value'] if isinstance(key, dict) else 0
    buff = data.get('BuffId', data.get('ShieldId', key if isinstance(key, int) else 0))
    return [
        row.get('ID', row.get('Id')), row['EffectType']['value'], data.get('Value', 0), attr, buff,
        data.get('Round', 0), data.get('Rate', 0), row.get('Stack', data.get('Statck', 0)),
        data.get('DmgFactor', data.get('Dmg', 0)), data.get('Factor', 0), data.get('Factor1', 0),
        data.get('Factor2', 0), data.get('HpPctLimit', 0), data.get('UpFactor', 0),
        data.get('UpFactorCount', 0), data.get('Limit', 0), listing(data.get('FactorValue', []))
    ]


def buff(row):
    data = row['Effect'] or {}
    trigger = row['TriggerType']
    return effect(row) + [
        row['Bufftype']['value'], (row['Buffstate'] or {}).get('value', 0), row['Finish']['Type']['value'],
        row['Finish']['Num'], row['MutexGroup'], row['MutexPriority'], trigger['Type']['value'],
        trigger['Condition']['value'], trigger['Value'], trigger['State']['value'], row['MaxStack'],
        row['AddType']['value'], row['RoundReduce'], row['PlayId'], row['ShowId'], data.get('Statck', 0),
        data.get('TargetBuffId', 0), data.get('AddBuffId', 0), int(row['Mutex']), int(row['CanAddStack']),
        int(row['CanDispel']), listing(data.get('Ids', []))
    ]


def skill(row, text):
    trigger, target = row['Trigger'], row['Target']
    return [
        row['ID'], row['SkillType']['value'], row['CD'], row['InitCD'], row['Order'], row['AddAct'],
        trigger['Type']['value'], trigger['Num'], target['Type']['value'], target['Num'], row['PlayId'],
        text, int(trigger['Percent']), listing(target['Ids']), listing(row['Effects'])
    ]


def closure(maps, skills, effects, buffs):
    learned = {i for hero in maps for ids in hero['StarMapToSkillList'].values() for i in ids}
    invoked = set(learned)
    for i in learned:
        invoked.update(skills[i]['Target']['Ids'])
    ordered = {i for key in invoked for i in skills[key]['Effects']}
    states = set()
    pending = [effects[i] for i in ordered]
    while pending:
        row = pending.pop()
        data = row['Effect'] or {}
        refs = [effect(row)[4], data.get('TargetBuffId'), data.get('AddBuffId'), *data.get('Ids', [])]
        for key in refs:
            if key and key not in states:
                states.add(key)
                pending.append(buffs[key])
    print('learned / including delegated / effects / buffs', len(learned), len(invoked), len(ordered), len(states))
    return invoked, ordered, states


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    book = openpyxl.load_workbook(BOOK)
    existing = {s.title: {row[0]: row for row in list(s.values)[3:]} for s in book}
    maps, skills, effects, buffs = map(table, ['herostarmaptoskilllist', 'heroskill', 'heroskilleffect', 'heroskillbuff'])
    models = maps.keys() & existing['FightModel'].keys()
    active, _, _ = closure([maps[i] for i in models], skills, effects, buffs)
    assert all(not skills[i]['PlayId'] or skills[i]['PlayId'] in existing['FightPlay'] for i in active)
    invoked, ordered, states = closure(maps.values(), skills, effects, buffs)
    for i in states:
        for key, sheet in [('PlayId', 'FightBuffPlay'), ('ShowId', 'FightBuffShow')]:
            assert not buffs[i][key] or buffs[i][key] in existing[sheet], (i, key)
    # Reuse the existing first-version localized name only after checking the entire source upgrade chain.
    names = {}
    for i, row in existing['FightSkill'].items():
        if i not in invoked or skills[i]['Level'] != 1:
            continue
        while i:
            assert skills[i]['Name'] == skills[row[0]]['Name']
            names[i] = row[11]
            i = skills[i]['NextLevelId']
    plans = {
        'FightSkill': [skill(skills[i], names[i]) for i in sorted(invoked)],
        'FightSkillEffect': [effect(effects[i]) for i in sorted(ordered)],
        'FightBuff': [buff(buffs[i]) for i in sorted(states)]
    }
    changed = False
    for title, rows in plans.items():
        sheet = book[title]
        count = 0
        for row in rows:
            assert len(row) == sheet.max_column
            if row[0] in existing[title]:
                original = existing[title][row[0]]
                assert tuple(row) == original, (title, row, original)
            else:
                sheet.append(row)
                changed = True
                count += 1
        print(title, 'additional rows', count)
    if args.apply and changed:
        book.save(BOOK)


if __name__ == '__main__':
    main()
