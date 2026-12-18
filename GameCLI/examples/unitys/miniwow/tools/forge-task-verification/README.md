# MW-051 中后期打造能力

2026-12-18 按 capability-increment 范围独立验收通过，2/3 轮结束。基线 main 99e2b7c6，无提交、推送或发布。未改变主线边界。

普通装备制造已接通打造任务，按签发后成功件数计。产品只改 [BlacksmithEntity.cs](../../client/Assets/Scripts/Systems/Blacksmith/BlacksmithEntity.cs)。数量增量用 long 计算再夹取，防止 int 回绕。生成前拒绝无效或不足的实例号空间、负生产记录及全店总数溢出，避免单配方尚可加而保存后全局求和失败。继续使用原容量错误反馈。未改 UI、配置、资产和存档格式。

[源码](SOURCE.md) · [31 项对照](forge-tasks.csv) · [账本](TRANSACTIONS.md) · [存档](SAVE.md) · [专项验收](ACCEPTANCE.md) · [轮次](ROUNDS.md) · [独立复核](REVIEW.md) · [证据定位](EVIDENCE.md) · [章节交接](HANDOFF.md)

原件复算与正式程序集隔离通过。真实制造走已开放建筑。63828 和后续任务均未在主线自然派发，交 MW-052、MW-057。MW-034、MW-056 和其他历史工单状态不变。
