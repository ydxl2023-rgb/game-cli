"""Validate or apply the campaign's dynamic CommonText entries with the shared CLI."""
from pathlib import Path
import sys
root = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(root / 'tools/explore-system/configuration'))
from prepare_regions import read_sheet, read_source, apply_plan

labels = dict(HELP='助力次数：{0}/{1}', POP='人口上限+{0}', CURRENT='当前关卡：{0}',
              TOTAL='合计击杀数:  <color={0}>{1}</color>/{2}', LEAVE='是否确认离开队伍？',
              OFFLINE='离线模式暂不支持邀请', ROUNDS='剩余{0}回合', KILLS='击杀数: {0}', TEAM='队{0}',
              REJECT='操作失败，请检查战役状态、阵容及奖励记录', NODEPLOY='暂无已上阵英雄', EMPTY='请选择英雄',
              TIMEOUT='组队挑战确认超时', EXPIRED='战报已失效', INVALID='阵容不可用，请重新布阵', LOCKED='关卡未解锁',
              LEVEL='Lv.{0}', RECORD='{0}  击杀数: {1}', BONUS='{0}<color=#206110>{1}</color>',
              PERSONAL='我', LIMIT='上阵人数已满')
rows = [dict(ID='TEXT_CAMPAIGN_'+k, NumID=18542000+i, Context=v) for i,(k,v) in enumerate(labels.items(),1)]
book = 'propCommonText.xlsx'
sheet = 'CommonText'

for r in read_sheet(book,sheet):
    assert all(t==r for t in rows if r['ID']==t['ID'] or r['NumID']==t['NumID']),r
if '--apply' in sys.argv:
    output=Path(__file__).resolve().parent/'cache/labels'
    output.mkdir(exist_ok=True,parents=True)
    apply_plan(dict(sheets=[dict(file=book,sheet=sheet,fields=[],rows=rows)]),output)
    current=read_sheet(book,sheet)
    assert all(r in current for r in rows)
print(len(rows))
