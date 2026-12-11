# MW-066 实际 HP 与狩猎边界

实施契约，尚不代表独立验收通过。源方法及批准差异见[机制矩阵](MECHANISMS.md)，完整判据见[独立矩阵](acceptance/MATRIX-R.md)。

`HomeVillageSave.healthPoints[heroId]` 是唯一当前健康真值，单位为原属性整数 HP，包含死亡的 0。`HeroEntity.ReadMaxHealth` 复用 `BlacksmithEntity.CaptureAttributes(HomeVillageSave, heroId)` 的基础生命与实际已装备生命之和，没有新属性/钱包/库存系统。Hero 实例的 `health/maxHealth/healthPercent` 均为提交聚合的只读投影。

旧 `healthPercent` 和 `recruit.health` 字段保留 JSON 兼容，只在该英雄缺少 healthPoints 条目时作为迁移输入。计算 `ceil(maximum × oldPercent / 100)` 并封顶；字段以后不用于资格、扣血、恢复或 v3 输入。新招募仍从其正式原配置初始百分比初始化该新身份。装备上限变化保留当前实际 HP，只裁超出上限的值，不重置健康或补满。0 不会因为显示或战斗边界的最小值恢复生命。

医院资格用实际 `HP × 100` 与 `maxHP × 80` 比较，满血比较实际上限；药效按付款时已冻结的百分比，完成时增加 `ceil(maximum × percent / 100)` 并封顶。新完成的 `recoveredHealth` 为实际整数 HP，世界反馈不再加百分号。原本人支付、药库存、收入、服务身份、药效、deadline、治疗收据仍在同一 Snapshot/Commit 中，迁移不重收费或改截止。医院/旅店拒绝死亡及未结束的灵魂圣所访问，灵魂圣所单列交付，医院不复活。

旧治疗完成档案的 `recoveredHealth` 原来保存百分比点，不将历史值改称实际HP。新增每条访问的 `recoveredHealthUnit`：缺省 `LegacyPercent`，旧 Leaving 恢复原 `+N%` 反馈；只有本轮以后真实治疗完成时，在同一健康/收据事务中写 `ActualHealth`，显示实际 `+N`。旧 Complete 不重放，旧已付 Healing 按冻结药效正常完成后才生成新实际单位记录。此标记只解释历史反馈，不参与当前健康或费用计算。

新 v3 普通战斗与狩猎输入在边界按冻结规则 `ceil(actualHP × HealthOutput / HealthInput)` 归一化，并封顶相同单位的最大生命。旧战报仍使用其已冻结的 current/maxHealth 和播放数据，不查新 HP 重算；普通固定/副本结算保持原批准语义，本轮不提交这些模式的持久伤害。

狩猎在真实世界出口到达后，于下一事件请求/地图路径起点冻结身份、原 MonsterID、装备实例及属性、实际输入/上限、v3规则及原模型动作，保存 `ExploreHuntingSave` 和完整有序 `FightReport`。复用 `FightResolver` 的 `CreateAlly/CreateEnemy/TakeTurn` 机制，单英雄对本地区原怪物，不建立三路副本场景。规则参数取正式 `ExploreDispatchSetting.HuntingRuleID` 指向已批准 v3，不冒称原服务器公式。

原 HP 与缩放 HP 的比例同结果记录保存。若缩放英雄死亡，实际结果为 0；否则把缩放单位的有符号净变化按 `delta × HealthInput / HealthOutput` 转回整数，加在冻结的实际起始 HP 上并封顶。此处 C# 整数除法向零取整，保留未参与归一化的起始余量，不能把战报上限 100 当原HP上限。胜负/每次命中/最终 HP 由一次解算冻结，页面和动画只读结果。

执行按原事件时间：Hunting 3000ms、Mining 2499ms、Fishing 7267ms、HerbPicking 1599ms。在执行截止的村庄事务中，`dispatchId:sequence` 收据、实际 HP、行动力、计数及原配置明确材料一并提交一次。狩猎原20怪物奖励均为空，不增加金币/经验/掉落。三采集按本地区正式映射每次1份。过程结束再走原地图离开和真实世界返回，低于医院自动门槛或死亡时不继续派遣。

主动召回、切区和集结取消尚未执行完成的本地结果，不制造收益或伤害；已提交结果和收据保留。此为既有离线召回语义的沿用：原客户端 RemoveHero 会先应用已收到服务端延后结果，但缺少服务器如何取消在途事件的证据，不称原服务端实现。真实出入口通知校验当前 Home 附件、dispatchId、阶段及实际终点；旧世界迟到消息无提交权。
