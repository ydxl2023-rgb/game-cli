# MW-074 交付与验收

**第 3 轮独立功能、UI 动态和代码规范均通过。** 本次基础系统必验项已闭合，三轮额度已用完。按影响复用的前两轮证据列在下方矩阵中。

目标为 examples/unitys/miniwow/client。产品改动清单及散列见 [R3 候选](r3.json)。[逐轮记录](ROUNDS.md) 保留前两轮未通过项和工具耗时。[来源、提交节点、批准差异及 MW-078 契约](CONTRACTS.md) 列出参考机制与实际消费者。

## 交付状态

|范围|结果与证据|
|---|---|
|基础机制|同一个 HomeVillageSave 管理离线和在线累计、时钟高水位、分段升级、联合领取与独立收据。资格为真实 60212 领取并通关至少一个原档位。旧档无历史补发。无章节开关、第二钱包或自动发货。|
|90 档配置|[propVillage.xlsx](../../config/propVillage.xlsx) 含 IdleProduction 与 IdleSetting。[propCommonText.xlsx](../../config/propCommonText.xlsx) 和官方语言导出承载动态文字。e2cs 正式生成的配置类和 bytes 与原顺序、物品、数值及下一档提示逐条一致。见 [逐表检查](independent/functional/r2-catalog.json)。|
|原生资源|[IdleProductionUI.xlsx](../../config/IdleProductionUI.xlsx) 含固定标签、控件与原图映射。沿既有税页安全区和 UGUI 原生制作链生成 UIHomeTax、UIHomeTaxReward 与 UIHome 红点，复用原税日报及共用奖励组件。[原始素材依据](independent/media/SOURCE.md) 和 [映射](widgets.json) 记录图片和尺寸。|
|资源铺量|客户端现有 BattleEntry 与 90 档相交 101001、101005、101010。其余 87 项有原表引用，未在本次安装战斗内容。未声称 90 场实战。|
|主线|没有重跑 054 或 076，没有开放第 11～14 章。自然时间链以真实历史档作为已具备的前置。未将历史进度、声明输入或隔离时间算作主线自然通关。|

## 验证矩阵及独立结论

|验证|记录|
|---|---|
|离线规则、资格、迁移、前后跳、跨日、整除守恒、末档、封顶升级、双空、单独税与不足 10 秒有税、重放及失败|[15 组隔离用例](independent/functional/r2-matrix.json) 对实际编译产物运行 2023 次断言。[R2 功能复核](independent/functional/r2.md) 说明真实调用和隔离输入的边界。|
|真实首胜与切档|[R1 真实 101005](independent/media/r1-promotion.md) 与 [功能复算](independent/functional/r1.md)，82860ms 按 40000、2151ms 按 40500，保留 944 余 3115500。后续无固定战斗逻辑变化。|
|合并、交付、日报与钱包|[R2 联合原片](independent/media/r2-combined.md) 中声明税袋输入，真实行走提交 17 笔，四种材料增加 5、4、4、4。挂机 324 和税 22 各有来源收据，合为 346 一次展示。现金直接进玩家金币，英雄账本、建筑收入、税明细口径未因挂机领取改变。|
|UI、时序和消费者|[R2 说明和 10 秒门槛](independent/media/r2-income.md)，[适配及红点](independent/media/r2-sizes.md)。1920 与 2400 及模拟安全区实际点击，2160、2340 核几何。声明起点模拟 16 小时封顶，640000 入账，红点清除。同期 77001×1 为独立探索事件。|
|最终正常启动、取消、完整重启及恢复|[独立功能](independent/functional/r3.md)、[自然原片审查](independent/media/r3-income.md)、[独立规范](independent/standards/r3.md) 和 [最终编辑器状态](final-editor.json)。实际退出判空是 R3 唯一产品改动，复用范围见 [差异记录](independent/functional/r3-impact.json)。|

## 原始证据

[原始索引](EVIDENCE.json) 记录路径、原片、帧时间戳、CLI、状态、完整重启及恢复文件的 SHA256。路径以产品目录为基准，原始运行目录均在 client/Library/GameCLI/MultiPartyBattle/acceptance 下。每次保护仅使用该次开始前最新用户档。最终 typed 三项、完整原生命名空间七项与当次双镜像相符。原片、全档、编译和临时缓存只在本机保留。正式导出及 Inspector 记录在 client/Library/GameCLI/IdleProduction 的 export2.log、inspector.json，代码与架构报告见 [签署索引](independent/standards/r3-audit.json)。

- [最终自然领取原片](../../client/Library/GameCLI/MultiPartyBattle/acceptance/20261214-210704-party-074-r3/income-window-video/capture.mp4)
- [联合领取原片](../../client/Library/GameCLI/MultiPartyBattle/acceptance/20261214-210114-party-074-r2/combined-window-video/capture.mp4)
- [封顶与尺寸原片](../../client/Library/GameCLI/MultiPartyBattle/acceptance/20261214-210114-party-074-r2/sizes-window-video/capture.mp4)
- [固定战斗首胜原片](../../client/Library/GameCLI/MultiPartyBattle/acceptance/20261214-205023-party-074-r1/promotion-window-video/capture.mp4)

## 边界

- **未实施范围**包括重复战斗资源铺量、章节内容和其他离线玩法。没有把挂机代码机制转给后续配表。
- **失败记录**包括开发首跑 Metadata 绑定异常、R1 规范与说明排版、R2 首次关闭静态缺陷，均保留原记录。未更改其他工单的失败或额度。
- **未实测范围**包括原作视频逐帧对照、真机、实等 16 小时、所有档位逐场自然通关和完整新档主线。原作动态对照限于恢复代码、协议、表和 FairyGUI 组件。战斗、计时、长时边界和实际运行证据分列。
- **有依据的不适用**为 Main/IdlePage 独立入口。恢复代码只见声明、注册及类实现。金币 Display=false，不另造背包物品格。未接入原服。
