# MW-077 装备交付与独立验收记录

**当前状态（2026-12-14用户确认结案）：MW-077功能已完成并提交，数据库同步为done，性能问题由独立专项继续处理。** 唯一明确功能阻断已在本文末追加修复并实测，状态依据见[STATUS.md](STATUS.md)。下文三轮历史裁定、原始独立签字和证据范围保留，不把历史失败改写为通过，也不补造新一轮整体签字；旧“停止/未提交”等描述按各自发生时点理解。

仅涉及 examples/unitys/miniwow。正式源 [propBlacksmith.xlsx](../../config/propBlacksmith.xlsx)、[propCommonText.xlsx](../../config/propCommonText.xlsx) 由 [configure.py](configure.py) 暂存后安装，经 [统一导表](../town/export-scene-config.ps1) 生成类型、加载注册和数据。运行态使用正式表。原生装配通过 Editor 中的 MiniwowForgeResourcesSetup、MiniwowEquipmentPurchaseSetup、MiniwowHeroEquipmentSetup、MiniwowMarketSetup、MiniwowForgeCatalogSetup、MiniwowForgeDealSetup、MiniwowForgeProductionSetup 完成。原始依据见 [UI 解码](resources/source-ui.json)、[引用位置](resources/source-usage.json)、[资源映射](resources/manifest.json)、[柜台点](resources/world-points.json)。

## 机制和核查入口

原始类位于 research/code-study/managed/decompiled/HotUpdate/Zombie。表位于 research/config-study/tables。本地实体和界面位于 client/Assets/Scripts/Systems。development 源基线检查 559 个文件中 196 项原始哈希不同，保留旧基线。复核目标 XEntityManager.QueryEntity、UISystem.OpenWidget/TryGetWidget、Widget 绑定和现有 Home、Shop、Recruit、Fight 的调用方式。继续用事件请求、实体快照、村庄聚合提交和原生 Metadata，不另存第二份经济状态。

|原始机制及配置|本地提交和消费|核查入口|
|---|---|---|
|ForgeProxy.GetEquipBuilding、GetFormulas、GetOnetimePapers、RecommendForge，tbbuilding、tbbuildinglevel、tbfeatureunlock|BuildingEntity.IsAvailable 保留 60329 和 60972。GetRecipes、Recommend 按当前店、部署、职业和库存投影。60002 武器、60016 防具、60003 饰品。三店图纸功能门槛与各自建筑一致|reference、entities、natural、armor、ring|
|UIForgeView.OnNumChanged、OnClickMaxBtn、OnClickMaterialList、OnClickForgeBtn，ForgeProxy.ForgeEquipment，tbitem、tbheroequip|UIBlacksmithConfirm → Quote / Change 核当单缺口，单独提交钻石补给。4 个来源跳转 ID 均有 TaskGuide。ExecuteBlacksmith → Forge 在同一候选扣料、扣图、推进随机流、写实例和 forged。成功清选择，PlayProduction 仅消费已保存批次|batch、supply、boundaries、entities|
|ForgeProxy.LockEquipment、DecomposeEquipment，UIDecomposeView，EquipmentDisassembly|Change 先核整批唯一性、归属、预约、锁，再按定义和当前行累加返还。按店 300 限制新增，转移不裁剪。货架锁防分解，已穿戴锁阻止换下|batch、boundaries、entities|
|ForgeProxy.DealWithHero、SellEquipment，BuildingHeroStateBuyEquipment，tbglobal|预约只存临时订单。HomeEquipmentPurchaseRuntime 逐帧驱动本人到达。CompleteEquipmentPurchase 核占用，再由 CompletePurchase 重验身份、原槽、价格、职业、锁和钱包。到达后 0.5 秒提交，后续 2 秒等待与成功表现不改变账目。取消只释放动作。本人钱包进入分店待领，Collect 归玩家|natural、armor、ring、entities、[柜台说明](BATTLE.md)|
|UIEquipmentStrengthDetailView.OnClickStrength、UIHeroDetailEquipmentCom、tbequipmentenhancelevel、tbequipmentaffixlib/pack|Hero 页发操作请求，HomeVillageEntity.ChangeEquipment → Change。真实地区 7、当前行扣费、下一行属性、原包升档后加槽。5204xx 七件可至 +9，其余缺下一行拒绝。旧实例缺词条保持空|hero、entities、boundaries、[公式和重复档说明](isolated/README.md)|
|HeroData.GetEquipmentAttr、HeroProxy.GroupMatchRequest，tbattribute、tbtotalattribute|槽 0 armor、1 沿用 equipped、2 rings，键是英雄 ID。shelf、三槽、listings 任一实例只占一处。CaptureAttributes 合并三槽、升星和百分比。Commit 调用 MigrateHealth 限制当前 HP。新战斗冻结，已付场和旧战报沿用旧输入|attributes、fight、natural、[42 属性消费表](BATTLE.md)|
|UITradeMarketView.SortEquipment、OnClickBuyBtn，AuctionPrice、EquipmentSoldInvalidTime|地区 6 开始，换下时冻结实例、卖家、价格及 UTC 截止时间。AdvanceShop 和 ChangeEquipment 处理到期。未售原物回库，买回扣玩家金币入卖家钱包。已移除条目不因回拨重建。两条路径都不记制造或柜台销售|buyback、entities、boundaries|
|tbtask、tbchaptertask 条件和 ListParam|VillageTaskObservations 从唯一 forged / sold、实际装备槽观察。TaskCollectionEntity.ActivateForgeTasks 记录基线，旧活跃任务沿用旧进度作 forgeCarry，仅新增成功件数入账。HeroEquipmentLevel 按最低档、品质、指定槽核英雄并去重。已领状态保留|[104 处参数](../development-tasks/equipment-mainline-source.csv)、任务隔离记录|

原服务端无可本地调用的制造、战力和战斗实现。独立随机流沿用招募的拒绝采样，按原表双层权重，品质不重抽。交易列表同档同品质用副本试穿后的英雄战力排序。战斗取整、评分和破防等本地选择详见 [战斗说明](BATTLE.md)。旧收入沿用 revenue，其余两店按 income 分户。所有实例号保持 Int64。

## 来源边界

[逐项来源](source-paths.csv) 覆盖 107 项币物和 70 张图纸。各列按正式导出表名列出关联行号，探索用地区/事件标记，感叹号表示 ConsumerAvailable 为假。Pool 仅为候选池。BlacksmithRecipe 和 BlacksmithEnhance 两列是分解返还，不能证明首次可取得。JumpIDs 为引导入口。BuyoutPrice 仅 76055、76077、76078、76079 为 100。任务配置中 210301、210311、210321 分别出现于 10107、10110、10113，三张还见于 62102。310411 见于 63002。未把这些配置视为已领取，余下 66 张在所查正式奖励列中无来源。高阶机制以明确的隔离库存验证。另见 [196 件原始定义](../development-tasks/equipment-source-catalog.csv)、[材料原始池](../development-tasks/equipment-material-sources.csv)、[属性来源](../development-tasks/equipment-attribute-source.csv)。

## 统一台账

独立签字副本见 acceptance/round01 至 round03。原始 CLI、MP4、快照和备份沿用忽略目录 client/Library/GameCLI/EquipmentSystem，以下相对于此目录。备份和完整用户数据不进入交付文档。

- 2026-12-14 13:39:03 至 13:40:02，工具预检 runs/20261214-053903-799604-preflight。一次实际 6011 买 12、制造 110001、领 976、完整重启与恢复。原片 one-forge-window-video/capture.mp4，33.126 秒。脚本末断言错误假设库存静止，保留原失败。working/preflight-reconciliation.json 复核七段，地区 1 事件 4 计数 9→10 对应多一件 76001。完整命名空间与双镜像精确恢复，无活动备份。预检不计正式签字。
- 预检后至首轮冻结前，修正制作首帧计时、详情对比度、库存详列、来源跳转、预约选择和交易弹层。working/export6.log 为最终语言表导出。working/catalog-apply.result、deal-result.json、production-result.json 和 hero-result.json 为装配结果。quality/dev03 为开发自查。
- 13:57:19 至 14:03:37，第一轮 377.741 秒。candidate01.json，起止 65c0bb23cd4c79d8cc7d5830dda4b2f5434ffb6844a435f9f65eaa72cfabceea。runs/20261214-055734-838728-round1。离线 6 组、运行时 7 组执行，两个侧店观察器在系统激活前调用失败。独立验收未通过。原片中挂牌名称遮挡、交易属性低对比度、两种弹窗误用关闭图，另有制作短窗长帧，未签时间。规范通过，文档 Q01 已改为 UIDecomposeView。
- 自然链核算见 round01/functional-review.md。原始 033 的英雄 125 已有 499922 金。真实地区 1 采铜计数 5→6，另购 6011 十一份花 110。制造 110001 扣 12 铜、5 碎片、67 金，得到 #8。帧 1266 预约，1371 到达，1395 成交，游戏计时 0.517 秒、墙钟 0.818 秒，仍有 3 枚飞币。1447 动作结束，1585 独立反馈结束。本人扣 113，HP 1300 不变，#3 回库。201001 新战斗 74b341635af347faaa40243afd312636 使用 #8 的 724 生命、60 护甲，胜利后 7 笔交付，店收入 791+113 手领 904。完整重启玩家金币 22098、本人 499866、店收入 0。此链未补造材料和任务。
- 14:03:37 至 14:07:41，集中修复与准备 244 秒。按 CommonEquipment 160×160 原中心枢轴计算 0.6 倍显示位置，恢复 EquipmentDetailCom 的属性文字和 CommonButtonBig 的黄色按钮。补给文案使用确定购买。观察器先激活系统，短窗加入轻量采样。
- 14:07:41 至 14:08:32，第二轮 50.618 秒。candidate02.json，起止 fa8448f4fbc57d5d2e348f14a4a657bd7400c4af3b3b6af688a04d6858ebd499。runs/20261214-060806-761688-round2。原门禁 60972 拒绝和内存隔离恢复有据。错误提示 60329 的弹窗阻挡导航，53 帧未见显著变化，触发公共录制保护，未进入成交和其余动态项。进入 Play 时 UnityWebRequestAsyncOperation 清理上个域的 GC 句柄出错四次，保留 007-armor-console、final-console 和 round02/GC-native-log-slice.txt。规范与资源复核通过，另报 Q02 数量缩写。前两轮均已精确恢复命名空间和双镜像，Stopped、未暂停、无活动备份或录屏进程。
- 第二轮后集中处理 UIShopPaperCom.RefreshTier、ForgeProxy.GetAllPapers、UIForgeView.OnClickEquipment、UIShopHeroCom.Refresh 和 UIUtils.FormatNum。按实际常驻配方取最高档，六项下拉按门槛锁定，读取 Forge_Title 和 Forge_Info。配方按品质、星数降序，补推荐角标、图纸件数、预览和已穿装备查看。大额数字复用 ExploreNumberText.Format。侧店使用 HomeBuildingCondition.DescriptionTextID。仅为验证后期路径，隔离档位取真实建筑等级，侧店先验原门禁拒绝，再临时切换内存中对应的单行门槛到真实已领的 60329，finally 还原 60972。未改源表门槛和任务收据。
- 14:08:32 至 14:18:02，修复及准备约 570 秒。working/export7.log、working/compile17.json、working/catalog-apply.result、deal-result.json、preview-result.json、production-result.json。MiniwowForgePreviewSetup 安装只读详情，交易页按已部署英雄和真实库存排序。没有独立服务器装备战力，详情展示穿戴前后英雄战力差。首轮 UI 问题原片保留，未用后续结果覆盖。
- 14:18:02 至 14:24:17，第三轮 375.262 秒。candidate03.json，11841 项，起止 b8b1d040c531a8fc301fb7cc6a7011fb7aad7af9110ee5995e5130f5893f54c8。runs/20261214-061814-596839-round3。standards、resources、entities、armor、ring、batch、buyback 执行成功，supply 在来源导航失败。两个侧店成交分别经过 0.515、0.550 游戏秒。1080×2400 安全区和 2160、2340 几何见 ring；1920 见其余路径。批量 35 帧、1.031 秒，裁缝 3 帧、1.172 秒，饰品 24 帧、1.285 秒，补给后单件 16 帧、1.051 秒。长帧保留实测值。Q01、Q02 已关闭。未改的战斗、任务、三槽强化和自然收支复用首轮，配方排序、英雄交易 UI、两个侧店和制造确认用第三轮证据。

## 最终裁定

**第三轮已达上限，整体未通过。停止开发与重跑。** 410001 的 76043 来源点击后，BlacksmithSystem.OnForgeMaterial → TaskSystem.OnContextGuide → TaskGuideRunner.Start → TaskPresentationAction.Start，1000017 的 OpenUI("ExploreMapPage") 无接收者，实际目标页超时。final-console.json 保留 1 条异常。106 项材料引用此引导，其中 93 项只有这一项来源跳转。实际失败样本是 76043，其余仅标为共享路径风险。原始 249、250、251、groups.json 和 diamond-shortage-window-video/capture.mp4 可回查。按要求未在第三轮后改动产品或工具。

三轮均在运行前重新保护当时用户全档。第三轮 restoration.json 的 exactNamespace、exactTyped 均为 true。完整命名空间 bb96dca27d54e0b460b9f00d0a9289982b45c5bd4025a57376b96608146d4b69，类型镜像 1d69c251efa05cb84fa58d982fed1aebd0948b84393502546f62fd0dc66e0f93。14:24:16 确认 Stopped，未暂停，无活动备份和录屏 PID，恢复错误为空。第二轮跨域 GC 错误保留原始日志。未提交、推送或发布。

每轮独立签字和 CLI、直录 MP4 索引见下表。各运行目录下 unity.jsonl 保留原始 CLI，groups.json 列分组，*-pts.json、*-manifest.json 和 *-window-video/capture.mp4 对应操作和时间。签字原件和原始媒体留在忽略目录。

|轮次|功能与动态|规范与资源|保存与恢复|
|---|---|---|---|
|1|[原片及业务签字](acceptance/round01/functional-review.md)|[规范](acceptance/round01/quality-review.md)|[恢复](../../client/Library/GameCLI/EquipmentSystem/runs/20261214-055734-838728-round1/restoration.json)|
|2|[失败与日志](acceptance/round02/functional-review.md)|[规范](acceptance/round02/quality-review.md)|[恢复](../../client/Library/GameCLI/EquipmentSystem/runs/20261214-060806-761688-round2/restoration.json)|
|3|[最终复核](acceptance/round03/functional-review.md)|[规范](acceptance/round03/quality-review.md)|[恢复](../../client/Library/GameCLI/EquipmentSystem/runs/20261214-061814-596839-round3/restoration.json)|

## 2026-12-14 追加修复与主城性能抽样

用户另行要求修复材料来源并初查主城卡顿。下述为专项开发验证，保留第三轮独立验收原结论。

- 原始 BuildingInteractiveModule 的 Explore 入口打开 Level/ExploreMapPage。正式 TaskGuide 1000017 调用 OpenUI("ExploreMapPage")。原有 TaskGuideRunner 解析后由 TaskPresentationAction.Start 发布请求，缺少对应接收方。BattleSystem 现仅接收这个地图操作，复用 HomeSystem.OnHomeMap 使用的 OnOpen 和正式入口检查。UISystem.OpenWidget<T>(Action<T>, Transform) 加载回调报告成功或失败，取消只释放当前引导所拥有的未完成打开请求。未绕过入口限制。development 漂移检查仍为 stale，未刷新基线。
- 沿用真实村庄存档，隔离输入只将铁匠铺等级设为 10 以显示 410001。两次专项操作均从主城走到铁匠铺，点 76043 → 副本获取 → UIBattleEntry → 关闭返回，核对装备账本相同。原始证据位于 client/Library/GameCLI/EquipmentSystem/development 下的 20261214-063400-967954-preflight 和 20261214-063947-883795-preflight。见 017、018、019、020、source-link-window-video/capture.mp4、restoration.json。两次全档及双镜像精确恢复，Stopped、未暂停、无活动录屏或备份，Console 零错误。仅覆盖该跳转样例。
- 每次先静置约 10 秒，再录制并用真实操作走至入口。以 Canvas.willRenderCanvases 实时时差和两帧间收到的 HomeVillageChanged 分组。006 为静置，007 为单独测量的 Snapshot，013 为走动至页面打开。优化前 8 次 Snapshot 中位约 44 毫秒。InnSystem 与 HospitalSystem 现在一次复制各自的制作计数字典和两项计数，ExploreSystem 直接核对同一份奖励收据。未改变村庄事务、任务事件、存档和角色移动。
- 发生状态变化的帧，静置中位从 422.0 毫秒（8 帧）降至 223.1 毫秒（7 帧），走动中位从 463.7 毫秒（10 帧）降至 338.3 毫秒（11 帧）。未发生状态变化的帧中位约 16.5 毫秒。优化后走动最长仍为 539.8 毫秒。样本是编辑器内各一次，包含导航操作与进入店铺，不能外推到设备。内存分配计数器返回全零，未用来估算分配。后续可重点测量真实提交中的 JSON 克隆、PlayerPrefs.Save 及事件订阅者耗时，现有数据不能把剩余卡顿归因于某一项。
