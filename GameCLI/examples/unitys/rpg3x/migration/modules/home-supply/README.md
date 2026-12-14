# 守村、狮鹫和补给

## 任务顺序

沿 taskChapter 的 TaskIDs 推进。治疗加伦后前往狮鹫，62004 到达后手动领奖。59013 吹哨，59014 招募影刃凯，59015 招募快枪托比。随后修复旅店 62001，59010 商店买小鱼，59011 旅店制作炸鱼，59012 消耗炸鱼，接铁匠铺 62005。补给目前只结算库存和任务，没有持续增益。托比使用 10005 猎人弓手外观。

## 运行规则

- 招募只预载章节引用的角色。带 rescueTaskId 的英雄需要治疗，其余在设施解锁后直接健康入队。按英雄实例去重。守卫死亡后当次 Home 不再部署，重登从健康名单恢复。守卫不写入入侵怪物存档。
- 在教学完成后点击商店、医院、旅店或对应 NPC，靠近即可重复交易。相同地点的当前任务优先。每次消耗按 costs，单产物按 Rewards。主线资源预留按剩余任务先扣后发计算最大缺口。
- SQL 版本 12 的 production_orders 按设施串行，跨设施独立。使用 UTC 毫秒，在线自动交付，登录补发到期订单。重复请求按玩家 revision 去重。重置测试数据时同步清除订单。

## 验收

tools/facility-repair/HomeSupplyProbe.cs 临时导入 Assets/Editor，停止播放时向 Library/HomeSupplyProbe.request 写 setup，在 App 进入 Play 后写 verify。独立档预置已完成 59001 至 59004。将退出后的测试库副本放入 runs/20261214-home-supply/combat-seed.sqlite3，重新播放并写 combat 验证在线生产和伤害。完成后删除 Editor 中临时探针。

结果见 runs/20261214-home-supply/result.txt 及 combat.txt。首次只在两人附近布置敌人，未观察到第三人的命中。分别在三人附近布置入侵者后，三人都有实际伤害记录。测试覆盖近敌战斗，未验证跨村支援。未做 Player 构建。
