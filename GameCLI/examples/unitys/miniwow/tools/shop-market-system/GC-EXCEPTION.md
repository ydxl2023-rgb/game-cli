# MW-075 旧域 GC 句柄异常

2026-12-14，用户确认将已存在的同类异常单独记录，本次按功能、动态 UI、代码与架构审查结果收口。仅适用于 MW-075 第三轮对应的四条记录。未清空 Console，未变更检查门槛或重写独立签字，未运行第四轮。根因尚未定位，后续验收仍检查 Console。

## 依据

- 基线 8d433269 已有 [MW-070 检查记录](../hero-system/completion/acceptance/UI-DYNAMIC-TOTAL06.md#L96) 和 [MW-072 第一轮](../random-dungeon-system/acceptance/CANDIDATE01.md#L34)、[第二轮](../random-dungeon-system/acceptance/CANDIDATE02.md#L20) 同类报错。
- 本次第三轮 024-refusal-console.json 与 final-console.json 为同一组四条 Release of invalid GC handle，来自旧域，CLI 未提供脚本栈。原始目录见 [索引](EVIDENCE.md)。第二轮终态为零。用户另行反馈自行启动一次未复现，该反馈不计入正式轮次。
- [轮次台账](ROUNDS.md) 所列编辑器日志中，最近四条同类原生调用栈去除地址后各有 22 帧，分为 Coroutine::CleanupCoroutine 和 UploadHandlerRaw 析构两类。在该日志首次出现 RandomDungeon 字样之前，两类各有两条逐帧相同的记录。均经 EnterPlayMode、RestoreSceneBackups 和 UnityWebRequestAsyncOperation。商店运行时代码和装配器未直接使用 UnityWebRequest、UploadHandler 或 GCHandle。
- 历史记录支持将同类现象作为既有异常追踪。原生调用栈不能确定发起请求的脚本，不能据此排除所有间接影响，也未认定故障已修复。
