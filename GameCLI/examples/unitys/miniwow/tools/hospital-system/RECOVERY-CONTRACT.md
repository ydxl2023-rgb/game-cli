# 医院健康、服务与事务契约

2026-12-09，MW-065。当前实现及最终候选/独立签字分别留据；本文不代替运行验收。范围依据为[完整医院计划](../development-tasks/NEXT-HOSPITAL-SYSTEM-PLAN.md)，原方法依据为[机制矩阵](MECHANISMS.md)。

最终candidate09已独立48/48通过，三签及62轮完整原档恢复见[最终报告](acceptance/FINAL-ACCEPTANCE-R.md)；主Agent最后只读Registry/typed/镜像及候选核验通过，MW-065已done。声明输入、跨版本严格继承和未交付范围仍按下述契约及[交付记录](DELIVERY.md)执行。

## 唯一健康和本人钱包

`HeroEntity.ReadHealth(saved, heroId)`读取现有权威数据：主英雄为`healthPercent`，非主为`recruit.health[heroId]`，未写健康覆盖的新招募者沿正式`RecruitHero.InitialHealthPercent`初始化。单位都是整数百分比点，上限100；0表示没有可治疗的存活资格。`HeroEntity.RecoverHealth`只向该实际来源增加已冻结的药效并封顶100，返回实际恢复量。医院服务记录只有身份、效果和实际恢复量，不保存第二个当前健康值。

HeroCollection保持每名实际英雄的HeroEntity实例，直接从同一完整聚合恢复健康、本人钱包和医院状态，不再为非主构造脱离服务身份的临时主英雄档案。钱包沿现`heroGold`/`heroGoldById`，`HomeVillageEntity.ReadHeroGold/SpendHeroGold`处理同一村庄候选，HeroEntity的gold是该来源的只读投影；医院不能扣玩家建造金币代付。库存、医院待收收入和任务/交易收据同样沿原聚合。

原作是long HP和属性Health。本产品旧档只有整数百分比，无法无损表示任意战斗HP；未来狩猎/战斗对接须由Hero明确唯一精度、转换和迁移，不能把当前百分比称为原原始HP，也不能把旅店stamina的Ceil算法套到HP。医院恢复不改变行动力、经验、等级、地区或派遣seed。

## 治疗意图、名额和到达

`GoingToWait → Waiting → GoingToHealing → Healing → Leaving → Complete`区分真实行走、无偿等待、预留、付费和出院。`GoingToHealing`及`Healing`占容量；Waiting不扣药/钱。原Goods次序决定首个有货且本人能付最终价的药，不承诺FIFO。

自动请求沿原≤80%门槛，只在真实回城后接受；60104首次例外不能推广到所有英雄。大于80%的英雄无需因医院存在强制回满。死亡、未拥有、未确认首次招募、已付旅店、满健康、未建成/未开放不开始付费治疗。高优先动作占用时等待/让路，药品、本人币或名额变化后重检。

HomeHospitalRuntime只驱动现有ActorEntity和原NavMesh。原`HealingWaitPoint`、`HealingPoint`和`InHealingPoint`由正式原生作者序列化绑定；医院出院偏移使用原负z、Y轴45°的15位置分布。`HospitalHeroArrived`携带当前Home附件`routeOwner`、visitId、heroId、phase和真实到达结果。HospitalSystem确认当前Ready Home及自身时钟仍持有附件；实体再检查该身份和阶段。无路/失败不能走进付款分支，必须释放预留。

到达治疗点后重新检查药品、本人的最终售价、存活/占用和容量，随后在同一`HomeVillageEntity.Snapshot/Commit`中完成本人扣款、耗药、医院待收收入、实际药品、药效、开始时间、UTC deadline和Healing身份。未到院不收费。最终价为原`Mathf.RoundToInt(basePrice × (1 + PricePct / 100f))`；时间为`UseSeconds − CutSeconds`，保留0秒。

## 截止、出院与后续行动

HospitalSystem拥有一次Home附件的协程；权威时间是已付visit.endTicks，页面没有独立恢复钟。到期在同次提交中写唯一健康、实际recoveredHealth、treatmentReceipts、累计treatments和Leaving；重复推进不再收费/恢复。药效和价格在付款时冻结，后续建筑升级不重算已付结果。

Home将已付英雄放入原InHealingPoint并隐藏既有场景Shape；出院回原HealingPoint偏移，恢复模型并播放独立原HP反馈，然后释放本次业务身份。反馈自然播放完，不阻挡下一次探索/购装，不因新访问截断。

Home每帧先RetireRoutes清理失效旅店/医院路线，再安装探索、税、购装等新动作；旧取消不得停止新动作。医院预留/已付治疗保留原Healing高优先，等待路线让税/购装等原高优先动作。探索读取唯一健康和服务占用，不直接完成治疗或重建派遣补满；当前>80%且无恢复访问的英雄可以继续现有探索。首次60105仍沿其独立已交付引导旅程。医院不冒充墓地复活，也不交付新狩猎链。

普通关页只释放Widget、列表、资源与飞料表现，已付治疗和自动工作继续。正常退出/独立卸载停止所属协程和未提交生产工作；重装按原已付deadline续算，不重收费。独立卸载未付释放、付费原deadline恢复、旧owner迟到拒绝及零秒新付款反馈均已实际专项通过。正常关闭确走Unref而非Deactive；显式解绑三列表/自有飞料后，独立真实双活飞料7旧引用及非空患者8旧引用核VM为空、订阅0、列表0、句柄0，库存不二次变化。最终按未变清理/业务及C09实际显示复验继承，原阶段失败仍保留。

## 制作、自动工作和任务

手动制作沿已批准的即时1原料→1药品提交点，当前具体产物必须属于已开放Goods；之后3秒制作和0.5秒飞料只有表现权，不能再次扣发。`hospital.crafts[productId]`累计真实该产物的批数；旧全局crafts继续保留历史。

自动开关持久。在线每3秒一个未提交工作，按原Goods次序逐种补到10；缺当前原料暂停、补料继续，普通关页继续，退出不追产。工作保存身份、实际产物和在线截止；提交时重新确认当前配方仍开放、原料足够、目标库存未达10，再作1:1事务。手动制作或患者消费发生后均以当前数量重检；不存在独立自动库存。

医院通过通用TaskProgressReported报告：CumulativeBuildItemTimes以真实productId和对应累计批数；UseCostItem(60018)以实际完成治疗次数；ReceiveBuildingGold以真实非空领取次数。VillageTaskObservations不再把全局crafts/主英雄完成布尔转发给制作和治疗任务。任务领取与业务提交分开，不写特定任务完成状态。

收入在真实原飞币完成回调后，用当前presentation身份与持久collectionReceipts一次领取已冻结金额；回调开始后新产生的收入留在医院。玩家金币、本人钱包、医院收入、旅店和税分账。

## 旧档迁移

仅`hospital == null`迁移。旧主英雄Healing成为legacy visit，保留旧healingEndTicks、原健康和已扣本人币/药、医院收入、收据。旧实现没有保存独立药品/药效字段，迁移沿其原GetService当前首档读取语义冻结，不退款重收、不提前回满。旧Traveling成为未付款等待路线；旧Complete只保留历史已完成一次的观察，不制造新付款。

旧全局crafts只迁入真实历史首药77101，不能复制成每种药次数。hospitalRevenue、hospitalCollections和所有既有村庄/任务/交易收据保持原值。新字段嵌入同一个原存档键，不增加PlayerPrefs键或第二健康、恢复、收入账本。主recovery/healingEndTicks保留兼容历史消费者的投影；新付费恢复以实际医院visit为权威。

## 配置能力与后继边界

正式propHomeBuilding源表和导出提供医院1～200级/1050条有序Goods，全部价格、减时、容量、费用、条件和6档材料/药品。1～5档沿原数组尾对齐；51级起六档按本轮批准5/5/15/50/80/100修正150条旧负索引，保留原来源证据。200级首药时间0秒。

后续同类型等级/商品/资源可沿现稳定数字ID与语言表配置；新机制类型须重新研究。60018011仍依61428，MapId通过唯一地区接口读取，缺未来地区真值则保持锁定。高等级/未来药材验收输入只证明机制，不能冒称自然升到200。建筑时间仍原0，不新增升级计时/加速。本轮不交付完整探索、狩猎、墓地或批量章节。
