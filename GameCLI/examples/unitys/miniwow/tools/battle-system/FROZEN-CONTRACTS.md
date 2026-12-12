# 冻结输入与结算契约

本页按现有实际方法说明后继系统可复用的边界；不表示已实现高塔、竞技场或任何新的经济政策。独立签收与当前 UI 缺陷状态另见 acceptance，本页不是验收报告。

| 阶段 | 实际入口 | 所有权及输出 |
| --- | --- | --- |
| 合法入口 | `BattleEntryEntity.Check/Select/SelectRandom` | 固定入口读取实际任务收据、前一固定关通关集合与真实拥有者；随机入口还读取真实 eventId/defId/Available 状态、区域和模式。UI 选择不写通关。 |
| 阵位与资格 | `BattleDeploymentEntity.Capture/Validate/Execute/FastDeploy/Save` | 唯一部署名单存于 HomeVillage，读取当前村落 DeployHero；全部实例唯一、三队槽位合法，旅店/医院/墓地/死亡/远行沿唯一英雄状态。被 Runtime 接受的换位通过现有聚合单次提交，取消不回滚已提交阵位。 |
| 原始属性 | `BlacksmithEntity.CaptureAttributes` → `BattleEntryEntity.Gather` | 捕获当前实际装备、原单位属性和实际 HP，按 ownedHeroId 建立映射；表现层不增加英雄属性或经验。 |
| 数值冻结 | `FightRuleSnapshot(stageId, attributes)`、随机事件/税率重载 | 同时深复制规则、波次、模型、播放、技能/效果/Buff、BuffPlay/Show、投射物和实际装备输入。随机波次在已有场次建立边界抽取一次；交换复用冻结波次，不通过重建 snapshot 挑结果。 |
| 首次解算 | `FightResolver.Resolve(int, HeroEntity[][], BlacksmithAttributes[])` | 输出带新 attemptId 的独立 FightReport。解算本身不发奖励、不完成任务、不写通关、不改变用户存档。 |
| 同场换位 | 内部 `Resolve(int, FightParticipant[][], FightRuleSnapshot, string attemptId)` | 保留原 attemptId、输入、成员绝对起始属性及结算上下文，仅按允许动作预算交换。随机目标使用该 attempt 的既有局部流，不改招募或持久随机状态。 |
| 播放副本 | `FightReport.Capture()`、`CapturePlayback()`、`FightRuntime.Prepare` | JSON 深复制持久表现数据；非持久 inputs 另用 `Capture()` 复制。序列化的战报用于原样播放，不作为重新查当前配置解算的输入。 |
| 完成身份 | `FightRuntime.HasFinished/CaptureFinishedReport` | 三路完整播放后，只有该 Runtime 实际发出的同一个 completionNotice 引用被接受；传同值伪造 report 无完成权。 |
| 聚合提交 | `BattleSystem.OnFinished` → `HomeVillageEntity.SettleFight(FightReport)` | 先验证当前 Runtime 完成身份，再同一次 Snapshot/Commit 写战报、收据、实际通关/奖励或随机收入及事件状态；固定重复场次/迟到完成不重奖。任务观察在真实提交之后。 |
| 已提交显示 | `FightRuntime.PresentSettlement` → `UIFight.ShowResult` | 固定只显示 actual grantedRewards；随机显示该 attempt 的已提交 gross/net/tax 和原政策真实掉落。没有来源的经验、升级标记、新纪录、活动或掉落不制造数据。 |
| 退出导航 | `NavigateResult(BattleResultDestination)` | ReturnTown 或 BossList 是具体目的地，先沿原返回过渡和异步场景释放，Stopped 后才打开目的入口；下一步不自动开新战。 |

`FightReport.inputs` 为 JsonIgnore 的场次编辑输入；持久报告保留的是已经算好的有序 actions、formation/encounters/rounds、每组有序 effects/targets 以及所需 playback/projectile/Buff 展示快照。后继系统若需要可恢复的在途编辑，应在其专属范围另定义存储事务；不能从旧报告缺失的 inputs 猜回当前配置再算。

规则版本与格式版本分开：既有 v2/v3 数值和掉落政策保留；新必要机制使用 ruleVersion4/formatVersion6。新增表现字段允许 null，旧报告按原路径播放。早于 format4 且没有冻结 choreography 的旧报告只在现有 `CapturePlayback` 显式迁移边界补齐一次播放配置；这类旧数据从未保存过完整历史 choreography，不声称能恢复未记录的信息。已有 format4 及以上缺少 playback 会明确失败，不悄悄用当前配置替代。

固定/随机副本伤害保持非持久；狩猎 `FightMode.Hunting` 沿既有 v3、实际 dispatch/receipt 和唯一持久 HP，不能套用副本通关或奖励提交。当前三种模式的结算身份不供后继系统随意借用：新玩法可以复用冻结参与者、有序报告、显示副本和完成身份边界，但必须由其自己的系统提供合法入口、原结算语义及单一收据事务。

用户批准的 101007/101012 声明夹具只验证原配置机制/表现，隔离 Runtime 经济完成与进度提交，不写任务/通关或发奖励；自然前置仍未通过。具体授权见 SCOPE-DECISION-20261211.md。该夹具不能成为产品入口或后继玩法的放行机制。
