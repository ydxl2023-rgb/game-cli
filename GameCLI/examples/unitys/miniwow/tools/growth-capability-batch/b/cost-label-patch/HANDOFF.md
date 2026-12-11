# 铁匠升级 GoldLabel 窄修复

本包只准备在 B 目录；没有修改实际 client、配置、Unity 或用户档。基于 M 当前已经修正的 BuildingTitle、铁匠根组件及医院 presentation 所有权生成；不能用此前 B release 整文件覆盖当前集成。

## 合并文件及来源

- `cost-label.patch` 只修改 `client/Assets/Editor/MiniwowBuildingGrowthSetup.cs` 和 `client/Assets/Scripts/Systems/Blacksmith/UI/UIBlacksmith.cs`。实际两文件基线、候选和 patch SHA256 见 `manifest.json`。
- `assets/hub_bg_2.png` 是唯一新增 PNG，正式目的 `Assets/Data/Widgets/Common/Icons/hub_bg_2.png`。保留 Unity 正式导入产生的 meta；没有手写 YAML/meta。
- `SOURCE-EVIDENCE.json` 和 `prepare.py` 保留实际 Common FGUI 的原层级、GearColor 解码、资源哈希及复现方式。该脚本只写本 B 子目录，读取实际 client 作为窄补丁输入；交付后不必再运行。

原 `UIBuildingPanel.Refresh` 对金币数足够/不足选择 `enough` 索引 1/0。GoldLabel `title` 的实际 GearColor controller 0/page `0` 为 `FD2B2BFF`，默认颜色为 `FFF5E4FF`。字体 22、左对齐/垂直居中；产品 1.5 倍后为 33。原 GoldLabel 为 142×48，背景 `(24,7,118,36)`，title `(54,7,86,36)`，icon `(0,0,48,48)`。

原金币 loader 精确指向 CommonIcon/small_gold；医院目前的 RevenueIcon 绑定的是 big_gold，因此本补丁只复用该原生 Image 组件结构，显式换成已存在且与原 PNG 逐字节相同的 Common/Icons/small_gold。该 PNG 原画布48×48，packed48×47、offset(0,1)；原生图像精确保留1.5像素顶部空白。背景原图37×36、scale9 `[9,0,8,36]`，Unity border `(9,0,20,0)`。

运行时沿用原 `UpgradeCost` SyncText，富文本仅表达上述原颜色；没有新 VM 字段、业务状态或同步器。费用、条件、扣款、等级、任务及提交时序均不改。

## M 独占工程的重应用顺序

1. 检查两份实际源码 SHA256 仍匹配 `manifest.json` 的 base；否则按窄 diff 合并，保留其他并行修改。`git apply --check tools/growth-capability-batch/b/cost-label-patch/cost-label.patch` 已通过；patch 路径对应真实 Git 根中的 `GameCLI/examples/unitys/miniwow/...`。
2. 合并两处源码，并把本包 PNG 拷到上述唯一正式目的；用既有 UnityCLI/AssetDatabase 流程导入。现有小金币 PNG、医院、源表、结果页、场景都不改。
3. 等本次统一编译后，正式调用 `MiniwowBuildingGrowthSetup.PreviewUi` 取得此时 `forgeHash`，紧接调用新增 `ApplyForgeCost(forgeHash)`。该入口只通过现有 BindForgePanel 保存铁匠 prefab；不调用结果页、医院特效、模型或购买场景作者，不重跑 ApplyUi。
4. 对 `UIBlacksmith/VMBlacksmith/Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab` 执行 widget-metadata dry-run→正式生成。仍应24字段，`UpgradeCost` 指向新 UpgradeGold 下同名内部文字；不需要生成新 VM。
5. 在实际 prefab 核对 BuildingTitle 仍唯一，UpgradeGlow/UpgradeCommitEffect 及 UIBlacksmith 的两个序列化引用仍在；UpgradeGold 中仅一个背景/一个 UpgradeCost/一个金币。原生作者支持重入，会迁移现有直接子 UpgradeCost，避免重复节点。
6. R 在实际足够/不足库存下检查文字原色、背景/币图、费用可读性、glow和按钮/反馈；需看真实1080×1920及1080×2400/安全区。该包的静态几何与哈希不能代替真实点击和视频验收。

## 静态检查与职责审阅

本包 CodeVerify oathx-code/12：0 errors，3条 OX015 均为 Editor 作者的固定节点查找（含原有2条及本次医院源 Image 限定路径），没有运行时绑定回退。原始输出 `code-review.json`。git apply --check通过，基线SHA逐一匹配；尚未执行Unity编译/运行，由M统一完成。

只读审查本批建筑/装备增量：升级条件读取现有 passedStages、任务收据和村庄等级；UpgradeBuilding 验证 displayed expectedLevel、条件、实际费用及 BuildSeconds=0 后，在现有 Snapshot/Commit 同次持久化扣款和等级。UI不改经济，Home事件在提交后刷新并发成功/失败，购买预约/到达0.5秒成交和既有2+4反馈时钟未改。新增统计由实际 forged/sold/equipped 投影，不按任务ID造次数；本批累计条件使用已配置的精确 Tier/Quality/Slot，不能据此宣称所有后继累计比较语义。

实际铁匠 prefab 的 upgradeGlow/effect 已分别解析到4155458519478185221/1558139070354018071，指向原loop/one-shot prefab、234ppu、24000/24030独立坐标；医院沿 UIHomeHospital.presentation 的1883306956080299541组件绑定9093905481950313971/2409826319849416163、26000/26030坐标。作者已保证这些固定引用，因此不要求运行时增加查找或重复兜底。UIBlacksmith.Deactive停自己的制作协程并关闭两个效果；效果 OnDisable 清RawImage、销毁 stage/camera、Release并销毁RT；one-shot依据原非循环emitters的IsAlive结束。新结果页 Deactive 停entrance，关闭/退出沿UISystem loading ownership取消迟到加载，没有添加第二代次/超时框架。

本轮未发现其他本批新增的确定静态事务/回调清理缺陷；这不代表R已通过。仍须运行验证重复输入只扣一次、拒绝不变、成功后关页/重进保留、关页/退出无残留stage/Camera/RT、旧档及绿色两职业制造/交易真实结果。医院2级实际服务仍由现 BuildingEntity.GetService 消费：50×1.03 RoundToInt→52、UseSeconds−CutSeconds→4秒、容量3；不把零耗时两组参数称作完整计时升级。
