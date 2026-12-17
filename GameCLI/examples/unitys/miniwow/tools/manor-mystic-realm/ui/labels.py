"""Validate or apply the realm's dynamic CommonText entries with the shared CLI."""
from pathlib import Path
import sys
root = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(root / 'tools/explore-system/configuration'))
from prepare_regions import read_sheet, read_source, apply_plan

labels = dict(TIMES='今日剩余进入次数：<color=#{0}>{1}</color>', RANGE='难度<color=#ffd900>{0}~{1}</color>可解救佣兵',
              GROW='获取时成长值 <color=#2dee07>+{0}%</color>', STAGE='{0}：第{1}层', LOCKED='{0}未解锁',
              BLOCKED='秘境已无法进入', PROGRESS='本次进度:{0} 第{1}层',
              OVERVIEW='共解救{0}名 <color=#ffbc43>佣兵</color>    消耗行动力:<color=#ffbc43>{1}</color>',
              AP='行动力不足', EXIT='打算结束本次秘境？', LEAVE='暂时离开', END='结束秘境',
              EXHAUSTED='行动力已耗尽，是否结束探险？', FINISH='结束探险', CANCEL='取消',
              HUNT='秘境', CONFIRM='确定', REJECT='操作失败，请检查秘境状态和资源',
              RECORD='记录失效倒计时：{0}', REWARD='+{0}', LOSS='-{0}')
for row in read_source('tblanguage'):
    if row['ID'].startswith('MysticRealm_'):
        labels[row['ID'][12:].upper()] = row['SimpleChinese'].replace('12难度','100难度').replace('消耗1点行动力','消耗3点行动力')
labels.update(PACK='当前进度：{0} 层级{1}', DETAILS='解救{0}名 <color=#27130c>佣兵</color>     消耗行动力：<color=#27130c>{1}</color>',
              EXPIRED='记录已失效', VALID='<color=#ffc954>{0}</color>后失效', POWER='我方战力: <color=#ffffff><size=45>{0}</size></color>',
              NEED='推荐战力: {0}', TEAM='队伍{0}', SAVE='确认是否覆盖？')
for row in read_source('tblanguage'):
    if row['ID'].startswith(('Random_','SweepRecords_')):
        labels[row['ID'].upper()] = row['SimpleChinese'].replace('[color=', '<color=').replace('[/color]', '</color>').replace(']', '>')
labels.update(FIRE_PROMPT='剩余人口不足，招募当前工人还需要遣散{0}人口', FIRE_NEED='还需释放{0}个人口',
              FIRE_REWARD='释放<color=#ffa627>{0}</color>，将获得<color=#ffa627>{1}</color>点储备经验',
              FIRE_RECALL='该佣兵正在采集，是否召回？')
labels.update(NO_BADGE='救赎徽记不足', NO_TICKET='今日次数不足且没有秘境道具', NO_RECORD='扫荡记录已失效',
              FULL_TEAM='上阵人数已满', EMPTY_TEAM='每队至少上阵一个英雄')
rows = [dict(ID='TEXT_MYSTIC_'+k, NumID=18541000+i, Context=v) for i,(k,v) in enumerate(labels.items(),1)]
book = 'propCommonText.xlsx'
sheet = 'CommonText'
assert 'STORY' in labels
for r in read_sheet(book,sheet):
    assert all(t==r for t in rows if r['ID']==t['ID'] or r['NumID']==t['NumID']),r
if '--apply' in sys.argv:
    output=Path(__file__).resolve().parent/'cache/labels'
    output.mkdir(exist_ok=True,parents=True)
    apply_plan(dict(sheets=[dict(file=book,sheet=sheet,fields=[],rows=rows)]),output)
    current=read_sheet(book,sheet)
    assert all(r in current for r in rows)
print(len(rows))


