# Android 集结、战斗与结算视口修正（2026-12-02）

最新 APK 已覆盖安装到 MuMu，使用真实存档完成“集结 → 开战 → 三路普通交战 → Boss → 结算 → 返回村庄”。
设备为 Android 12、900×1600，应用 `com.gamecli.miniwow`，最终复测进程 PID 5120。

## 原因与修改

- 集结：`Gather` 固定 1080×2400，在 1080×1920 视口中底部多出 240 单位；其底部面板的出战和返回控件被裁掉。`BattlePassageView.TickGather` 计算真实视口底边在面板父节点中的位置，补偿下沿差值，继续使用原来的缓动与出战回调。
- 战斗：三个 `Surface` 固定在距顶 602.74286、1200、1797.2572，单路高 568.2857。第三路超出屏幕；`LaneOverlays` 自身又是居中的 2400 高容器，造成 Boss 血条与相机画面错位。
- `UIFight.FitBattleViewport` 读取 `Screen.safeArea`，经当前 Canvas 相机转换为全屏 Widget 的本地矩形。三路保留原始宽高比，统一缩放后按顺序排列，顶部留 24、路间留 16，底部预留提示和操作区。没有非等比拉伸战斗相机或角色。
- `BattlePassageView.FitBattleLane` 把现有单路 Overlay 及角色详情归入对应 Surface，Boss 血条、首领预警、路终结果与相机画面共用一个坐标基准。原渐变边缘同样跟随所属 Surface。原伤害与角色血条仍由 `BattleNumberPresenter` / `BattleHealthIndicator` 投影到真实 Surface。
- 结算：`Overview` 与 `OutcomeDetails` 原本各自居中固定 2400 高，顶部插画被截、奖励区压住返回键。现在两层共用顶部位置与等比缩放，以原始内容有效高度 1900 留出独立底部操作区，保留原三列卡片、插画、任务动效、字体和奖励数据。
- `MiniwowBattleViewportSetup` 经 dry-run / apply，通过 Unity `SerializedObject` 与 `PrefabUtility` 绑定三个已有渐变边缘及提示节点。`UIFight.prefab` 只增加五行引用，原 GUID、Metadata、VM 字段顺序均保留。没有手写 prefab YAML。

运行时代码：

- `client/Assets/Scripts/Systems/BattleEntry/UI/UIFight.cs`
- `client/Assets/Scripts/Systems/BattleEntry/BattlePassageView.cs`

本轮未调整战斗计算、阵容、伤害、任务资格、奖励或结算持久化规则。

## 参考机制与产品差异

实施前核对 verified binding 与 `ProjectSettings/GameCLIProject.json` 的两项身份。读取共享 development-rules、development 源码学习入口、SYSTEMS/FRAMEWORK、Widget、Battle 与 Miniwow 集结战斗约定。
重新运行 `index_sources.py`，参考源码仍为 stale；原始漂移列表在 `source-drift.json`，未刷新不相关源码基线，也未把索引当作全量源码审阅。

实际核对的方法与沿用机制：

- development 与产品 `UIWidget.Ref/Bind/Unref`：保留现有 Widget、VM、Metadata、点击派发及页面资源所有权。
- 产品 `UIFight.ShowLane/AttachIndicators/Begin/ShowResult`、`FightRuntime.OpenRooms/Continue`：相机输出仍绑定既有 RawImage，战报播放与回城继续走原 Runtime。
- 产品 `BattleNumberPresenter.ShowComponent/ShowHealth`、`BattleLaneView.AttachIndicators/Open`：显示坐标仍由房间相机投影到实际 Surface，不另建数字或血条系统。
- 产品 `BattlePassageView.TickGather/BeginEncounter/UpdateRoom/ShowOutcome` 与既有 `MiniwowBattlePresentationSetup.ApplyPage/SetRow`：保留原几何比例、动画、Boss 通知和结算机制。
- 构建继续调用 miniwow 自带 Oathx 窗口相同的 `BuildBundles` 入口。

必要产品差异是本项目规定的 1080×1920 竖屏与原还原资源 1080×2400 不同；因此以真实视口布局，原生素材、相机与表现机制继续使用。

## 复测证据

| 状态 | 修复前 | 修复后 |
| --- | --- | --- |
| 集结 | [出战键裁切](before.png) | [完整出战与返回入口](gather-final.png) |
| 三路战斗 | [第三路被裁掉、Boss 血条错位](combat-before.png) | [三路完整与底部操作区](combat-final.png) |
| Boss | 同上 | [三路 Boss 血条](boss-final.png)、[预警与血条](boss-sequence-8.png) |
| 结算 | [顶部截断与返回键重叠](result-before.png) | [完整插画、三列卡片及返回键](result-retest.png) |
| 回城 | — | [实际点击返回后的村庄](home-return-verified.png) |

最终复测为已通关后的真实重打，原逻辑返回 `rewardCount=0`，因此奖励图标和数量不显示；不能把它描述为新获得三份奖励。首次自然通关前后的原始数据另存 `user-checkpoint.xml` / `first-battle-settled.xml`。

- 最终 BuildReport：Succeeded，0 errors、0 warnings，104.93 秒，见 `build-report.json`。`build-report-entry.json` 保留只修集结时的前一轮构建。
- 全项目业务手写代码、系统依赖检查通过：`code-combat.json` / `architecture-combat.json`。报告保留静态检查范围限制，不以此代替 Player 编译与设备运行。
- Unity Console 错误数 0：`editor-errors.json`。最终 Android 进程 Unity / AndroidRuntime 错误输出为空：`final-errors.txt`。
- APK 签名 v1/v2 验证通过，两个 META-INF 条目的常规提示保留在 `apk-signature.txt`。
- APK 为 197,508,884 bytes，SHA256 `dad3a4e0a51ada19767a1fd9d6214b3089a7466ba7c7eb5f5b0a4ee1c5c884e5`，包含两个 ARM 架构和 18 个产品 Bundle，见 `apk-audit.json`。
- Editor 构建后恢复 Local / `Assets/Data/Jsons`，身份文件不变，没有遗留构建、绑定请求或配置恢复文件。

## 存档记录

未清档、注入测试数据或人工修改 PlayerPrefs。实际自然通关与两次重打共形成三条场次收据，首通奖励哨子总量为 3，两次重打没有重复发放；最后记录为三路获胜。`final-playerprefs.xml` 与 `save-audit.json` 保存最终真实状态。

本次会话期间，金币从 18,710 变为 19,110，60111 最终状态为已领取；首次战斗结算快照金币仍是 18,710。本轮没有执行任务领取点击，诊断没有独立追踪这段领取的触发来源，不将 400 金币归因于重复战斗奖励。探索状态也有实际推进，因此不能声称存档逐值不变。

验收覆盖当前 MuMu 的 900×1600 正常胜利与重打流程；物理设备、其他安全区形状和战败结算未在本轮设备实测。
