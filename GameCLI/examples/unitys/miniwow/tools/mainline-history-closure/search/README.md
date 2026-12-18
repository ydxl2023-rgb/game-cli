# MW-046 搜索定点复核

[实时工单副本](../raw/046.json)要求实付、余额不足、重试、取消和完整重启。以下均为**辅助分支**，不接入 60980 自然链。[本机原件摘要](archives.json)路径起于 client/Library/GameCLI。

- [R6](../../mainline-chapters-15-26/independent/R6.md) 紫胜后，00058～60 第四单 87→86 券，关闭及 00064 领 62107 后四单相同。[R9](../../mainline-chapters-15-26/independent/R9.md) 00074～76 仍有前四单，另付 91→90 券，第五单 34ad08cc20be4616897d3f298a9a5a8f，关闭未重扣。00210、00211 与 R10 的 00001、00032～34 重启前后均 95 券，五单全文与 00075 相同。复核了三次历史运行的恢复记录及镜像摘要。
- [本次隔离执行](result.txt)使用 [R9 区域 2 末档 00210 和生产程序集](build.json)。真实历史请求重试返回 Unavailable，95 券五单。另一份脱离持久化的内存对象仅将 83009 余额设零，新请求返回 Insufficient，零券五单。两个调用对各自入参的前后序列化完全一致。使用真实 UTC，未调用存档、领取或结算。可在此目录运行 pwsh.exe -File ./isolated.ps1。
- [MW-072 第二轮](../../random-dungeon-system/acceptance/CANDIDATE02.md) 原始 search-denied.json 有 2400 档“副本随机券不足”、余额 0，重开余额 0，search-issues.json 为空。该历史声明输入早于 62101 门槛，拒绝反馈来自 UI 文本快照。[R9 审片](../../mainline-chapters-15-26/independent/media-R9.md) 片 3 的 177.600 已见两绿一蓝、券余 90，片 4 的 62.500 三路胜。[R6 原片冻结](../../mainline-chapters-15-26/independent/media-R6.md)仍不能证明紫胜动态。
- [取消脚本](cancel.py)仅离线核过原件和输入，未由本复核者操作 Unity。唯一操作者在产品根按共享轮次运行 python -B -X utf8 tools/mainline-history-closure/search/cancel.py --execute R1。沿用 Continuous 保护和 Mainline 的真实按钮、重开和恢复。以 R9 区域 2 原件打开搜索，SearchBtn 只查射线，点 CloseBtn 后退出并完整重启。不加券，不支付。执行结果另计，勿将历史付费后关闭当作本次付款前取消。

开发参考检查返回 stale，未刷新基线。按 development 与 Miniwow 的 GamePlugin.ReadConfigFiles / TryGetExcelFields、Config.IConfigData.GetName / GetData 核实绑定。沿用设备外 [Mono 验证方式](../../equipment-system/isolated/task/run.ps1)，仅读两张实际导出表。直接调用 ExploreEntity.SearchEvents(HomeVillageSave, int, string, long)，仅测拒绝分支。产品 HomeVillageEntity.SearchRandomEvents 只对 Applied 提交。BattleSearchView.Close 释放背景并关闭页面，BattleSystem.OnSearch 按页面与区域派发，ReportSearchProgress 读取购买数。未改产品、公共工具或工单。

