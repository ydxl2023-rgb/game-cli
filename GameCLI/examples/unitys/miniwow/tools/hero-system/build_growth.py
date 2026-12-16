"""Project the supplied growth tables into the product e2cs workbook."""
import json
import re
from pathlib import Path
import openpyxl

root = Path(__file__).resolve().parents[2]
config = root / 'config'
book = openpyxl.load_workbook(config / 'propHero.xlsx')
for owned in ('HeroGrowth', 'HeroStat', 'HeroLevel', 'HeroStar', 'HeroSkillMap', 'HeroAbility'):
    if owned in book:
        del book[owned]


def table(name):
    return json.loads((root / f'research/config-study/tables/tb{name}.json').read_text(encoding='utf8'))


def sheet(name, fields):
    page = book.create_sheet(name)
    columns = [field.split(':') for field in fields.split()]
    for _ in range(2):
        page.append([c[0] for c in columns])
    page.append([c[1] if len(c) > 1 else 'int' for c in columns])
    return page


def vector(values):
    return '{' + ','.join(map(str, values)) + '}'


def icon(value):
    return 'Assets/Data/Widgets/Hero/Images/' + value.split('/')[-1] + '.png'


heroes = table('hero')
assert len(heroes) == 57
growth = sheet('HeroGrowth', 'ID Quality Sort ChipID GeneralFragment UnlockChip TranslateChip InitStar MaxStar StarGroup LevelGroup MaxLevel Portrait:string BodyPortrait:string ChipIcon:string Limit:bool')
stars = sheet('HeroStar', 'ID StarGroup Star CostValue Attack Health Armor')
levels = sheet('HeroLevel', 'ID LevelGroup Level CostValue AttributeIDs:List<int> Values:List<int> CostID NeedBuildingType NeedBuildingLevel')
mapping = sheet('HeroSkillMap', 'ID HeroID Star Skills:List<int>')
abilities = sheet('HeroAbility', 'ID UnlockStar Slot Level Order Name:string Icon:string Description:string')
types = {a['ID']: a['AttributeType']['value'] for a in table('attribute')}
addition = {a['ID']['value']: a['Addition']['value'] for a in table('totalattribute')}
detail = sheet('HeroStat', 'ID Section Position SourceID Name:string Description:string Icon:string DataType Addition')
totals = {a['ID']['value']: a for a in table('totalattribute')}
source = {types[i]: i for i in {a['AttributeID'] for t in ('herolevel','herostar')
                                for r in table(t) for a in r['Attribute']}}
groups = table('global')[0]
for section, key in enumerate(['HeroBaseAttrArray','HeroAdditiveAttrArray','HeroSpecialAttrArray']):
    for position, attr in enumerate(groups[key]):
        identity = attr['value']
        item = totals[identity]
        detail.append([identity, section, position, source.get(identity, 0), item['Name'], item['Desc'],
                       icon(item['Icon']) if item['Icon'] else None, item['DataType']['value'], addition[identity]])
assert detail.max_row == 51
for row in table('herostar'):
    bonuses = {types[a['AttributeID']]: a['AttributeValue'] for a in row['Attribute']}
    stars.append([row[k] for k in ('ID','StarGroup','Star','CostValue')] +
                 [bonuses[addition[types[i]]] for i in (4100,4101,4107)])
for row in table('herolevel'):
    levels.append([row[k] for k in ('ID','LevelGroup','Level','CostValue')] +
                  [vector(a[k] for a in row['Attribute']) for k in ('AttributeID','AttributeValue')] +
                  [row['CostID'], row['NeedBuilding']['Type'], row['NeedBuilding']['Lv']])
skills = {r['ID']: r for r in table('heroskill')}
maps = {r['ID']: r['StarMapToSkillList'] for r in table('herostarmaptoskilllist')}
seen = set()
recruit = openpyxl.load_workbook(config / 'propRecruit.xlsx')
roster = recruit['RecruitHero']
existing = {r[0] for r in roster.values}
initial_gold = table('global')[0]['HeroInitialGold']
items = {row['Id']: row for row in table('item')}
for h in heroes:
    identity = h['ID']
    growth.append([identity, h['HeroQuality']['value']] + [h[k] for k in
        'Sort ChipID GeneralFragment UnlockChip TranslateChip InitStar MaxStar StarGroup LevelGroup MaxLevel'.split()] +
        [icon(h['HalfIcon']), icon(h['BodyIcon']), icon(items[h['ChipID']]['Icon']), h['Limit']])
    if identity not in existing:
        roster.append([identity,0,0,900000+identity,None,None,0,0,0,0,0,0,100,initial_gold])
    for star in range(1, h['MaxStar'] + 1):
        ids = maps[identity][str(star)]
        mapping.append([identity*1000+star,identity,star,vector(ids)])
        for slot, key in enumerate(ids):
            if key in seen:
                continue
            seen.add(key)
            skill = skills[key]
            desc = skill['Description']
            desc = re.sub(r'\[(color=[^\]]+|/color)\]', r'<\1>', desc)
            abilities.append([key,star,slot,skill['Level'],skill['Order'],skill['Name'],icon(skill['Icon']),desc])
assert len(seen) == 570 and stars.max_row == 99 and levels.max_row == 3423
book.save(config / 'propHero.xlsx')
if existing != {r[0] for r in roster.values}:
    recruit.save(config / 'propRecruit.xlsx')
