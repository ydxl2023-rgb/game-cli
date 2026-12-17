"""Install local manor messages via the product Excel provider."""
import sys,datetime
from pathlib import Path
root=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(root/'tools/explore-system/configuration'))
from prepare_regions import read_sheet,apply_plan
texts=dict(RIVAL='本地领主{0}', ASK='是否助威{0}？', INVALID='邀请已失效', ATTACK='抢夺', DEFEND='防守', HELP='助威{0}', WIN='{0}获胜，获得{1}×{2}', LOCKED='领地达到{0}级开启抢夺', SENT='已发送本地助威邀请', PROTECT='保护中 {0}', DRAW='僵持中', SELF='我', RETURN='返回我的领地', REPLACE='插队', UNAVAILABLE='当前无法参与该争夺', CHANGED='资源状态已变化，请重新选择', BONUS='收益{0:+0.##;-0.##;0}%', DENIED='助威保护中', LIMIT='可置顶{0}人', VISITOR='{0}的领地', SUCCESS='抢夺成功', FAILURE='抢夺失败', SUPPORTED='助威胜利', LOST='助威失败', BUY='购买', PRICE='是否花费{0}钻石购买一张{1}？', USE='使用', CARD='道具卡', BOUGHT='获得{0}×1')
rows=[dict(ID='TEXT_PLUNDER_'+k,NumID=16100100+i,Context=v) for i,(k,v) in enumerate(texts.items())]
book='propCommonText.xlsx'
existing=read_sheet(book,'CommonText')
for old in existing:
    for row in rows:
        if old['ID']==row['ID'] or old['NumID']==row['NumID']:
            assert old==row
if '--apply' in sys.argv and not all(r in existing for r in rows):
    out=root/'client/Library/GameCLI/ManorPlunderCheer/messages'/datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    out.mkdir(parents=True)
    apply_plan(dict(sheets=[dict(file=book,sheet='CommonText',fields=[],rows=[r for r in rows if r not in existing])]),out)
installed=read_sheet(book,'CommonText')
assert all(installed.count(row)==1 for row in rows)
print(len(rows))
