# 双缺货、顶部资源及材料不足

## 历史专项入口

唯一 Unity 操作者从产品目录执行。省略 `--execute` 只核本机输入、T1 源一致性和已编译观察器，不启动 Unity。

```powershell
python -X utf8 -B tools/continuous-01-14/product/feedback.py --observer productANew --execute
```

历史输入沿用 [history.py](../../mainline-chapters-11-14/history.py) 的 `RECRUITED`、`DRAW_HASH`，原件位于 `client/Library/GameCLI/MW078/history/20261215-034039-late/0058-restart-recruited-natural-preferences.json`，SHA256 为 `16606ba56ead002907548ca8d0a035b97d4ef537dd4991839b66db48ede10a99`。这是第 11 章历史分支，文件名沿用旧工具格式，不能计入自然档。已离线通过 productANew 检查。实跑继承 T1 的 execute、保护和恢复，限 360 秒，唯一输出在 `client/Library/GameCLI/Continuous/feedback/<运行目录>/`。原件首充展示日为 15，如跨日出现意外遮罩须保留记录，禁止触发购买。

## 复验路径与预期

1. 按 `HospitalEntity` 和 `InnEntity` 枚举，phase 0 仍在前往队列，phase 1 才是等待，waitReason 3 分别为 NoMedicine 和 NoFood。原件医院 133、137、138、141 在赶往等待点，旅店 125、127、129、139、143 已等待。两处自动生产关闭。实际加载后最多等待 45 秒，要求双方同时有真实缺货等待者，记录英雄、帧、时间和 UIHome。依次沿真实医院入口 60018 和裁缝 60016 导航行走，在两处再次读取双缺与 HUD。
2. 对照 [PRESENTATION.md](PRESENTATION.md) 的 60756 和 0045 原片，用 `dual-shortage` 区间原始 MP4 核对行走中与停步后的英雄位置、两条提示、顶部金币、宝石和行动力。仅有 waitReason 或两条相同文案不能证明画布层级、相互避让或资源可读。若气泡没有经过顶部资源区域，所缺交叠帧仍列待证。本路线未覆盖单独缺药、单独缺食、补货消失或多分辨率。
3. `armor-no-material` 区间由 UIHomeBuildingEntries.ArmorClick 打开二级裁缝，绑定 UIBlacksmithEntry 的 110111，核对预览图标、生产状态和数量 1。配置耗 76001×18、76006×8、70001×67，原件 76006 仅 5，确认前复读实际缺口。三项 BuyoutPrice 均为 0。按 `BlacksmithEntity.Forge`、`Quote` 和 `BlacksmithSystem` 的失败分支，缺料会进入 `UIBlacksmithConfirm.ShowFeedback`，不会产生可购买报价。只点一次 ConfirmClick，检查 TransientFeedback 绑定和活动 Text 均为“材料不足”，SupplyPanel 未开启，物品、铁匠账和任务回执不变。取消并关店后复核物品与铁匠账。文字是否完整、实际浮动效果仍由独立审片判定。

## 141 奖励层

0058 已持有 141，既无待结算呼唤，也无待展示奖励。医院中出现英雄 141 属于等待服务。对 HeroCompletion、MW078/history、MW054、HeroSystem 和 MultiPartyBattle/acceptance 的 3664 个按文件名筛选的候选 JSON 检查，排除保护件和用户档，未找到同时包含村庄全档及 pendingCall 141 的有效隔离输入。该筛查不覆盖所有本机文件。保留 [上批 C3 60753 审片记录](../../mainline-chapters-11-14/independent/c3-media.md) 及其 16.893 秒原尺寸证据。当前候选的 141 精确复验缺证，不能用 127 或 137 代签，也不为 141 回滚自然档或重抽。
