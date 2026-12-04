# 已确认布局问题的定向修复

2026-12-02。接续“只修复这几处有问题的布局”。保留原截图复核作为历史证据，不将本次结果追写为旧截图已通过。

## 本次结果

最终生成规则已由 Unity 原生 API 应用到 8 个问题预制：UILogin、UIHomeOpening、UIBattleEntry、UIBattlePassage、UIFight、UIHomeHospital、UIInn、UIBlacksmith。对照 `layout-repair-before`，其余 24 个受审预制内容未变；32 个预制的 GUID、所有原始对象 ID 及 39 处 Metadata 内容均保留。重复执行定向应用后，32 个预制哈希全部不变。

| 原问题 | 修复与本次证据 |
| --- | --- |
| V01 登录、回城背景变形 | 按原素材逻辑画幅 720/1560 设置 EnvelopeParent，避免使用打包存储的 512×2048 比例。[登录](repair-after-safe/Login-UILogin-main-contact.png)、[回城](repair-after-safe/BattleEntry-UIBattlePassage-loading-contact.png) |
| V02 招募展示背景拉伸 | 将背景图片拆到独立视口下，按逻辑比例覆盖，前景保持原有绑定与尺寸。[四档高度](repair-after-safe/Home-UIHomeOpening-recruit-contact.png) |
| V03 地图状态牌遮挡 | 改为底部关系定位，与头像栏、地区操作分别保留间距；普通/安全区四档几何交集检查通过。[地图](repair-after-safe/BattleEntry-UIBattleEntry-map-contact.png) |
| V04 集结标记压叠 | 预览圆圈重新排位，文字挂到所属圆圈下，跟随运行时原有圆圈投影；四档圈间及与底部面板的交集检查通过。[集结](repair-after-safe/BattleEntry-UIFight-gather-contact.png) |
| V05 医院详情遮药瓶 | 详情底板移到底部区域，四档普通/安全区均不与药瓶点击区域相交。[医院详情](repair-after-safe/Hospital-UIHomeHospital-details-contact.png) |
| V06 安全区漏底、结算色带 | 背景与遮罩独立覆盖全屏，前景继续使用安全区；结算停用重复背景图层。[说明遮罩](repair-after-safe/Hospital-UIHomeHospital-information-contact.png)、[结算](repair-after-safe/BattleEntry-UIFight-result-contact.png) |
| V07 铁匠铺拼接边界 | 背景上沿跟随内容关系，底栏背景延伸到底部安全区。[铁匠铺](repair-after-safe/Blacksmith-UIBlacksmith-catalog-contact.png) |

## 验证范围

- `repair-after/renders.json`、`repair-after-safe/renders.json`：各 104 张，共 26 个状态 × 4 档高度 × 2 组。两组各检查 572 个活动按钮边界，越界为 0。背景比例、全屏遮罩覆盖、地图/集结/医院的上述几何断言通过。针对问题状态查看了四档联系图。
- `repair-native-validation.json`：32 个预制缺失脚本、缺失引用和无效 Metadata 均为 0。
- `repair-code-completed.json`、`repair-architecture-completed.json`：本次重新执行均通过。Unity 编译完成，`repair-editor-errors.json` 错误数为 0。
- `repair-validation-summary.json`：本次资产哈希、保留检查、按钮与几何汇总、源码哈希及重复应用结果。

这些是未绑定 VM 的 Editor 资产预览。旅店详情仍缺少可见的完整提示内容，不能用该状态截图验收完整详情功能；文字、动态列表、世界场景及完整战斗流程的既有证据缺口仍保留。本次没有 Android 构建或设备验收，不恢复“整个产品视觉验收通过”的结论。

版本库保留制作源码、规则、检查报告和联系图。逐张原始 PNG、实施前源码/资产快照及设备构建产物保留在本地，不随本次提交上传；原始预览可通过上述 Editor 请求重新采集。报告内原始文件路径用于本地证据追溯。

## 机制与接续说明

沿用 `MiniwowUiAdaptationSetup.ApplyLayouts` 的请求队列、dry-run、PrefabUtility 保存以及原有 Widget/Metadata 机制；产品差异仅为 UGUI 背景逻辑比例、局部锚点、背景与安全区分离及圆圈文字父子关系。没有引入第二套 UI 管理或绑定方案。源码研究及既有漂移记录见 `../../research/ui-adaptation/`；接续时重新运行漂移检查，基线仍为 stale，未刷新公共基线。本次接续未再修改 C#，仅应用已有最终规则、采集验证并记录结果。

写入前读取 Studio 项目 `p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3` 的 unity-binding API，状态 verified；返回目录及身份文件的 Unity ID 均为 `83c29c9f-21c1-4597-9691-6707ca146fa7`。

旧聊天最后一轮持续约 78 分钟，期间有多轮修改、编译和截图，末尾预制请求等待 50 秒超时后中断。接续时 Unity 已正常响应：重新定向应用不到 1 秒，两组截图约十几秒完成。现有证据无法确定此前请求延迟的具体原因。
