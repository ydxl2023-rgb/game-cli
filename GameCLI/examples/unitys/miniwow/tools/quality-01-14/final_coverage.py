"""Overlay observations onto the immutable discovery sample. No inferred passes."""
from pathlib import Path
import csv
here=Path(__file__).resolve().parent
def read(name):
    with (here/name).open(encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))
base=read('coverage.csv')
pages={r['widget'] for r in read('pages.csv')}
obs={}
def add(names,code,states):
    for name in names.split():
        for state in states.split():
            assert state in base[0]
            obs.setdefault(name,{}).setdefault(state,[]).append(code)
add('UILogin','I/R','稳定 过渡 重入 重启 1920')
add('UIHome','I/R/W','稳定 操作前后 过渡 返回 重入 重启 1920')
add('UIHomeBuildingEntries 主城服务队列','W','稳定 操作前后 过渡 1920')
add('UIHospital','W','稳定 操作前后 关闭 返回 1920')
add('UIBattleEntry','W','首次 稳定 操作前后 过渡 弹窗遮罩 关闭 返回 1920 2160 2340 2400 安全区')
add('UIBattleStage','W','操作前后 返回 2400 安全区')
add('地图随机事件','W','稳定 操作前后 弹窗遮罩 关闭 返回 重入 1920 安全区')
add('UIDailyTask','P/R','稳定 操作前后 弹窗遮罩 过渡 正常 已领 关闭 重入 重启 1920')
add('UIDailyTaskRow','P','稳定 操作前后 正常 已领 1920')
add('每日箱预览','R','稳定 操作前后 弹窗遮罩 已领 关闭 重入 重启 1920')
add('UIChapterReward','P','稳定 操作前后 弹窗遮罩 过渡 关闭 1920')
add('UIGrowthTrial UIGrowthTrialRow','A/R','稳定 操作前后 正常 过渡 锁定 1920')
add('UIGrowthTrial','R','关闭 返回')
add('公告中途插窗 UITaskFinish','A','稳定 过渡 弹窗遮罩 1920')
add('UIMarketShop UIMarketList UIMarketOffer','A','稳定 过渡 1920')
add('UIMarketShop','A','操作前后 关闭 返回 锁定')
add('UIBlacksmith UIBlacksmithEntry','P/I','首次 稳定 过渡 操作前后 重入 1920')
add('UIBlacksmithHero 预约选人 交易取消','I','稳定 操作前后 关闭 重入 1920')
modes={r['mode']:r['rawResult'] for r in read('runs.csv')}
if modes.get('quality-qa2-store')=='completed':
    add('UIBlacksmith','S','首次 过渡 稳定 操作前后 关闭 重入 1920')
    add('UIBlacksmithConfirm','S','稳定 操作前后 弹窗遮罩 关闭 1920')
if modes.get('quality-qa2-door')=='completed':
    add('UIRecruitCall','D','首次 稳定 操作前后 过渡 弹窗遮罩 关闭 重入 1920')
    add('普通招募结果','D','稳定 操作前后 过渡 关闭 1920')
    add('UIHomeRecruitEntry','D','操作前后')
for name,state,run in [('UIBattleDeployment','关闭','header-60329/072838'),('UIExploreLevel','关闭','screen-stages/090051'),('UIHomeRecruitEntry','操作前后','starter/054118')]:
    row=next(r for r in base if r['页面或子控件']==name)
    row['证据']='actions.jsonl '+run
    row[state]='历史派发'
assert obs.keys()<={r['页面或子控件'] for r in base}
with (here/'final-coverage.csv').open('w',encoding='utf-8-sig',newline='') as f:
    writer=csv.DictWriter(f,fieldnames=['注册窗口','覆盖层级',*base[0]])
    writer.writeheader()
    for row in base:
        name=row['页面或子控件']
        row['注册窗口']=int(name in pages)
        if name in obs and row['证据'] in ['仅静态','专项缺证']: row['证据']='见专项列及原片索引'
        row['覆盖层级']='专项样本' if name in obs else ('历史样本' if {'历史样本','历史派发'}.intersection(row.values()) else '缺动态')
        for state,codes in obs.get(name,{}).items():
            row[state]='/'.join(codes)
        writer.writerow(row)
from collections import Counter
data=read('final-coverage.csv')
for subset in [data,[v for v in data if v['注册窗口']=='1']]:
    print(len(subset),Counter(v['覆盖层级'] for v in subset))


