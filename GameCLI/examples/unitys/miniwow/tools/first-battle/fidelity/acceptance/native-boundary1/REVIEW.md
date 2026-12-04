# MW-024 边界专项独立复验

在开发交接的 Unity 编辑器中以 Prepare(true) 隔离夹具分别运行入口和动作轨道两项专项。强弱胜负、领奖和旧档的独立结果见相邻 native-round1/REVIEW.md。

| 用例 | 判定和原始证据 |
| --- | --- |
| 加载中取消、立即重进、旧回调 | passed。首轮 GatherBack 因转场遮挡无法点中，原始失败见 entrance-1.log。复验等待真实射线可点后取消，立即经选关控件开新场。旧 OnOpened、FightFinished、FightClosed 均未提交进度，新场身份及主城上下文保留，手动出征后有三个房间。关闭后无活动场次、房间零、相机数回基线、余额19000。见 entrance.jsonl、entrance-2.log。 |
| 非法模型加载失败后重试 | passed 清理与重试。真实集结按钮触发后把一个模型号改为 int.MaxValue，原始 Console 记录 Assemble 的 IndexOutOfRangeException。Runtime 销毁且 Stopped，未产生收据，回城输入可用，再经选关集结出征，三个房间就绪。见 entrance.jsonl。 |
| 长动作及多目标效果 | passed。冻结同一 skill 轨道并推进播放时钟10秒，1×/2×时进度及轨道均保持。继续推进后分别2136、1088步结束，逐目标伤害和治疗轨迹相同。见 track.jsonl、track-1.log。 |
| 当前测试夹具 | passed。每次专项后暂停恢复并停止 Play，结束时确认退出 Play、Unity 进程为零、进程外验证两份封存及三个原生值一致。历史原村庄尚未恢复。见 final-guard.json。 |
