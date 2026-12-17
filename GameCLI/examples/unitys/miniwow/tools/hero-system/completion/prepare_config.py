"""Project original hero completion fields through the existing dry/apply Excel CLI workflow."""
import argparse
import datetime
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / 'tools/explore-system/configuration'))
from prepare_regions import apply_plan, field_schema, read_sheet


def source(name):
    return json.loads((ROOT / 'research/config-study/tables' / (name + '.json')).read_bytes())


def ordinary_pool():
    """Keep original IDs and use the existing quality group for each additional hero."""
    rows = [dict(ID=row['ID'], PoolID=row['PoolId'], HeroID=row['HeroId'], Probability=row['Probability'],
                 NeedActive=row['NeedActive'], WishWeight=row['WishWeight']) for row in source('tbherocallpool')]
    quality = {row['ID']: row['HeroQuality']['value'] for row in source('tbhero')}
    assigned = {r['HeroID'] for r in rows}
    assert len(rows) == len(assigned) == 41 and len(quality) == 57
    serial = max(r['ID'] for r in rows)
    for hero in sorted(quality.keys() - assigned):
        profile, = {(r['PoolID'], r['Probability'], r['NeedActive'], r['WishWeight'])
                    for r in rows if quality[r['HeroID']] == quality[hero]}
        pool, weight, gated, wish = profile
        assert not gated and weight > 0
        serial += 1
        rows.append(dict(ID=serial, PoolID=pool, HeroID=hero, Probability=weight, NeedActive=gated, WishWeight=wish))
    return rows


def plan():
    global_row = source('tbglobal')[0]
    base = global_row['HeroCallBase']
    again = global_row['HeroCallOnceAgain']
    refresh = global_row['HeroCallRefresh']
    item = next(row for row in source('tbitem') if row['Id'] == base['NeedItem'])
    result = []

    def add(file, name, fields, rows):
        result.append(dict(file=file, sheet=name, fields=fields, rows=rows))

    # Use the same opening wallet for every first ownership, including activation rewards.
    add('propRecruit.xlsx', 'RecruitHero', [('ID', 'int'), ('InitialGold', 'int')],
        [dict(ID=row['ID'], InitialGold=global_row['HeroInitialGold'])
         for row in read_sheet('propRecruit.xlsx', 'RecruitHero')])
    fields = [('ID', 'int'), ('NeedExp', 'int'), ('PoolIDs', 'List<int>'), ('Weights', 'List<int>')]
    add('propRecruit.xlsx', 'RecruitCallLevel', fields,
        [dict(ID=row['ID'], NeedExp=row['NeedExp'], PoolIDs=[r['Id'] for r in row['Drop']],
              Weights=[r['Num'] for r in row['Drop']]) for row in source('tbherocalllevel')])
    fields = [(key, kind) for key, kind in [('ID', 'int'), ('PoolID', 'int'), ('HeroID', 'int'),
              ('Probability', 'int'), ('NeedActive', 'bool'), ('WishWeight', 'int')]]
    add('propRecruit.xlsx', 'RecruitCallPool', fields, ordinary_pool())
    add('propRecruit.xlsx', 'RecruitCallQuality', [('ID', 'int'), ('Weight', 'int')],
        [dict(ID=i, Weight=global_row['HeroCallQualityWeight'][key])
         for i, key in enumerate(['Elite', 'Rare', 'Epic', 'Legendary', 'Star'])])
    setting = dict(ID=1, CostItemID=base['NeedItem'], CostCount=base['NeedNum'], Multiple=base['Multiple'],
                   DiamondID=global_row['DiamondId'], WhistleDiamondPrice=item['Price'],
                   SecondDiscount=again['SecondDiscount'], ThirdDiscount=again['ThirdDiscount'],
                   FreeRefreshTimes=refresh['FreeRefreshTimes'], RefreshDiamondCount=refresh['RefreshNeedDiamondNum'],
                   SystemRefreshTimes=refresh['SystemRefreshTimes'], InvalidSeconds=refresh['InvalidTime'],
                   AutoDeployedHeroes=global_row['AutoDeployedHeroes'])
    add('propRecruit.xlsx', 'RecruitCallSetting', [(key, 'int') for key in setting], [setting])
    setting = dict(ID=1, HuntingExperienceVersion=1, ZeroMonsterExperience=global_row['HeroExpAddValue1'],
                   NeedBuildingVillageType=60023)
    add('propHero.xlsx', 'HeroGrowthSetting', [(key, 'int') for key in setting], [setting])
    original = {row['ID']: row for row in source('tbherolevel')}
    rows = []
    for row in read_sheet('propHero.xlsx', 'HeroLevel'):
        raw = original[row['ID']]
        row.update(CostID=raw['CostID'], NeedBuildingType=raw['NeedBuilding']['Type'],
                   NeedBuildingLevel=raw['NeedBuilding']['Lv'])
        rows.append(row)
    fields = field_schema('propHero.xlsx', 'HeroLevel')
    fields += [(key, 'int') for key in ['CostID', 'NeedBuildingType', 'NeedBuildingLevel']
               if key not in dict(fields)]
    add('propHero.xlsx', 'HeroLevel', fields, rows)
    monsters = {row['ID']: row for row in source('tbmonster')}
    rows = read_sheet('propExploreDispatch.xlsx', 'ExploreDispatchEvent')
    for row in rows:
        row['MonsterExp'] = monsters[row['MonsterID']]['Exp'] if row['MonsterID'] else 0
    fields = field_schema('propExploreDispatch.xlsx', 'ExploreDispatchEvent')
    if 'MonsterExp' not in dict(fields):
        fields.append(('MonsterExp', 'int'))
    add('propExploreDispatch.xlsx', 'ExploreDispatchEvent', fields, rows)
    originals = {row['ID']: row for row in source('tbheroskill')}
    rows = read_sheet('propHero.xlsx', 'HeroAbility')
    for row in rows:
        row['Description'] = re.sub(r'\[(color=[^\]]+|/color)\]', r'<\1>', originals[row['ID']]['Description'])
    add('propHero.xlsx', 'HeroAbility', field_schema('propHero.xlsx', 'HeroAbility'), rows)
    keys = sorted(set(re.findall(r'href=([^ >]+)', ' '.join(row['Description'] for row in originals.values()))))
    language = {row['id']: row['zh'] for row in json.loads((ROOT / 'research/language.json').read_bytes())}
    add('propHero.xlsx', 'HeroDescriptionLink', [('ID', 'int'), ('Href', 'string'), ('Description', 'string')],
        [dict(ID=index + 1, Href=key, Description=language[key]) for index, key in enumerate(keys)])
    heroes = {row['ID']: row for row in source('tbhero')}
    items = {row['Id']: row for row in source('tbitem')}
    rows = read_sheet('propHero.xlsx', 'HeroGrowth')
    for row in rows:
        original = heroes[row['ID']]
        row['BodyPortrait'] = 'Assets/Data/Widgets/Hero/Images/' + original['BodyIcon'].split('/')[-1] + '.png'
        row['ChipIcon'] = 'Assets/Data/Widgets/Hero/Images/' + items[original['ChipID']]['Icon'].split('/')[-1] + '.png'
        row['Limit'] = original['Limit']
        assert all((ROOT / 'client' / row[key]).is_file() for key in ['BodyPortrait', 'ChipIcon'])
    fields = field_schema('propHero.xlsx', 'HeroGrowth')
    fields += [(key, 'string') for key in ['BodyPortrait', 'ChipIcon'] if key not in dict(fields)]
    if 'Limit' not in dict(fields):
        fields.append(('Limit', 'bool'))
    add('propHero.xlsx', 'HeroGrowth', fields, rows)
    # Native world and battle bindings are reviewed independently in each roster import.
    # A general combat or economy refresh must preserve the installed readiness flags.
    resources = read_sheet('propHero.xlsx', 'HeroResource')
    assert {row['ID'] for row in resources} == set(heroes)
    add('propHero.xlsx', 'HeroResource', field_schema('propHero.xlsx', 'HeroResource'), resources)
    labels = {
        'EXPIRE': '可招募英雄将在<color=#4fec18>{0}</color>后自动刷新',
        'MULTIPLE': '{0}倍', 'FREE': '刷新次数：{0}', 'CURRENT': '当前等级：{0}', 'NEXT': '下一等级：{0}',
        'MAX': '已达最高等级', 'LEVELUP': '招募等级提升至 {0}',
        'INFO_TITLE': language['HeroCall_Title'], 'INFO': language['HeroCall_Info'],
        'DIAMONDS_MISSING': '钻石不足', 'REFRESH': '刷新', 'FREE_REFRESH': '免费刷新',
        'PAID_REFRESH': '钻石刷新', 'AGAIN': '再次招募', 'ABANDON': '换一批',
        'ABANDON_MESSAGE': '放弃本轮剩余可招募英雄，重新生成候选英雄？',
        'CONFIRM': '确定', 'CANCEL': '取消', 'LEVEL_TITLE': '招募等级', 'PROBABILITY': '招募概率',
        'EXPERIENCE': '经验 {0}/{1}', 'HERO_MAX': '英雄已达满级',
        'HERO_GATE': '经验已保留，提升村庄等级后可继续升级',
    }
    texts = [dict(ID='TEXT_RECRUIT_DYNAMIC_' + key, NumID=70910001 + index, Context=value)
             for index, (key, value) in enumerate(labels.items())]
    texts.append(dict(ID='TEXT_HERO_RESOURCE_UNAVAILABLE', NumID=70910100, Context='该英雄的资源尚未就绪'))
    add('propCommonText.xlsx', 'CommonText', [], texts)
    return dict(schema='miniwow-hero-completion/1', sheets=result)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    parser.add_argument('--only')
    args = parser.parse_args()
    value = plan()
    if args.only:
        names = set(args.only.split(','))
        value['sheets'] = [entry for entry in value['sheets'] if entry['sheet'] in names]
        assert names == {entry['sheet'] for entry in value['sheets']}
    output = ROOT / 'client/Library/GameCLI/HeroSystem/completion/config' / datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    output.mkdir(parents=True, exist_ok=False)
    (output / 'plan.json').write_text(json.dumps(value, ensure_ascii=False, indent=2), encoding='utf8')
    if args.apply:
        apply_plan(value, output)
    print(json.dumps(dict(output=str(output), applied=args.apply,
                          counts={entry['sheet']: len(entry['rows']) for entry in value['sheets']})))
