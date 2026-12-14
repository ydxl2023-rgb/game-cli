# MW-077 第一轮独立复核

独立复核人 Codex /root/quality。候选 candidate01.json 共 11829 文件，清单 SHA256 为 65c0bb23cd4c79d8cc7d5830dda4b2f5434ffb6844a435f9f65eaa72cfabceea。复核统一批原始输出和实际代码，未重跑、未操作 Unity 或存档。

**规范、静态架构及原生资源分项通过。交付文档有一项待修正。**

- standards/exit.json 和 resources/exit.json 均为 0。standards/raw/checks.json 记录工具、规则和范围。code.json 对 374 个文件统计 65741 行，XML 7792/7792。editor.json 对 9 个文件统计 4706 行，XML 192/192。architecture.json 为 374 文件、14 系统、空 issues。naming.json 为空 issues，批次记录检查 4839 项。生成配置和第三方内容按工具排除范围处理。
- 运行时代码 11 处人工项。GamePlugin 的 UNITY_EDITOR 条件及启动校验、ActorEntity 生成校验、BattleEntryEntity 和 ExploreEntity 随机事件状态、BattleRandomMapCellView 空格状态、UIHero 无技能、HomeEntity 出生点、HomeScene 系统缺失、TaskEntity 奖励接收检查均有具体分支条件。UIBlacksmith.Deal.RefreshWorn 在空槽返回前已设置 DealBare 和 DealWorn。编辑器 5 项中 MiniwowEquipmentPurchaseSetup 与 MiniwowHeroEquipmentSetup 的 4 处节点操作用于制作预制体和场景，MiniwowMarketSetup 的空项检查用于滚动项。未见借这些分支在运行时补造装备 UI。
- 回查 ForgeProxy 的常驻和一次性图纸、预约、成交、锁定、分解，UITradeMarketView 的排序及购买，HeroData 的属性读取。BlacksmithEntity 处理规则，HomeVillageEntity 在 ExecuteBlacksmith、ChangeEquipment、CompleteEquipmentPurchase 集中提交，VillageTaskObservations 消费制造和成交事实，TaskCollectionEntity 保存激活基线，FightRuleSnapshot 固化战斗输入。三槽叠加相对原入口取首项的差异由本地规则覆盖。
- resources/raw/native.json 记录 changed 514、named 11263、images 511，issues 为空。检查涵盖变更资产及 meta、GUID、预制体及场景外部引用、图片源字节与 Sprite 导入及配置路径。此结论限于静态检查范围，操作效果和画面由对应验收环节判断。

## 退回开发 Q01

tools/equipment-system/DELIVERY.md 第 13 行分解依据误写 UIBatchDecomposeView。原类第 22、77 行使用 PetMeta。应引用 Zombie/UIDecomposeView.cs 第 49、97 行，筛除预约和锁定装备后调用 ForgeProxy.DecomposeEquipment。resources/source-usage.json 第 148 行与 prepare_resources.py 第 284 行已指向正确原类。需修正交付表并在后续候选中复核。

签署范围仅含以上分项，保留 Q01。
