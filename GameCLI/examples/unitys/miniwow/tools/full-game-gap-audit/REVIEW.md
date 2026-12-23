# 独立研究复核

2026-12-17，独立复核者 reviewgap，main 99e2b7c6。只读原件和工作区，对照初次归类，未参与初次编表。未启动 Unity、未新验收、未签产品状态。参考项目 index_sources.py 报 stale 196 项，未刷新基线。核对目标 UISystem.cs 的 646 泛型 OpenWidget、852 类型数组 CloseWidget 与 LoginSystem.OnActive/OnDetive 的实际订阅、取消和立即关闭。

## 复算范围

从产品目录执行 `python -B -X utf8 tools/full-game-gap-audit/review.py`。脚本独立读取源表、propTask.xlsx 与导出配置，不导入初次盘点脚本。输入指纹、逐条件统计在 [review-check.json](review-check.json)。复算通过代表下列静态关系成立。

- SYSTEM-DEVELOPMENT-ROADMAP.md 的 1～22 与 S01～S22 按职责逐项对应。每组均有子项，数目相符。逐行回到 HotUpdate 核对原方法定义行。行号存在不能代替调用链成立。按职责归并英雄与招募、拆出墓地、交易行、符文和完整背包，不能将扩展行都解释为原有机制完全缺失。
- 从 tbchaptertask 的 TaskId 数组逐位重建 114 章 754 项。TaskChapter 与 Excel 的顺序和后继一致，40 章后无接续。前 329 项是派发范围。逐项比较后 425 项的条件、参数、阈值、直接引导与奖励，展开成功和失败两支得到 704 节点。检查 13 类中各类的原始位置，独立核固定战、探索消耗、村庄与切区前置、建筑等级、塔层、随机战供给。表述“可沿用”仅指局部能力，真实开章仍缺。
- 直接关卡 146，探索材料 145，村庄 23、切区 14。按 ExploreArea 全部 BossIDs 差集计 682 个固定入口缺失，与随机事件 198 个 ConsumerAvailable 关闭分开。BattleEntryEntity.Check 要求上一固定关已通，UIBattleEntry.cs:502 过滤未配置行。63826 的 106012 必先从 106009 连补四关，随后 64263、63827，再到 63828。建议先打通这段和材料、经济来源，MW-051 验证已有制造计数。
- 30 项建筑、15 项塔层、16 项采集、1 项抢夺只验静态契约。64221 地区 20 没有已启用随机战，集结与胜利口径需明确。64224、64225、64226、64227 均非旧累计值直接满足。HomeVillageEntity.ManorPlunder.cs:673 要求目标胜且自己在有效助威队列，ManorTasks.cs:56 限在激活记录。RecruitEntity.Dynamic.cs:506 按任务记招募，ArenaSave.cs:233 胜负后按激活键记参与。末项领奖后停留、重置与否须取得依据，未测试。
- 31 项 ForgeAnyEquipment。ForgeProxy.ForgeEquipment 发送 num，成功响应后更新仓库。产品 BlacksmithEntity.cs:717–718 按件累加，TaskCollectionEntity.cs:120、137–141、336 存入、采集和恢复激活基线，TaskEntity.cs:208–213 排除旧值，VillageTaskObservations.cs:38 取制造而非售出。支持基础机制已存在，不能代签跨重启、防重入和后段材料经济。

## 风险抽查和更正

下列原类位于 research/code-study/managed/decompiled/HotUpdate/Zombie，产品类位于 client/Assets/Scripts/Systems。

|抽查|结论与复核依据|
|---|---|
|S01、S11 完整范围|UIConsumableShopView:472 交 ConsumableProxy.CraftConsumable。InnSystem:278 检查页面，ExecuteInn 成功后才通知并播表现，参看 tools/inn-system/DELIVERY.md。DungeonProxy:97 传扫荡次数，TowerSystem:115 与 HomeVillageEntity.Tower:174 校验版本、胜利与钥匙并提交抽取；tools/tower-system/ROUNDS.md 独立 R2 通过，末层实机未验。|
|S08 原料购买|初表 RequestShopBuy 仅在 UICardExchangeView:70、93 出现。UIShopBuyView:183 交易行分支，189 常规购买走 RequestBuyShopGoods。产品 ShopSystem:534 经 CommitSelection 调实体 Confirm。通知主编调整对应，tools/shop-market-system/ROUNDS.md 有旧域 GC 例外，不能改写为退出码正常。|
|S09、S14、S22 锚点|OnHeroEquipment 仅导航，应以 BlacksmithEntity.Operations.cs:215 的强化前置及事务为据。OnRefresh、OnLoaded、OnConfirm 有跨模块同名噪声。领地看 ManorSystem:166，日常查看看 DailyTaskSystem:158–191 绑定后等待 Presented 并核页面身份。已通知主编，不能把其他同名候选当接入证据。|
|S18 与 S21|全搜 ObserveDaily 仅登录、招募、首次随机集结、收款。DailyPool 1、2 与 Task 中每项 20005×10，最多 40，DailyStage 的 60、90 档缺口成立。FirstRechargeSystem:107 受 UNITY_EDITOR 或 DEVELOPMENT_BUILD 限制，不能推导发行支付已通。|
|S26～28、S34 未实现抽查|UIMainTabsCom:193–213 依开放判断进入藏品、宠物、书，原组件 RelicCataloguePage、PetGachaPage、BookMainPage 均有记录。PetProxy:233 请求抽取并刷新免费次数。当前 UIHero:442–443 提示不可用，UIBattleDeployment:198 占位，无宠物业务闭环。UIMainFunctionBtnsCom:106–111 可开背包、邮件，PlayerProxy:463、526 取信与领附件。当前 HomeEntity:52 仅有 Mail 枚举，未见收发及领取事务。缺少产品证据不能反推服务器开放时段。|

## 结论边界

支持前述盘点口径及首阻优先级。人工深查集中在高风险链，其他功能的静态索引仅支持后续定位，不证明每个原页都对所有区服开放。未对全量历史片逐帧重审，不把系统级签收扩展到每个分支。未复核最终 HTML 外观或未来工单实施效果。全局数量以最终校验与相同输入摘要为准。
更正回读已完成。features.csv 的 S08-01 现指 RequestBuyShopGoods 与 CommitSelection，S09-05 改指强化事务第 215 行，S14-03 与 S22-05 已剔除抽查发现的异域同名候选。调整后独立复算通过。
