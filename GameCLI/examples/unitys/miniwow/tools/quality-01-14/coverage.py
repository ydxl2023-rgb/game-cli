from pathlib import Path
import csv
here=Path(__file__).parent
states='首次 稳定 操作前后 弹窗遮罩 过渡 滚动 正常 缺料 锁定 已领 空 关闭 返回 重入 重启 1920 2160 2340 2400 安全区'.split()
items={}
def add(names,source,seen):
    for name in names.split():
        items[name]=(source,seen.split())
add('UILogin','094709 60–65','稳定 过渡 重入 1920')
add('UIHome','094709 17–20 / 100054 38.584','稳定 操作前后 过渡 正常 返回 重入 重启 1920 2400 安全区')
add('UIBattleEntry','094709 43.78–51','首次 稳定 操作前后 弹窗遮罩 过渡 正常 关闭 返回 1920 2160 2340 2400 安全区')
add('UIBattleStage','094709 44–49','稳定 正常 1920 2160 2340 2400 安全区')
add('UIInn','094709 21.9–23.9','稳定 缺料 关闭 2400 安全区')
add('UIRecruitCall','094709 36.7–39.7 / screen-cover','稳定 操作前后 正常 过渡 关闭 1920 2400 安全区')
add('UIHeroReward UIHero','world.md A–H','稳定 过渡')
add('UIDailyTask UIDailyTaskRow','095528 20–27 / 100054 14–17','稳定 操作前后 弹窗遮罩 正常 已领 重入 重启 1920')
add('UIChapterReward','095528 20.794 / 095913','首次 稳定 弹窗遮罩 过渡 关闭 1920')
add('UISevenDaySign','095913 / events.md','稳定 操作前后 正常 已领 弹窗遮罩 关闭 返回 1920')
add('UIFirstRecharge','MW036 R2 / events.md','稳定 操作前后 弹窗遮罩 重入 关闭')
add('UIGrowthTrial UIGrowthTrialRow','095722 14–20','稳定 操作前后 过渡 正常 锁定 已领 1920')
add('UITaskFinish','095722 19.9–22.4','首次 稳定 过渡 1920')
add('UIBlacksmith UIBlacksmithEntry UIBlacksmithHero','100054 25.508 / 095722 35–40','首次 稳定 操作前后 正常 关闭 重入 1920')
add('UIMarketShop UIMarketList','screen-cover 29.467 / trade.md','首次 过渡 稳定 1920')
add('UIBlacksmithConfirm','trade.md T3','缺料 弹窗遮罩')
add('UIHomeBuildingEntries','100054 38.584','稳定 过渡 1920')
add('UIHospital','screen-cover / followup/REVIEW.md','稳定 关闭 1920')
add('UIChapterTask','continuous-01-14/README.md 61201','操作前后 滚动 1920')
add('UIFight','results/ECONOMY.md 060537','过渡')
add('UIHomeTaxReport','results/ECONOMY.md 060537','稳定')
add('预约选人 货架详情 推荐','095722 35–40','操作前后 关闭 返回 1920')
add('每日箱预览','095528 26.264','稳定 操作前后 关闭 1920')
add('普通招募结果 特殊招募结果 装备分解 装备强化 交易取消 批量制造 转售 购买确认 背包 试炼阶段奖励 公告中途插窗 主城服务队列 地图随机事件 地图搜索 集结确认 战斗失败重试','专项缺证', '')
with (here/'coverage.csv').open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.writer(f)
    w.writerow(['页面或子控件','证据',*states])
    for name in dict.fromkeys([v['widget'] for v in csv.DictReader((here/'static.csv').open(encoding='utf-8-sig'))]+list(items)):
        ref,seen=items.get(name,('仅静态',[]))
        w.writerow([name,ref,*['历史样本' if s in seen else '缺证' for s in states]])
