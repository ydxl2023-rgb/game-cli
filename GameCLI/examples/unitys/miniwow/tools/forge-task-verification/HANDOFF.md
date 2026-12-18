# 给 MW-052 和 MW-057

原数组中的 31 项可以复用同一消费者。保持 TaskConditionType=ForgeAnyEquipment、EmptyCondition、FinishValue=3、GuideID=1041001 和原奖励 70001×10000，tbitem.AutoUse 为 false。无任务 ID 特判。保留各章顺序，见 forge-tasks.csv。签发时记录基线，不把点击前往视为激活。

当前 TaskChapterConfig[40].NextChapterID=0，正式固定关最大 106008。MW-056 数据库仍 blocked，不能仅由第 40 章检查点推断前序全单已通过。41～114 的 425 个位置未开放。

|原位置|后续自然验证前置|
|---|---|
|41-1 63826|补齐 106009～106012，按 BattleEntryEntity.Check 顺序实战并结算 106012|
|41-2 64263|HomeSettlement 17 需 106010 和 90000 金|
|41-3 63827|ExploreLevel 53→54，地区 6，消耗 106012 的 tbbattle.Reward 中 83101×1|
|41-4 63828|核实际签发时刻、前往和十步引导、制造三件、进度、手领及后继 63829|
|41-5、6|仍需至 106016、表现 80028 和地区 6 随机 206005、206003 等，参考全游戏盘点 CHAPTERS.md|

MW-052 再做自然集成和跨章恢复。MW-057 核 31 处复用和末章出口，包括 114-7 的 64227。当前未配置或提前开放任何新章节。
