"""Prepare the localized hero page labels with the existing Excel CLI workflow."""
import argparse
import datetime
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]


def texts():
    labels = {
        'DEPLOYED': '已上阵英雄 {0}/{1}',
        'NAME': '{0}.{1}星',
        'LEVEL': '等级:{0}',
        'EXPERIENCE': '经验 {0}/{1}',
        'POWER': '战力: {0}',
        'UNOWNED': '未获得',
        'INSUFFICIENT': '碎片不足！',
        'MAXIMUM': '英雄已升至满星',
        'GENERAL': '使用通用碎片（{0}）',
        'FRAGMENTS': '{0}/{1}',
        'CURRENT': '当前星级:{0}星',
        'NEXT': '下一星级:{0}星',
        'VALUE': '{0} <color=#4fec18>(+{1})</color>',
        'UNLOCK': '{0}星解锁',
        'SKILL_LEVEL': '{0}级',
        'SKILL_DESC': '{0}级：{1}',
        'UPGRADE': '{0}    {1}级 → {2}级',
        'NEW_SKILL': '解锁新技能  {0}',
        'ATTACK': '攻击: {0}',
        'LIFE': '生命: {0}',
        'ARMOR': '护甲: {0}',
        'UNAVAILABLE': '暂未开放',
        'SHIELD': '盾战',
        'CAPTAIN': '盗贼',
        'RANGER': '猎人',
        'MAGE': '法师',
        'HEALER': '牧师',
        'STATS': '攻击 {0}      生命 {1}      护甲 {2}',
        'BONUS': '升星效果: 攻击 / 血量 / 护甲 提升   {0}% → <color=#5cce00>{1}%</color>',
        'PIECE_HINT': '集齐{0}个{1}碎片可招募该英雄，招募后碎片可用于提升英雄星级。',
        'PREVIEW': '{0}星预览',
        'ACTIVATE': '合成',
        'ENHANCE': '升星',
        'EQUIPPED': '当前装备: {0}',
        'EMPTY_EQUIPMENT': '未装备',
        'ATTR_CHANGE': '{0} → <color=#5cce00>{1}</color>',
        'VERSION': '{0}  {1}级',
        'READY': '可合成',
        'SKILL_UPDATED': '技能升级',
        'SKILL_UNLOCKED': '解锁新技能',
        'UNLOCK_COST': '专属碎片 {0}/{1}',
        'ROSTER': '英雄列表',
        'RESERVE': '未上阵英雄',
        'NO_HERO': '暂无英雄',
        'DEPLOY': '上阵',
        'HERO': '英雄',
        'PET_DISPATCH': '宠物分配',
        'STAR_LIMIT': '英雄星级达到上限',
        'SKILLS': '技能',
        'EQUIPMENT': '装备',
        'PET': '宠物',
        'GO_EQUIPMENT': '前往装备',
        'SUCCESS': '升星成功',
        'NO_CHANGE': '[ 无技能变化 ]',
        'CLOSE_HINT': '点击任意处关闭界面',
        'UNLOCK_CHANGE': '{0}    未解锁 → {1}级',
        'LOCKED_GATE': '（{0}星解锁）',
        'BASE_STATS': '基础属性',
        'BONUS_STATS': '加成属性',
        'SPECIAL_STATS': '特殊属性',
        'STAT_VALUE': '{0}: {1}',
        'STAT_TITLE': '属性详情',
        'SLOT': '可上阵{0}人',
        'PREVIEW_LEVEL': '{0}    {1}',
        'SKILL_EFFECT': '升级效果',
    }
    return [dict(ID='TEXT_HERO_PAGE_' + key, NumID=70900001 + index, Context=value)
            for index, (key, value) in enumerate(labels.items())]


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    sys.path.insert(0, str(ROOT / 'tools/explore-system/configuration'))
    from prepare_regions import apply_plan, read_sheet
    identity = json.loads((ROOT / 'client/ProjectSettings/GameCLIProject.json').read_text(encoding='utf-8-sig'))
    assert identity['projectId'] == 'p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3'
    assert identity['unityProjectId'] == '83c29c9f-21c1-4597-9691-6707ca146fa7'
    existing = read_sheet('propCommonText.xlsx', 'CommonText')
    by_number = {row['NumID']: row['ID'] for row in existing}
    by_id = {row['ID']: row['NumID'] for row in existing}
    for row in texts():
        assert by_number.get(row['NumID'], row['ID']) == row['ID']
        assert by_id.get(row['ID'], row['NumID']) == row['NumID']
    plan = dict(sheets=[dict(file='propCommonText.xlsx', sheet='CommonText', fields=[], rows=texts())])
    if args.apply:
        output = ROOT / 'client/Library/GameCLI/HeroSystem/text' / datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
        output.mkdir(parents=True, exist_ok=True)
        apply_plan(plan, output)
    print(json.dumps(dict(labels=len(texts()), applied=args.apply)))
