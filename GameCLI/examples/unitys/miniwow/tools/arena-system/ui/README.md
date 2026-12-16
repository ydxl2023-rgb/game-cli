# MW-042 试炼与竞技场界面

## 原始证据

相对路径均从 Miniwow 根目录计算。原代码见 `research/code-study/managed/decompiled/HotUpdate/Zombie`。原配置见 `research/config-study/tables`。界面包来自本机 106 缓存与已解包公共资源，`source.json` 保留 PlayMode、PvPArena、jjc_bg_6 的文件名、SHA-256、对象 ID 和 67 份组件结构（含 TipsBar）与 244 个图片地址，含控制器、关系、组件覆盖值、列表参数和转场数据。原生控件以 720 × 1560 为源设计尺寸，按 1.5 倍转到产品画布。源组件数量包括公共依赖和对照项。

| 原机制 | 产品落点 |
| --- | --- |
| UIMainView、UIPlayModeView、tbplaymode 与 MainPage.Tabs | 保留 UIHome 的 Entry404，按 village.arenaUnlocked 检查试炼。复用 UIFeatureUnlock 绑定 1023、1039。五条横幅中仅竞技场有可用业务入口，圣印塔保持锁定。 |
| PvPArenaProxy、UIPvPRankView、RankPlayer、RankItem、ChallengePlayer | ArenaSystem 接现有 HomeEntryRequested、HomeReady、HomeSessionClosing。榜首三位用固定容器，后续用 SyncFancyView 回收。名次点击查看防守阵容，选择对手的信息按钮对机器人显示限制。 |
| UIPlayerHead、UIUtils.ShowUIEffect、tbhead、tbborder | 3001 至 3004 头像，1001、1002、1004 静态框。1003 取原 e_ui_yuanzhengtongshuai_1 粒子和 11 项依赖，参照 MiniwowFirstRechargeSetup.Shine、MiniwowOpeningEffectsSetup.CreateEffect 和 BuildingUpgradeEffect，页面共享一份正交投影，回收单元借用纹理。 |
| UIPvPArenaPrepareView.OnShow、SelectTrade、OnRenderHeroList、OnClickHeroList | 使用实际已拥有且战斗资源可用的 HeroCard，按战力排列，按职业筛选，点击切换选中。攻防各保留一套，按 Column 排列。阵容投影使用已有 Spine 数据。 |
| PvPArenaBattlePage、PvPArenaResultPage、PvPArenaUpRankPage、PvPArenaStatisticPage、RecordItem | 竞技场战斗与记录共用 ArenaBattlePlayback 和实际战报。中断重入从头播放同一已提交战报，可跳过。播放失败关闭挑战页面或在回放时提示，保留待恢复结果。回放不发奖。 |
| PvPArenaRewardPage、PvPArenaShopPage、ShopBuyPage | 日周页签、兑换数量和费用由正式表及存档驱动。成功后执行飞入背包和缩放反馈。 |
| 产品 UIHero、WidgetSpritePath.Prepare、SyncScrollRect 和 WidgetMetadataPrefabGenerator.Generate | 复用卡片与图标地址，在首次同步列表绑定前预载。VList 承载英雄和记录。所有页面及条目由 Editor 创建并生成 Metadata，运行时不解析 FairyGUI。 |

## 可复建步骤

需要本机已提供的原始包、公共图集、正式表、已导入的英雄和战斗资源以及 UnityPy。以下是 PowerShell 7 命令。输出临时数据均位于 Library。

```powershell
python tools/arena-system/ui/decode.py
python tools/prebattle-fidelity/collect-effects.py e_ui_yuanzhengtongshuai_1 --folder Assets/Data/Widgets/Arena/Effects --mesh-identity-paths --bundle-directory client/Library/GameCLI/Continuous/cache106 --output-root client/Library/GameCLI/ArenaSource/staging --evidence-prefix client/Library/GameCLI/ArenaSource/frame
$work = 'client/Library/GameCLI/ArenaSystem'
New-Item -ItemType Directory -Force $work | Out-Null
Set-Content "$work/ui.request" 'dry-run' -Encoding utf8
```

在目标工程停止播放且编译完成后，MiniwowArenaSetup.Poll 验证工程身份并读取请求。核对本次 `ui-dry-run.json` 的时间和 ok 后再执行下一段。apply 会重建竞技场资源，并保存 UIHome 和 UIFeatureUnlock 的相关绑定。避免与其他预制体写入并发。

```powershell
Set-Content "$work/ui.request" 'apply' -Encoding utf8
```

dry-run 验证输入和临时层级。正式导入、粒子、战场挂接、列表实例与 Metadata 的两次生成在 apply 完成。回读 `ui-apply.json` 和 `UIArena*-True.json`、`UIArena*-False.json`。R1 冻结时的生成报告为 15 页、243 个图片地址，UIArena 63/63、UIArenaHero 12/12、UIArenaRank 9/9、UIArenaRecord 11/11。该轮四个预制体的本地 fileID 均能解析，包括嵌套实例。该检查只证明生成和引用闭合。

## 引导与核验边界

- 1025003 至 1025012、9005 对应步骤使用 Main/MainPage/Tabs/2、试炼第 0 行、排行榜挑战、对手第 4 行、出战卡片第 0 至 4 行和出战确认。原表将第 4 行写成 PvPArenaPreparePage/playerList，绑定保留原键，目标为实际选择对手页的按钮。1049 沿相同试炼入口转排行榜商店和第 2 行购买。
- TaskGuideTarget 绑定实际按钮，英雄筛选重新生成当前可见列表序号。手指不替玩家选择英雄。原 OnClickHeroList 对已选卡执行下阵。重复引导恰好已有前五名上阵时，按序点击会全部下阵，空队确认提示并阻止扣票，需手动重新上阵。
- 保留原开放条件。现阶段第 15 章无法自然到达，隔离验证不证明自然任务链。未接入圣印塔或圣印。
- 原 GoWrapper 为每个头像单独播放特效，产品复用一份投影，因此多个 1003 动画同相。原 BlurBlackBG 改为半透明遮罩，头像裁切、文字描边和数值排版存在渲染差异。界面转场和控制器按状态实现，未完整移植每项 FairyGUI 时间轴，尤其历史名次弹层。统计页签选中表现、长屏适配、嵌套列表复用、粒子材质与手指时序需要运行画面核验。此处不以源数据或预制体生成结果代替实机动态验收。

## R1 退回项的界面修改

- R1-3 对照 UIPvPArenaShopView.OnRenderGood、UIShopBuyView.OnShow、OnSliderChanged、OnClickNumList 和产品 UIShopPurchase。5001 至 5004 四行按 ArenaShop.Amount 显示每包 1、1、5、5 件，单包价格依次为 20、60、40、160。弹窗图标保留每包数量和品质框，数量栏显示包数，购买按钮显示代币和总价，余额不足时总价标红。预制工具从 UIShopPurchase 复制 QuickPanel 到原 numList，依次采用连续已解锁区域的最后一行 QuickBuyNum。重置回到一包，增量、加减和滑条均受剩余包数限制。
- R1-3 对照 UIPvPArenaShopView.FlyItem、产品 ShopFlight 和 MiniwowMarketSetup.Flight。已提交的兑换按序播放，每次 0.6 秒飞行和缩小，袋子用 0.2 秒淡入，到达播放 Shop 自带 e_ui_wuping_huode_1，袋子每 0.1 秒往返缩放后用 0.2 秒淡出。复用 BuildingUpgradeEffect 的一次性投影和释放机制。为避免复用袋子及粒子时互相打断，连续购买的动画进入队列，账本提交无需等待。离开商店或关闭界面清空队列、停止协程、隐藏飞入物、释放特效并重置袋子。
- R1-4 对照 HomeVillageEntity 的 AcceptArena、BuyArenaTicket、RefreshArena、ExchangeArena。拒绝时优先识别待结算或版本变化，再以当前状态判断日限、满票、道具不足、售罄与代币不足。未识别原因保留通用提示。失败不投放飞行动画。
- 本段记录实现和原版对照，后续生成及独立审查需各自记录结果。
